import json
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from sqlalchemy import text
from urllib.parse import urlparse, parse_qs
import jwt

from database import get_db
from config import SECRET_KEY

class AvvisiHandler(BaseHTTPRequestHandler):

    def do_GET(self):
        if self.path.startswith("/api/get_avvisi/"):
            self.handle_get_avvisi()
        else:
            self._send_error_json(404, "Endpoint non trovato")

    def do_PATCH(self):
        if self.path.startswith("/api/get_avvisi/"):
           self.handle_patch_avvisi()
        else:
            self._send_error_json(404, "Endpoint non trovato")

    def handle_get_avvisi(self):
        try:
            print(f"📥 Path richiesta: {self.path}")
            token = self.headers.get('Authorization')
            if not token or not token.startswith("Bearer "):
                self._send_error_json(401, "Token mancante o non valido")
                return

            token = token.replace("Bearer ", "")
            client_id_jwt = self.verify_jwt_token(token)
            if not client_id_jwt:
                self._send_error_json(401, "Token non valido o scaduto")
                return

            url_parts = urlparse(self.path)
            path_parts = url_parts.path.strip("/").split("/")
            if len(path_parts) < 3:
                self._send_error_json(400, "Formato URL non valido")
                return
            try:
             client_id_str = path_parts[2].split("?")[0]
             client_id = int(client_id_str)
            except ValueError:
               self._send_error_json(400, "ID cliente non valido")
               return
        
            if client_id != client_id_jwt:
                self._send_error_json(403, "Accesso negato a questi avvisi")
                return
            #prendi i parametri dell'endopint e applica il filtro
            query_params = parse_qs(url_parts.query)
            filtro_letto = query_params.get("letto", [None])[0]  # "1", "0" o None
            filtro_cancellato = query_params.get("cancellato", [None])[0]  # "1", "0" o None

            db: Session = next(get_db())

            query = """
                SELECT id, id_cliente, titolo, messaggio, inviato_da, stato_lettura, data_invio,cancellato
                FROM Avviso
                WHERE id_cliente = :client_id 
            """

            if filtro_letto == "1":
               query += " AND stato_lettura = 'letto'"
            elif filtro_letto == "0":
               query += " AND stato_lettura = 'non_letto'"
            if filtro_cancellato == "1":
               query += " AND cancellato = true"
            elif filtro_cancellato == "0":
               query += " AND cancellato = false"
            query += " ORDER BY data_invio DESC"
            # esegue la query con i parametri e il filtro
            result = db.execute(text(query), {"client_id": client_id}).fetchall()

            avvisi = [
                {
                    "Id": row.id,
                    "Id_Cliente": row.id_cliente,
                    "Titolo": row.titolo,
                    "Messaggio": row.messaggio,
                    "Inviato_da":row.inviato_da,
                    "Letto": row.stato_lettura == "letto",
                    "Data_Invio": row.data_invio.isoformat(),
                    "Cancellato": row.cancellato
                }
                for row in result
            ]
          

            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            self.wfile.write(json.dumps(avvisi).encode("utf-8"))

        except Exception as e:
            self._send_error_json(500, f"Errore nel recupero degli avvisi: {str(e)}")

    def handle_patch_avvisi(self):
        try:
            # Controllo token
            token = self.headers.get('Authorization')
            if not token or not token.startswith("Bearer "):
                self._send_error_json(401, "Token mancante o non valido")
                return

            token = token.replace("Bearer ", "")
            client_id_jwt = self.verify_jwt_token(token)
            if not client_id_jwt:
                self._send_error_json(401, "Token non valido o scaduto")
                return

            # Estraggo l'id avviso 
            url_parts = urlparse(self.path)
            path_parts = url_parts.path.strip("/").split("/")
            if len(path_parts) < 3:
                self._send_error_json(400, "Formato URL non valido. Serve l'ID dell'avviso da aggiornare.")
                return

            avviso_id = int(path_parts[2])

            # Leggo il body della PATCH
            content_length = int(self.headers.get('Content-Length', 0))
            body_bytes = self.rfile.read(content_length)
            body_str = body_bytes.decode('utf-8')

            try:
                data = json.loads(body_str)
            except json.JSONDecodeError:
                self._send_error_json(400, "Corpo della richiesta non valido o JSON malformato")
                return

            # Controllo che almeno un campo da aggiornare sia presente
            allowed_fields = ['letto', 'cancellato']
            if not any(field in data for field in allowed_fields):
                self._send_error_json(400, "Nessun campo valido da aggiornare")
                return

            db: Session = next(get_db())
            try:
                # Verifico che l'avviso appartenga al client
                check_query = db.execute(text("""
                    SELECT id FROM Avviso 
                    WHERE id = :avviso_id AND id_cliente = :client_id
                """), {"avviso_id": avviso_id, "client_id": client_id_jwt}).fetchone()

                if not check_query:
                    self._send_error_json(404, "Nessun avviso trovato per il cliente")
                    return

                # Preparo i campi da aggiornare
                update_fields = []
                params = {"avviso_id": avviso_id}

                if 'letto' in data:
                    # aggiorna il campo stato lettura 
                    stato_lettura_val = 'letto' if data['letto'] in [1, True, "1", "true", "True"] else 'non_letto'
                    update_fields.append("stato_lettura = :stato_lettura")
                    params["stato_lettura"] = stato_lettura_val

                if 'cancellato' in data:
                    cancellato_val = bool(data['cancellato'])
                    update_fields.append("cancellato = :cancellato")
                    params["cancellato"] = cancellato_val

                if not update_fields:
                    self._send_error_json(400, "Nessun campo valido da aggiornare")
                    return
                # esegue la query per aggiornare i campi dell'avviso 
                update_query = text(f"UPDATE Avviso SET {', '.join(update_fields)} WHERE id = :avviso_id")
                db.execute(update_query, params)
                db.commit()

                self.send_response(200)
                self.send_header("Content-Type", "application/json")
                self.end_headers()
                self.wfile.write(json.dumps({"message": "Avviso aggiornato con successo"}).encode("utf-8"))
            finally:
                db.close()

        except Exception as e:
                self._send_error_json(500, f"Errore durante l'aggiornamento dell'avviso: {str(e)}")


    def verify_jwt_token(self, token):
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
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        self.wfile.write(json.dumps({"error": message}, ensure_ascii=False).encode("utf-8"))
        print(f"⚠️ Errore {status_code}: {message}")

