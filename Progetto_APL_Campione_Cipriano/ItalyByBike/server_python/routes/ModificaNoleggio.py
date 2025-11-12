import json
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from sqlalchemy import text
from database import get_db
import jwt
from config import SECRET_KEY
from datetime import datetime, timedelta
from decimal import Decimal
from scheduler import invia_email

class ModificaNoleggioHandler(BaseHTTPRequestHandler):
    # Handle PUT requests for modifying rentals
    def do_PUT(self):
        if self.path.startswith("/api/modifica_noleggio_cliente/"):
            parts = self.path.lstrip("/").split("/")
            if len(parts) == 3 and parts[1] == "modifica_noleggio_cliente":
                noleggio_id_str = parts[2]
                # Verifica che l'ID noleggio sia un numero  
                if not noleggio_id_str.isdigit():
                    self._send_error_json(400, "ID noleggio non valido")
                    return
                # Converti l'ID noleggio in intero   
                noleggio_id = int(noleggio_id_str)
                self.handle_modifica_noleggio(noleggio_id)
                return
            else:
                # Formato URL non corretto
                self._send_error_json(400, "Formato della richiesta non valido")
        else: 
            self._send_error_json(404, "Endpoint non trovato")
        
    # Gestisce la logica per modificare un noleggio
    def handle_modifica_noleggio(self, noleggio_id):
        db = None
        # Verifica il token JWT e ottieni l'ID utente
        try:
            token = self.headers.get('Authorization')
            if not token:
                self._send_error_json(401, "Token mancante")
                return
            token = token.replace("Bearer ", "")
            user_id = self.verify_jwt_token(token)
            if not user_id:
                self._send_error_json(401, "Token non valido o scaduto")
                return
            # Verifica che l'ID utente sia un numero
            content_length = int(self.headers['Content-Length'])
            if content_length == 0:
                self._send_error_json(400, "Il corpo della richiesta è vuoto")
                return
            # Leggi il corpo della richiesta  
            request_body = self.rfile.read(content_length)
            data = json.loads(request_body)
            print("📨 Dati ricevuti dal client:", data)
            # Verifica che il tipo di richiesta sia "UpdateNoleggio" 
            if data.get("Type") != "UpdateNoleggio":
               self._send_error_json(400, "Tipo di richiesta non valido")
               return
            # Verifica che i dati contengano le informazioni necessarie per l'aggiornamento
            update_data = data.get("Data", {})
            #print("📨 Dati ricevuti dal client:", update_data)
           
            # Inizializza il database
            db: Session = next(get_db())
            # Recupera il noleggio specifico dal database
            noleggio = db.execute(
                text("""
                    SELECT n.id, n.id_cliente,n.id_bicicletta,n.id_stazione_noleggio, n.stato, n.data_inizio,n.data_fine,n.costo_totale,n.modifiche_effettuate
                    FROM Noleggio n
                    WHERE n.id = :noleggio_id
                """),
                {"noleggio_id": noleggio_id}
            ).fetchone()
            # Se il noleggio non esiste, restituisci un errore 404
            if not noleggio:
                self._send_error_json(404, "Noleggio non trovato")
                return
            # Verifica che l'ID del cliente corrisponda all'ID utente del token JWT
            if noleggio.id_cliente != user_id:
                self._send_error_json(403, "Non autorizzato a modificare questo noleggio")
                return
            if noleggio.modifiche_effettuate >= 2:
               self._send_error_json(403, "Hai raggiunto il numero massimo di modifiche consentite per questo noleggio.Contatta l'admin!!.")
               return
            # Controlla lo stato del noleggio e le regole di modifica  
            current_time = datetime.now() 
            if noleggio.stato=='attivo':
                # Per un noleggio attivo, le modifiche sono consentite fino a 30 minuti prima della data_fine
                allowed_modification_time = noleggio.data_fine - timedelta(minutes=30)
                # Se la data corrente è oltre il limite di modifica, restituisci un errore
                if current_time > allowed_modification_time:
                    self._send_error_json(403, "Impossibile modificare il noleggio meno di 30 minuti prima della sua conclusione.")
                    return 
           
            elif noleggio.stato == 'programmato':
                # Per un noleggio programmato, le modifiche sono consentite fino a 30 minuti prima della data_inizio
                allowed_modification_time = noleggio.data_inizio - timedelta(minutes=30)
                # Se la data corrente è oltre il limite di modifica, restituisci un errore
                if current_time > allowed_modification_time:
                    self._send_error_json(403, "Impossibile modificare il noleggio meno di 30 minuti prima del suo inizio.")
                    return
            # Se il noleggio è attivo, verifica i campi obbligatori
            if noleggio.stato == 'attivo':
                if 'data_fine' not in update_data or 'costo_totale' not in update_data:
                    self._send_error_json(400, "Campi obbligatori 'data_fine' e 'costo_totale' mancanti")
                    return
                # Verifica che i campi 'data_fine' e 'costo_totale' siano validi
                try:
                    nuova_data_fine = datetime.strptime(update_data['data_fine'], '%Y-%m-%d %H:%M:%S')
                    if nuova_data_fine <= noleggio.data_inizio:
                        self._send_error_json(400, "La data di fine deve essere successiva alla data di inizio")
                        return
                    nuovo_costo_totale = Decimal(str(update_data['costo_totale']))
                    if nuovo_costo_totale < 0:
                        self._send_error_json(400, "Il costo totale non può essere negativo")
                        return
                except Exception:
                    self._send_error_json(400, "Dati non validi per 'data_fine' o 'costo_totale'")
                    return
                
                # verifica se ci sono sovrapposizioni con altri noleggi  
                # Controlla se esiste un altro noleggio per la stessa bicicletta nelle date selezionate
                # Se esiste, restituisci un errore 400
                overbooking = db.execute(
                    text("""
                        SELECT 1
                        FROM Noleggio
                        WHERE id_bicicletta = :id_bicicletta
                          AND id != :noleggio_id
                          AND (
                                data_inizio < :data_fine AND data_fine > :data_inizio
                              )
                    """),
                    {
                        "id_bicicletta": noleggio.id_bicicletta,
                        "noleggio_id": noleggio.id,
                        "data_inizio": noleggio.data_inizio,
                        "data_fine": nuova_data_fine
                    }
                ).fetchone()
                # Se esiste un altro noleggio per la stessa bicicletta nelle date selezionate, restituisci un errore 400
                if overbooking:
                    self._send_error_json(400, "Esiste già un altro noleggio per questa bicicletta nelle date selezionate")
                    return
                
                # Controlla se esiste un altro noleggio per lo stesso cliente nelle date selezionate
                # Se esiste, restituisci un errore 400 
                overbooking_client = db.execute(
                    text("""
                        SELECT 1
                        FROM Noleggio
                        WHERE id_cliente = :id_cliente
                        AND id != :noleggio_id
                        AND (
                                data_inizio < :data_fine AND data_fine > :data_inizio
                            )
                    """),
                    {
                        "id_cliente": noleggio.id_cliente,  # ← L’ID dell’utente che sta prenotando
                        "noleggio_id": noleggio_id,  # ← Se è una modifica, escludi la riga corrente
                        "data_inizio": noleggio.data_inizio,
                        "data_fine": nuova_data_fine
                    }
                ).fetchone()
                # Se esiste un altro noleggio per lo stesso cliente nelle date selezionate, restituisci un errore 400
                if overbooking_client:
                    self._send_error_json(400, "Hai già un altro noleggio in questo intervallo di tempo.")
                    return
                # Se tutto è valido, aggiorna il noleggio nel database
                # E incrementa il contatore delle modifiche effettuate
                db.execute(
                    text("""
                        UPDATE Noleggio
                        SET data_fine = :data_fine,
                            costo_totale = :costo_totale
                        WHERE id = :noleggio_id
                    """),
                    {
                        "data_fine": nuova_data_fine,
                        "costo_totale": nuovo_costo_totale,
                        "noleggio_id": noleggio_id
                    }
                )
                db.execute(
                    text("""
                    UPDATE Noleggio
                    SET modifiche_effettuate = modifiche_effettuate + 1
                    WHERE id = :noleggio_id
                    """),
                    {"noleggio_id": noleggio_id}
                )
                db.commit()
                self.send_response(200)
                self.send_header("Content-Type", "application/json; charset=utf-8")
                self.end_headers()
                response_body = json.dumps({"message": f"Noleggio ID {noleggio_id} modificato con successo!."}, ensure_ascii=False)
                self.wfile.write(response_body.encode("utf8"))
            # Se il noleggio è programmato, gestisci le modifiche
            elif noleggio.stato == 'programmato':
                  
                updates = {}
                # Controlla se i campi obbligatori sono presenti
                if 'data_inizio' in update_data:
                    try:
                        nuova_data_inizio = datetime.strptime(update_data['data_inizio'], '%Y-%m-%d %H:%M:%S')
                        # Verifica che la data inizio ricevuta sia diversa da quella del noleggio esistente,se è cosi, aggiorna
                        if nuova_data_inizio != noleggio.data_inizio:
                            updates['data_inizio'] = nuova_data_inizio
                        # Se la nuova data inizio è uguale a quella attuale, imposta lo stato su 'attivo'
                        if nuova_data_inizio == datetime.now(): 
                            updates["stato"] = 'attivo'
                            
                    except ValueError:
                        self._send_error_json(400, "Formato data_inizio non valido")
                        return
                # Controlla se i campi opzionali sono presenti e validi
                if 'data_fine' in update_data:
                    try:
                        nuova_data_fine = datetime.strptime(update_data['data_fine'], '%Y-%m-%d %H:%M:%S')
                        if nuova_data_fine != noleggio.data_fine:
                            # Usa la nuova_data_inizio aggiornata se presente, altrimenti quella originale
                            data_inizio_per_check = updates.get('data_inizio', noleggio.data_inizio) 
                            #verifica che la nuova data_fine sia successiva alla data_inizio
                            if nuova_data_fine <= data_inizio_per_check:
                                self._send_error_json(400, "La data di fine deve essere successiva alla data di inizio")
                                return
                            #aggiungi la nuova data_fine agli aggiornamenti
                            updates['data_fine'] = nuova_data_fine
                    except ValueError:
                        self._send_error_json(400, "Formato data_fine non valido")
                        return
                if 'costo_totale' in update_data:
                    try:
                        nuovo_costo_totale = Decimal(str(update_data['costo_totale']))
                        # Verifica che il nuovo costo totale sia diverso da quello esistente e non negativo
                        if nuovo_costo_totale != noleggio.costo_totale and nuovo_costo_totale >= 0:
                            updates['costo_totale'] = nuovo_costo_totale
                        # Se il nuovo costo totale è negativo, restituisci un errore
                        elif nuovo_costo_totale < 0:
                            self._send_error_json(400, "Il costo totale non può essere negativo")
                            return
                    except Exception:
                        self._send_error_json(400, "Valore 'costo_totale' non valido")
                        return
                if 'id_bicicletta' in update_data:
                    # Verifica che l'ID bicicletta sia un intero e diverso da quello esistente
                    nuovo_bicicletta_id = update_data['id_bicicletta']
                    # Verifica che l'ID bicicletta sia un intero
                    if not isinstance(nuovo_bicicletta_id, int):
                        self._send_error_json(400, "ID bicicletta non valido")
                        return
                    # Se l'ID bicicletta è diverso da quello esistente, aggiungilo agli aggiornamenti
                    if nuovo_bicicletta_id != noleggio.id_bicicletta:
                        updates['id_bicicletta'] = nuovo_bicicletta_id
        
                    
                if 'id_stazione_noleggio' in update_data:
                    # Verifica che l'ID stazione noleggio sia un intero e diverso da quello esistente e se è cosi lo aggiunge agli aggiornamenti
                    nuovo_stazione_id = update_data['id_stazione_noleggio']
                    if nuovo_stazione_id != noleggio.id_stazione_noleggio:
                        if isinstance(nuovo_stazione_id, int):
                            updates['id_stazione_noleggio'] = nuovo_stazione_id
                        else:
                            self._send_error_json(400, "ID stazione non valido")
                            return
                # Verifica se ci sono aggiornamenti da applicare
                if updates:
                    nuova_data_inizio_eff = updates.get('data_inizio', noleggio.data_inizio)
                    nuova_data_fine_eff = updates.get('data_fine', noleggio.data_fine)
                    id_bici_eff = updates.get('id_bicicletta', noleggio.id_bicicletta)
                    id_cliente = updates.get('id_cliente', noleggio.id_cliente)
                    
                    # ✅ Verifica sovrapposizione della bici
                    overbooking_eff = db.execute(
                        text("""
                            SELECT 1
                            FROM Noleggio
                            WHERE id_bicicletta = :id_bicicletta
                              AND id != :noleggio_id
                              AND (
                                    data_inizio < :data_fine AND data_fine > :data_inizio
                                  )
                        """),
                        {
                            "id_bicicletta": id_bici_eff,
                            "noleggio_id": noleggio_id,
                            "data_inizio": nuova_data_inizio_eff,
                            "data_fine": nuova_data_fine_eff
                        }
                    ).fetchone()
                    if overbooking_eff:
                        self._send_error_json(400, "Esiste già un altro noleggio per questa bicicletta nelle date selezionate")
                        return
                    
                    # ✅ Verifica sovrapposizione per il cliente
                    overbooking_client_eff = db.execute(
                        text("""
                            SELECT 1
                            FROM Noleggio
                            WHERE id_cliente = :id_cliente
                            AND id != :noleggio_id
                            AND (
                                    data_inizio < :data_fine AND data_fine > :data_inizio
                                )
                        """),
                        {
                            "id_cliente": id_cliente,
                            "noleggio_id": noleggio_id,
                            "data_inizio": nuova_data_inizio_eff,
                            "data_fine": nuova_data_fine_eff
                        }
                    ).fetchone()
                    # Se esiste un altro noleggio per lo stesso cliente nelle date selezionate, restituisci un errore 400
                    if overbooking_client_eff:
                        self._send_error_json(400, "Hai già un altro noleggio in questo intervallo di tempo.")
                        return
                    # Se tutto è valido, aggiorna il noleggio nel database
                    # Crea la query di aggiornamento dinamica
                    # Usa i campi aggiornati per costruire la query
                    set_clause = ", ".join([f"{key} = :{key}" for key in updates.keys()])
                    sql = f"""
                    UPDATE Noleggio
                    SET {set_clause}
                    WHERE id = :noleggio_id
                    """
                    # Aggiungi l'ID del noleggio agli aggiornamenti
                    updates["noleggio_id"] = noleggio_id
                    db.execute(text(sql), updates)
                   # Incrementa il contatore delle modifiche effettuate 
                    db.execute(
                        text("""
                        UPDATE Noleggio
                        SET modifiche_effettuate = modifiche_effettuate + 1
                        WHERE id = :noleggio_id
                        """),
                        {"noleggio_id": noleggio_id}
                    )

                    # 🔁 Gestione cambio stato biciclette (solo se è cambiata la bici)
                    vecchia_bici_id = noleggio.id_bicicletta
                    nuova_bici_id = updates.get('id_bicicletta') # Recupera l'ID della bici *nuova* se è stata modificata

                    if nuova_bici_id is not None and nuova_bici_id != vecchia_bici_id:
                        print(f"DEBUG: Nuova Bici ID selezionata: {nuova_bici_id}")
                        #  Ripristina lo stato della vecchia bici se non ha altri noleggi futuri 
                        # Controlla se ci sono noleggi attivi per la vecchia bici
                        # Se non ci sono noleggi attivi, imposta lo stato su 'disponibile'
                        # Se ci sono noleggi attivi, non fare nulla
                        
                        try:
                            noleggi_attivi_vecchia = db.execute(
                                text("""
                                SELECT COUNT(*) FROM Noleggio
                                WHERE id_bicicletta = :id_bici
                                AND id != :id_noleggio
                                AND data_fine > NOW()
                                """),
                                {"id_bici": vecchia_bici_id, "id_noleggio": noleggio_id}
                            ).scalar()
                            if noleggi_attivi_vecchia is None:
                                noleggi_attivi_vecchia = 0 # Assicurati che sia sempre un numero intero
                            print(f"DEBUG: Conteggio noleggi attivi vecchia bici ({vecchia_bici_id}): {noleggi_attivi_vecchia}")

                        except Exception as e:
                            print(f"⚠️ ERRORE CRITICO DEBUG: La query per noleggi_attivi_vecchia è fallita: {e}")
                            noleggi_attivi_vecchia = 0 # In caso di errore, assumi 0 per prevenire NameError
                       
                        if noleggi_attivi_vecchia == 0:
                            db.execute(
                                text("UPDATE Bicicletta SET stato = 'disponibile' WHERE id = :id"),
                                {"id": vecchia_bici_id}
                            ) 

                        #  Aggiorna lo stato della nuova bici se è disponibile 
                        stato_nuova = db.execute(
                            text("SELECT stato FROM Bicicletta WHERE id = :id"),
                            {"id": nuova_bici_id}
                        ).scalar()
                        # Se la nuova bici è disponibile, imposta lo stato su 'noleggiata' o 'prenotata' a seconda dello stato del noleggio
                        if stato_nuova == 'disponibile':
                            nuovo_stato = 'noleggiata' if updates.get("stato") == 'attivo' else 'prenotata'
                            db.execute(
                                text("UPDATE Bicicletta SET stato = :stato WHERE id = :id"),
                                {"stato": nuovo_stato, "id": nuova_bici_id}
                            )

                    
                            db.commit()
                    # Invia una notifica via email al cliente
                    email_row = db.execute(
                    text("SELECT email,nome FROM Cliente WHERE id = :id_cliente"),
                    {"id_cliente": noleggio.id_cliente}
                    ).fetchone()

                    if email_row:
                       email = email_row.email
                       nome  =email_row.nome
                       
                       messaggio = (
                       f"Ciao{nome}! Il tuo noleggio con ID {noleggio_id} è stato modificato con successo.Controlla i dettagli aggiornati nell'applicazione.\n\n"
                       "Il team di Italy by Bike!"
     )
                       invia_email(db, noleggio.id_cliente, email, "Modifica noleggio", messaggio)
                    else:
                       print(f"⚠️ Email non trovata per il cliente con ID {noleggio.id_cliente}")
                    # Invia la risposta di successo al client              
                    self.send_response(200)
                    self.send_header("Content-Type", "application/json; charset=utf-8")
                    self.end_headers()
                    response_body = json.dumps({"message": f"Noleggio con Id {noleggio_id} modificato con successo!."}, ensure_ascii=False)
                    self.wfile.write(response_body.encode("utf8"))
                    print(f"✅ Noleggio con ID {noleggio_id} modificato con successo!")
                else:
                    # Nessun campo è stato modificato
                    self._send_error_json(400, "Modifica del noleggio non avvenuta o nessun campo valido fornito per la modifica.")


        except Exception as e:
            if db:
                db.rollback()
            self._send_error_json(500, f"Errore del server durante la modifica: {str(e)}")

        finally:
            if db:
                db.close()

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
    # Invia un messaggio di errore in formato JSON
    def _send_error_json(self, status_code, message):
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json;charset=utf-8")
        self.end_headers()
        error_data = json.dumps({"error": message}, ensure_ascii=False)
        self.wfile.write(error_data.encode("utf8"))
        print(f"⚠️ Errore {status_code}: {message}")



