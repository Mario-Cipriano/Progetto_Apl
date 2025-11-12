import json
from http.server import BaseHTTPRequestHandler
from sqlalchemy.orm import Session
from database import get_db
from sqlalchemy import text
from datetime import datetime
from scheduler import invia_email


class NoleggioHandlerAdmin(BaseHTTPRequestHandler):
    # Gestione delle richieste HTTP per l'admin dei noleggi
    def do_GET(self):
        print(f"🔵 Richiesta ricevuta su: {self.path}")  # Debug URL
        if self.path==("/api/admin/visualizza_noleggi"):
           self.visualizza_noleggi_attivi()
        elif self.path.startswith("/api/admin/visualizza_noleggio/"):
           self.visualizza_noleggio()
        elif self.path==("/api/admin/statistiche_noleggio"):
            self.visualizza_statistiche_noleggio()
        else:
            self._send_error(404, "Endpoint non trovato")
    # Gestione delle richieste PUT per modificare i noleggi
    def do_PUT(self):
        print(f"🔵 PUT ricevuto su: {self.path}")  # Debug URL
        if self.path == "/api/admin/modifica_noleggio":
            self.modifica_noleggio()
        else:
            self._send_error(404, "Endpoint non trovato")
        
    # Funzioni per gestire le operazioni sui noleggi
    def visualizza_noleggi_attivi(self): #funzione per visualizzare TUTTI i noleggi attivi
        db: Session = next(get_db())
        # Esegui la query per ottenere i noleggi attivi
        try:
            noleggi = db.execute(
                text("""
                    SELECT id, id_cliente, id_bicicletta, id_stazione_noleggio,
                        data_inizio, data_fine, costo_totale, stato,modifiche_effettuate
                    FROM Noleggio
                    WHERE stato IN ('attivo', 'programmato')
                    ORDER BY data_inizio DESC
                """)
            ).fetchall()

            print(f"📊 RISULTATO QUERY: {noleggi}")

            if not noleggi:
                self._send_error(404, "Nessun noleggio attivo trovato")
                return
            
            
            # Prepara i dati per la risposta JSON
            # Converti i risultati in un formato JSON leggibile
            # Utilizza il metodo strftime per formattare le date
            # Utilizza float per i costi totali
            response_data = [{
                "id": n[0],
                "id_cliente": n[1],
                "id_bicicletta": n[2],
                "id_stazione_noleggio": n[3],
                "data_inizio": n[4].strftime("%Y-%m-%d %H:%M:%S") if n[4] else None,
                "data_fine": n[5].strftime("%Y-%m-%d %H:%M:%S") if n[5] else None,
                "costo_totale": float(n[6]) if n[6] is not None else 0.0,
                "stato": n[7],
                "modifiche_effettuate":n[8]
            } for n in noleggi]

            print(f"📤 JSON RISPOSTA: {json.dumps({'message': response_data}, indent=2)}")

        except Exception as e:
            import traceback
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
        self.wfile.write(json.dumps({"type": "visualizza_noleggi","message": response_data}).encode())

    # Funzione per aggiornare lo stato della bicicletta in base ai noleggi attivi
    # Controlla se ci sono noleggi attivi o programmati per la bicicletta specificata
    # Se non ci sono noleggi attivi, imposta lo stato su "disponibile"
    # Se ci sono noleggi attivi, imposta lo stato su "noleggiata"
    # Se ci sono noleggi programmati futuri, imposta lo stato su "prenotata"
   
    def aggiorna_stato_bicicletta(self,db: Session, id_bici: int):
        now = datetime.now()
        result = db.execute(text("""
        SELECT stato, data_inizio
        FROM Noleggio
        WHERE id_bicicletta = :id_bici AND stato IN ('attivo', 'programmato')
         """), {"id_bici": id_bici})
        usi = result.fetchall()
        if not usi:
           nuovo_stato = "disponibile"
        else:
           nuovo_stato = "disponibile"  # fallback
           for stato, data_inizio in usi:
                if stato == "attivo":
                    nuovo_stato = "noleggiata"
                    break
                elif stato == "programmato" and datetime.strptime(data_inizio, "%Y-%m-%d %H:%M:%S") > now:
                    nuovo_stato = "prenotata"
       # Esegui l'update dello stato della bicicletta
        db.execute(
        text("UPDATE Bicicletta SET stato = :stato WHERE id = :id_bici"),
        {"stato": nuovo_stato, "id_bici": id_bici}
        )
        db.commit()
    # Funzione per modificare un noleggio
    # Controlla se l'ID del noleggio è presente nel payload
    def modifica_noleggio(self):
        content_length = int(self.headers.get('Content-Length', 0))
        post_data = self.rfile.read(content_length)
        data = json.loads(post_data)

        print(f"📥 Dati modifica ricevuti: {data}")

        payload = data.get("Data", {})
        id_noleggio = payload.get("id")

        if not id_noleggio:
            self._send_error(400, "ID noleggio mancante.")
            return
        # Controlla se l'ID è un intero
        # Se non lo è, invia un errore
        try:
            # Validazione delle date
            if "data_inizio" in payload:
                datetime.strptime(payload["data_inizio"], "%Y-%m-%d %H:%M:%S")
            if "data_fine" in payload:
                nuova_data_fine = datetime.strptime(payload["data_fine"], "%Y-%m-%d %H:%M:%S")
                if nuova_data_fine < datetime.now():
                    self._send_error(400, "La data di fine non può essere nel passato.")
                    return
        except ValueError:
            self._send_error(400, "Formato data non valido. Usa 'YYYY-MM-DD HH:MM:SS'.")
            return

        db: Session = next(get_db())
        try:
            # Recupera il noleggio esistente
            result = db.execute(text("SELECT * FROM Noleggio WHERE id = :id"), {"id": id_noleggio})
            existing_row = result.fetchone()
            # Se il noleggio non esiste, invia un errore
            if not existing_row:
                self._send_error(404, "Noleggio non trovato.")
                return
            # Estrai i dati esistenti
            id_cliente = existing_row[1]  
            id_bicicletta_corrente = existing_row[2]  # colonna 1 = id_bicicletta
            data_inizio_corrente = existing_row[3]
            data_fine_corrente = existing_row[4]

               # Se payload non ha date, prendi quelle correnti per i controlli
            data_inizio_nuova = payload.get("data_inizio", data_inizio_corrente)
            data_fine_nuova = payload.get("data_fine", data_fine_corrente)
            

             #  Controllo overlap noleggi cliente (escluso l'attuale noleggio)
            overlap_query = text("""
                SELECT COUNT(*) FROM Noleggio
                WHERE id_cliente = :id_cliente
                AND id != :id_noleggio
                AND stato IN ('attivo', 'programmato')
                AND (
                    (data_inizio < :data_fine AND data_fine > :data_inizio)
                )
            """)
            # Esegui la query per verificare se ci sono sovrapposizioni
            overlap_result = db.execute(overlap_query, {
                "id_cliente": id_cliente,
                "id_noleggio": id_noleggio,
                "data_inizio": data_inizio_nuova,
                "data_fine": data_fine_nuova
            }).scalar()

            if overlap_result > 0:
                self._send_error(400, "Overlap con un altro noleggio attivo o programmato per questo cliente.")
                return
            
             #  Controllo disponibilità bici 
            id_bicicletta_nuova = int(payload.get("id_bicicletta", id_bicicletta_corrente))
            # Se la bicicletta è cambiata o le date sono cambiate, controlla la disponibilità
            if (id_bicicletta_nuova != id_bicicletta_corrente) or (data_inizio_nuova != data_inizio_corrente) or (data_fine_nuova != data_fine_corrente):
                # Controlla se la nuova bicicletta è disponibile nel periodo selezionato
                # Escludi l'attuale noleggio per evitare conflitti
                # Usa una query per contare i noleggi attivi o programmati che sovrappongono con le nuove date
                # Se il conteggio è maggiore di 0, la bicicletta non è disponibile
                bici_disponibile_query = text("""
                    SELECT COUNT(*) FROM Noleggio
                    WHERE id_bicicletta = :id_bici
                    AND id != :id_noleggio
                    AND stato IN ('attivo', 'programmato')
                    AND (
                        (data_inizio < :data_fine AND data_fine > :data_inizio)
                    )
                """)
                
                bici_occupata = db.execute(bici_disponibile_query, {
                    "id_bici": id_bicicletta_nuova,
                    "id_noleggio": id_noleggio,
                    "data_inizio": data_inizio_nuova,
                    "data_fine": data_fine_nuova
                }).scalar()
                # Se la bicicletta è occupata, invia un errore
                if bici_occupata > 0:
                    self._send_error(400, "La bicicletta scelta non è disponibile nel periodo selezionato.")
                    return
            # Se siamo qui, significa che possiamo procedere con l'update
            # Prepara i campi da aggiornare
            # Controlla quali campi sono stati modificati e prepara i parametri per l'update
            # Usa un dizionario per raccogliere i campi da aggiornare
            # Se un campo non è presente nel payload, usa il valore corrente
            # Se un campo è stato modificato, aggiungilo alla lista degli aggiornamenti
            fields_to_check = ["id_bicicletta", "id_stazione_noleggio", "data_inizio", "data_fine", "stato", "costo_totale", "modifiche_effettuate"]
            update_fields = []
            update_params = {"id": id_noleggio}
            nuova_bicicletta = None

            for i, field in enumerate(fields_to_check):
                if field in payload:
                    new_value = payload[field]
                    current_value = existing_row[i + 1]
                    if str(new_value) != str(current_value):
                        update_fields.append(f"{field} = :{field}")
                        update_params[field] = new_value
                        if field == "id_bicicletta":
                           nuova_bicicletta = int(new_value)

            if not update_fields:
                self._send_error(400, "Nessuna modifica rilevata.")
                return

            # Esegui l'update del noleggio
            update_query = f"UPDATE Noleggio SET {', '.join(update_fields)} WHERE id = :id"
            db.execute(text(update_query), update_params)

            # Se è cambiata la bici
            if nuova_bicicletta and nuova_bicicletta != id_bicicletta_corrente:
                # 🔄 Aggiorna stato della vecchia bici in base agli altri noleggi
               self.aggiorna_stato_bicicletta(db, id_bicicletta_corrente)

                # 🔄 Imposta stato corretto per la nuova bici
               nuovo_stato_noleggio = payload.get("stato", existing_row[5])
               nuova_data_inizio_str = payload.get("data_inizio", existing_row[3])
               nuova_data_inizio = datetime.strptime(nuova_data_inizio_str, "%Y-%m-%d %H:%M:%S")
                # Se il noleggio è programmato e la data di inizio è futura, imposta la bici come prenotata
               if nuovo_stato_noleggio == "programmato" and nuova_data_inizio > datetime.now():
                    stato_nuova_bici = "prenotata"
               else:
                    stato_nuova_bici = "noleggiata"

               db.execute(
                    text("UPDATE Bicicletta SET stato = :stato WHERE id = :id_bici"),
                    {"stato": stato_nuova_bici, "id_bici": nuova_bicicletta}
                )


            db.commit()
            # Invia una notifica via email al cliente
            result = db.execute(
            text("SELECT email,nome FROM Cliente WHERE id = :id_cliente"),
            {"id_cliente": id_cliente}
            ).fetchone()

            if result:
                email_cliente = result.email
                nome_cliente =result.nome

                messaggio = (
                    f"Ciao {nome_cliente}! Il tuo noleggio per la bicicletta con ID {id_bicicletta_nuova} "
                    "è stato modificato con successo dal nostro admin.Per i dettagli aggiornati controlla nella tua app'.\n\n"
                    "Il team di Italy by Bike!"
                ) 
                
                # Invia mail e registra avviso
                invia_email(db, id_cliente, email_cliente, "Modifica noleggio effettuata", messaggio)
            else:
                print(f"⚠️ Email cliente con id {id_cliente} non trovata, impossibile inviare conferma.")
            # Invia la risposta di successo al client
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            self.wfile.write(json.dumps({
                "type": "modifica_noleggio",
                "message": "Modifica effettuata con successo"
            }).encode())

        except Exception as e:
            import traceback
            print(traceback.format_exc())
            self._send_error(500, f"Errore durante modifica: {str(e)}")
        finally:
            db.close()
    # Funzione per visualizzare un singolo noleggio
    def visualizza_noleggio(self): #funzione per filtrare un singolo noleggio per id
     # Parsing dell'URL, es: /admin/visualizza_noleggio/10
     parts = self.path.lstrip("/").split("/")
     if len(parts) == 4 and parts[2] == "visualizza_noleggio":
         try:
             id_noleggio = int(parts[3])
         except ValueError:
             self._send_error(400, "ID noleggio non valido")
             return
     else:
         self._send_error(400, "Formato URL errato. Usa /api/admin/visualizza_noleggio/{id}")
         return

     db: Session = next(get_db())

     try:
         noleggio = db.execute(
             text("""
                 SELECT id, id_cliente, id_bicicletta, id_stazione_noleggio,
                     data_inizio, data_fine, costo_totale, stato, modifiche_effettuate
                 FROM Noleggio
                 WHERE id = :id_noleggio AND stato IN ('attivo', 'programmato')
             """),
             {"id_noleggio": id_noleggio}
         ).fetchone()


         print(f"📊 RISULTATO QUERY: {noleggio}")

         if not noleggio:
             self._send_error(404, f"Noleggio con ID {id_noleggio} non attivo o programmato")
             return
         
        # Se il noleggio esiste, estrai i dati
         id_cliente = noleggio[1]
         id_bicicletta = noleggio[2]

          # Recupera l'età del cliente e noleggi completati + noleggi attivi/programmati/annullati
         dati_cliente = db.execute(
             text("""
                 SELECT
                     età AS eta_cliente,
                     numeroNoleggiCompletati AS noleggi_completati,
                     (
                         SELECT COUNT(*)
                         FROM Noleggio n
                         WHERE n.id_cliente = c.id
                         AND n.stato IN ('attivo', 'programmato', 'annullato')
                     ) AS noleggi_attivi_programmati_annullati
                 FROM Cliente c
                 WHERE c.id = :id_cliente
             """),
             {"id_cliente": id_cliente}
         ).fetchone()

         if dati_cliente is None:
             self._send_error(404, "Cliente non trovato")
             return

         # Ora sono campi nominati
         eta_cliente = dati_cliente[0]
         noleggi_completati = dati_cliente[1]
         noleggi_attivi_programmati_annullati = dati_cliente[2]

         # Recupera il prezzo orario della bicicletta
         prezzo_orario = db.execute(
             text("""
                 SELECT prezzo_orario 
                 FROM ModelloBicicletta mb JOIN Bicicletta b ON b.id_modello= mb.id
                 WHERE b.id = :id_bicicletta
             """),
             {"id_bicicletta": id_bicicletta}
         ).scalar()
        # Prepara la risposta JSON
         # Usa float per i costi totali e prezzo orario
         # Usa strftime per formattare le date
         # Usa un dizionario per strutturare i dati
         # Includi tutti i campi richiesti nella risposta
         # Includi i campi aggiuntivi come età cliente, noleggi completati, noleggi attivi/programmati/annullati e prezzo orario
         response_data = {
             "noleggio": {
                 "id": noleggio[0],
                 "id_cliente": id_cliente,
                 "id_bicicletta": id_bicicletta,
                 "id_stazione_noleggio": noleggio[3],
                 "data_inizio": noleggio[4].strftime("%Y-%m-%d %H:%M:%S") if noleggio[4] else None,
                 "data_fine": noleggio[5].strftime("%Y-%m-%d %H:%M:%S") if noleggio[5] else None,
                 "costo_totale": float(noleggio[6]) if noleggio[6] is not None else 0.0,
                 "stato": noleggio[7],
                 "modifiche_effettuate": noleggio[8]
             },
             "eta_cliente": eta_cliente,
             "noleggi_completati": noleggi_completati,
             "noleggi_attivi_programmati_annullati": noleggi_attivi_programmati_annullati,
             "prezzo_orario": float(prezzo_orario) if prezzo_orario is not None else None
         }

         print(f"📤 JSON RISPOSTA: {json.dumps({'type': 'visualizza_noleggio', 'message': response_data}, indent=2)}")
     except Exception as e:
         import traceback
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
     self.wfile.write(json.dumps({"type": "visualizza_noleggio", "message": response_data}).encode())
    # Funzione visualizza statistiche
    def visualizza_statistiche_noleggio(self):
        db: Session = next(get_db())

        try:
            noleggi = db.execute(
                text("""
                    SELECT id, id_cliente, id_bicicletta, id_stazione_noleggio,
                        data_inizio, data_fine, costo_totale, stato,modifiche_effettuate
                    FROM Noleggio
                    ORDER BY data_inizio DESC
                """)
            ).fetchall()

            print(f"📊 RISULTATO QUERY (statistiche noleggi): {noleggi}")

            if not noleggi:
                self._send_error(404, "Nessun noleggio trovato")
                return
            # formatta i dati e li invia al client
            response_data = [{
                "id": n[0],
                "id_cliente": n[1],
                "id_bicicletta": n[2],
                "id_stazione_noleggio": n[3],
                "data_inizio": n[4].strftime("%Y-%m-%d %H:%M:%S") if n[4] else None,
                "data_fine": n[5].strftime("%Y-%m-%d %H:%M:%S") if n[5] else None,
                "costo_totale": float(n[6]) if n[6] is not None else 0.0,
                "stato": n[7],
                "modifiche_effettuate":n[8]
            } for n in noleggi]

            print(f"📤 JSON RISPOSTA (statistiche noleggi): {json.dumps({'message': response_data}, indent=2)}")
            #risposta
            self.send_response(200)
            self.send_header("Content-Type", "application/json")
            self.end_headers()
            self.wfile.write(json.dumps({
                "type": "statistiche_noleggio",
                "message": response_data
            }).encode())

        except Exception as e:
            import traceback
            print(traceback.format_exc())
            self._send_error(500, f"Errore durante il recupero dei noleggi: {str(e)}")

        finally:
            db.close()
     # Invia un messaggio di errore in formato JSON
    def _send_error(self, status_code, message):
        """Funzione di supporto per inviare errori in JSON"""
        print(f"🔴 Errore {status_code}: {message}")
        self.send_response(status_code)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(json.dumps({"error": message}).encode())
