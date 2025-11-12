package handlers

import (
	"encoding/json"
	"fmt"
	"go_microservice_review/models"
	"go_microservice_review/storage" // Importa il package storage
	"log"
	"net/http"
	"strconv" //per conversione stringa a int
	"strings"
	"time"
)

// ReviewHandlers struct contiene un puntatore all'istanza di ReviewStorage.
// Tutte le funzioni handler diventeranno metodi di questa struct.
type ReviewHandlers struct {
	Storage *storage.ReviewStorage // Un puntatore alla tua istanza di ReviewStorage
}

// SubmitReviewHandler gestisce la ricezione della recensione dal client C#
func (h *ReviewHandlers) SubmitReviewHandler(w http.ResponseWriter, r *http.Request) {

	if r.Method != http.MethodPost {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}
	log.Println("INFO: Richiesta POST ricevuta su /api/invia_recensioni")
	// Verifica la presenza e la correttezza del token JWT
	authHeader := r.Header.Get("Authorization")
	if authHeader == "" || !strings.HasPrefix(authHeader, "Bearer ") {
		http.Error(w, "Token JWT mancante o malformato", http.StatusUnauthorized)
		log.Println("WARN: Header Authorization assente o scorretto")
		return
	}
	//Estrae il token e verifica che sia valido.
	//Decodifica il JWT per ottenere i claims, come l’ID cliente
	tokenString := strings.TrimPrefix(authHeader, "Bearer ")

	claims, err := decodeToken(tokenString)
	if err != nil {
		http.Error(w, "Token JWT non valido", http.StatusUnauthorized)
		return
	}

	var reqWrapper models.CSharpRequestWrapper
	err = json.NewDecoder(r.Body).Decode(&reqWrapper)
	if err != nil {
		http.Error(w, fmt.Sprintf("Errore nel parsing JSON: %v", err), http.StatusBadRequest)
		log.Printf("ERROR: Parsing JSON fallito - %v", err)
		return
	}
	//verifica del tipo di richiesta
	if reqWrapper.Type != "CreateReview" {
		http.Error(w, "Azione non supportata", http.StatusBadRequest)
		log.Printf("WARN: Azione %s non supportata", reqWrapper.Type)
		return
	}

	var clientReview models.ClientReviewRequest
	err = json.Unmarshal(reqWrapper.Data, &clientReview)
	if err != nil {
		http.Error(w, fmt.Sprintf("Errore nel parsing del payload: %v", err), http.StatusBadRequest)
		log.Printf("ERROR: Payload non valido - %v", err)
		return
	}
	log.Printf("DEBUG: Recensione ricevuta: %+v", clientReview)
	//Estrae il vero oggetto recensione dal campo Data del wrapper.
	if clientReview.IdCliente != claims.ID {
		http.Error(w, "ID cliente non corrispondente al token", http.StatusForbidden)
		log.Printf("WARN: ID cliente %d non corrisponde al token %d", clientReview.IdCliente, claims.ID)
		return
	}
	//Verifica che il cliente del token sia davvero colui che sta inviando la recensione.
	if clientReview.Testo == "" || clientReview.Voto < 1 || clientReview.Voto > 5 || clientReview.IdModello == 0 || clientReview.IdNoleggio == 0 || clientReview.IdCliente == 0 {
		http.Error(w, "Dati recensione incompleti o non validi", http.StatusBadRequest)
		log.Println("ERROR: Dati recensione incompleti o errati")
		return
	}
	//Controlli di validazione sul contenuto della recensione.
	review := models.Review{
		IdNoleggio: clientReview.IdNoleggio,
		IdModello:  clientReview.IdModello,
		IdCliente:  claims.ID,
		Testo:      clientReview.Testo,
		Voto:       clientReview.Voto,
		Stato:      "In_attesa",
	}

	//Crea un oggetto Review e lo salva nello storage in stato "In_attesa".

	createdReview := h.Storage.AddReview(review)
	//log.Println("DEBUG: Scrivo header risposta HTTP...")
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusAccepted)
	json.NewEncoder(w).Encode(map[string]interface{}{"message": "Recensione inviata per moderazione.",
		"review_id": createdReview.Id})
	log.Printf("INFO: Notifica a C++ Admin: Nuove recensione in attesa di moderazione")
}

// GetPendingReviewsForAdmin gestisce la richiesta del C++ Admin per ottenere le recensioni in attesa.
func (h *ReviewHandlers) GetPendingReviewsForAdmin(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}

	// Chiama il metodo GetPendingReviews sull'istanza di storage
	pendingReviews := h.Storage.GetPendingReviews()

	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(pendingReviews)
	log.Printf("INFO: Fornite %d recensioni in attesa all'admin C++\n", len(pendingReviews))
}

// HandleModerationDecision gestisce la decisione dell'amministratore, ricevuta dal client C++ Admin.(richiesta PUT)
// verifica che la richiesta sia put
func (h *ReviewHandlers) HandleModerationDecision(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPut {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}

	var decision models.ModerationDecisionRequest
	err := json.NewDecoder(r.Body).Decode(&decision)
	if err != nil {
		http.Error(w, fmt.Sprintf("Errore nel parsing della decisione JSON: %v", err), http.StatusBadRequest)
		return
	}
	//Legge la decisione (ID + stato + eventuale motivo rifiuto).
	if decision.Id == 0 || (decision.Stato != "Approvata" && decision.Stato != "Respinta") {
		http.Error(w, "Decisione di moderazione non valida (ID o Stato mancante/non valido). Stato deve essere 'Approvata' o 'Respinta'.", http.StatusBadRequest)
		return
	}

	// Recupera la recensione
	review, err := h.Storage.GetReviewByID(decision.Id)
	if err != nil {
		http.Error(w, "Recensione non trovata nel sistema di moderazione del Go.", http.StatusNotFound)
		return
	}

	// Aggiorna stato e motivo rifiuto
	review.Stato = decision.Stato
	review.MotivoRifiuto = decision.MotivoRifiuto

	// Aggiorna recensione
	err = h.Storage.UpdateReview(review)
	if err != nil {
		http.Error(w, "Impossibile aggiornare lo stato della recensione.", http.StatusInternalServerError)
		log.Printf("ERRORE: Impossibile aggiornare la recensione %d: %v\n", review.Id, err)
		return
	}
	//Invia una risposta JSON all’admin con l’ID e lo stato aggiornato.
	response := map[string]interface{}{
		"review_id": review.Id,
		"status":    review.Stato,
	}

	if review.Stato == "Approvata" {

		log.Printf("Recensione con Id %d approvata dall'admin C++ \n", review.Id)
	} else { // Respinta
		log.Printf("Recensione con Id %d rifiutata. Motivo: '%s'.\n", review.Id, review.MotivoRifiuto)

	}
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusOK)
	json.NewEncoder(w).Encode(response)
}

// CheckReviewStatus gestisce la richiesta di polling per verificare lo stato della recensione.
func (h *ReviewHandlers) CheckReviewStatus(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}

	// Controlla e valida il token JWT dall'header Authorization
	authHeader := r.Header.Get("Authorization")
	if authHeader == "" || !strings.HasPrefix(authHeader, "Bearer ") {
		http.Error(w, "Token JWT mancante o malformato", http.StatusUnauthorized)
		return
	}
	tokenString := strings.TrimPrefix(authHeader, "Bearer ")

	claims, err := decodeToken(tokenString)
	if err != nil {
		http.Error(w, "Token JWT non valido", http.StatusUnauthorized)
		return
	}

	// Recupera l'ID recensione dai parametri query
	reviewIDStr := r.URL.Query().Get("review_id")
	if reviewIDStr == "" {
		http.Error(w, "ID recensione mancante", http.StatusBadRequest)
		return
	}

	reviewID, err := strconv.Atoi(reviewIDStr) // Converte stringa in int
	if err != nil {
		http.Error(w, "ID recensione non valido (deve essere un numero intero)", http.StatusBadRequest)
		log.Printf("ERROR: Formato ID recensione non valido '%s': %v", reviewIDStr, err)
		return
	}
	// Recupera la recensione dallo storage
	review, err := h.Storage.GetReviewByID(reviewID)
	if err != nil {
		http.Error(w, "Recensione non trovata", http.StatusNotFound)
		return
	}

	// Controlla che il cliente della recensione corrisponda al token
	if review.IdCliente != claims.ID {
		http.Error(w, "Accesso negato: recensione non appartiene al cliente", http.StatusForbidden)
		return
	}

	w.Header().Set("Content-Type", "application/json")
	//Se la recensione è approvata, invia conferma e pianifica cancellazione futura.
	switch review.Stato {
	case "Approvata":
		json.NewEncoder(w).Encode(map[string]string{
			"message": "Recensione pubblicata con successo.",
		})
		if err != nil {
			http.Error(w, "Errore durante l'invio della risposta JSON", http.StatusInternalServerError)
			log.Printf("ERROR: Fallita codifica JSON per recensione approvata: %v", err)
			return
		}
		//elimina recensione dallo storage dopo che invio la risposta al client
		go func(id int) {
			time.Sleep(1000 * time.Second) // puoi regolare il tempo
			err := h.Storage.DeleteReview(id)
			if err != nil {
				log.Printf("Errore eliminazione recensione %d: %v", id, err)
			} else {
				log.Printf("Recensione %d eliminata dallo storage dopo pubblicazione.", id)
			}
		}(reviewID)
		//Se rifiutata, invia errore con motivo e pianifica rimozione.
	case "Respinta":
		json.NewEncoder(w).Encode(map[string]string{
			"error": fmt.Sprintf("Recensione respinta per motivo: %s", review.MotivoRifiuto),
		})
		if err != nil {
			http.Error(w, "Errore durante l'invio della risposta JSON", http.StatusInternalServerError)
			log.Printf("ERROR: Fallita codifica JSON per recensione respinta: %v", err)
			return
		}
		//elimina la recensione dalla mappa
		go func(id int) {
			time.Sleep(1000 * time.Second) // Stesso tempo o diverso, come preferisci
			err := h.Storage.DeleteReview(id)
			if err != nil {
				log.Printf("Errore eliminazione recensione %d: %v", id, err)
			} else {
				log.Printf("Recensione %d eliminata dallo storage dopo rifiuto.", id)
			}
		}(reviewID)
	default:
		log.Printf("INFO: Recensione con id %d in attesa di moderazione.", reviewID)

	}
}

// / GetPendingRentalsHandler restituisce l'elenco degli ID di noleggio
// per cui il cliente autenticato ha recensioni ancora "in attesa" (non approvate o rifiutate).
func (h *ReviewHandlers) GetPendingRentalsHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}
	//	Estrae il token rimuovendo il prefisso "Bearer "

	authHeader := r.Header.Get("Authorization")
	if authHeader == "" || !strings.HasPrefix(authHeader, "Bearer ") {
		http.Error(w, "Token JWT mancante o malformato", http.StatusUnauthorized)
		return
	}
	tokenString := strings.TrimPrefix(authHeader, "Bearer ")
	// Decodifica e valida il token per ottenere i dati del cliente (claims)
	claims, err := decodeToken(tokenString)
	if err != nil {
		http.Error(w, "Token JWT non valido", http.StatusUnauthorized)
		return
	}

	// Ora recupera le recensioni in attesa dell'utente specifico (claims.ID)
	pendingReviews := h.Storage.GetPendingReviewsByCliente(claims.ID)

	// Itera su tutte le recensioni trovate e aggiunge gli ID dei noleggi al set
	rentalSet := make(map[int]struct{})
	for _, rev := range pendingReviews {
		rentalSet[rev.IdNoleggio] = struct{}{}
	}
	// Converte la mappa (set) in una slice di interi per la risposta JSON
	rentalIDs := make([]int, 0, len(rentalSet))
	for id := range rentalSet {
		rentalIDs = append(rentalIDs, id)
	}
	// Imposta il tipo di contenuto della risposta HTTP in JSON
	w.Header().Set("Content-Type", "application/json")
	//  Invia la lista di ID noleggio come JSON al client
	json.NewEncoder(w).Encode(rentalIDs)
}
