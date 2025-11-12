import json
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from sqlalchemy import text
from database import get_db  
import jwt
from config import SECRET_KEY  
from datetime import datetime
from scheduler import invia_email


class AnnullaNoleggioHandler(BaseHTTPRequestHandler):
    #controllo per il metodo DELETE(endpoint corretto)
    def do_DELETE(self):
        if self.path.startswith("/api/annulla_noleggio_cliente/"):
            parts = self.path.lstrip("/").split("/")
            if len(parts) == 3 and parts[1] == "annulla_noleggio_cliente":
                noleggio_id_str = parts[2]

                if not noleggio_id_str.isdigit():
                    self._send_error_json(400, "ID noleggio non valido")
                    return
                noleggio_id = int(noleggio_id_str)
                self.handle_annulla_noleggio(noleggio_id)
            else:
                self._send_error_json(400, "Formato della richiesta non valido")
        else:
            self._send_error_json(404, "Endpoint non trovato")

    def handle_annulla_noleggio(self, noleggio_id):
        db = None
        try:
            # Verifica token
            token = self.headers.get('Authorization')
            if not token:
                self._send_error_json(401, "Token mancante")
                return

            token = token.replace("Bearer ", "")
            user_id = self.verify_jwt_token(token)
            if not user_id:
                self._send_error_json(401, "Token non valido o scaduto")
                return

            db: Session = next(get_db())

            # Recupera dati noleggio
            noleggio = db.execute(
                text("""
                SELECT id, id_cliente, stato, id_bicicletta
                FROM Noleggio
                WHERE id = :noleggio_id
                """),
                {"noleggio_id": noleggio_id}
            ).fetchone()

            if not noleggio:
                self._send_error_json(404, "Noleggio non trovato")
                return

            if noleggio.id_cliente != user_id:
                self._send_error_json(403, "Non autorizzato ad annullare questo noleggio")
                return

            stato_precedente = noleggio.stato.lower()
            if noleggio.stato.lower() != 'programmato':
                self._send_error_json(400, f"Impossibile annullare noleggio con stato '{noleggio.stato}'")
                return

            # Aggiorna stato del noleggio
            db.execute(
                text("""
                UPDATE Noleggio
                SET stato = 'annullato'
                WHERE id = :noleggio_id
                """),
                {"noleggio_id": noleggio_id}
            )
            db.execute(
                text("""
                INSERT INTO StoricoNoleggi (id_noleggio, data_modifica, stato_precedente, stato_attuale)
                VALUES (:id_noleggio, :data_modifica, :stato_precedente, :stato_attuale)
                """),
                {
                    "id_noleggio": noleggio_id,
                    "data_modifica": datetime.now(), # Timestamp della modifica
                    "stato_precedente": stato_precedente, 
                    "stato_attuale": 'annullato'
                }
            )
        
            # Aggiorna stato della bici associata
            self.aggiorna_stato_bici(db, noleggio.id_bicicletta, noleggio_id)
            db.commit()
          


            email_nome_row = db.execute(
            text("SELECT email,nome FROM Cliente WHERE id = :id_cliente"),
            {"id_cliente": noleggio.id_cliente}
        ).fetchone()

            if email_nome_row:
                email = email_nome_row.email
                nome  = email_nome_row.nome
                messaggio = (
                    f"Ciao {nome}! Il tuo noleggio con ID {noleggio_id} è stato annullato con successo.\n"
                    "Controlla i dettagli nell'applicazione.\n"
                    "Il team di Italy by Bike!"
                )
                # Invia email di notifica
                invia_email(db, noleggio.id_cliente, email, "Annullamento noleggio", messaggio)
            else:
                print(f"⚠️ Email non trovata per il cliente con ID {noleggio.id_cliente}")


            # Risposta di successo
            self.send_response(200)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.end_headers()
            response_body = json.dumps({"message": f"Noleggio con ID {noleggio_id} annullato con successo."}, ensure_ascii=False)
            self.wfile.write(response_body.encode("utf8"))
            print(f"✅ Noleggio con ID {noleggio_id} annullato con successo!")

        except Exception as e:
            if db:
                db.rollback()
            self._send_error_json(500, f"Errore del server durante l'annullamento: {str(e)}")
        finally:
            if db:
                db.close()

    def aggiorna_stato_bici(self, db, id_bici, noleggio_id):
        """Aggiorna lo stato della bici basandosi su altri noleggi"""
        # Noleggi attivi diversi da quello annullato
        noleggi_attivi = db.execute(
            text("""
            SELECT COUNT(*) FROM Noleggio
            WHERE id_bicicletta = :id_bici
              AND stato = 'attivo'
              AND id != :noleggio_id
            """),
            {"id_bici": id_bici, "noleggio_id": noleggio_id}
        ).scalar()

        # Noleggi programmati diversi da quello annullato
        noleggi_futuri = db.execute(
            text("""
            SELECT COUNT(*) FROM Noleggio
            WHERE id_bicicletta = :id_bici
              AND stato = 'programmato'
              AND id != :noleggio_id
            """),
            {"id_bici": id_bici, "noleggio_id": noleggio_id}
        ).scalar()

        # Determina il nuovo stato
        if noleggi_attivi > 0:
            nuovo_stato = 'noleggiata'
        elif noleggi_futuri > 0:
            nuovo_stato = 'prenotata'
        else:
            nuovo_stato = 'disponibile'

        # Aggiorna stato bici
        db.execute(
            text("""
            UPDATE Bicicletta
            SET stato = :nuovo_stato
            WHERE id = :id_bici
            """),
            {"nuovo_stato": nuovo_stato, "id_bici": id_bici}
        )

    def verify_jwt_token(self, token):
        """Verifica validità del token JWT"""
        try:
            decoded_token = jwt.decode(token, SECRET_KEY, algorithms=["HS256"])
            return decoded_token.get("id")
        except jwt.ExpiredSignatureError:
            print("⚠️ Token scaduto")
            return None
        except jwt.InvalidTokenError:
            print("⚠️ Token non valido")
            return None
    # risposta di errore in formato JSON 
    def _send_error_json(self, status_code, message):
        """Invia errori in formato JSON"""
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        error_data = json.dumps({"error": message}, ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message}")



