package models

import (
	"encoding/json"
)

// Review rappresenta la struttura completa di una recensione nel sistema di moderazione del Go.
// Contiene tutti i campi, inclusi lo stato intermedio e il motivo di rifiuto.
type Review struct {
	Id            int    `json:"id,omitempty"`
	IdNoleggio    int    `json:"idNoleggio"`
	IdModello     int    `json:"idModello"`
	IdCliente     int    `json:"idCliente"`
	Testo         string `json:"testo"`
	Voto          int    `json:"voto"`
	Stato         string `json:"stato"`
	MotivoRifiuto string `json:"motivoRifiuto,omitempty"`
}
type UpdateReview struct {
	Id            int    `json:"id"`
	IdNoleggio    int    `json:"idNoleggio"`
	IdModello     int    `json:"idModello"`
	IdCliente     int    `json:"idCliente"`
	Testo         string `json:"testo"`
	Voto          int    `json:"voto"`
	Stato         string `json:"stato"`
	MotivoRifiuto string `json:"motivoRifiuto,omitempty"`
}

// ClientReviewRequest è la struttura attesa dal client C# per l'invio iniziale della recensione.
// Non include ID, Stato o MotivoRifiuto, poiché sono generati dal Go.
type ClientReviewRequest struct {
	IdNoleggio int    `json:"idNoleggio"`
	IdModello  int    `json:"idModello"`
	IdCliente  int    `json:"idCliente"`
	Testo      string `json:"testo"`
	Voto       int    `json:"voto"`
}

// é la struttura attesa dal client C# per l'aggiornamento della recensione.
type ClientReviewUpdateRequest struct {
	Id         int    `json:"id"`
	IdNoleggio int    `json:"idNoleggio"`
	IdModello  int    `json:"idModello"`
	IdCliente  int    `json:"idCliente"`
	Testo      string `json:"testo"`
	Voto       int    `json:"voto"`
}

// ModerationDecisionRequest è la struttura attesa dal client C++ Admin
// quando invia la sua decisione sulla recensione.
type ModerationDecisionRequest struct {
	Id            int    `json:"id"`
	Stato         string `json:"stato"` // "APPROVED" or "REJECTED"
	MotivoRifiuto string `json:"motivoRifiuto,omitempty"`
}

// versione per updateReview
type UpdateModerationDecisionRequest struct {
	Id            int    `json:"id"`
	Stato         string `json:"stato"` // "APPROVED" or "REJECTED"
	MotivoRifiuto string `json:"motivoRifiuto,omitempty"`
}

// CSharpRequestWrapper è il wrapper generico che il client C# utilizza.
// Il Go ne farà l'unmarshalling per estrarre type e data.
type CSharpRequestWrapper struct {
	Type string          `json:"Type"`
	Data json.RawMessage `json:"Data"`
}
