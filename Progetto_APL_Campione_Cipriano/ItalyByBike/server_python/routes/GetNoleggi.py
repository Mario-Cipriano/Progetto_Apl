import json
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from sqlalchemy import text
from database import get_db
import jwt
from config import SECRET_KEY  # Il segreto per decodificare i JWT
from urllib.parse import urlparse, parse_qs

class GetNoleggiHandler(BaseHTTPRequestHandler):
    def do_GET(self):
        # Gestisce le richieste GET per l'endpoint dei noleggi cliente
        if self.path.startswith("/api/get_noleggi_cliente/"):
            url_parts = urlparse(self.path)
            parts = url_parts.path.lstrip("/").split("/")
            # Verifica che il formato dell'URL sia corretto
            if len(parts) == 3 and parts[1] == "get_noleggi_cliente":
                client_id_str = parts[2] # Ottiene l'ID cliente come stringa

                # Valida che l'ID cliente sia un numero
                if not client_id_str.isdigit():
                    self._send_error_json(400, "ID cliente non valido")
                    return
               # Estrae i parametri della query string per eventuali filtri 
                query_params = parse_qs(url_parts.query)
                stato_filter = query_params.get('stato', [None])[0]  # None se non presente
                # Converte l'ID cliente in intero e gestisce la richiesta
                self.handle_get_noleggi(int(client_id_str),stato_filter)

            else:
                # Formato URL non corretto
                self._send_error_json(400, "Formato della richiesta non valido")
        else:
            # Endpoint non trovato
            self._send_error_json(404, "Endpoint non trovato")

    # Gestisce la richiesta per ottenere i noleggi del cliente autenticato
    def handle_get_noleggi(self, client_id,stato_filter):
        """Recupera i noleggi dell'utente autenticato"""
        try:
            # Verifica del token JWT nell'header Authorization
            token = self.headers.get('Authorization')
            if not token:
                self._send_error_json(401, "Token mancante")
                return

            # Rimuove il prefisso "Bearer " dal token
            token = token.replace("Bearer ", "")

            # Verifica la validità del token e ottiene l'ID utente dal payload
            id_token = self.verify_jwt_token(token)
            if not id_token:
                self._send_error_json(401, "Token non valido o scaduto")
                return

            if id_token != client_id:
                 self._send_error_json(403, "Non autorizzato a visualizzare i noleggi di questo cliente")
                 return
            # Ottiene una sessione del database
            db: Session = next(get_db())

            # Recupera i dati dei noleggi
            base_query="""
                SELECT n.id,n.id_bicicletta,n.id_stazione_noleggio,n.modifiche_effettuate, mb.id AS id_modello, mb.nome AS modello_bicicletta, mb.prezzo_orario, s.nome_stazione AS stazione_noleggio,
                       n.data_inizio, n.data_fine, n.costo_totale, n.stato
                FROM Noleggio n
                JOIN Bicicletta b ON n.id_bicicletta = b.id
                JOIN ModelloBicicletta mb ON b.id_modello = mb.id 
                JOIN Stazioni s ON n.id_stazione_noleggio = s.id
                WHERE n.id_cliente = :client_id
                """
            params = {"client_id": client_id}
            # Aggiunge il filtro per lo stato del noleggio se specificato
            if stato_filter:
                base_query += " AND n.stato = :stato_filter"
                params["stato_filter"] = stato_filter

                if stato_filter.lower() == "completato":
                    base_query += """
                        AND NOT EXISTS (
                            SELECT 1 FROM Recensione r WHERE r.id_noleggio = n.id
                        )
                    """
            # Aggiunge l'ordinamento per data di inizio del noleggio
            base_query += " ORDER BY n.data_inizio DESC"
            # Esegue la query con i parametri
            noleggi = db.execute(text(base_query), params).fetchall()

            print("risultati della query:", noleggi)

            # Verifica se sono stati trovati noleggi
            if not noleggi:
                self._send_error_json(404, "Nessun noleggio trovato")
                return

            # Formatta i risultati della query in una lista di dizionari per la risposta JSON
            noleggi_list = [
               {
                 "id": noleggio.id,
                 "modello": noleggio.modello_bicicletta,
                 "id_modello": noleggio.id_modello,
                 "prezzo_orario": str(noleggio.prezzo_orario),
                 "stazione": noleggio.stazione_noleggio,
                 "id_bicicletta":noleggio.id_bicicletta,
                 "id_stazione_noleggio":noleggio.id_stazione_noleggio,
                 # Formatta le date come stringhe nel formato richiesto
                 "data_inizio": noleggio.data_inizio.strftime('%Y-%m-%d %H:%M:%S'),
                 "data_fine": noleggio.data_fine.strftime('%Y-%m-%d %H:%M:%S'),
                 "costo_totale": str(noleggio.costo_totale), # Converte Decimal in stringa
                 "stato": noleggio.stato,
                 "modifiche_effettuate":noleggio.modifiche_effettuate
               }
                for noleggio in noleggi
            ]
           

            # Invia la risposta di successo
            self.send_response(200)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.end_headers()
            # Serializza la lista di noleggi in JSON
            response_body = json.dumps(noleggi_list, ensure_ascii=False)
            self.wfile.write(response_body.encode("utf8"))

        except Exception as e:
            # Gestisce eventuali eccezioni durante l'elaborazione
            self._send_error_json(500, f"Errore del server: {str(e)}")

    def verify_jwt_token(self, token):
        """Verifica la validità del token JWT e decodifica il payload"""
        try:
            # Decodifica il token usando la chiave segreta e l'algoritmo HS256
            decoded_token = jwt.decode(token, SECRET_KEY, algorithms=["HS256"])
            # Restituisce l'ID utente dal payload
            return decoded_token.get("id")
        except jwt.ExpiredSignatureError:
            # Gestisce token scaduto
            print("⚠️ Token scaduto")
            return None
        except jwt.InvalidTokenError:
            # Gestisce token non valido
            print("⚠️ Token non valido")
            return None
    # Funzione di supporto per inviare errori in formato JSON    
    def _send_error_json(self, status_code, message):
        """Funzione di supporto per inviare errori in formato JSON"""
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        # Crea un oggetto JSON per l'errore
        error_data = json.dumps({"error": message}, ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message}")


