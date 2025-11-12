package storage

import (
	"encoding/json"
	"fmt"
	"go_microservice_review/models"
	"log"
	"os"
	"sync"
)

// ReviewStorageInt incapsula la mappa delle recensioni e il percorso del file di persistenza.
type UpdateReviewStorage struct {
	reviewsMap map[int]models.UpdateReview
	filePath   string
	mu         sync.RWMutex
}

// NewReviewStorageInt crea e inizializza una nuova istanza di ReviewStorageInt.
// Tenta di caricare le recensioni da un file specificato all'avvio.
func UpdateNewReviewStorage(path string) *UpdateReviewStorage {
	rs := &UpdateReviewStorage{
		reviewsMap: make(map[int]models.UpdateReview),
		filePath:   path,
	}
	rs.loadReviewsFromFile()
	return rs
}

// loadReviewsFromFile carica le recensioni dal file JSON nel reviewsMap in memoria.
func (rs *UpdateReviewStorage) loadReviewsFromFile() {
	rs.mu.Lock()
	defer rs.mu.Unlock()

	data, err := os.ReadFile(rs.filePath)
	if err != nil {
		if os.IsNotExist(err) {
			log.Printf("INFO: File '%s' non trovato. Storage int inizializzato vuoto.\n", rs.filePath)
		} else {
			log.Printf("ERRORE: Errore lettura '%s': %v\n", rs.filePath, err)
		}
		rs.reviewsMap = make(map[int]models.UpdateReview)
		return
	}

	var loaded []models.UpdateReview
	if err := json.Unmarshal(data, &loaded); err != nil {
		log.Printf("ERRORE: Errore parsing JSON file '%s': %v\n", rs.filePath, err)
		rs.reviewsMap = make(map[int]models.UpdateReview)
		return
	}

	rs.reviewsMap = make(map[int]models.UpdateReview, len(loaded))
	for _, r := range loaded {
		rs.reviewsMap[r.Id] = r
	}
	log.Printf("INFO: Caricate %d recensioni (int ID) dal file '%s'.\n", len(rs.reviewsMap), rs.filePath)
}

// saveReviewsToFile serializza tutte le recensioni dalla mappa in memoria e le salva sul file JSON
func (rs *UpdateReviewStorage) saveReviewsToFile() error {
	reviews := make([]models.UpdateReview, 0, len(rs.reviewsMap))
	log.Printf("DEBUG_SAVE: reviewsMap contiene %d recensioni", len(rs.reviewsMap))
	for _, r := range rs.reviewsMap {
		reviews = append(reviews, r)
	}

	data, err := json.MarshalIndent(reviews, "", "  ")
	if err != nil {
		return err
	}
	tmp := rs.filePath + ".tmp"
	if err := os.WriteFile(tmp, data, 0644); err != nil {
		return err
	}
	return os.Rename(tmp, rs.filePath)
}

// AddReview aggiunge una nuova recensione alla mappa.
func (rs *UpdateReviewStorage) AddReview(review models.UpdateReview) {
	rs.mu.Lock()
	defer rs.mu.Unlock()
	rs.reviewsMap[review.Id] = review
	log.Printf("INFO: Recensione con id '%d' aggiunta con successo alla mappa in memoria.", review.Id)
	if err := rs.saveReviewsToFile(); err != nil {
		log.Printf("ERRORE salvataggio recensione int: %v", err)
	} else {
		log.Println("DEBUG: Salvataggio completato senza errori")
	}
}

// GetReviewByID recupera una recensione per ID.
func (rs *UpdateReviewStorage) GetReviewByID(id int) (models.UpdateReview, error) {
	rs.mu.RLock()
	defer rs.mu.RUnlock()
	r, ok := rs.reviewsMap[id]
	if !ok {
		return models.UpdateReview{}, fmt.Errorf("recensione con ID %d non trovata", id)
	}
	return r, nil
}

// UpdateReview aggiorna una recensione esistente.
func (rs *UpdateReviewStorage) UpdateReview(review models.UpdateReview) error {
	rs.mu.Lock()
	defer rs.mu.Unlock()

	if _, ok := rs.reviewsMap[review.Id]; !ok {
		return fmt.Errorf("recensione con ID %d non trovata", review.Id)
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
func (rs *UpdateReviewStorage) DeleteReview(id int) error {
	rs.mu.Lock()
	defer rs.mu.Unlock()
	if _, ok := rs.reviewsMap[id]; !ok {
		return fmt.Errorf("recensione con id %d non trovata per l'eliminazione", id)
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
func (rs *UpdateReviewStorage) GetPendingReviews() []models.UpdateReview {
	rs.mu.RLock()
	defer rs.mu.RUnlock()

	var pending []models.UpdateReview
	for _, r := range rs.reviewsMap {
		if r.Stato == "In_attesa" {
			pending = append(pending, r)
		}
	}
	return pending
}

// recupera tutte le recensioni in stato "In_attesa" per il cliente.
func (s *UpdateReviewStorage) GetPendingReviewsModifiedByCliente(clienteID int) []models.UpdateReview {
	var result []models.UpdateReview
	for _, rev := range s.reviewsMap {
		if rev.IdCliente == clienteID && rev.Stato == "In_attesa" {
			result = append(result, rev)
		}
	}
	return result
}
