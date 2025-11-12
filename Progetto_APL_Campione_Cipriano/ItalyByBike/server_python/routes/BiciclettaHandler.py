import json
import traceback
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from database import get_db
from sqlalchemy import text
from urllib.parse import unquote

class BiciclettaHandlerAdmin(BaseHTTPRequestHandler):
    #controllo per il metodo GET(endpoint corretto)
    def do_GET(self):
        print(f"🔵 Richiesta ricevuta su: {self.path}")  # Debug URL
        if self.path.startswith("/api/admin/visualizza_biciclette"):
            self.visualizza_biciclette()
        else:
            self._send_error(404, "Endpoint non trovato")
    #controllo per il metodo POST(endpoint corretto)
    def do_POST(self):
        print(f"🔵 Richiesta ricevuta su: {self.path}")  # Debug URL
        if self.path == "/api/admin/aggiungi_bicicletta":
            self.aggiungi_bicicletta()
        elif self.path == "/api/admin/rimuovi_bicicletta":
            self.rimuovi_bicicletta()
        elif self.path == "/api/admin/visualizza_biciclette_disponibili":
            self.visualizza_biciclette_disponibili()
        else:
            self._send_error(404, "Endpoint non trovato")
    #Controllo del corpo della richiesta
    def aggiungi_bicicletta(self):
        content_length = int(self.headers.get("Content-Length", 0))
        if content_length == 0:
            self._send_error(400, "Il corpo della richiesta è vuoto")
            return
        # Legge il corpo della richiesta
        post_data = self.rfile.read(content_length)
          # 📌 Debug: Stampiamo il contenuto grezzo dei dati ricevuti
        print(f"📜 RAW POST DATA: {post_data}")
        
        try:
            # Decodifica i byte in stringa UTF-8 e prova a caricare il JSON
            decoded_data = post_data.decode("utf-8")
            received_json = json.loads(decoded_data)
            print (received_json)

        except UnicodeDecodeError as e:
            print(f"❌ Errore di decodifica UTF-8: {e}")
            self._send_error(400, "Dati ricevuti non in UTF-8")
            return

        except json.JSONDecodeError as e:
            print(f"❌ Errore JSON: {e}")
            self._send_error(400, "Formato JSON non valido")
            return

        # Controllo che il JSON inizi effettivamente con un oggetto
        if not decoded_data.strip().startswith('{'):
            self._send_error(400, "Dati non validi. Atteso JSON")
            return

        # Se tutto va bene, stampa i dati
        print(f"📜 Dati ricevuti: {received_json}")
            

        if received_json.get("Type") != "aggiungi_bicicletta":
            self._send_error(400, "Tipo di richiesta non valido")
            return
        # Estrai i dati dal JSON
        data = received_json.get("Data", {})

        modello = data.get("modello")
        nome_stazione = data.get("stazione")
        stato = "disponibile"  # Default 'disponibile'
        numero_noleggi = 0  # Default: 0

        if not all([modello, nome_stazione]):
            self._send_error(400, "Tutti i campi sono obbligatori")
            return

        db: Session = next(get_db())  # Ottieni la sessione SQLAlchemy

        try:
            # Controlla se il modello esiste
            modello = db.execute(
                text("SELECT id FROM ModelloBicicletta WHERE nome = :nome"),
                {"nome": modello}
            ).fetchone()

            if not modello:
                self._send_error(400, "Modello di bicicletta non trovato")
                return
            id_modello = modello[0]

            # Controlla se la stazione esiste
            stazione = db.execute(
                text("SELECT id FROM Stazioni WHERE nome_stazione = :nome_stazione"),
                {"nome_stazione": nome_stazione}
            ).fetchone()

            if not stazione:
                self._send_error(400, "Stazione non trovata")
                return
            id_stazione = stazione[0]


            # Controlla quante biciclette ci sono già nella stazione
            count_bici = db.execute(
                text("SELECT COUNT(*) FROM Bicicletta WHERE id_stazione = :id_stazione"),
                {"id_stazione": id_stazione}
            ).scalar()

            if count_bici >= 10:
                self._send_error(400, "La stazione ha gia il numero massimo di biciclette (10)")
                return

            # Inserisci la bicicletta
            db.execute(
                text("INSERT INTO Bicicletta (id_modello, stato, id_stazione,numero_noleggi) "
                     "VALUES (:id_modello, :stato, :id_stazione, :numero_noleggi)"),
                {"id_modello": id_modello, "stato": stato, "id_stazione": id_stazione, "numero_noleggi": numero_noleggi}
            )
            db.commit()
            print("✅ Bicicletta aggiunta con successo.")

        except Exception as e:
            db.rollback()
            self._send_error(500, f"Errore del server: {str(e)}")
            return

        finally:
            db.close()
        # Risposta di successo
        self.send_response(201)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        dati = {"type": "aggiungi_bicicletta", "message": "Bicicletta aggiunta con successo"}
        self.wfile.write(json.dumps(dati).encode())

    # Funzione per rimuovere una bicicletta
    def rimuovi_bicicletta(self):
        content_length = int(self.headers.get("Content-Length", 0))
        if content_length == 0:
            self._send_error(400, "Il corpo della richiesta è vuoto")
            return
        # Legge il corpo della richiesta
        post_data = self.rfile.read(content_length)
        print(f"📜 RAW POST DATA: {post_data}")

        try:
            decoded_data = post_data.decode("utf-8")
            received_json = json.loads(decoded_data)
            print(received_json)

        except UnicodeDecodeError as e:
            print(f"❌ Errore di decodifica UTF-8: {e}")
            self._send_error(400, "Dati ricevuti non in UTF-8")
            return

        except json.JSONDecodeError as e:
            print(f"❌ Errore JSON: {e}")
            self._send_error(400, "Formato JSON non valido")
            return
        # Controllo che il JSON inizi effettivamente con un oggetto
        if not decoded_data.strip().startswith('{'):
            self._send_error(400, "Dati non validi. Atteso JSON")
            return
        # Se tutto va bene, stampa i dati
        print(f"📜 Dati ricevuti: {received_json}")
        # Controllo del tipo di richiesta
        if received_json.get("Type") != "rimuovi_bicicletta":
            self._send_error(400, "Tipo di richiesta non valido")
            return
        # Estrai i dati dal JSON
        data = received_json.get("Data", {})
        id_bicicletta = data.get("id")
        # Controllo che l'ID della bicicletta sia presente
        if not id_bicicletta:
            self._send_error(400, "ID bicicletta mancante")
            return

        db: Session = next(get_db())

        try:
         # Verifica se la bicicletta esiste
            bici = db.execute(
             text("SELECT id FROM Bicicletta WHERE id = :id_bicicletta"),
                {"id_bicicletta": id_bicicletta}
            ).fetchone()
            # Se la bicicletta non esiste, restituisce un errore 404
            if not bici:
                self._send_error(404, "Bicicletta non trovata")
                return

            # Elimina la bicicletta
            db.execute(
                text("DELETE FROM Bicicletta WHERE id = :id_bicicletta"),
                {"id_bicicletta": id_bicicletta}
            )
            db.commit()
            print("✅ Bicicletta rimossa con successo.")

        except Exception as e:
            db.rollback()
            self._send_error(500, f"Errore del server: {str(e)}")
            return

        finally:
         db.close()
        # Risposta di successo
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        dati = {"type": "rimuovi_bicicletta", "message": "Bicicletta rimossa con successo"}
        self.wfile.write(json.dumps(dati).encode())
    
    # Funzione per visualizzare le biciclette in una stazione
    def visualizza_biciclette(self):
        # Estrae il nome della stazione dall'URL
        parts = self.path.lstrip("/").split("/")
        if len(parts) == 4 and parts[2] == "visualizza_biciclette":
            nome_stazione = unquote(parts[3])  # Decodifica %20 in spazio
        else:
            nome_stazione = None
     
        print(nome_stazione)
        if not nome_stazione:
            self._send_error(400, "Nome stazione mancante")
            return

        db: Session = next(get_db())
        # Esegue la query per ottenere le biciclette nella stazione specificata
        try:
            biciclette = db.execute(
                text("""
                    SELECT b.id, m.nome AS modello, b.stato, b.numero_noleggi 
                    FROM Bicicletta b
                    JOIN ModelloBicicletta m ON b.id_modello = m.id
                    JOIN Stazioni s ON b.id_stazione = s.id
                    WHERE s.nome_stazione = :nome_stazione
                """),
                {"nome_stazione": nome_stazione}
            ).fetchall()
            # 📊 Debug: Stampiamo il risultato della query
            print(f"📊 RISULTATO QUERY: {biciclette}")
            # Se non ci sono biciclette, restituisce un errore 404
            if not biciclette:
                self._send_error(404, "Nessuna bicicletta trovata per questa stazione")
                return
            # Prepara la risposta in formato JSON
            response_data = [{
                "id": b[0],
                "modello": b[1],
                "nome_stazione": nome_stazione,
                "stato": b[2],
                "numero_noleggi": b[3]
            } for b in biciclette]
   
            print(f"📤 JSON RISPOSTA: {json.dumps({'message': response_data}, indent=2)}")

        except Exception as e:
            error_message = traceback.format_exc()
            print(f"❌ Errore SQL: {error_message}")
            self._send_error(500, f"Errore del server: {str(e)}")
            return

        finally:
            db.close()  
        # Invia la risposta al client
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(json.dumps({"type": "visualizza_biciclette", "message": response_data}).encode())
    # Funzione per visualizzare le biciclette disponibili in una stazione
    def visualizza_biciclette_disponibili(self):
        # Legge il body JSON
        content_length = int(self.headers.get('Content-Length', 0))
        body = self.rfile.read(content_length).decode('utf-8')
        data = json.loads(body)
     
        params = data.get("Data", data)

        id_stazione_noleggio = params.get("id_stazione_noleggio")
        id_noleggio_corrente = params.get("id_noleggio_corrente")
        data_inizio = params.get("data_inizio")
        data_fine = params.get("data_fine")
        # Controlla che i parametri obbligatori siano presenti
        if not id_stazione_noleggio or not data_inizio or not data_fine:
            self._send_error(400, "Parametri obbligatori: id_stazione_noleggio, data_inizio, data_fine")
            return
     
        db: Session = next(get_db())
            
        #otteniamo le biciclette che un utente può selezionare per un noleggio, garantendo che siano disponibili nella stazione e nel periodo di tempo desiderato,
        #e permettendo all'utente di mantenere la bicicletta già assegnata se sta modificando un noleggio esistente.    
        try:
            biciclette = db.execute(
                text("""
  WITH bici_corrente AS (
    SELECT n.id_bicicletta
    FROM Noleggio n
    JOIN Bicicletta b ON b.id = n.id_bicicletta
    WHERE n.id = :id_noleggio_corrente
      AND b.id_stazione = :id_stazione_noleggio
)

SELECT 
    b.id, 
    m.nome AS modello, 
    b.numero_noleggi
FROM Bicicletta b
JOIN ModelloBicicletta m ON b.id_modello = m.id
WHERE (
    -- Includi la bici attualmente selezionata solo se si trova nella stazione selezionata
    b.id IN (SELECT id_bicicletta FROM bici_corrente)
    OR (
        b.id_stazione = :id_stazione_noleggio
        AND b.stato = 'disponibile'
        AND NOT EXISTS (
            SELECT 1
            FROM Noleggio n
            WHERE 
                n.id_bicicletta = b.id
                AND n.id != :id_noleggio_corrente
                AND n.stato IN ('attivo', 'programmato')
                AND (
                    n.data_inizio < :data_fine
                    AND n.data_fine > :data_inizio
                )
        )
    )
)


            """),
            {
                "id_stazione_noleggio": id_stazione_noleggio,
                "data_inizio": data_inizio,
                "data_fine": data_fine,
                "id_noleggio_corrente": id_noleggio_corrente

                }
            ).fetchall()

            print(f"📊 RISULTATO QUERY: {biciclette}")
            # Se non ci sono biciclette disponibili, restituisce un errore 404
            if not biciclette:
                self._send_error(404, "Nessuna bicicletta disponibile trovata")
                return
            # Prepara la risposta in formato JSON
            response_data = [{
                "id": b[0],
                "modello": b[1],
                "numero_noleggi": b[2]
            } for b in biciclette]

            print(f"📤 JSON RISPOSTA: {json.dumps({'message': response_data}, indent=2)}")
        
        except Exception as e:
            error_message = traceback.format_exc()
            print(f"❌ Errore SQL: {error_message}")
            self._send_error(500, f"Errore del server: {str(e)}")
            return

        finally:
            db.close()  # Nessun commit necessario su SELECT!
        # Invia la risposta al client
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(json.dumps({"type": "visualizza_biciclette_disponibili", "message": response_data}).encode())
    # Funzione di supporto per inviare errori in formato JSON
    def _send_error(self, status_code, message):
        """Funzione di supporto per inviare errori in JSON"""
        print(f"🔴 Errore {status_code}: {message}")
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(json.dumps({"error": message}).encode())