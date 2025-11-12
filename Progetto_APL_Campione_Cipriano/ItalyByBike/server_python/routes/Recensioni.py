import json
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from sqlalchemy import text
import jwt
from config import SECRET_KEY  # Il segreto per decodificare i JWT
from database import get_db # Assicurati che il percorso di importazione sia corretto per il tuo progetto
from scheduler import invia_email  # Assicurati che il percorso di importazione sia corretto per il tuo progetto

class RecensioniHandler(BaseHTTPRequestHandler):
    def do_GET(self):
        """
        Gestisce le richieste GET per le recensioni di un modello specifico e per quell del cliente.
        """
        if self.path.startswith("/api/get_recensioni/"):
            parts = self.path.lstrip("/").split("/")
            if len(parts) == 3 and parts[1] == "get_recensioni":
                modello_id_str = parts[2]
                
                if not modello_id_str.isdigit():
                    self._send_error_json(400, "ID modello non valido.")
                    return
                self.handle_get_recensioni_by_model(int(modello_id_str))    
                #vede se c'è l'id del cliente
        elif self.path.startswith("/api/get_mie_recensioni/"):
            parts = self.path.lstrip("/").split("/")
            if len(parts) == 3 and parts[1] == "get_mie_recensioni":
                cliente_id_str = parts[2]
            # controlla che l'id del cliente sia un numero
                if not cliente_id_str.isdigit():
                    self._send_error_json(400, "ID cliente non valido.")
                    return
                self.handle_get_recensioni_by_cliente(int(cliente_id_str))
                return
       
        else:
            self._send_error_json(404, "Endpoint non trovato.")
    def do_DELETE(self):
        """
        Gestisce le richieste DELETE per la cancellazione di una recensione specifica.
        """
        # controlla se c'è l'id della recensione nell'endpoint
        if self.path.startswith("/api/cancella_recensione/"):
            parts = self.path.lstrip("/").split("/")
            if len(parts) == 3 and parts[1] == "cancella_recensione":
                recensione_id_str = parts[2]
                self.handle_delete_recensione(int(recensione_id_str))
            else:
                self._send_error_json(400, "Formato URL per la cancellazione recensione non valido.")
        else:
            self._send_error_json(404, "Endpoint non trovato.")
            
    #recupero recensioni per modello e le ordina per data più recente    
    def handle_get_recensioni_by_model(self, id_modello):
        """
        Recupera tutte le recensioni per un modello specifico.
        """
        #controllo validità token
        try:
            token = self.headers.get('Authorization')
            if not token:
                self._send_error_json(401, "Token di autenticazione mancante.")
                return

            token = token.replace("Bearer ", "")

            client_id = self.verify_jwt_token(token)
            if client_id is None:
                self._send_error_json(401, "Token non valido o scaduto.")
                return

            db: Session = next(get_db())

            result = db.execute(
                text("""
                    SELECT r.id, r.id_modello, r.id_cliente, r.testo, r.voto, r.data_recensione, c.username,mb.nome
                    FROM Recensione r
                    JOIN Cliente c ON r.id_cliente = c.id 
                    JOIN ModelloBicicletta mb ON r.id_modello = mb.id
                    WHERE r.id_modello = :id_modello
                    ORDER BY r.data_recensione DESC
                """),
                {"id_modello": id_modello}
            ).fetchall()
            
            if not result:
               self._send_error_json(401, "Nessuna recensione trovata per il modello selezionato.")
               return
      
            
            recensioni_list = []
            if result:
                for row in result:
                    recensioni_list.append({
                        "Id": row[0],
                        "Id_modello": row[1],
                        "Id_cliente": row[2],
                        "Testo": row[3],
                        "Voto": row[4],
                        "DataRecensione": row[5].isoformat(),
                        "Autore": row[6], # Assicurati che la query restituisca un campo chiamato 'nome_cliente'
                        "Modello": row[7]
                    })
            
            self.send_response(200)
            self.send_header("Content-Type", "application/json;charset=utf-8")
            self.end_headers()
            self.wfile.write(json.dumps(recensioni_list, ensure_ascii=False).encode("utf8"))

        except Exception as e:
            print(f"Errore in handle_get_recensioni_by_model: {e}") # Debugging
            self._send_error_json(500, f"Errore interno del server durante il recupero delle recensioni: {str(e)}")
    #recupero recensioni del cliente con il suo id
    def handle_get_recensioni_by_cliente(self, id_cliente):
        """
        Recupera tutte le recensioni lasciate da un cliente specifico.
        """
        try:
            token = self.headers.get('Authorization')
            if not token:
                self._send_error_json(401, "Token di autenticazione mancante.")
                return

            token = token.replace("Bearer ", "")

            # Verifica che il client_id del token corrisponda all'id_cliente richiesto
            # Questo è cruciale per la sicurezza: un utente può vedere solo le proprie recensioni.
            authenticated_client_id = self.verify_jwt_token(token)
            if authenticated_client_id is None:
                self._send_error_json(401, "Token non valido o scaduto.")
                return
            if authenticated_client_id != id_cliente:
                self._send_error_json(403, "Non autorizzato a visualizzare le recensioni di altri clienti.")
                return

            db: Session = next(get_db())

            result = db.execute(
                text("""
                    SELECT r.id, r.id_modello,r.id_noleggio, mb.nome AS nome, r.id_cliente, r.testo, r.voto, r.data_recensione, c.username 
                    FROM Recensione r
                    JOIN Cliente c ON r.id_cliente = c.id
                    JOIN ModelloBicicletta mb ON r.id_modello = mb.id
                    WHERE r.id_cliente = :id_cliente
                    ORDER BY r.data_recensione DESC
                """),
                {"id_cliente": id_cliente}
            ).fetchall()

            if not result:
               self._send_error_json(401, "Nessuna recensione trovata per il cliente.")
               return

            Myrecensioni_list = []
            for row in result:
                Myrecensioni_list.append({
                    "Id": row[0],
                    "IdModello": row[1],
                    "IdNoleggio":row[2],
                    "Modello": row[3],
                    "IdCliente": row[4],
                    "Testo": row[5],
                    "Voto": row[6],
                    "DataRecensione": row[7].isoformat(),
                    "Autore": row[8] 
                })
            self.send_response(200)
            self.send_header("Content-Type", "application/json;charset=utf-8")
            self.end_headers()
            self.wfile.write(json.dumps(Myrecensioni_list, ensure_ascii=False).encode("utf8"))

        except Exception as e:
            print(f"Errore in handle_get_recensioni_by_cliente: {e}") 
            self._send_error_json(500, f"Errore interno del server durante il recupero delle recensioni per cliente: {str(e)}")
            
#recupero modelli per visualizzare recensioni sui modelli delle bici
    def handle_get_all_models(self):
        try:
            token = self.headers.get('Authorization')
            if not token:
                self._send_error_json(401, "Token di autenticazione mancante.")
                return

            token = token.replace("Bearer ", "")

            client_id = self.verify_jwt_token(token)
            if client_id is None:
                self._send_error_json(401, "Token non valido o scaduto.")
                return
            
            
            db: Session = next(get_db())
            result = db.execute(
                text(""" 
                    SELECT id, nome FROM ModelloBicicletta
                """)
            ).fetchall()
            
            if not result:
                self._send_error_json(401, "Nessun modello trovato")
                return
            if result:
                modelli = [
                    {
                        "id": row[0],
                        "nome": row[1],
                    }
                    for row in result
                ]
                print(modelli)

            self.send_response(200)
            self.send_header("Content-Type", "application/json;charset=utf-8")
            self.end_headers()
            self.wfile.write(json.dumps(modelli, ensure_ascii=False).encode("utf8"))

        except Exception as e:
            print(f"Errore in handle_get_all_models: {e}") # Debugging
            self._send_error_json(500, f"Errore interno del server durante il recupero dei modelli: {str(e)}")
            
            
    def handle_delete_recensione(self, id_recensione):
        """
        Cancella una recensione specifica dal database.
        """
        try:
            token = self.headers.get('Authorization')
            if not token:
                self._send_error_json(401, "Token di autenticazione mancante.")
                return

            token = token.replace("Bearer ", "")

            authenticated_client_id = self.verify_jwt_token(token)
            if authenticated_client_id is None:
                self._send_error_json(401, "Token non valido o scaduto.")
                return

            db: Session = next(get_db())

            # Prima, verifica che la recensione esista e che l'utente autenticato ne sia l'autore
            recensione = db.execute(
                text("SELECT id_cliente FROM Recensione WHERE id = :id_recensione"),
                {"id_recensione": id_recensione}
            ).fetchone()

            if not recensione:
                self._send_error_json(404, "Recensione non trovata.")
                return

            # Ottieni l'ID del cliente che ha scritto la recensione
            autore_recensione_id = recensione[0] 

            # Verifica che l'utente autenticato sia l'autore della recensione
            if authenticated_client_id != autore_recensione_id:
                self._send_error_json(403, "Non autorizzato a cancellare questa recensione.")
                return

            # Se l'utente è autorizzato, procedi con la cancellazione
            db.execute(
                text("DELETE FROM Recensione WHERE id = :id_recensione"),
                {"id_recensione": id_recensione}
            )
            db.commit() # Esegui il commit delle modifiche
           
            result = db.execute(
            text("SELECT email,nome FROM Cliente WHERE id = :id_cliente"),
            {"id_cliente": autore_recensione_id}  # Usa l'ID del cliente che ha scritto la recensione
            ).fetchone()

            if result:
                email_cliente = result.email
                nome_cliente =result.nome

                messaggio = (
                    f"Ciao {nome_cliente}! La tua recensione con ID {id_recensione} "
                    "è stato rimossa con successo'.\n\n"
                    "Il team di Italy by Bike!"
                ) 
                
                # Invia mail e registra avviso
                invia_email(db, autore_recensione_id, email_cliente, "Cancellazione recensione", messaggio)
            else:
                print(f"⚠️ Email cliente con id {autore_recensione_id} non trovata, impossibile inviare conferma.")
            self.send_response(200)
            self.send_header("Content-Type", "application/json;charset=utf-8")
            self.end_headers()
            response_data = json.dumps({"message": "Recensione cancellata con successo."}, ensure_ascii=False)
            self.wfile.write(response_data.encode("utf8"))

        except Exception as e:
            db.rollback() # Effettua il rollback in caso di errore
            print(f"Errore in handle_delete_recensione: {e}")
            self._send_error_json(500, f"Errore interno del server durante la cancellazione della recensione: {str(e)}")

    def verify_jwt_token(self, token):
        """Verifica la validità del token JWT e decodifica il payload."""
        try:
            decoded_token = jwt.decode(token, SECRET_KEY, algorithms=["HS256"])
            # Puoi aggiungere un controllo se l'ID del cliente è presente nel token
            if 'id' not in decoded_token:
                print("⚠️ Token JWT valido ma non contiene 'id' del cliente.")
                return None
            return decoded_token.get("id")  # Restituisce l'ID del cliente dal token
        except jwt.ExpiredSignatureError:
            print("⚠️ Token JWT scaduto.")
            return None
        except jwt.InvalidTokenError:
            print("⚠️ Token JWT non valido o malformato.")
            return None
        except Exception as e:
            print(f"Errore imprevisto nella verifica del JWT: {e}")
            return None

    def _send_error_json(self, status_code, message):
        """Funzione di supporto per inviare risposte di errore in formato JSON."""
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        error_data = json.dumps({"error": {"message": message}}, ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message}")