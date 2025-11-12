import json
import jwt
from datetime import datetime, timedelta
from http.server import BaseHTTPRequestHandler
from config import SECRET_KEY
from sqlalchemy.orm import Session
from database import get_db
from sqlalchemy import text

class RefreshTokenHandler(BaseHTTPRequestHandler):
    def do_POST(self):
        print(f"Richiesta ricevuta su: {self.path}")
        # controllo endpoint
        if self.path == "/api/refresh-token":
            self.handle_refresh_token()
        else:
            self._send_error_json(404, "Endpoint non trovato")

    def handle_refresh_token(self):
        """Gestisce la rigenerazione del token JWT con un refresh token valido"""
        try:
            content_length = int(self.headers.get("Content-Length", 0))
            if content_length == 0:
                self._send_error_json(400, "Il corpo della richiesta è vuoto")
                return

            post_data = self.rfile.read(content_length)
            received_json = json.loads(post_data)

            print(f"🔄 Richiesta refresh token: {received_json}")

            refresh_token = received_json.get("refreshToken")

            if not refresh_token:
                self._send_error_json(400, "Refresh token mancante")
                return

            # Verifica la validità del refresh token
            userId = self.verify_refresh_token(refresh_token)
            if not userId:
                self._send_error_json(401, "Refresh token non valido o scaduto")
                return

            # Ottieni i dati utente dal database
            db: Session = next(get_db())
            result = db.execute(
                text("SELECT id FROM Cliente WHERE id = :id"),
                {"id": userId}
            ).fetchone()

            if not result:
                self._send_error_json(404, "Utente non trovato")
                return

            stored_id = result[0]  # Estrai l'id cliente
            print(f"🔄 Utente trovato con id: {stored_id}")

            # Verifica la scadenza del JWT
            decoded_token = self.decode_jwt(received_json.get("token"))
            if decoded_token:
                # Il JWT è ancora valido, non creare un nuovo token
                self._send_error_json(400, "Il JWT è ancora valido. Non è necessario il refresh.")
                return

            # Crea un nuovo JWT 
            new_token = self.create_jwt(stored_id)

            response_data = json.dumps({"token": new_token},ensure_ascii=False)
            print(f"🔄 Nuovo token generato per cliente con id {stored_id}")

            self.send_response(200)
            self.send_header("Content-Type", "application/json;charset=utf-8")
            self.send_header("Content-Length", str(len(response_data)))
            self.end_headers()
            self.wfile.write(response_data.encode("utf8"))

        except json.JSONDecodeError:
            self._send_error_json(400, "Formato JSON non valido")
        except Exception as e:
            print(f"🔥 Errore server: {str(e)}")
            self._send_error_json(500, f"Errore del server: {str(e)}")

    def create_jwt(self,stored_id):
        """Crea un nuovo JWT per l'autenticazione dell'utente"""
        expiration_time = datetime.now() + timedelta(hours=1)  # Scade in 1 ora
        payload = {
            "id":stored_id,
            "exp": expiration_time
        }
        return jwt.encode(payload, SECRET_KEY, algorithm="HS256")

    def decode_jwt(self, token):
        """Decodifica il JWT e verifica la sua scadenza"""
        try:
            decoded_token = jwt.decode(token, SECRET_KEY, algorithms=["HS256"])
            return decoded_token  # Restituisce il payload se il token è valido
        except jwt.ExpiredSignatureError:
            print("⚠️ JWT scaduto")
            return None
        except jwt.InvalidTokenError:
            print("⚠️ JWT non valido")
            return None

    def verify_refresh_token(self, refresh_token):
        """Verifica la validità del refresh token"""
        try:
            decoded_token = jwt.decode(refresh_token, SECRET_KEY, algorithms=["HS256"])
            return decoded_token["id"]  
        except jwt.ExpiredSignatureError:
            print("⚠️ Refresh token scaduto")
            return None
        except jwt.InvalidTokenError:
            print("⚠️ Refresh token non valido")
            return None
    # funzione che invia errori al client in formato json
    def _send_error_json(self, status_code, message):
        """Funzione di supporto per inviare errori in JSON"""
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        error_data = json.dumps({"error": message},ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message}")

 