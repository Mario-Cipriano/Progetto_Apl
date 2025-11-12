import json
import logging
import traceback
import datetime
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from database import get_db
from sqlalchemy import text
from datetime import datetime
#
logging.getLogger('sqlalchemy').setLevel(logging.ERROR)  # Sopprime info debug
logging.getLogger('sqlalchemy.engine').setLevel(logging.ERROR) 
logging.disable(logging.CRITICAL)

class ManutenzioneHandlerAdmin(BaseHTTPRequestHandler):
    # Gestisce le richieste GET per l'endpoint di manutenzione
    def do_GET(self):
        # Verifica che la richiesta sia per l'endpoint di manutenzione
        print(f"🔵 Richiesta ricevuta su: {self.path}")  # Debug URL
        if self.path==("/api/admin/visualizza_manutenzione"):
            self.visualizza_manutenzioni_in_corso()
        elif self.path==("/api/admin/prossima_manutenzione"):
            self.prossima_manutenzione()
        elif self.path==("/api/admin/storico_manutenzione"):
            self.storico_manutenzione()
        else:
            self._send_error(404, "Endpoint non trovato")
         # Gestisce le richieste GET per l'endpoint di manutenzione     
    def do_POST(self):
        print(f"🔵 Richiesta ricevuta su: {self.path}")  # Debug URL
        if self.path == "/api/admin/aggiungi_manutenzione":
            self.aggiungi_manutenzione()
        elif self.path == "/api/admin/completa_manutenzione":
            self.completa_manutenzione()
        else:
            self._send_error(404, "Endpoint non trovato")
    # Gestisce la richiesta per aggiungere una manutenzione
    def aggiungi_manutenzione(self):
        content_length = int(self.headers.get("Content-Length", 0))
        if content_length == 0:
            self._send_error(400, "Il corpo della richiesta è vuoto")
            return
        # Legge i dati JSON dal corpo della richiesta
        post_data = self.rfile.read(content_length)
        post_data_str = post_data.decode('utf-8')  # Decodifica i byte
        received_json = json.loads(post_data_str)  # Parsea il JSON
        #received_json = json.loads(post_data)
        print(f"📜 Dati ricevuti: {received_json}")  # Debug JSON
        # Verifica che il JSON contenga il tipo di richiesta
        if received_json.get("Type") != "aggiungi_manutenzione":
            self._send_error(400, "Tipo di richiesta non valido")
            return
        # Estrae i dati dal JSON ricevuto
        data = received_json.get("Data", {})
        # Verifica che i campi obbligatori siano presenti
        id_bicicletta = data.get("id_bicicletta")
        descrizione = data.get("descrizione")
        data_inizio = datetime.now
        data_fine = data.get("data_fine")
        # Controllo che tutti i campi siano presenti
        if not all([id_bicicletta, descrizione, data_fine]):
            self._send_error(400, "Tutti i campi sono obbligatori")
            return
        
        # Controllo e conversione delle date
        try:
            data_inizio = datetime.now()  # Data attuale
            data_fine = datetime.strptime(data_fine, "%Y-%m-%d %H:%M:%S")
        except ValueError:
            self._send_error(400, "Formato data non valido. Usa YYYY-MM-DD HH:MM:SS")
            return

        # Controllo: data_fine deve essere maggiore della data attuale
        if data_fine <= data_inizio:
            self._send_error(400, "La data di fine manutenzione deve essere successiva alla data attuale")
            return
        # Ottiene la sessione del database
        db: Session = next(get_db())  # Ottieni la sessione SQLAlchemy

        try:
            # Controlla se la bicicletta esiste
            bicicletta = db.execute(
                text("SELECT id, stato FROM Bicicletta WHERE id = :id"),
                {"id": id_bicicletta}
            ).fetchone()
            # Se la bicicletta non esiste, restituisce un errore
            if not bicicletta:
                self._send_error(400, "Bicicletta non trovata")
                return
            # Se la bicicletta esiste, verifica il suo stato    
            _, bicicletta_stato = bicicletta
            
            # Se la bicicletta è già in manutenzione, impedisce di aggiungerla di nuovo
            if bicicletta_stato == "in_manutenzione":
                self._send_error(400, "La bicicletta gia in manutenzione")
                return
            # Se la bicicletta è prenotata, impedisce di aggiungere la manutenzione  
            if bicicletta_stato == "prenotata":
                self._send_error(400, "La bicicletta è prenotata")
                return
            
            # Inserisci la manutenzione
            db.execute(
                text("INSERT INTO Manutenzione (id_bicicletta, descrizione, data_inizio, data_fine, stato) "
                     "VALUES (:id_bicicletta, :descrizione, :data_inizio, :data_fine, 'in_corso')"),
                {"id_bicicletta": id_bicicletta, "descrizione": descrizione,"data_inizio": data_inizio, "data_fine": data_fine}
            )
            #UPDATE STATO BICICLETTA
            # Aggiorna lo stato della bicicletta a 'in_manutenzione'
            db.execute(
                text("UPDATE Bicicletta SET stato = 'in_manutenzione' WHERE id = :id_bicicletta"),
                {"id_bicicletta": id_bicicletta}
            )
            # Commit della transazione
            db.commit()
            print("✅ Manutenzione aggiunta con successo.")

            
        # Se si verifica un errore durante l'esecuzione della query, esegue il rollback
        except Exception as e:
            db.rollback()
            self._send_error(500, f"Errore del server: {str(e)}")
            return
        # Se tutto va a buon fine, invia una risposta di successo
        finally:
            db.close()
        # Invia la risposta di successo
        self.send_response(201)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(json.dumps({"type": "aggiungi_manutenzione", "message": "Manutenzione aggiunta con successo"}).encode())
    # Gestisce la richiesta per visualizzare le manutenzioni in corso
    def visualizza_manutenzioni_in_corso(self):
        db: Session = next(get_db())
        # Esegue la query per ottenere le manutenzioni in corso
        try:
            manutenzioni = db.execute(
                text("""
                    SELECT id, id_bicicletta, descrizione, data_inizio, data_fine, stato
                    FROM Manutenzione
                    WHERE stato = 'in_corso'
                """)
            ).fetchall()

            print(f"📊 RISULTATO QUERY: {manutenzioni}")
            # Se non ci sono manutenzioni in corso, restituisce un errore
            if not manutenzioni:
                self._send_error(404, "Nessuna manutenzione in corso trovata")
                return
            # Prepara i dati per la risposta JSON
            # Converte i risultati della query in un formato JSON
            response_data = [{
                "id": m[0],
                "id_bicicletta": m[1],
                "descrizione": m[2],
                "data_inizio": m[3].strftime("%Y-%m-%d %H:%M:%S") if m[3] else None,
                "data_fine": m[4].strftime("%Y-%m-%d %H:%M:%S") if m[4] else None,
                "stato": m[5]
            } for m in manutenzioni]
            # Serializza i dati in JSON
            print(f"📤 JSON RISPOSTA: {json.dumps({'message': response_data}, indent=2)}")

        except Exception as e:
            error_message = traceback.format_exc()
            print(f"❌ Errore SQL: {error_message}")
            self._send_error(500, f"Errore del server: {str(e)}")
            return
        # Invia la risposta di successo
        finally:
            db.close()
    
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(json.dumps({"type": "visualizza_manutenzione", "message": response_data}).encode())

    # Gestisce la richiesta per completare una manutenzione
    def completa_manutenzione(self):
        content_length = int(self.headers.get("Content-Length", 0))
        if content_length == 0:
            self._send_error(400, "Il corpo della richiesta è vuoto")
            return
        # Legge i dati JSON dal corpo della richiesta
        post_data = self.rfile.read(content_length)
        received_json = json.loads(post_data.decode("utf-8"))
        # Verifica che il JSON contenga il tipo di richiesta
        print(f"📜 Dati ricevuti: {received_json}")  # Debug JSON
        if received_json.get("Type") != "completa_manutenzione":
            self._send_error(400, "Tipo di richiesta non valido")
            return
        # Estrae i dati dal JSON ricevuto
        data = received_json.get("Data", {})
        id = data.get("id")
        # Verifica che l'ID della manutenzione sia presente
        if not id:
            self._send_error(400, "ID manutenzione mancante")
            return
        # Ottiene la sessione del database
        db: Session = next(get_db())  # Ottieni la sessione SQLAlchemy

        try:
            # Recupera la manutenzione in corso
            manutenzione = db.execute(
                text("SELECT id, id_bicicletta, stato FROM Manutenzione WHERE id = :id AND stato = 'in_corso'"),
                {"id": id}
            ).fetchone()
            # Se la manutenzione non esiste o non è in corso, restituisce un errore
            if not manutenzione:
                self._send_error(404, "Manutenzione non trovata o già completata")
                return
            # Estrae i dati della manutenzione
            id, id_bicicletta, stato = manutenzione
            # Aggiorna lo stato della manutenzione a 'completata' e imposta la data di fine
            print("Aggiornamento stato manutenzione...")
            db.execute(
                text("UPDATE Manutenzione SET stato = 'completata', data_fine = :data_fine WHERE id = :id"),
                {"id": id, "data_fine": datetime.now() }
            )
            print("Aggiornamento stato bicicletta...")
            db.execute(
                text("UPDATE Bicicletta SET stato = 'disponibile' WHERE id = :id_bicicletta"),
                {"id_bicicletta": id_bicicletta}
            )
            print("Commit transazione...")
            db.commit()
            print("✅ Commit eseguito.")

       
        except Exception as e:
            db.rollback()
            self._send_error(500, f"Errore del server: {str(e)}")
            return

        finally:
            db.close()
        # Invia la risposta di successo
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(json.dumps({"type": "completa_manutenzione","message":"Manutenzione completata con successo"}).encode())
    # Gestisce la richiesta per visualizzare le biciclette prossime alla manutenzione
    def prossima_manutenzione(self):
        db: Session = next(get_db())  # Ottieni la sessione SQLAlchemy
        # Esegue la query per ottenere le biciclette prossime alla manutenzione
        try:
         biciclette = db.execute(
            text(("SELECT id, numero_noleggi FROM Bicicletta WHERE numero_noleggi >= 6 AND numero_noleggi < 8")
)
        ).fetchall()
        # Se non ci sono biciclette prossime alla manutenzione, restituisce un messaggio
         if not biciclette:
            # Nessuna bicicletta con noleggi >= 7
            response = {
                "message": "Nessuna bicicletta prossima alla manutenzione",
                "biciclette": []
            }
         else:
            biciclette_lista = [
                {
                    "id": row.id,
                    "numero_noleggi": row.numero_noleggi
                }
                for row in biciclette
            ]
            response = {
                "message": "Biciclette prossime alla manutenzione trovate",
                "biciclette": biciclette_lista
            }
            # Stampa la risposta JSON per il debug
         print("Risposta JSON da inviare:", json.dumps(response, indent=4))

        except Exception as e:
         db.rollback()
         self._send_error(500, f"Errore del server: {str(e)}")
         return
        finally:
         db.close()
        # Invia la risposta di successo
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(json.dumps({"type": "prossima_manutenzione", "message": response}).encode())
    # Gestisce la richiesta per visualizzare lo storico delle manutenzioni
    def storico_manutenzione(self):
    
     db: Session = next(get_db())  # Ottieni la sessione SQLAlchemy
        # Esegue la query per ottenere lo storico delle manutenzioni completate
     try:
        manutenzioni = db.execute(
            text("SELECT id, id_bicicletta, descrizione, data_inizio, data_fine, stato "
                 "FROM Manutenzione WHERE stato = 'completata' "
                 "ORDER BY data_inizio DESC")
        ).fetchall()
        # Se non ci sono manutenzioni completate, restituisce un messaggio
        if not manutenzioni:
            response = {
                "message": "Nessuna manutenzione completata trovata",
                "manutenzioni": []
            }
        else:
            manutenzioni_lista = [
                {
                    "id": row.id,
                    "id_bicicletta": row.id_bicicletta,
                    "descrizione": row.descrizione,
                    "data_inizio": row.data_inizio.strftime("%Y-%m-%d %H:%M:%S"),
                    "data_fine": row.data_fine.strftime("%Y-%m-%d %H:%M:%S"),
                    "stato": row.stato
                }
                for row in manutenzioni
            ]
            response = {
                "message": "Storico delle manutenzioni trovato",
                "manutenzioni": manutenzioni_lista
            }

        print("Risposta JSON da inviare:", json.dumps(response, indent=4))

     except Exception as e:
        db.rollback()
        self._send_error(500, f"Errore del server: {str(e)}")
        return
     finally:
        db.close()
        # Invia la risposta di successo
     self.send_response(200)
     self.send_header("Content-Type", "application/json")
     self.end_headers()
     self.wfile.write(json.dumps({"type": "storico_manutenzione", "message": response}).encode())
    # Invia un errore al client  
    def _send_error(self, status_code, message):
        """Invia un errore al client."""
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        error_response = {"error": {"message": message}}
        self.wfile.write(json.dumps(error_response).encode())
        print(f"❌ Errore inviato: {message}")