package handlers

//questo file contiene la funzione di decodifica del token e la chiave del token.Esse sono condivise da tutti gli handler
import (
	"fmt"
	"log"

	"github.com/golang-jwt/jwt/v5"
)

// SecretKey è condivisa tra tutti gli handler
var SecretKey = []byte("My_secret_key")

// CustomClaims contiene l'ID cliente nel JWT
type CustomClaims struct {
	ID int `json:"id"`
	jwt.RegisteredClaims
}

// decodeToken è riutilizzabile da qualsiasi handler
func decodeToken(tokenString string) (*CustomClaims, error) {
	token, err := jwt.ParseWithClaims(tokenString, &CustomClaims{}, func(token *jwt.Token) (interface{}, error) {
		return SecretKey, nil
	})
	if err != nil {
		log.Printf("ERROR: Token non valido - %v", err)
		return nil, err
	}

	claims, ok := token.Claims.(*CustomClaims)
	if !ok || !token.Valid {
		return nil, fmt.Errorf("token JWT non valido")
	}
	return claims, nil
}
