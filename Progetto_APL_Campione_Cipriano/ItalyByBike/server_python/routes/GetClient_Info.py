import json
from decimal import Decimal 
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from sqlalchemy import text
from database import get_db
import jwt
from config import SECRET_KEY  # Il segreto per decodificare i JWT

class ClientHandler(BaseHTTPRequestHandler):
    # Gestisce le richieste GET per ottenere le informazioni di un cliente specifico
    def do_GET(self):
        if self.path.startswith("/api/client_info/"):
            parts = self.path.lstrip("/").split("/")
            if len(parts) == 3 and parts[1] == "client_info":
                client_id = parts[2]  
                # Controlla che l'ID del cliente sia un numero valido   
                if not client_id.isdigit():
                    self._send_error_json(400, "ID cliente non valido")
                    return
                # Gestisce la richiesta per ottenere le informazioni del cliente
                # Passa l'ID del cliente come intero
                self.handle_Client_Info(int(client_id)) 
                 
            else:
                self._send_error_json(400, "Formato della richiesta non valido")
        else:
            self._send_error_json(404, "Endpoint non trovato")
    # Funzione per gestire la logica di recupero delle informazioni del cliente
    # Prende l'ID del cliente come parametro
    def handle_Client_Info(self, client_id):
    
        try:
            # Verifica il token JWT nell'intestazione
            token = self.headers.get('Authorization')
            if not token:
                self._send_error_json(401, "Token mancante")
                return

            # Rimuove "Bearer " dal token
            token = token.replace("Bearer ", "")

            # Decodifica il token per autenticare l'utente
            id_token = self.verify_jwt_token(token)
            if not id_token:
                self._send_error_json(401, "Token non valido o scaduto")
                return
            if id_token != client_id:
                 self._send_error_json(self, 403, "Non autorizzato ad ottenere le informazioni sul cliente")
                 return
            db: Session = next(get_db())

            # Recupera i dati del cliente
            result = db.execute(
                text(""" 
                    SELECT Cliente.nome, Cliente.cognome, Cliente.username, Cliente.età,Cliente.email,Cliente.numeroNoleggiCompletati
                    FROM Cliente WHERE Cliente.id = :client_id
                """),
                {"client_id": client_id}
            ).fetchall()
            print("risultati della query:",result)
            #recupera il numero di noleggi attivi, programmati e annullati
            # Esegue una query per contare i noleggi attivi, programmati e annullati del cliente
            count_result = db.execute(
                text("""
                SELECT COUNT(*) AS count
                FROM Noleggio
                WHERE id_cliente = :client_id
                AND stato IN ('attivo', 'programmato', 'annullato')
                """),
                {"client_id": client_id}
                  ).fetchone()
            # Se non ci sono noleggi attivi, programmati o annullati, il conteggio sarà 0
            numero_attivi_programmati_annullati = count_result.count
               # Se non ci sono risultati, restituisce un errore 404   
            if not result:
                self._send_error_json(404, "Nessuna informazione trovata per questo cliente")
                return
               # Se ci sono risultati, prepara le informazioni del cliente    
            if result:
                row= result[0]
                info_cliente = {
                    "nome": row[0],
                    "cognome": row[1],
                    "username":row[2],
                    "età": row[3],
                    "email":row[4],
                    "numeroNoleggiCompletati": row[5],
                    "numero_noleggi_attivi_programmati_annullati":numero_attivi_programmati_annullati
                }
               
                print(info_cliente)
            # Invia la risposta al client con le informazioni del cliente in formato JSON      
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            response_body=json.dumps(info_cliente, ensure_ascii=False)
            self.wfile.write(response_body.encode("utf8"))

        except Exception as e:
            self._send_error_json(500, f"Errore nel recupero delle informazioni e: {str(e)}")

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
    # Funzione di supporto per inviare errori in formato JSON
    def _send_error_json(self, status_code, message):
        """Funzione di supporto per inviare errori in formato JSON"""
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        error_data = json.dumps({"error": message},ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message}")