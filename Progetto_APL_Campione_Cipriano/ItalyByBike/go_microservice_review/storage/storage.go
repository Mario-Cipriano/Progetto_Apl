package storage

import (
	"encoding/json"
	"fmt"
	"go_microservice_review/models" // Importa il package models  // Per leggere e scrivere file
	"log"
	"os"   // Per controllare l'esistenza del file e rinominarlo
	"sync" // Per garantire la concorrenza safe
)

// ReviewStorage incapsula la mappa delle recensioni e il percorso del file di persistenza.
type ReviewStorage struct {
	reviewsMap map[int]models.Review // La mappa effettiva delle recensioni in memoria,
	filePath   string
	nextID     int
	mu         sync.RWMutex
}

// NewReviewStorage crea e inizializza una nuova istanza di ReviewStorage.
// Tenta di caricare le recensioni da un file specificato all'avvio.
func NewReviewStorage(path string) *ReviewStorage {
	rs := &ReviewStorage{
		reviewsMap: make(map[int]models.Review), // Inizializza la mappa vuota
		filePath:   path,
		nextID:     1,
	}
	rs.loadReviewsFromFile() // Tenta di caricare le recensioni esistenti
	return rs
}

// loadReviewsFromFile carica le recensioni dal file JSON nel reviewsMap in memoria.
func (rs *ReviewStorage) loadReviewsFromFile() {
	rs.mu.Lock() // Blocca per la scrittura sulla mappa
	defer rs.mu.Unlock()

	data, err := os.ReadFile(rs.filePath)
	if err != nil {
		if os.IsNotExist(err) {
			log.Printf("INFO: File di recensioni '%s' non trovato. Inizializzo storage vuoto.\n", rs.filePath)
		} else {
			log.Printf("ERRORE: Impossibile leggere il file '%s': %v. Inizializzo storage vuoto.\n", rs.filePath, err)
		}
		rs.reviewsMap = make(map[int]models.Review)
		rs.nextID = 1 // Resetta contatore se il file non esiste o è vuoto/corrotto
		return
	}

	var loadedReviews []models.Review
	if err := json.Unmarshal(data, &loadedReviews); err != nil {
		log.Printf("ERRORE: Impossibile parsare JSON dal file '%s': %v. Contenuto: %s. Inizializzo storage vuoto.\n", rs.filePath, err, string(data))
		rs.reviewsMap = make(map[int]models.Review)
		rs.nextID = 1 // Resetta contatore in caso di errore
		return
	}

	rs.reviewsMap = make(map[int]models.Review, len(loadedReviews))
	maxID := 0
	for _, review := range loadedReviews {
		rs.reviewsMap[review.Id] = review
		if review.Id > maxID {
			maxID = review.Id // Trova l'ID massimo esistente
		}
	}
	rs.nextID = maxID + 1
	log.Printf("INFO: Caricate %d recensioni dal file '%s'. Prossimo ID: %d.\n", len(rs.reviewsMap), rs.filePath, rs.nextID)
}

// saveReviewsToFile serializza tutte le recensioni dalla mappa in memoria e le salva sul file JSON.
func (rs *ReviewStorage) saveReviewsToFile() error {

	// ⚠️ NON usiamo lock qui perché è già preso da chi chiama
	reviewsToSave := make([]models.Review, 0, len(rs.reviewsMap))
	log.Printf("DEBUG_SAVE: reviewsMap contiene %d recensioni", len(rs.reviewsMap))
	for _, review := range rs.reviewsMap {
		reviewsToSave = append(reviewsToSave, review)
	}

	jsonData, err := json.MarshalIndent(reviewsToSave, "", "  ")
	if err != nil {
		log.Printf("ERROR_SAVE: impossibile serializzare le recensioni in JSON: %v", err)
		return fmt.Errorf("impossibile serializzare le recensioni in JSON: %w", err)
	}
	tempFilePath := rs.filePath + ".tmp"
	if err := os.WriteFile(tempFilePath, jsonData, 0644); err != nil {
		//log.Printf("ERROR_SAVE: impossibile scrivere sul file temporaneo '%s': %v", tempFilePath, err)
		return fmt.Errorf("impossibile scrivere sul file temporaneo '%s': %w", tempFilePath, err)
	}
	if err := os.Rename(tempFilePath, rs.filePath); err != nil {
		return fmt.Errorf("impossibile rinominare il file temporaneo in '%s': %w", rs.filePath, err)
	}

	log.Printf("INFO: Salvate %d recensioni nel file '%s'.\n", len(reviewsToSave), rs.filePath)
	return nil
}

//  METODI PER L'INTERAZIONE CON LO STORAGE

// AddReview aggiunge una nuova recensione alla mappa.
func (rs *ReviewStorage) AddReview(review models.Review) models.Review {

	rs.mu.Lock()
	defer rs.mu.Unlock()
	review.Id = rs.nextID
	rs.nextID++ // Incrementa per la prossima recensione
	rs.reviewsMap[review.Id] = review

	log.Printf("INFO: Recensione con id '%d' aggiunta con successo alla mappa in memoria.", review.Id)

	if err := rs.saveReviewsToFile(); err != nil {
		log.Printf("ERRORE: Impossibile salvare la recensione '%d' sul file: %v\n", review.Id, err)
	} else {
		log.Println("DEBUG: Salvataggio completato senza errori")
	}
	return review
}

// GetReviewByID recupera una recensione per ID.
func (rs *ReviewStorage) GetReviewByID(id int) (models.Review, error) {
	rs.mu.RLock()
	defer rs.mu.RUnlock()
	review, ok := rs.reviewsMap[id]
	if !ok {
		return models.Review{}, fmt.Errorf("recensione con ID %d non trovata", id)
	}
	return review, nil
}

// UpdateReview aggiorna una recensione esistente.
func (rs *ReviewStorage) UpdateReview(review models.Review) error {
	rs.mu.Lock()
	defer rs.mu.Unlock()

	if _, ok := rs.reviewsMap[review.Id]; !ok {
		return fmt.Errorf("recensione con ID %d non trovata per l'aggiornamento", review.Id)
	}
	rs.reviewsMap[review.Id] = review
	log.Printf("INFO: Recensione con id '%d' aggiornata con successo.", review.Id)

	if err := rs.saveReviewsToFile(); err != nil {
		log.Printf("ERRORE: Impossibile salvare la recensione '%d' aggiornata sul file: %v\n", review.Id, err)
		return err
	}
	return nil
}

// DeleteReview rimuove una recensione.
func (rs *ReviewStorage) DeleteReview(id int) error {
	rs.mu.Lock()
	defer rs.mu.Unlock()

	if _, ok := rs.reviewsMap[id]; !ok {
		return fmt.Errorf("recensione con ID %d non trovata per l'eliminazione", id)
	}
	delete(rs.reviewsMap, id)
	log.Printf("INFO: Recensione con id '%d' eliminata con successo.", id)

	if err := rs.saveReviewsToFile(); err != nil {
		log.Printf("ERRORE: Impossibile salvare lo stato dopo l'eliminazione della recensione '%d' sul file: %v\n", id, err)
		return err
	}
	return nil
}

// GetPendingReviews recupera tutte le recensioni in stato "In_attesa".
func (rs *ReviewStorage) GetPendingReviews() []models.Review {
	rs.mu.RLock()
	defer rs.mu.RUnlock()
	var pendingReviews []models.Review
	for _, review := range rs.reviewsMap {
		if review.Stato == "In_attesa" {
			pendingReviews = append(pendingReviews, review)
		}
	}
	return pendingReviews
}

// recupera tutte le recensioni in stato "In_attesa" per il cliente.
func (s *ReviewStorage) GetPendingReviewsByCliente(clienteID int) []models.Review {
	var result []models.Review
	for _, rev := range s.reviewsMap {
		if rev.IdCliente == clienteID && rev.Stato == "In_attesa" {
			result = append(result, rev)
		}
	}
	return result
}
