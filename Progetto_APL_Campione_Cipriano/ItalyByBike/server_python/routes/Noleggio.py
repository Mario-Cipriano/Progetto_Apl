import json
from datetime import datetime
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from sqlalchemy import text
from database import get_db
import jwt
from config import SECRET_KEY
from scheduler import invia_email

class Noleggio__Handler(BaseHTTPRequestHandler):
    def do_POST(self):
        print(f"Richiesta ricevuta su: {self.path}")
        
        if self.path == "/api/noleggio":
            self.handle_create_noleggio()
        else:
            self._send_error_json(404, "Endpoint non trovato")

    def handle_create_noleggio(self):
        """Gestisce la creazione di un nuovo noleggio"""
        try:
            token = self.headers.get('Authorization')
            if not token:
                self._send_error_json(401, "Token mancante")
                return

            token = token.replace("Bearer ", "")
            client_id = self.verify_jwt_token(token)
            if not client_id:
                self._send_error_json(401, "Token non valido o scaduto")
                return

            content_length = int(self.headers.get("Content-Length", 0))
            if content_length == 0:
                self._send_error_json(400, "Il corpo della richiesta è vuoto")
                return

            post_data = self.rfile.read(content_length)
            received_json = json.loads(post_data)

            print(f" Dati ricevuti: {received_json}")

            if received_json.get("Type") != "CreateNoleggio":
                self._send_error_json(400, "Tipo di richiesta non valido")
                return

            data = received_json.get("Data", {})
            if not all(key in data for key in ["id_cliente", "id_bicicletta", "id_stazione_noleggio", "data_inizio", "data_fine", "costo_totale"]):
               self._send_error_json(400, "Tutti i campi sono obbligatori")
               return

            # Accesso diretto sicuro dopo il controllo delle chiavi
            id_cliente = data["id_cliente"]
            id_bicicletta = data["id_bicicletta"]
            id_stazione_noleggio = data["id_stazione_noleggio"]
            data_inizio = data["data_inizio"]
            data_fine = data["data_fine"]
            costo_totale = data["costo_totale"]

            try:
                data_inizio = datetime.strptime(data_inizio, "%Y-%m-%d %H:%M:%S")
                data_fine = datetime.strptime(data_fine, "%Y-%m-%d %H:%M:%S")
            except ValueError:
                self._send_error_json(400, "Formato data non valido. Usa il formato YYYY-MM-DD HH:MM:SS.")
                return

            if data_fine <= data_inizio:
                self._send_error_json(400, "La data di fine deve essere successiva alla data di inizio.")
                return

            db: Session = next(get_db())

            # Verifica se esiste una prenotazione attiva che si sovrappone alle nuove date
            overlapping_client_booking = db.execute(
                text("""
                    SELECT 1 FROM Noleggio
                    WHERE id_cliente = :id_cliente 
                    AND stato IN ('attivo', 'programmato')
                    AND (data_inizio < :data_fine AND data_fine > :data_inizio)
                    LIMIT 1
                """),
                {"id_cliente": id_cliente, "data_inizio": data_inizio, "data_fine": data_fine}
            ).fetchone()

            if overlapping_client_booking:
                self._send_error_json(400, "Hai già una prenotazione per quel periodo.")
                db.rollback()
                return
           
            # Verifica se l'utente ha già una prenotazione con stato 'effettuato' per la stessa bici,
            # e se il periodo della nuova prenotazione si sovrappone con quella precedente
          
            # Verifica la disponibilità della bicicletta
            
            bicicletta_disponibile = db.execute(
                text("""
        SELECT id 
        FROM Bicicletta
        WHERE id = :id_bicicletta
        AND id_stazione = :id_stazione_noleggio
        AND NOT EXISTS (
            SELECT 1
            FROM Noleggio
            WHERE id_bicicletta = :id_bicicletta
            AND stato IN ('attivo', 'programmato')
            AND (
                data_inizio < :data_fine AND
                data_fine > :data_inizio
            )
        )
        LIMIT 1
    """),
                {"id_bicicletta": id_bicicletta,"id_stazione_noleggio": id_stazione_noleggio, "data_inizio": data_inizio, "data_fine": data_fine}
            ).fetchone()

            if not bicicletta_disponibile:
                self._send_error_json(400, "La bicicletta non è disponibile per il noleggio.")
                db.rollback()
                return

            id_bicicletta_noleggiata = bicicletta_disponibile.id
            print(id_bicicletta_noleggiata)

            # Determina lo stato della prenotazione in base alla data di inizio
            stato = "programmato" if data_inizio > datetime.now() else "attivo"
            data_inizio_formatted = data_inizio.strftime('%Y-%m-%d %H:%M:%S')
            data_fine_formatted = data_fine.strftime('%Y-%m-%d %H:%M:%S')

            # Inserisci il noleggio nel database
            db.execute(
                text(""" 
                    INSERT INTO Noleggio (id_cliente, id_bicicletta, id_stazione_noleggio, data_inizio, data_fine, costo_totale, stato)
                    VALUES (:id_cliente, :id_bicicletta, :id_stazione_noleggio, :data_inizio, :data_fine, :costo_totale, :stato)
                """),
                {
                    "id_cliente": id_cliente,
                    "id_bicicletta": id_bicicletta_noleggiata,
                    "id_stazione_noleggio": id_stazione_noleggio,
                    "data_inizio": data_inizio_formatted,
                    "data_fine": data_fine_formatted,
                    "costo_totale": costo_totale,
                    "stato": stato
                }
            )

            print(f"Righe inserite: {db.execute(text('SELECT ROW_COUNT()')).scalar()}")

            # Aggiorna lo stato della bicicletta a 'noleggiata'
            if stato == 'attivo':
               update_result= db.execute(
               text("UPDATE Bicicletta SET stato = 'noleggiata' WHERE id = :id_bicicletta"),
               {"id_bicicletta": id_bicicletta_noleggiata}
               )
               print(f"🔧 Biciclette aggiornate: {update_result.rowcount}")
               print(f"Stato della bici noleggiata cambiato con sucesso!!")
            else:
               # Se il noleggio è effettuato, cambia lo stato a 'prenotata'
               update_result = db.execute(
               text("UPDATE Bicicletta SET stato = 'prenotata' WHERE id = :id_bicicletta"),
               {"id_bicicletta": id_bicicletta_noleggiata}
               )
               print(f"🔧 Biciclette aggiornate: {update_result.rowcount}")
               print(f"Stato della bici aggiornato a 'prenotata'!")
            
          
            db.commit()

            result = db.execute(
            text("SELECT email,nome FROM Cliente WHERE id = :id_cliente"),
            {"id_cliente": id_cliente}
            ).fetchone()

            if result:
                email_cliente = result.email
                nome_cliente =result.nome

                messaggio = (
                    f"Ciao {nome_cliente}! Il tuo noleggio per la bicicletta con ID {id_bicicletta_noleggiata} "
                    "è stato confermato con successo.Buona pedalata!'.\n\n"
                    "Il team di Italy by Bike!"
                ) 
                
                # Invia mail e registra avviso
                invia_email(db, id_cliente, email_cliente, "Conferma noleggio effettuato", messaggio)
            else:
                print(f"⚠️ Email cliente con id {id_cliente} non trovata, impossibile inviare conferma.")

            self.send_response(201)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.end_headers()
            response_data = json.dumps({"message": "Noleggio creato con successo!!"})
            self.wfile.write(response_data.encode())

            print(f"✅ Noleggio creato con successo per il cliente {id_cliente}, stato: {stato}")

        except json.JSONDecodeError:
            self._send_error_json(400, "Formato JSON non valido")
        except Exception as e:
            print(f" Errore server: {str(e)}")
            self._send_error_json(500, f"Errore del server: {str(e)}")

    def verify_jwt_token(self, token):
        """Verifica la validità del token JWT e decodifica il payload"""
        try:
            decoded_token = jwt.decode(token, SECRET_KEY, algorithms=["HS256"])
            return decoded_token.get("id")
        except jwt.ExpiredSignatureError:
            print("⚠️ Token scaduto")
            return None
        except jwt.InvalidTokenError:
            print("⚠️ Token non valido")
            return None

    def _send_error_json(self, status_code, message):
        """Funzione di supporto per inviare errori in formato JSON"""
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        error_data = json.dumps({"error": message}, ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message}")



        
        


