package handlers

import (
	"encoding/json"
	"fmt"
	"log"
	"net/http"
	"strings"
	"time"

	"go_microservice_review/models"  // Package per la gestione della struttura delle recensioni
	"go_microservice_review/storage" // Package per la gestione in memoria delle recensioni
)

// UpdateReviewHandlers è lo struct che incapsula il riferimento allo storage delle recensioni da modificare.
type UpdateReviewHandlers struct {
	Storage *storage.UpdateReviewStorage
}

// UpdateReviewHandler gestisce la richiesta PUT da parte del client C# per aggiornare una recensione già inviata.
func (h *UpdateReviewHandlers) UpdateReviewHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPut {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}
	log.Println("INFO: Richiesta POST ricevuta su /api/modifica_recensione")

	// Verifica presenza e correttezza del token JWT nell'header
	authHeader := r.Header.Get("Authorization")
	if authHeader == "" || !strings.HasPrefix(authHeader, "Bearer ") {
		http.Error(w, "Token JWT mancante o malformato", http.StatusUnauthorized)
		log.Println("WARN: Header Authorization assente o scorretto")
		return
	}
	tokenString := strings.TrimPrefix(authHeader, "Bearer ")
	claims, err := decodeToken(tokenString)
	if err != nil {
		http.Error(w, "Token JWT non valido", http.StatusUnauthorized)
		return
	}

	// Decodifica il wrapper della richiesta C#
	var reqWrapper models.CSharpRequestWrapper
	if err := json.NewDecoder(r.Body).Decode(&reqWrapper); err != nil {
		http.Error(w, "Errore nel parsing JSON", http.StatusBadRequest)
		log.Printf("ERROR: Parsing JSON fallito - %v", err)
		return
	}

	// Controlla il tipo di richiesta
	if reqWrapper.Type != "UpdateReview" {
		http.Error(w, "Azione non supportata", http.StatusBadRequest)
		log.Printf("WARN: Azione %s non supportata", reqWrapper.Type)
		return
	}

	// Decodifica il contenuto della richiesta in una struct di aggiornamento recensione
	var updateData models.ClientReviewUpdateRequest
	if err := json.Unmarshal(reqWrapper.Data, &updateData); err != nil {
		http.Error(w, "Payload non valido", http.StatusBadRequest)
		log.Printf("ERROR: Payload non valido - %v", err)
		return
	}
	log.Printf("DEBUG: Recensione ricevuta: %+v", updateData)

	// Verifica che l'ID cliente della recensione corrisponda a quello del token
	if updateData.IdCliente != claims.ID {
		http.Error(w, "ID cliente non corrispondente", http.StatusForbidden)
		log.Printf("WARN: ID cliente %d non corrisponde al token %d", updateData.IdCliente, claims.ID)
		return
	}

	// Controlla che i dati fondamentali della recensione siano validi
	if updateData.Testo == "" || updateData.Voto < 1 || updateData.Voto > 5 || updateData.IdModello == 0 || updateData.IdNoleggio == 0 || updateData.Id == 0 || updateData.IdCliente == 0 {
		http.Error(w, "Dati recensione incompleti o non validi", http.StatusBadRequest)
		log.Println("ERROR: Dati recensione incompleti o errati")
		return
	}

	// Crea una nuova struct Review con stato "In_attesa"
	review := models.UpdateReview{
		Id:         updateData.Id,
		IdNoleggio: updateData.IdNoleggio,
		IdModello:  updateData.IdModello,
		IdCliente:  claims.ID,
		Testo:      updateData.Testo,
		Voto:       updateData.Voto,
		Stato:      "In_attesa",
	}

	// Salva nello storage la nuova versione della recensione
	h.Storage.AddReview(review)

	// Risposta al client
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusAccepted)
	json.NewEncoder(w).Encode(map[string]interface{}{
		"message":   "Recensione modificata inviata per moderazione.",
		"review_id": review.Id,
	})
	log.Printf("INFO: Notifica a C++ Admin: Nuove recensione in attesa di moderazione")
}

// GetPendingIntReviewsForAdmin consente al pannello admin C++ di ottenere tutte le recensioni modificate in attesa.
func (h *UpdateReviewHandlers) GetPendingIntReviewsForAdmin(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}

	pendingReviews := h.Storage.GetPendingReviews()

	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(pendingReviews)
	log.Printf("INFO: Fornite %d recensioni in attesa all'admin C++\n", len(pendingReviews))
}

// HandleModerationDecisionInt gestisce la decisione (approvata/respinta) dell'admin per recensioni modificate.
func (h *UpdateReviewHandlers) HandleModerationDecisionInt(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodPut {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}

	var decision models.UpdateModerationDecisionRequest
	if err := json.NewDecoder(r.Body).Decode(&decision); err != nil {
		http.Error(w, "Errore parsing JSON", http.StatusBadRequest)
		return
	}

	if decision.Id == 0 || (decision.Stato != "Approvata" && decision.Stato != "Respinta") {
		http.Error(w, "Decisione di moderazione non valida", http.StatusBadRequest)
		return
	}

	review, err := h.Storage.GetReviewByID(decision.Id)
	if err != nil {
		http.Error(w, "Recensione non trovata", http.StatusNotFound)
		return
	}

	// Aggiorna lo stato e il motivo di rifiuto se presente
	review.Stato = decision.Stato
	review.MotivoRifiuto = decision.MotivoRifiuto

	if err := h.Storage.UpdateReview(review); err != nil {
		http.Error(w, "Errore aggiornamento recensione", http.StatusInternalServerError)
		log.Printf("ERRORE: Impossibile aggiornare la recensione %d: %v\n", review.Id, err)
		return
	}

	// Risposta
	response := map[string]interface{}{
		"review_id": review.Id,
		"status":    review.Stato,
	}
	if review.Stato == "Approvata" {
		log.Printf("Recensione con Id %d approvata dall'admin C++ \n", review.Id)
	} else {
		log.Printf("Recensione con Id %d rifiutata. Motivo: '%s'.\n", review.Id, review.MotivoRifiuto)
	}

	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(http.StatusOK)
	json.NewEncoder(w).Encode(response)
}

// CheckReviewStatusInt permette al client di sapere se la recensione è stata approvata, respinta o è ancora in attesa.
func (h *UpdateReviewHandlers) CheckReviewStatusInt(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}

	// Validazione JWT
	authHeader := r.Header.Get("Authorization")
	if authHeader == "" || !strings.HasPrefix(authHeader, "Bearer ") {
		http.Error(w, "Token mancante", http.StatusUnauthorized)
		return
	}
	tokenString := strings.TrimPrefix(authHeader, "Bearer ")
	claims, err := decodeToken(tokenString)
	if err != nil {
		http.Error(w, "Token non valido", http.StatusUnauthorized)
		return
	}

	// Recupera l'ID recensione dalla query string
	reviewIDStr := r.URL.Query().Get("review_id")
	if reviewIDStr == "" {
		http.Error(w, "ID recensione mancante", http.StatusBadRequest)
		return
	}

	var reviewID int
	fmt.Sscanf(reviewIDStr, "%d", &reviewID)

	// Recupera la recensione dal database
	review, err := h.Storage.GetReviewByID(reviewID)
	if err != nil {
		http.Error(w, "Recensione non trovata", http.StatusNotFound)
		return
	}

	// Verifica che la recensione appartenga al cliente del token
	if review.IdCliente != claims.ID {
		http.Error(w, "Accesso negato", http.StatusForbidden)
		return
	}

	switch review.Stato {
	case "Approvata":
		err := json.NewEncoder(w).Encode(map[string]string{
			"message": "Recensione modificata e pubblicata con successo.",
		})
		if err != nil {
			http.Error(w, "Errore JSON", http.StatusInternalServerError)
			log.Printf("ERROR: Fallita codifica JSON per recensione approvata: %v", err)
			return
		}
		// Eliminazione asincrona della recensione
		go func(id int) {
			time.Sleep(1000 * time.Second)
			if err := h.Storage.DeleteReview(id); err != nil {
				log.Printf("ERROR: Impossibile eliminare la recensione %d dopo approvazione: %v", id, err)
			}
		}(reviewID)

	case "Respinta":
		err := json.NewEncoder(w).Encode(map[string]string{
			"error": fmt.Sprintf("Recensione respinta: %s", review.MotivoRifiuto),
		})
		if err != nil {
			http.Error(w, "Errore JSON", http.StatusInternalServerError)
			log.Printf("ERROR: Fallita codifica JSON per recensione respinta: %v", err)
			return
		}
		go func(id int) {
			time.Sleep(1000 * time.Second)
			if err := h.Storage.DeleteReview(id); err != nil {
				log.Printf("ERROR: Impossibile eliminare la recensione %d dopo approvazione: %v", id, err)
			}
		}(reviewID)

	default:
		log.Printf("INFO: Recensione con id %d in attesa di moderazione.", reviewID)
	}
}

// GetPendingReviewModifiedHandler restituisce al client C# l'elenco degli ID delle recensioni modificate e ancora in attesa.
func (h *UpdateReviewHandlers) GetPendingReviewModifiedHandler(w http.ResponseWriter, r *http.Request) {
	if r.Method != http.MethodGet {
		http.Error(w, "Metodo non consentito", http.StatusMethodNotAllowed)
		return
	}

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

	// Ottiene tutte le recensioni "In_attesa" modificate dal cliente
	pendingReviews := h.Storage.GetPendingReviewsModifiedByCliente(claims.ID)

	// Crea un set per evitare duplicati
	reviewSet := make(map[int]struct{})
	for _, rev := range pendingReviews {
		reviewSet[rev.Id] = struct{}{}
	}

	// Converte il set in una lista
	reviewIDs := make([]int, 0, len(reviewSet))
	for id := range reviewSet {
		reviewIDs = append(reviewIDs, id)
	}

	// Risposta JSON
	w.Header().Set("Content-Type", "application/json")
	json.NewEncoder(w).Encode(reviewIDs)
}
