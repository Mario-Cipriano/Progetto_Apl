import json
import bcrypt
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from database import get_db
from sqlalchemy import text  # Importa il modulo per SQL nativo

class RegisterHandler(BaseHTTPRequestHandler):
    def do_POST(self):
        print(f" Richiesta ricevuta su: {self.path}")  # controllo endpoint
        if self.path == "/api/register":
            content_length = int(self.headers.get("Content-Length", 0))
            if content_length == 0:
                self._send_error(400, "Il corpo della richiesta è vuoto")
                return
            # leggi i dati ricevuti
            post_data = self.rfile.read(content_length)
            received_json = json.loads(post_data)
            
            print(f"🟢 Dati ricevuti dal client: {received_json}")  # Debug JSON ricevuto
            # contollo tipo richiesta
            if received_json.get("Type") != "register":
                self._send_error(400, "Tipo di richiesta non valido")
                return

            data = received_json.get("Data", {})

            nome = data.get("Nome")
            cognome = data.get("Cognome")
            età = data.get("Età")
            email = data.get("Email")
            username = data.get("Username")
            password = data.get("Password")  # Password ricevuta dal client

            if not all([nome, cognome, età, email, username, password]):
                self._send_error(400, "Tutti i campi sono obbligatori")
                return

           
            password_hash = password

            db: Session = next(get_db())  # Ottieni la sessione SQLAlchemy

            try:
                # Controllo separato per email
                email_check = db.execute(
                    text("SELECT id FROM Cliente WHERE email = :email"),
                    {"email": email}
                ).fetchone()

                if email_check:
                    self._send_error(400, "Email già in uso")
                    return

                # Controllo separato per username
                username_check = db.execute(
                    text("SELECT id FROM Cliente WHERE username = :username"),
                    {"username": username}
                ).fetchone()

                if username_check:
                    self._send_error(400, "Username già in uso")
                    return

                # Inserisci il nuovo cliente
                db.execute(
                    text("INSERT INTO Cliente (nome, cognome, età, email, username, password) "
                         "VALUES (:nome, :cognome, :eta, :email, :username, :password)"),
                    {"nome": nome, "cognome": cognome, "eta": int(età), "email": email, "username": username, "password": password_hash}
                )
                db.commit()
                print(f"✅ Cliente salvato nel database.")

            except Exception as e:
                db.rollback()
                self._send_error(500, f"Errore del server: {str(e)}")
                return

            finally:
                db.close()
            # risposta
            self.send_response(201)
            self.send_header("Content-Type", "application/json;charset=utf-8")
            self.end_headers()
            response_data= json.dumps({"message":"Registrazione completata con successo!"},ensure_ascii=False)
            self.wfile.write(response_data.encode("utf8"))
    # funzione per inviare errori al client in json
    def _send_error(self, status_code, message):
        """Funzione di supporto per inviare errori in JSON"""
        print(f"🔴 Errore {status_code}: {message}")
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.end_headers()
        error_data = json.dumps({"error": message},ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message}")



