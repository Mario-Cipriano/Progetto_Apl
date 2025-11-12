import json
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from database import get_db
from sqlalchemy import text

class StazioneHandlerAdmin(BaseHTTPRequestHandler):
    def do_POST(self):
        print(f"🔵 Richiesta ricevuta su: {self.path}")  # Debug URL
        # controllo endpoint
        if self.path == "/api/admin/aggiungi_stazione":
            self.aggiungi_stazione()
        elif self.path == "/api/admin/rimuovi_stazione":
            self.rimuovi_stazione()
        else:
            self._send_error(404, "Endpoint non trovato")
    # controllo corpo della richiesta
    def aggiungi_stazione(self):
        content_length = int(self.headers.get("Content-Length", 0))
        if content_length == 0:
            self._send_error(400, "Il corpo della richiesta è vuoto")
            return
        # leggi i dati ricevuti
        post_data = self.rfile.read(content_length)
        print(f"📜 RAW POST DATA: {post_data}")  # Debug dei dati grezzi

        try:
            decoded_data = post_data.decode("utf-8")
            received_json = json.loads(decoded_data)
        except UnicodeDecodeError as e:
            print(f"❌ Errore di decodifica UTF-8: {e}")
            self._send_error(400, "Dati ricevuti non in UTF-8")
            return
        except json.JSONDecodeError as e:
            print(f"❌ Errore JSON: {e}")
            self._send_error(400, "Formato JSON non valido")
            return

        if not decoded_data.strip().startswith('{'):
            self._send_error(400, "Dati non validi. Atteso JSON")
            return

        print(f"📜 Dati ricevuti: {received_json}")  # Debug JSON
        # controllo sul tipo di richiesta
        if received_json.get("Type") != "aggiungi_stazione":
            self._send_error(400, "Tipo di richiesta non valido")
            return

        data = received_json.get("Data", {})
        nome_stazione = data.get("nome_stazione")
        indirizzo = data.get("indirizzo")
        capacita_max = data.get("capacita_max")

        if not all([nome_stazione, indirizzo, capacita_max is not None]):
            self._send_error(400, "Tutti i campi sono obbligatori")
            return

        db: Session = next(get_db())

        try:
            # Controlla se la stazione esiste già
            stazione_esistente = db.execute(
                text("SELECT id FROM Stazioni WHERE nome_stazione = :nome_stazione"),
                {"nome_stazione": nome_stazione}
            ).fetchone()

            if stazione_esistente:
                self._send_error(400, "Stazione già esistente")
                return

            # Inserisce la stazione
            db.execute(
                text("INSERT INTO Stazioni (nome_stazione, indirizzo, capacita_max) "
                    "VALUES (:nome_stazione, :indirizzo, :capacita_max)"),
                {"nome_stazione": nome_stazione, "indirizzo": indirizzo, "capacita_max": capacita_max}
            )
            db.commit()
            print(f"✅ Stazione '{nome_stazione}' aggiunta con successo.")

        except Exception as e:
            db.rollback()
            self._send_error(500, f"Errore del server: {str(e)}")
            return

        finally:
            db.close()
    # risposta 
        self.send_response(201)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        response = {"type": "aggiungi_stazione","message": "Stazione aggiunta con successo"}
        self.wfile.write(json.dumps(response).encode())

    # funzione rimuovi stazione
    def rimuovi_stazione(self):
        content_length = int(self.headers.get("Content-Length", 0))
        if content_length == 0:
            self._send_error(400, "Il corpo della richiesta è vuoto")
            return

        post_data = self.rfile.read(content_length)
        print(f"📜 RAW POST DATA: {post_data}")  # Debug dati grezzi

        try:
            decoded_data = post_data.decode("utf-8")
            received_json = json.loads(decoded_data)
        except UnicodeDecodeError as e:
            print(f"❌ Errore di decodifica UTF-8: {e}")
            self._send_error(400, "Dati ricevuti non in UTF-8")
            return
        except json.JSONDecodeError as e:
            print(f"❌ Errore JSON: {e}")
            self._send_error(400, "Formato JSON non valido")
            return

        if not decoded_data.strip().startswith('{'):
            self._send_error(400, "Dati non validi. Atteso JSON")
            return

        print(f"📜 Dati ricevuti: {received_json}")  # Debug JSON
        # controllo sul tipo della richiesta
        if received_json.get("Type") != "rimuovi_stazione":
            self._send_error(400, "Tipo di richiesta non valido")
            return

        data = received_json.get("Data", {})
        stazione_id = data.get("id")

        if not stazione_id:
            self._send_error(400, "ID della stazione mancante")
            return

        db: Session = next(get_db())  # Ottieni la sessione SQLAlchemy

        try:
            # Verifica esistenza della stazione
            stazione = db.execute(
                text("SELECT id FROM Stazioni WHERE id = :id"),
                {"id": stazione_id}
            ).fetchone()

            if not stazione:
                self._send_error(404, "Stazione non trovata")
                return

            # Verifica biciclette associate
            biciclette_associate = db.execute(
                text("SELECT id FROM Bicicletta WHERE id_stazione = :id"),
                {"id": stazione_id}
            ).fetchone()

            if biciclette_associate:
                self._send_error(400, "Impossibile rimuovere la stazione: sono presenti biciclette associate")
                return

            # Rimuovi la stazione
            db.execute(
                text("DELETE FROM Stazioni WHERE id = :id"),
                {"id": stazione_id}
            )
            db.commit()
            print(f"✅ Stazione con ID {stazione_id} rimossa con successo.")

        except Exception as e:
            db.rollback()
            self._send_error(500, f"Errore del server: {str(e)}")
            return

        finally:
            db.close()

        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        response = {"type": "rimuovi_stazione","message":"Stazione rimossa con successo"}
        self.wfile.write(json.dumps(response).encode())
    # funzione che invia errori in formato json al client    
    def _send_error_json(self, status_code, message):
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        error_data = {"error": {"message": message}}
        self.wfile.write(json.dumps(error_data, ensure_ascii=False).encode("utf-8"))