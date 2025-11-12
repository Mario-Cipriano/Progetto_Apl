from apscheduler.schedulers.background import BackgroundScheduler
from datetime import datetime, timedelta
from database import get_db
from sqlalchemy import text, bindparam
# funzione per inviare la mail al cliente
def log_email(destinatario, oggetto, corpo):
    mittente = "italybybikerental@hotmail.com"
    print("📧 === EMAIL===")
    print(f"Da      : {mittente}")
    print(f"A       : {destinatario}")
    print(f"Oggetto : {oggetto}")
    print(f"Corpo   :\n{corpo}")
    print(f"📨 Email inviata con successo a {destinatario} con oggetto {oggetto}")

def invia_email(db, id_cliente, email, titolo, messaggio):
    try:
        mittente = "italybybikerental@hotmail.com"
        log_email(email, titolo, messaggio)
        db.execute(text("""
            INSERT INTO Avviso (id_cliente, titolo, messaggio, inviato_da)
            VALUES (:id_cliente, :titolo, :messaggio, :inviato_da)
        """), {
            "id_cliente": id_cliente,
            "titolo": titolo,
            "messaggio": messaggio,
            "inviato_da": mittente
        })
        db.commit()
        print(f"🔔 Avviso registrato per cliente con id {id_cliente}")
    except Exception as e:
        print(f"❌ Errore durante l'invio avviso: {str(e)}")
# aggiorna lo stato dei noleggi
def aggiorna_noleggi():
    db = None
    now = datetime.now()
    two_day= now + timedelta(days=2)
    one_min_ago = now - timedelta(minutes=1)
    SOGLIA_NOLEGGI = 3
    print(f"[{now}] Verifica stato noleggi e biciclette...")

    try:
        db = next(get_db())

        # Programmato → Attivo 
        noleggi_da_attivare = db.execute(text("""
            SELECT id FROM Noleggio
            WHERE stato = 'programmato' AND data_inizio <= :now
        """), {"now": now}).fetchall()

        programmato_attivo_count = 0
        for n in noleggi_da_attivare:
            id_noleggio = n.id

            db.execute(text("""
                UPDATE Noleggio SET stato = 'attivo' WHERE id = :id
            """), {"id": id_noleggio})
            # inserisci i noleggi nello storico
            db.execute(text("""
                INSERT INTO StoricoNoleggi (id_noleggio, data_modifica, stato_precedente, stato_attuale)
                VALUES (:id, :now, 'programmato', 'attivo')
            """), {"id": id_noleggio, "now": now})

            programmato_attivo_count += 1
        if programmato_attivo_count > 0:
           db.execute(text("""
             SELECT n.id, n.id_cliente, n.data_inizio, n.id_bicicletta, c.email, c.nome
                FROM Noleggio n
                JOIN Cliente c ON c.id = n.id_cliente
                WHERE n.stato = 'attivo'
                  AND EXISTS (
                      SELECT 1 FROM StoricoNoleggi
                      WHERE id_noleggio = n.id
                        AND stato_precedente = 'programmato'
                        AND stato_attuale = 'attivo'
                        AND data_modifica BETWEEN :one_min_ago AND :now
              )
        """), {"now": now,"one_min_ago":one_min_ago})
        #aggiorna lo stato della bici da prenotata a noleggiata
        if programmato_attivo_count > 0:
            db.execute(text("""
                UPDATE Bicicletta AS B
                JOIN Noleggio AS N ON B.id = N.id_bicicletta
                SET B.stato = 'noleggiata'
                WHERE N.stato = 'attivo'
                  AND N.data_inizio <= :now
                  AND B.stato = 'prenotata'
            """), {"now": now})

            noleggi_attivi = db.execute(text("""
                SELECT n.id, n.id_cliente, n.data_inizio, n.id_bicicletta, c.email, c.nome
                FROM Noleggio n
                JOIN Cliente c ON c.id = n.id_cliente
                WHERE n.stato = 'attivo'
                  AND EXISTS (
                      SELECT 1 FROM StoricoNoleggi
                      WHERE id_noleggio = n.id
                        AND stato_precedente = 'programmato'
                        AND stato_attuale = 'attivo'
                        AND data_modifica BETWEEN :one_min_ago AND :now
                  )
            """), {"now": now, "one_min_ago": one_min_ago}).fetchall()
            #invia mail al cliente
            for n in noleggi_attivi:
                messaggio = (
                    f"Ciao {n.nome}! Il tuo noleggio programmato per la bicicletta con id n° {n.id_bicicletta} è ora attivo.\n"
                    "Puoi iniziare ad usarla da subito.\n\n"
                    "Il team di Italy by Bike."
                )
                invia_email(db, n.id_cliente, n.email, "Noleggio attivo", messaggio)

        # Trova biciclette con noleggi terminati
        bici_ids_noleggi_terminati = db.execute(text("""
            SELECT id_bicicletta FROM Noleggio
            WHERE stato = 'attivo' AND data_fine <= :now
        """), {"now": now}).fetchall()
        # 1. Seleziona i clienti con noleggi "attivi" che sono terminati
        clienti_da_incrementare = db.execute(text("""
            SELECT DISTINCT id_cliente
            FROM Noleggio
            WHERE stato = 'attivo' AND data_fine <= :now
        """), {"now": now}).fetchall()

        #  Attivo → Completato
        attivo_completato = db.execute(text("""
            UPDATE Noleggio
            SET stato = 'completato'
            WHERE stato = 'attivo' AND data_fine <= :now
        """), {"now": now})
        attivo_completato_count = attivo_completato.rowcount
        # Per ciascun cliente con noleggi completati, aggiorna il contatore nel profilo
        # Evita doppioni controllando che non siano già nello storico
        if attivo_completato_count > 0:
            for c in clienti_da_incrementare:
                noleggi_terminati = db.execute(text("""
                    SELECT COUNT(id) AS num_completati
                    FROM Noleggio
                    WHERE id_cliente = :id_cliente
                      AND stato = 'completato'
                      AND data_fine <= :now
                      AND NOT EXISTS (
                          SELECT 1 FROM StoricoNoleggi
                          WHERE id_noleggio = Noleggio.id AND stato_attuale = 'completato'
                      )
                """), {"id_cliente": c.id_cliente, "now": now}).scalar_one()
                # aggiorna il numero di noleggi completati del cliente
                if noleggi_terminati > 0:
                    db.execute(text("""
                        UPDATE Cliente
                        SET NumeroNoleggiCompletati = NumeroNoleggiCompletati + :incremento
                        WHERE id = :id_cliente
                    """), {
                        "id_cliente": c.id_cliente,
                        "incremento": noleggi_terminati
                    })
                    print(f"Contatore noleggi completati incrementato di {noleggi_terminati} per il cliente {c.id_cliente}")
                    
 
      # Se presenti biciclette associate a noleggi terminati, aggiorna il loro stato:
      #'prenotata' se c'è un noleggio futuro
      #'disponibile' se non ci sono più prenotazioni
        biciclette_count = 0
        if bici_ids_noleggi_terminati:
            ids_to_check = tuple(row.id_bicicletta for row in bici_ids_noleggi_terminati)
            if len(ids_to_check) == 1:
                ids_to_check = (ids_to_check[0],)
#  Imposta le bici a "prenotata" se hanno un prossimo noleggio programmato
            prenotata = db.execute(text("""
                UPDATE Bicicletta AS b
                SET stato = 'prenotata'
                WHERE b.id IN :ids_to_check
                  AND b.stato = 'noleggiata'
                  AND EXISTS (
                      SELECT 1 FROM Noleggio n
                      WHERE n.id_bicicletta = b.id
                        AND n.stato = 'programmato'
                        AND n.data_inizio > :now
                  )
            """).bindparams(bindparam("ids_to_check", expanding=True)),
            {"ids_to_check": ids_to_check, "now": now})
            prenotata_count = prenotata.rowcount
# Altrimenti, imposta la bici come "disponibile"
            disponibile = db.execute(text("""
                UPDATE Bicicletta AS b
                SET stato = 'disponibile'
                WHERE b.id IN :ids_to_check
                  AND b.stato = 'noleggiata'
                  AND NOT EXISTS (
                      SELECT 1 FROM Noleggio n
                      WHERE n.id_bicicletta = b.id
                        AND n.stato = 'programmato'
                        AND n.data_inizio > :now
                  )
            """).bindparams(bindparam("ids_to_check", expanding=True)),
            {"ids_to_check": ids_to_check, "now": now})
            disponibile_count = disponibile.rowcount

            biciclette_count = prenotata_count + disponibile_count
            
    
        if bici_ids_noleggi_terminati:
           ids_to_check = tuple(row.id_bicicletta for row in bici_ids_noleggi_terminati)
           if len(ids_to_check) == 1:
                ids_to_check = (ids_to_check[0],)

            #  Incrementa numero noleggi completati per le biciclette interessate
           db.execute(text("""
                UPDATE Bicicletta
                SET numero_noleggi = numero_noleggi + 1
                WHERE id IN :ids_bici
            """).bindparams(bindparam("ids_bici", expanding=True)),
            {"ids_bici": ids_to_check})

            # Controlla la soglia e imposta manutenzione se serve
           for id_bici in ids_to_check:
                numero_noleggi = db.execute(text("""
                    SELECT numero_noleggi FROM Bicicletta WHERE id = :id_bici
                """), {"id_bici": id_bici}).scalar_one()

                if numero_noleggi >= SOGLIA_NOLEGGI:
                   #  Aggiorna lo stato della bicicletta a "in_manutenzione"
                   db.execute(text("""
                    UPDATE Bicicletta
                    SET stato = 'in_manutenzione'
                    WHERE id = :id_bici
                   """), {"id_bici": id_bici})
                   print(f"🛠️ Bicicletta {id_bici} messa in manutenzione (raggiunta soglia noleggi).")

                   #  Inserisci il record nella tabella Manutenzione
                   db.execute(text("""
                        INSERT INTO Manutenzione (id_bicicletta,descrizione,data_inizio,data_fine,stato)
                        VALUES (:id_bici,:descrizione,:data_inizio,:data_fine,:stato)
                       """), {
                        "id_bici": id_bici,
                        "descrizione": "Manutenzione di routine",
                        "data_inizio": now,
                        "data_fine": two_day,
                        "stato": "in_corso"
                      })
        
                    #  Cerca tutti i noleggi futuri per questa bici e invia le notifiche
                   noleggi_futuri = db.execute(text("""
                    SELECT n.id, n.id_cliente, c.email, c.nome, n.data_inizio
                    FROM Noleggio n
                    JOIN Cliente c ON c.id = n.id_cliente
                    WHERE n.id_bicicletta = :id_bici
                    AND n.stato = 'programmato'
                    AND n.data_inizio > :now
                    """), {"id_bici": id_bici, "now": now}).fetchall()
                   
                   if noleggi_futuri:
                      print(f"📢 Trovati {len(noleggi_futuri)} noleggi futuri per la bici {id_bici}. Invio notifiche...")
                      for n in noleggi_futuri:
                          messaggio = (
                            f"Ciao {n.nome}! Ti informiamo che la bicicletta che hai prenotato (ID: {id_bici}) "
                            f"è stata messa in manutenzione e potrebbe non essere disponibile per il noleggio "
                            f"previsto in data {n.data_inizio.strftime('%d/%m/%Y %H:%M')}.\n"
                            "Ti invitiamo a modificare o annullare la tua prenotazione al più presto.\n\n"
                            "Ci scusiamo per il disagio.\n\n"
                            "Il team di Italy by Bike"
                          )
                          invia_email(db, n.id_cliente, n.email, "Bicicletta non disponibile - Manutenzione", messaggio)

        # 8. Storico 'attivo' → 'completato
        if attivo_completato_count > 0:
            noleggi_completati = db.execute(text("""
                SELECT n.id, n.id_cliente, n.data_fine, n.id_bicicletta, c.email, c.nome
                FROM Noleggio n
                JOIN Cliente c ON c.id = n.id_cliente
                WHERE n.stato = 'completato' AND n.data_fine <= :now
                AND NOT EXISTS (
                    SELECT 1 FROM StoricoNoleggi
                    WHERE id_noleggio = n.id AND stato_attuale = 'completato'
                )
            """), {"now": now}).fetchall()
            #inserisci nello storico i noleggi che passano da attivo a completato
            if noleggi_completati:
                db.execute(text("""
                    INSERT INTO StoricoNoleggi (id_noleggio, data_modifica, stato_precedente, stato_attuale)
                    SELECT id, :now, 'attivo', 'completato'
                    FROM Noleggio
                    WHERE stato = 'completato' AND data_fine <= :now
                      AND NOT EXISTS (
                          SELECT 1 FROM StoricoNoleggi
                          WHERE id_noleggio = Noleggio.id AND stato_attuale = 'completato'
                      )
                """), {"now": now})
                #invia la mail ai clienti che hanno completato il noleggio
                for n in noleggi_completati:
                    messaggio = (
                        f"Ciao {n.nome}! Il tuo noleggio per la bicicletta con id n° {n.id_bicicletta} è terminato.\n"
                        "Grazie per aver utilizzato il nostro servizio e non dimenticare di lasciare una recensione!\n\n"
                        "Il team di Italy by Bike."
                    )
                    invia_email(db, n.id_cliente, n.email, "Noleggio terminato", messaggio)

        db.commit()
        # print del riepilogo dei noleggi aggiornati
        if programmato_attivo_count or attivo_completato_count or biciclette_count:
            print(f"[{now}] ✅ Aggiornamenti effettuati:")
            if programmato_attivo_count:
                print(f"   - Noleggi da 'programmato' a 'attivo': {programmato_attivo_count}")
            if attivo_completato_count:
                print(f"   - Noleggi da 'attivo' a 'completato': {attivo_completato_count}")
            if biciclette_count:
                print(f"   - Biciclette aggiornate (a 'disponibile' o 'prenotata'): {biciclette_count}")
        else:
            print(f"[{now}] 🔄 Nessun noleggio o bicicletta da aggiornare al momento.")

    except Exception as e:
        if db:
            db.rollback()
        print(f"[{now}] ❌ Errore nell'aggiornamento degli stati: {str(e)}")
    finally:
        if db:
            db.close()
# controlla i noleggi e invia le mail per ricordare al cliente l'estensione o la modifica del noleggio
def controlla_noleggi():
    now = datetime.now()
    db = next(get_db())
    try:
        # 1. Noleggi modificabili (programmato)
        risultati_modificabili = db.execute(text("""
            SELECT n.id, n.id_cliente, n.id_bicicletta, n.data_inizio, c.email, c.nome
            FROM Noleggio n
            JOIN Cliente c ON c.id = n.id_cliente
            WHERE n.stato = 'programmato' 
              AND n.data_inizio BETWEEN :inizio AND :fine
        """), {
            "inizio": now + timedelta(minutes=29),
            "fine": now + timedelta(minutes=31)
        }).fetchall()

        for r in risultati_modificabili:
            messaggio = (
                f"Ciao {r.nome}! Ti ricordiamo che il tempo per modificare il noleggio programmato per le {r.data_inizio} sta per iniziare.\n"
                "Se vuoi effettuare modifiche al tuo noleggio affrettati.\n\n"
                "Il team di Italy by Bike."
            )
            invia_email(db, r.id_cliente, r.email, "Modifica noleggio", messaggio)

        # 3. Noleggi estendibili (attivo)
        risultati_estendibili = db.execute(text("""
            SELECT n.id, n.id_cliente, n.id_bicicletta, n.data_fine, c.email, c.nome
            FROM Noleggio n
            JOIN Cliente c ON c.id = n.id_cliente
            WHERE n.stato = 'attivo'
              AND n.data_fine BETWEEN :inizio AND :fine
        """), {
            "inizio": now + timedelta(minutes=14),
            "fine": now + timedelta(minutes=16)
        }).fetchall()

        for r in risultati_estendibili:
            messaggio = (
                f"Ciao {r.nome}! Ti ricordiamo che il noleggio attivo per la bicicletta {r.id_bicicletta} sta per scadere.\n"
                "Se vuoi estenderlo non perdere altro tempo!\n\n"
                "Il team di Italy by Bike."
            )
            invia_email(db, r.id_cliente, r.email, "Estensione noleggio", messaggio)

        db.commit()

    except Exception as e:
        print(f"Errore durante il controllo: {str(e)}")
        db.rollback()
    finally:
        db.close()
# mette la bici in manutenzione in automatico
def aggiorna_manutenzioni_scadute():
    from datetime import datetime
    from database import get_db
    from sqlalchemy import text

    db = next(get_db())
    now = datetime.now()
    print(f"[{now}] 🔧 Controllo manutenzioni completate...")
# vede se ci sono bici da mettere con stato manutenzione in corso
    try:
        scadute = db.execute(text("""
            SELECT id, id_bicicletta
            FROM Manutenzione
            WHERE stato = 'in_corso' AND data_fine <= :now
        """), {"now": now}).fetchall()

        if not scadute:
            print(f"[{now}] 🔍 Nessuna manutenzione da completare.")
        else:
            for m in scadute:
                manutenzione_id = m.id
                id_bici = m.id_bicicletta

                print(f"🔄 Completamento manutenzione ID {manutenzione_id}")
                #aggiorna lo stato della bici da manutenzione in corso a completata
                db.execute(text("""
                    UPDATE Manutenzione
                    SET stato = 'completata'
                    WHERE id = :id
                """), {"id": manutenzione_id})
                # aggiorna stato della bici a disponibile dopo che è stata completata la manutenzione
                db.execute(text("""
                    UPDATE Bicicletta
                    SET stato = 'disponibile'
                    WHERE id = :id_bici
                """), {"id_bici": id_bici})

            db.commit()
            print(f"✅ Completate {len(scadute)} manutenzioni.")

    except Exception as e:
        db.rollback()
        print(f"❌ Errore aggiornamento manutenzioni: {str(e)}")
    finally:
        db.close()
# avvio dello scheduler (Background scheduler)
def start_scheduler():
    scheduler = BackgroundScheduler()
    scheduler.add_job(aggiorna_noleggi, "interval", minutes=1)
    scheduler.add_job(controlla_noleggi, "interval", minutes=1)
    scheduler.add_job(aggiorna_manutenzioni_scadute, "interval", minutes=1)
    scheduler.start()
    print("✅ Scheduler avviato. Esecuzione ogni minuto.")




