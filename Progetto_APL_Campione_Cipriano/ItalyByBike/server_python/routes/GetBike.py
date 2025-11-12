import json
from decimal import Decimal 
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from sqlalchemy import text
from urllib.parse import urlparse, parse_qs
from datetime import datetime
from database import get_db
import jwt
from config import SECRET_KEY
# Handler per la richiesta GET delle biciclette disponibili in una stazione specifica
class GetBikeHandler(BaseHTTPRequestHandler):
    # Gestisce le richieste GET per ottenere biciclette disponibili in una stazione
    def do_GET(self):
        if self.path.startswith("/api/get_biciclette/"):
            parsed_url = urlparse(self.path)
            parts = parsed_url.path.lstrip("/").split("/")
            # Verifica che la richiesta sia nel formato corretto
            if len(parts) == 3 and parts[1] == "get_biciclette":
                stazione_id = parts[2]
                # Controlla che l'ID della stazione sia un numero valido
                if not stazione_id.isdigit():
                    self._send_error_json(400, "ID stazione non valido")
                    return

                # Estrai le date dalla query string
                query_params = parse_qs(parsed_url.query)
                data_inizio = query_params.get("data_inizio", [None])[0]
                data_fine = query_params.get("data_fine", [None])[0]
                # Controlla che le date siano fornite e nel formato corretto
                if not all([data_inizio, data_fine]):
                    self._send_error_json(400, "Specificare data_inizio e data_fine nel formato query string")
                    return
               
                try:
                    data_inizio = datetime.strptime(data_inizio, "%Y-%m-%d %H:%M:%S")
                    data_fine = datetime.strptime(data_fine, "%Y-%m-%d %H:%M:%S")
                except ValueError:
                    self._send_error_json(400, "Formato data non valido. Usa 'YYYY-MM-DD HH:MM:SS'")
                    return
                # Gestisce la richiesta per ottenere le biciclette disponibili in base alla stazione e al periodo
                self.handle_get_biciclette_by_stazione(int(stazione_id), data_inizio, data_fine)
            else:
                self._send_error_json(400, "Formato della richiesta non valido")
        else:
            self._send_error_json(404, "Endpoint non trovato")
    # Funzione per gestire la logica di recupero delle biciclette disponibili
    def handle_get_biciclette_by_stazione(self, stazione_id, data_inizio, data_fine):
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

            db: Session = next(get_db())
            # Esegue la query per ottenere le biciclette disponibili nella stazione specificata ritornando anche il modello, il prezzo orario e il totale delle biciclette
            # La query utilizza GROUP_CONCAT per ottenere gli ID delle biciclette disponibili in un'unica stringa
            # La query considera le biciclette disponibili in base ai noleggi attivi e alle manutenzioni in corso
            # La query raggruppa i risultati per modello di bicicletta e restituisce il totale delle biciclette disponibili e anche gli ID delle biciclette disponibili
            result = db.execute(
                text("""
   SELECT 
    M.id AS id_modello,
    M.nome AS modello,
    CAST(M.prezzo_orario AS FLOAT) AS prezzo_orario,
    COUNT(*) AS totale_bici,
    SUM(CASE 
        WHEN NOT EXISTS ( -- Controlla sovrapposizioni con noleggi attivi/programmati
            SELECT 1
            FROM Noleggio N
            WHERE N.id_bicicletta = B.id
            AND N.stato IN ('attivo', 'programmato')
            AND (N.data_inizio < :data_fine AND N.data_fine > :data_inizio)
        )
        AND NOT EXISTS ( -- Controlla sovrapposizioni con Manutenzioni in_corso
            SELECT 1
            FROM Manutenzione M_table -- Ho rinominato l'alias per evitare conflitti con ModelloBicicletta (M)
            WHERE M_table.id_bicicletta = B.id
            AND M_table.stato = 'in_corso' -- Considera solo le manutenzioni attualmente in corso
            AND (
                M_table.data_inizio < :data_fine -- La manutenzione inizia prima della fine del periodo richiesto
                AND (M_table.data_fine IS NULL OR M_table.data_fine > :data_inizio) -- E la manutenzione finisce DOPO l'inizio del periodo richiesto (o è senza fine)
            )
        )
        THEN 1 ELSE 0
    END) AS disponibilita,

    GROUP_CONCAT(CASE 
        WHEN NOT EXISTS ( -- Controlla sovrapposizioni con noleggi attivi/programmati
            SELECT 1
            FROM Noleggio N
            WHERE N.id_bicicletta = B.id
            AND N.stato IN ('attivo', 'programmato')
            AND (N.data_inizio < :data_fine AND N.data_fine > :data_inizio)
        )
        AND NOT EXISTS ( -- Controlla sovrapposizioni con Manutenzioni in_corso
            SELECT 1
            FROM Manutenzione M_table
            WHERE M_table.id_bicicletta = B.id
            AND M_table.stato = 'in_corso'
            AND (
                M_table.data_inizio < :data_fine 
                AND (M_table.data_fine IS NULL OR M_table.data_fine > :data_inizio)
            )
        )
        THEN B.id ELSE NULL
    END ORDER BY B.id ASC) AS available_ids_str

FROM Bicicletta B
JOIN ModelloBicicletta M ON B.id_modello = M.id
WHERE B.id_stazione = :stazione_id
GROUP BY M.id, M.nome, M.prezzo_orario;
    """),
                {
                    "stazione_id": stazione_id,
                    "data_inizio": data_inizio.strftime("%Y-%m-%d %H:%M:%S"),
                    "data_fine": data_fine.strftime("%Y-%m-%d %H:%M:%S")
                }
            ).fetchall()
        
            if not result:
                self._send_error_json(404, "Nessuna bicicletta trovata per questa stazione")
                return
         
            biciclette = []
            for row in result:
                id_modello = row[0]
                modello_nome = row[1]
                prezzo_orario = row[2]
                totale_bici = row[3]
                disponibilita = int(row[4])
                available_ids_str = row[5]
                stato = "disponibile" if disponibilita > 0 else "non disponibile"
                # Converte la stringa degli ID disponibili in una lista di interi
                # Se non ci sono biciclette disponibili, la lista sarà vuota
                available_ids_list = []
                if disponibilita > 0 and available_ids_str:
                    try:
                        available_ids_list = [int(id_str) for id_str in available_ids_str.split(',') if id_str]
                    except ValueError:
                        print(f"Errore conversione ID per modello {id_modello}: '{available_ids_str}'")
                # Aggiunge le informazioni della bicicletta al dizionario
                biciclette.append({
                    "id_modello": id_modello,
                    "modello": modello_nome,
                    "prezzo_orario": prezzo_orario,
                    "totale_bici": totale_bici,
                    "stato": stato,
                    "disponibilita": disponibilita,
                    "available_ids": available_ids_list
                })
            # Invia la risposta al client
            self.send_response(200)
            self.send_header("Content-Type", "application/json; charset=utf-8")
            self.end_headers()
            response_body = json.dumps(biciclette, ensure_ascii=False)
            self.wfile.write(response_body.encode("utf8"))

        except Exception as e:
            self._send_error_json(500, f"Errore nel recupero delle biciclette: {str(e)}")
    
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
    # Funzione di supporto per inviare errori in formato JSON
    def _send_error_json(self, status_code, message):
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.end_headers()
        error_data = json.dumps({"error": message}, ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message}")

        





