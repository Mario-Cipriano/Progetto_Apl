import json
import jwt
from datetime import datetime, timedelta
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from sqlalchemy import text
from database import get_db
from config import SECRET_KEY

class LoginHandler(BaseHTTPRequestHandler):
    def do_POST(self): 
        """Gestisce le richieste POST per l'endpoint di login"""
        # Verifica che la richiesta sia per l'endpoint di login
        print(f"Richiesta ricevuta su: {self.path}")
        # Gestisce le richieste POST per l'endpoint di login
        if self.path == "/api/login":
            self.handle_login()
        else:
            self._send_error_json(404, "Endpoint non trovato") 
        # Gestisce le richieste POST per l'endpoint di login
    def handle_login(self):
        """Gestisce il login dell'utente con verifica delle credenziali"""
        try:
            content_length = int(self.headers.get("Content-Length", 0))
            if content_length == 0:
                self._send_error_json(400, "Il corpo della richiesta è vuoto")
                return
            # Legge i dati JSON dal corpo della richiesta
            post_data = self.rfile.read(content_length)
            received_json = json.loads(post_data)

            print(f"📜 Dati ricevuti: {received_json}")  # Debug input client
            # Verifica che il JSON contenga il tipo di richiesta
            if received_json.get("Type") != "login":
                self._send_error_json(400, "Tipo di richiesta non valido")
                return
            # Estrae i dati dal JSON ricevuto
            data = received_json.get("Data", {})
            username = data.get("Username")
            hashed_password = data.get("Password")
            # Verifica che username e password siano presenti
            if not username or not hashed_password:
                self._send_error_json(400, "Username e password sono obbligatori")
                return

            db: Session = next(get_db())

            # Query per ottenere la password hashata e l'id cliente
            result = db.execute(
                text("SELECT id,password FROM Cliente WHERE username = :username"),
                {"username": username}
            ).fetchone()
            # Verifica se l'utente esiste   
            if not result:
                # Se l'utente non esiste
                print(f"❌ Username non trovato: {username}")
                self._send_error_json(404, "Utente non registrato","USER_NOT_FOUND")
                return
            # Estrae l'ID cliente e la password hashata  
            stored_id, stored_password = result  # Estrai la password, nome e cognome
            print(f"📜 Dati utente:,Id - {stored_id}")
            # Verifica la password
            if not stored_password or stored_password != hashed_password:
                print("❌ Credenziali non valide (username o password errati)")
                self._send_error_json(401, "Username o password errati,riprova!","INVALID_CREDENTIALS")  # Messaggio generico per username o password errati
                return

           
           

            # Genera i token
            token = self.create_jwt(stored_id)
            refresh_token = self.create_refresh_token(stored_id)
            # Prepara la risposta JSON
            response_data = json.dumps({
                "message":"Login riuscito con successo!",
                "token": token,
                "refreshToken": refresh_token,
                "id": stored_id,
              
            },ensure_ascii=False)

            print(f"✅ Login riuscito per cliente con id {stored_id}")

            # Rispondi con il JWT e il refresh token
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
        finally:
            db.close()
    # Crea un JWT per l'autenticazione dell'utente
    def create_jwt(self,stored_id): 
        """Crea un JWT per l'autenticazione dell'utente"""
        expiration_time = datetime.now() + timedelta(hours=1)  
        payload = {
            "id": stored_id,
            "exp": expiration_time
            
        }
        return jwt.encode(payload, SECRET_KEY, algorithm="HS256")
    # Crea un refresh token per l'utente
    def create_refresh_token(self,stored_id):
        """Crea un refresh token per l'utente"""
        expiration_time = datetime.now() + timedelta(days=1)  # Scade in 1 giorno
        payload = {
            "id": stored_id,
            "exp": expiration_time
        }
        return jwt.encode(payload, SECRET_KEY, algorithm="HS256")   
   # Gestisce la richiesta per ottenere i noleggi del cliente autenticato
    def _send_error_json(self, status_code, message,error_code=None):
        """Funzione di supporto per inviare errori in JSON"""
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        error_data = json.dumps({"error":{ "message":message,"code": error_code }},ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message} (Codice: {error_code})")
