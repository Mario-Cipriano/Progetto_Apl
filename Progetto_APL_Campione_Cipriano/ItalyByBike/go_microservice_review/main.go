package main

import (
	"log"
	"net/http"

	"go_microservice_review/handlers" //package che contiene i gestori delle richieste HTTP
	"go_microservice_review/storage"
)

func main() {
	// Inizializza il ReviewStorage
	// Specifica il nome del file JSON per la persistenza.
	reviewStorage := storage.NewReviewStorage("recensioni.json")

	// Inizializza gli handler con l'istanza dello storage
	reviewHandlers := &handlers.ReviewHandlers{
		Storage: reviewStorage,
	}
	// Inizializza lo storage updateStorage
	// Specifica il nome del file JSON per la persistenza.
	updateStorage := storage.UpdateNewReviewStorage("UpdateReviews.json")

	updatereviewHandlers := &handlers.UpdateReviewHandlers{
		Storage: updateStorage,
	}
	//Crea un nuovo router HTTP che permette di associare gli endpoint agli  handler specifici.
	mux := http.NewServeMux()

	//  Registra gli handler come metodi dell'istanza di ReviewHandlers
	mux.HandleFunc("/api/recupera_noleggi", reviewHandlers.GetPendingRentalsHandler)
	mux.HandleFunc("/api/invia_recensioni", reviewHandlers.SubmitReviewHandler)
	mux.HandleFunc("/recensioni_in_attesa", reviewHandlers.GetPendingReviewsForAdmin)
	mux.HandleFunc("/recensioni_moderate", reviewHandlers.HandleModerationDecision)
	mux.HandleFunc("/api/controllo_stato_recensione", reviewHandlers.CheckReviewStatus)

	mux.HandleFunc("/api/recupera_recensioni", updatereviewHandlers.GetPendingReviewModifiedHandler)
	mux.HandleFunc("/api/modifica_recensione/", updatereviewHandlers.UpdateReviewHandler)
	mux.HandleFunc("/recensioni_da_modificare_in_attesa", updatereviewHandlers.GetPendingIntReviewsForAdmin)
	mux.HandleFunc("/recensioni_da_modificare_moderate", updatereviewHandlers.HandleModerationDecisionInt)
	mux.HandleFunc("/api/controllo_stato_modifica_recensione", updatereviewHandlers.CheckReviewStatusInt)

	// Fallback per tutte le altre rotte non riconosciute
	mux.HandleFunc("/", func(w http.ResponseWriter, r *http.Request) {
		log.Printf("WARN: Endpoint non trovato: %s %s", r.Method, r.URL.Path)
		http.Error(w, "Endpoint non valido", http.StatusNotFound)
	})

	// Wrappa il mux con logging middleware
	loggedMux := logRequestMiddleware(mux)

	log.Println("Server avviato sulla porta :9000...")
	err := http.ListenAndServe(":9000", loggedMux)
	if err != nil {
		log.Fatalf("Errore avvio server: %v", err)
	}
}

// Middleware per loggare tutte le richieste
func logRequestMiddleware(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		next.ServeHTTP(w, r)
	})
}
