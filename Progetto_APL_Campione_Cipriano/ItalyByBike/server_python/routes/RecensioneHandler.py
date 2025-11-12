import json
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from database import get_db
import traceback
from sqlalchemy import text
from datetime import datetime
from scheduler import invia_email  # Assicurati che il percorso sia corretto


class RecensioneHandlerAdmin(BaseHTTPRequestHandler):
    #controlla endpoint 
    def do_POST(self):
        print(f"🔵 Richiesta ricevuta su: {self.path}")

        if self.path == "/api/admin/invia_recensione":
            self.invia_recensione_approvata()
        else:
            self._send_error_json(404, "Endpoint non trovato.")
# controlla se è presente l'id della recensione
    def do_PUT(self):
        print(f"🔵 PUT ricevuto su: {self.path}")
        if self.path.startswith("/api/admin/modifica_recensione/"):
            parts = self.path.lstrip("/").split("/")
            if len(parts) == 4 and parts[2] == "modifica_recensione":
                reviewId = parts[3]
                if not reviewId.isdigit():
                    self._send_error_json(400, "ID recensione non valido")
                    return
                self.modifica_recensione(reviewId)
                return
            else:
                self._send_error_json(400, "Formato della richiesta non valido")
        else:
            self._send_error_json(404, "Endpoint non trovato")

    def do_GET(self):
        print(f"🔵 GET ricevuto su: {self.path}")
        if self.path == "/api/admin/visualizza_recensioni":
            self.visualizza_recensioni()
        else:
            self._send_error_json(404, "Endpoint non trovato.")

    def invia_recensione_approvata(self):
        content_length = int(self.headers.get("Content-Length", 0))
        if content_length == 0:
            self._send_error_json(400, "Corpo della richiesta mancante.")
            return

        body = self.rfile.read(content_length)
        print(f"📜 Dati grezzi: {body}")

        try:
            decoded_data = body.decode("utf-8")
            received_json = json.loads(decoded_data)
        except UnicodeDecodeError as e:
            print(f"❌ Errore di decodifica UTF-8: {e}")
            self._send_error_json(400, "Dati ricevuti non in UTF-8")
            return
        except json.JSONDecodeError as e:
            print(f"❌ Errore JSON: {e}")
            self._send_error_json(400, "Formato JSON non valido")
            return

        if not decoded_data.strip().startswith('{'):
            self._send_error_json(400, "Dati non validi. Atteso JSON")
            return

        print(f"📜 Dati ricevuti: {received_json}")

        if received_json.get("Type") != "invia_recensione":
            self._send_error_json(400, "Tipo di richiesta non valido")
            return

        data = received_json.get("Data", {})
        motivo_rifiuto = data.get("motivoRifiuto")
        id_cliente = data.get("id_cliente")
        id_noleggio = data.get("id_noleggio")
        
        print(f"ID Cliente ricevuto: {id_cliente}")
        
        db: Session = next(get_db())

        try:
            # Caso recensione RESPINTA (cioè se c'è il motico rifiuto)
            if motivo_rifiuto:
                result = db.execute(
                    text("SELECT email, nome FROM Cliente WHERE id = :id_cliente"),
                    {"id_cliente": id_cliente}
                ).fetchone()

                if result:
                    email_cliente = result.email
                    nome_cliente = result.nome

                    messaggio = (
                        f"Ciao {nome_cliente}, purtroppo la tua recensione per il noleggio con ID {id_noleggio} "
                        f"è stata respinta per il seguente motivo: {motivo_rifiuto}. "
                        "Puoi modificarla e inviarla nuovamente. Grazie per la comprensione.\n\n"
                        "Il team di Italy by Bike!"
                    )
                    invia_email(db, id_cliente, email_cliente, "Recensione respinta", messaggio)
                    print("📩 Email di rifiuto inviata con successo.")
                else:
                    print(f"⚠️ Impossibile trovare l'email del cliente con id {id_cliente}")

                self.send_response(200)
                self.send_header("Content-Type", "application/json;charset=utf-8")
                self.end_headers()
                response = {
                    "type": "invia_recensione",
                    "message": "Recensione respinta e utente notificato via email"
                }
                self.wfile.write(json.dumps(response, ensure_ascii=False).encode("utf-8"))
                return

            # Caso recensione APPROVATA(cioè senza motivo rifiuto nel payload)
            id_modello = data.get("id_modello")
            testo = data.get("testo")
            voto = data.get("voto")

            if not all([id_noleggio, id_cliente, id_modello, testo, voto is not None]):
                self._send_error_json(400, "Tutti i campi sono obbligatori.")
                return

            db.execute(
                text("""
                    INSERT INTO Recensione (id_noleggio, id_cliente, id_modello, testo, voto)
                    VALUES (:id_noleggio, :id_cliente, :id_modello, :testo, :voto)
                """),
                {
                    "id_noleggio": id_noleggio,
                    "id_cliente": id_cliente,
                    "id_modello": id_modello,
                    "testo": testo,
                    "voto": voto
                }
            )
            db.commit()

            result = db.execute(
                text("SELECT email, nome FROM Cliente WHERE id = :id_cliente"),
                {"id_cliente": id_cliente}
            ).fetchone()

            if result:
                email_cliente = result.email
                nome_cliente = result.nome

                messaggio = (
                    f"Ciao {nome_cliente}! La tua recensione sul noleggio con Id {id_noleggio} "
                    "è stata approvata e pubblicata con successo. "
                    "Grazie per aver recensito la tua esperienza e torna a trovarci!\n\n"
                    "Il team di Italy by Bike!"
                )
                invia_email(db, id_cliente, email_cliente, "Conferma pubblicazione recensione", messaggio)
            else:
                print(f"⚠️ Email cliente con id {id_cliente} non trovata, impossibile inviare conferma.")

            print("✅ Recensione inserita con successo.")

        except Exception as e:
            db.rollback()
            print(f"❌ Errore DB: {e}")
            self._send_error_json(500, f"Errore interno: {str(e)}")
            return
        finally:
            db.close()

        self.send_response(201)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        response = {"type": "invia_recensione", "message": "Recensione inserita con successo dall'admin"}
        self.wfile.write(json.dumps(response, ensure_ascii=False).encode("utf-8"))

    def modifica_recensione(self, reviewId):
        content_length = int(self.headers.get('Content-Length', 0))
        post_data = self.rfile.read(content_length)

        try:
            data = json.loads(post_data)
            print(f"📥 Dati recensione ricevuti: {data}")
        except json.JSONDecodeError:
            self._send_error_json(400, "Formato JSON non valido")
            return
        #controlla che ci siano i campi testo e voto nel payload
        payload = data.get("Data", {})
        if not all(k in payload for k in ["testo", "voto"]):
            self._send_error_json(400, "I campi testo e voto sono obbligatori")
            return

        # ✅ Caso RECENSIONE RESPINTA
        if "motivoRifiuto" in payload:
            motivo_rifiuto = payload.get("motivoRifiuto")
            id_cliente = payload.get("id_cliente")
            id_noleggio = payload.get("id_noleggio")

            db: Session = next(get_db())
            try:
                result = db.execute(
                    text("SELECT email, nome FROM Cliente WHERE id = :id_cliente"),
                    {"id_cliente": id_cliente}
                ).fetchone()

                if result:
                    email_cliente = result.email
                    nome_cliente = result.nome

                    messaggio = (
                        f"Ciao {nome_cliente}, la tua recensione per il noleggio con Id {id_noleggio} è stata respinta "
                        f"per il seguente motivo: {motivo_rifiuto}.\n\n"
                        "Il team di Italy by Bike!"
                    )
                    invia_email(db, id_cliente, email_cliente, "Rifiuto modifica recensione", messaggio)
                    print("📩 Email di rifiuto inviata.")
                else:
                    print(f"⚠️ Cliente con id {id_cliente} non trovato.")

                self.send_response(200)
                self.send_header("Content-Type", "application/json")
                self.end_headers()
                self.wfile.write(json.dumps({
                    "type": "modifica_recensione",
                    "message": f"Recensione respinta. Motivo: {motivo_rifiuto}"
                }).encode("utf-8"))

            except Exception as e:
                print(traceback.format_exc())
                self._send_error_json(500, f"Errore durante la notifica: {str(e)}")
            finally:
                db.close()
            return  # ⬅️ Fermati qui dopo il rifiuto

        # ✅ Caso RECENSIONE MODIFICATA (approvata)
        db: Session = next(get_db())
        try:
            recensione_esistente = db.execute(
                text("SELECT id FROM Recensione WHERE id = :id"),
                {"id": payload["id"]}
            ).scalar()

            if recensione_esistente is None:
                self._send_error_json(404, "Recensione non trovata")
                return
# aggiorna i campi della recensione
            db.execute(
                text("""
                    UPDATE Recensione
                    SET testo = :testo,
                        voto = :voto,
                        data_recensione = :data_recensione
                    WHERE id = :id
                """),
                {
                    "testo": payload["testo"],
                    "voto": payload["voto"],
                    "data_recensione": datetime.now(),
                    "id": reviewId
                }
            )
            db.commit()

            id_cliente = payload.get("id_cliente") or payload.get("idCliente")
            id_noleggio = payload.get("id_noleggio") or payload.get("idNoleggio")

            result = db.execute(
                text("SELECT email, nome FROM Cliente WHERE id = :id_cliente"),
                {"id_cliente": id_cliente}
            ).fetchone()

            if result:
                email_cliente = result.email
                nome_cliente = result.nome

                messaggio = (
                    f"Ciao {nome_cliente}! La tua recensione per il noleggio con Id {id_noleggio} "
                    "è stata modificata e pubblicata con successo.\n\n"
                    "Il team di Italy by Bike!"
                )
                invia_email(db, id_cliente, email_cliente, "Conferma modifica recensione", messaggio)
                print("📩 Email di conferma inviata.")
            else:
                print(f"⚠️ Cliente con id {id_cliente} non trovato, email non inviata.")

            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            self.wfile.write(json.dumps({
                "type": "modifica_recensione",
                "message": "Recensione modificata con successo"
            }).encode("utf-8"))

        except Exception as e:
            print(traceback.format_exc())
            self._send_error_json(500, f"Errore durante la modifica: {str(e)}")
        finally:
            db.close()
 # visualizza tutte le recensioni recuperate dal db

    def visualizza_recensioni(self):
        db: Session = next(get_db())
        try:
            result = db.execute(
                text("""
                    SELECT r.id, r.id_noleggio, r.id_cliente, r.id_modello, r.testo, r.voto, r.data_recensione
                    FROM Recensione r
                """)
            )
            recensioni = result.fetchall()

            if not recensioni:
                self._send_error_json(404, "Nessuna recensione trovata.")
                return

            response_data = [{
                "id": r.id,
                "id_noleggio": r.id_noleggio,
                "id_cliente": r.id_cliente,
                "id_modello": r.id_modello,
                "testo": r.testo,
                "voto": r.voto,
                "data_recensione": r.data_recensione.isoformat()
            } for r in recensioni]

            print(f"📤 JSON RISPOSTA: {json.dumps({'message': response_data}, indent=2)}")

            self.send_response(200)
            self.send_header("Content-Type", "application/json;charset=utf-8")
            self.end_headers()
            self.wfile.write(json.dumps({
                "type": "visualizza_recensioni",
                "message": response_data
            }, ensure_ascii=False).encode("utf-8"))

        except Exception as e:
            print(f"❌ Errore durante la visualizzazione delle recensioni: {e}")
            self._send_error_json(500, f"Errore interno: {str(e)}")
        finally:
            db.close()

    def _send_error_json(self, status_code, message):
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        error_data = {"error": {"message": message}}
        self.wfile.write(json.dumps(error_data, ensure_ascii=False).encode("utf-8"))


