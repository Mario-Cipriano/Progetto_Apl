from http.server import HTTPServer, BaseHTTPRequestHandler
from socketserver import ThreadingMixIn
from routes import(RegisterHandler, LoginHandler,RefreshTokenHandler,GetBikeHandler,StazioniHandler,Noleggio__Handler,
ClientHandler,GetNoleggiHandler,AnnullaNoleggioHandler,ModificaNoleggioHandler,AvvisiHandler,RecensioniHandler,BiciclettaHandlerAdmin,
ManutenzioneHandlerAdmin,NoleggioHandlerAdmin,StazioneHandlerAdmin,RecensioneHandlerAdmin)
from scheduler import start_scheduler 

class ThreadedHTTPServer(ThreadingMixIn, HTTPServer):
    """Server multithreading che gestisce più richieste contemporaneamente"""
    daemon_threads = True  # Chiude i thread quando il server si spegne
    
# Classe principale che eredita da tutti gli handler importati
class MainHandler(RegisterHandler, LoginHandler,RefreshTokenHandler,Noleggio__Handler, GetBikeHandler,StazioniHandler,ClientHandler,
GetNoleggiHandler,AnnullaNoleggioHandler,ModificaNoleggioHandler,AvvisiHandler,RecensioniHandler,BiciclettaHandlerAdmin,
ManutenzioneHandlerAdmin,NoleggioHandlerAdmin,StazioneHandlerAdmin,RecensioneHandlerAdmin):
    """Handler principale che smista le richieste agli handler specifici"""
    
    def do_GET(self):
        """Smista la richiesta GET al giusto handler"""
        print(f"Richiesta GET ricevuta: {self.path}")  # Debug
        if self.path == "/api/get_stazioni":
            StazioniHandler.do_GET(self)  # Passa la richiesta al metodo do_GET di StazioniHandler
        elif self.path.startswith ("/api/get_biciclette/"):
            GetBikeHandler.do_GET(self)  # Passa la richiesta al metodo do_GET di GetBikeHandler
        elif self.path.startswith ("/api/client_info/"):
            ClientHandler.do_GET(self)
        elif self.path .startswith("/api/get_noleggi_cliente/"): 
            GetNoleggiHandler.do_GET(self)  
        elif self.path .startswith("/api/get_avvisi/"): 
            AvvisiHandler.do_GET(self)   
        elif self.path == "/api/get_modelli": # Nota: controllo esatto del path
            RecensioniHandler.handle_get_all_models(self) 
        elif self.path.startswith("/api/get_recensioni/"): 
            RecensioniHandler.do_GET(self) 
        elif self.path.startswith("/api/get_mie_recensioni/"): 
            RecensioniHandler.do_GET(self) 
        elif self.path.startswith("/api/admin/visualizza_biciclette"):
            BiciclettaHandlerAdmin.do_GET(self)
        elif self.path == "/api/admin/visualizza_manutenzione":
            ManutenzioneHandlerAdmin.do_GET(self)
        elif self.path == "/api/admin/prossima_manutenzione":
            ManutenzioneHandlerAdmin.do_GET(self)
        elif self.path == "/api/admin/storico_manutenzione":
            ManutenzioneHandlerAdmin.do_GET(self)
        elif self.path == "/api/admin/visualizza_noleggi":
            NoleggioHandlerAdmin.do_GET(self)
        elif self.path.startswith("/api/admin/visualizza_noleggio"):
            NoleggioHandlerAdmin.do_GET(self)
        elif self.path == "/api/admin/statistiche_noleggio":
            NoleggioHandlerAdmin.do_GET(self)
        elif self.path == "/api/admin/visualizza_recensioni":
            RecensioneHandlerAdmin.do_GET(self)
        else:
            self.send_error(404, "Endpoint non trovato")

    
    def do_POST(self):
        """Smista la richiesta al giusto handler"""
        print(f"Richiesta ricevuta: {self.path}")  # Debug
        if self.path == "/api/register":
            RegisterHandler.do_POST(self)  # Usa il metodo della classe base
        elif self.path == "/api/login":
            LoginHandler.do_POST(self)  # Usa il metodo della classe base
        elif self.path == "/api/refresh-token":
             RefreshTokenHandler.do_POST(self)  
        elif self.path == "/api/noleggio":
             Noleggio__Handler.do_POST(self)  
        elif self.path == "/api/admin/aggiungi_bicicletta":
            BiciclettaHandlerAdmin.do_POST(self)  # Usa il metodo della classe base 
        elif self.path == "/api/admin/rimuovi_bicicletta":
            BiciclettaHandlerAdmin.do_POST(self)  # Usa il metodo della classe base  
        elif self.path=="/api/admin/visualizza_biciclette_disponibili":
            BiciclettaHandlerAdmin.do_POST(self)
        elif self.path == "/api/admin/aggiungi_manutenzione":
            ManutenzioneHandlerAdmin.do_POST(self)
        elif self.path == "/api/admin/completa_manutenzione":
            ManutenzioneHandlerAdmin.do_POST(self)
        elif self.path == "/api/admin/aggiungi_stazione":
           StazioneHandlerAdmin.do_POST(self)
        elif self.path == "/api/admin/rimuovi_stazione":
           StazioneHandlerAdmin.do_POST(self)
        elif self.path == "/api/admin/invia_recensione":
           RecensioneHandlerAdmin.do_POST(self) 
        else:
            self.send_error(404, "Endpoint non trovato")
            
    def do_DELETE(self):
        """Smista la richiesta al giusto handler"""
        print(f"Richiesta ricevuta: {self.path}")  # Debug
        if self.path.startswith ("/api/annulla_noleggio_cliente/"):
            AnnullaNoleggioHandler.do_DELETE(self)
        elif self.path.startswith ("/api/cancella_recensione/"):
            RecensioniHandler.do_DELETE(self)
        else:
            self.send_error(404, "Endpoint non trovato")
            
    def do_PUT(self):
        """Smista la richiesta al giusto handler"""
        print(f"Richiesta ricevuta: {self.path}")  # Debug
        if self.path.startswith ("/api/modifica_noleggio_cliente/"):
            ModificaNoleggioHandler.do_PUT(self)
        elif self.path == "/api/admin/modifica_noleggio":
            NoleggioHandlerAdmin.do_PUT(self)
        elif self.path .startswith("/api/admin/modifica_recensione/"):
            RecensioneHandlerAdmin.do_PUT(self)    
        else:
            self.send_error(404, "Endpoint non trovato")        
            
    def do_PATCH(self):
        """Smista la richiesta al giusto handler"""
        print(f"Richiesta ricevuta: {self.path}")  # Debug
        if self.path.startswith ("/api/get_avvisi/"):
            AvvisiHandler.do_PATCH(self)
        else:
            self.send_error(404, "Endpoint non trovato")   
        
# avvio del server sulla porta 8080 e avvia lo scheduler
def run(server_class=ThreadedHTTPServer, port=8080):
    """Avvia il server HTTP multithreading"""
    server_address = ("", port)
    httpd = server_class(server_address, MainHandler)  # Passa direttamente MainHandler
    print(f"Server in esecuzione sulla porta {port}...")
    start_scheduler()
    
# Avvia il loop infinito per servire le richieste
    try:
        httpd.serve_forever()
    except KeyboardInterrupt: ## Intercetta Ctrl+C per terminare server e scheduler 
        print("\nServer interrotto manualmente.")
        print("\nScheduler interrotto.")

# Punto di ingresso principale del programma
if __name__ == "__main__":
    run()  

