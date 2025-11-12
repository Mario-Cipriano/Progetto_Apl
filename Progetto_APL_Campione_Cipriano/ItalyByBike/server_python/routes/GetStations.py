import json
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from sqlalchemy import text
from database import get_db
import jwt
from config import SECRET_KEY  # Il segreto per decodificare i JWT

class StazioniHandler(BaseHTTPRequestHandler):
    # Gestione delle richieste per le stazioni di noleggio
    def do_GET(self):
        if self.path == "/api/get_stazioni":
            self.handle_get_stazioni()
        else:
            self._send_error_json(404, "Endpoint non trovato")
            return
    def handle_get_stazioni(self):
        """Recupera tutte le stazioni di noleggio"""
        try:
            # Verifica il token JWT nell'intestazione
            token = self.headers.get('Authorization')
            if not token:
                self._send_error_json(401, "Token mancante")
                return

            # Rimuovi la parola "Bearer " dal token
            token = token.replace("Bearer ", "")

            # Verifica il token JWT (decodifica il token per autenticare l'utente)
            client_id = self.verify_jwt_token(token)
            if not client_id:
                self._send_error_json(401, "Token non valido o scaduto")
                return

            db: Session = next(get_db())

            # Recupera tutte le stazioni
            result = db.execute(
                text(""" 
                    SELECT id, nome_stazione FROM Stazioni
                """)
            ).fetchall()
               # Se non ci sono stazioni, restituisce un errore     
            if not result:
                self._send_error_json(401, "Nessuna stazione trovata")
                return
            # Crea una lista di dizionari per le stazioni
            if result:
                stazioni = [
                    {
                        "id": row[0],
                        "nome_stazione": row[1],
                    }
                    for row in result
                ]
                print(stazioni)
            # Invia la risposta con le stazioni in formato JSON 
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            self.wfile.write(json.dumps(stazioni).encode())

        except Exception as e:
            self._send_error_json(500, f"Errore nel recupero delle stazioni: {str(e)}")

    def verify_jwt_token(self, token):
        """Verifica la validità del token JWT e decodifica il payload"""
        try:
            decoded_token = jwt.decode(token, SECRET_KEY, algorithms=["HS256"])
            return decoded_token.get("id")  # Puoi restituire altre informazioni, ad esempio l'id
        except jwt.ExpiredSignatureError:
            print("⚠️ Token scaduto")
            return None
        except jwt.InvalidTokenError:
            print("⚠️ Token non valido")
            return None
    # Funzione di supporto per inviare errori in formato JSON
    def _send_error_json(self, status_code, message):
        """Funzione di supporto per inviare errori in formato JSON"""
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        error_data = json.dumps({"error": message},ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message}")

