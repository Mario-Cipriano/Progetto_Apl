#include "json.hpp"
#include "menu.h"
#include "admin.h"
#include "bicicletta.h"
#include "modelloBicicletta.h"
#include "manutenzione.h"
#include "stazione.h"
#include "noleggio.h"
#include <vector>
#include <iostream>
#include <limits>  
#include <algorithm> 
#include <cctype> 

Admin admin;
void gestioneFlotta(Admin& admin) {
    int sceltaFlotta = 0;
    while (true) {  // Ciclo per la gestione flotta
        std::cout << "\n--- Gestione Flotta Biciclette ---\n";
        std::cout << "1. Aggiungi Bicicletta\n";
        std::cout << "2. Rimuovi Bicicletta\n";
        std::cout << "3. Visualizza Biciclette\n";
        std::cout << "4. Torna al Menu Principale\n";
        std::cout << "Seleziona un'opzione: ";
        std::cin >> sceltaFlotta;
        std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');  // Pulisce il buffer

        switch (sceltaFlotta) {
            case 1: {
                std::string nome_modello, stazione;
                int numero_noleggi=0;
                std::cout << "Inserisci il nome del modello: ";
                std::getline(std::cin, nome_modello);
                std::cout << "Inserisci la stazione: ";
                std::getline(std::cin, stazione);
                Bicicletta bici(nome_modello, stazione,StatoBicicletta::disponibile,numero_noleggi);
                bici.printInfo();
                admin.sendRequest(AggiungiBicicletta,bici.codificaJson());
                break;
            }
            
            case 2: {
                int id_bicicletta;
                std::cout << "Inserisci l'ID della bicicletta da rimuovere: ";
                std::cin >> id_bicicletta;
                std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');
                Bicicletta bici(id_bicicletta);
                admin.sendRequest(RimuoviBicicletta,bici.codificaJson());
                break;
            }

            case 3: {
                // Aggiungiamo la logica per visualizzare le biciclette di una stazione
                std::string nome_stazione;
                std::cout << "Inserisci il nome della stazione: ";
                std::getline(std::cin, nome_stazione);  // Ottieni il nome della stazione
                // Creiamo un oggetto Bicicletta per richiedere le biciclette della stazione
                Stazione stazione(nome_stazione);
                json arrayjson = admin.sendRequest(VisualizzaBiciclette,stazione.codificaJson());
                std::vector<Bicicletta> listaBiciclette;
                for (const auto& elemento : arrayjson) {
                    Bicicletta b= Bicicletta(elemento["id"].get<int>(), elemento["modello"].get<std::string>(),elemento["nome_stazione"].get<std::string>(),Bicicletta::stringToStato(elemento["stato"].get<std::string>()), elemento["numero_noleggi"].get<int>());
                    listaBiciclette.push_back(b);
                }
                for (const auto& bici : listaBiciclette) {
                    bici.printInfo();
                }
                break;
            }
            case 4:
                std::cout << "Tornando al menu principale...\n";
                return; // Torna al menu principale
            default:
                std::cout << "Opzione non valida. Riprova.\n";
                break;
        }
    }  // Fine ciclo della gestione flotta
}

void gestioneStazioni(Admin& admin) {
    int scelta = 0;

    while (true) {  // Ciclo per la gestione flotta
        std::cout << "\n--- Gestione Stazione ---\n";
        std::cout << "1. Aggiungi Stazione\n";
        std::cout << "2. Rimuovi Stazione\n";
        std::cout << "3. Torna al Menu Principale\n";
        std::cout << "Seleziona un'opzione: ";
        std::cin >> scelta;
        std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');  // Pulisce il buffer

        switch (scelta) {
            case 1: {
                std::string nome_stazione, indirizzo;
                std::cout << "Inserisci il nome della stazione: ";
                std::getline(std::cin, nome_stazione);  // Usa getline per leggere l'intera linea
                std::cout << "Inserisci l'indirizzo: ";
                std::getline(std::cin, indirizzo);  // Usa getline per leggere l'intera linea
                Stazione stazione(nome_stazione, indirizzo);  
                admin.sendRequest(AggiungiStazione,stazione.codificaJson());
                break;
            }
        
            case 2: {
                int id_stazione;
                std::cout << "Inserisci l'ID della stazione da rimuovere: ";
                std::cin >> id_stazione;
                std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');
                Stazione stazione(id_stazione);
                admin.sendRequest(RimuoviStazione, stazione.codificaJson());
                break;
            }
            case 3:
                std::cout << "Tornando al menu principale...\n";
                return; // Torna al menu principale
            default:
                std::cout << "Opzione non valida. Riprova.\n";
                break;
        }
    }  // Fine ciclo della gestione flotta
}

void gestioneManutenzione(Admin& admin) {
    int sceltaManutenzione = 0;

    while (true) {  // Ciclo per la gestione della manutenzione
        std::cout << "\n--- Gestione Manutenzione ---\n";
        std::cout << "1. Metti una bici in Manutenzione:\n";
        std::cout << "2. Visualizza manutenzioni in corso:\n";
        std::cout << "3. Completa Manutenzione:\n";
        std::cout << "4. Promemoria Manutenzioni\n";
        std::cout << "5. Storico Manutenzioni\n";
        std::cout << "6. Torna al Menu Principale\n";
        std::cout << "Seleziona un'opzione: ";
        std::cin >> sceltaManutenzione;
        std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');  // Pulisce il buffer

        switch (sceltaManutenzione) {
            case 1: {
                int id_bicicletta;
                std::string descrizione;
                std::time_t data_fine;
                std::string data_fine_str;
                std::cout << "Inserisci l'ID della bicicletta: ";
                std::cin >> id_bicicletta;
                std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');
                std::cout << "Inserisci la descrizione della manutenzione: ";
                std::getline(std::cin, descrizione);
             
                 // Richiediamo la data di fine fino a quando non viene inserita correttamente
                while (true) {
                    std::cout << "Inserisci la data di fine manutenzione (YYYY-MM-DD HH:MM:SS): ";
                    std::getline(std::cin, data_fine_str);

                    std::tm tm = {};
                    std::istringstream ss(data_fine_str);
                    if (ss >> std::get_time(&tm, "%Y-%m-%d %H:%M:%S")) {
                       data_fine = Manutenzione::parseDataOra(data_fine_str);
                        break;  // Se la data è valida, esce dal ciclo
                    } else {
                        std::cout << "Formato data non valido. Riprova.\n";
                    }
                }
                // Crea una nuova manutenzione (con stato in_corso)
               Manutenzione manutenzione(id_bicicletta, descrizione,data_fine);
               admin.sendRequest(AggiungiManutenzione, manutenzione.codificaJsonAggiunta());
                break;
            }

            case 2: {
                
                json arrayjson = admin.sendRequest(VisualizzaManutenzione, json());
                std::vector<Manutenzione> listaManutenzioni;
                if(arrayjson != nullptr){
                    for (const auto& elemento : arrayjson) {
                        try {
                            // Parsing della data
                            std::time_t dataInizio = Manutenzione::parseDataOra(elemento["data_inizio"].get<std::string>());
                            std::time_t dataFine = Manutenzione::parseDataOra(elemento["data_fine"].get<std::string>());
                            // Crea oggetto Manutenzione
                            Manutenzione m = Manutenzione(
                                elemento["id"].get<int>(),
                                elemento["id_bicicletta"].get<int>(),
                                elemento["descrizione"].get<std::string>(),
                                dataInizio,
                                dataFine,
                                Manutenzione::stringToStato(elemento["stato"].get<std::string>())
                            );
                            listaManutenzioni.push_back(m);
                        } catch (const std::exception& e) {
                            std::cerr << "❌ Errore nella conversione JSON → Manutenzione: " << e.what() << std::endl;
                        }
                    }
                }
                
                for (const auto& manutenzione : listaManutenzioni) {
                    manutenzione.printInfo();
                }
                break;
            }
            
            case 3: {
                int id_manutenzione;
                std::cout << "Inserisci l'ID della manutenzione: ";
                std::cin >> id_manutenzione;
                std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');
                Manutenzione manutenzione(id_manutenzione);
                admin.sendRequest(CompletaManutenzione,manutenzione.codificaJsonCompletamento());
                break;
            }

            case 4:{
                json responseJson = admin.sendRequest(ProssimaManutenzione, json());

                if (!responseJson.is_null() && responseJson.contains("message") && responseJson.contains("biciclette")) {
                    std::string message = responseJson["message"].get<std::string>();
                    std::cout << "📢 Messaggio: " << message << "\n";
            
                    const auto& bicicletteArray = responseJson["biciclette"];
                    if (bicicletteArray.is_array() && !bicicletteArray.empty()) {
                        std::cout << "🚲 Biciclette prossime alla manutenzione:\n";
                        for (const auto& bici : bicicletteArray) {
                            try {
                                int id = bici["id"].get<int>();
                                int numero_noleggi = bici["numero_noleggi"].get<int>();
                                std::cout << " - Id Bicicletta: " << id 
                                          << ", Numero noleggi: " << numero_noleggi << "\n";
                            } catch (const std::exception& e) {
                                std::cerr << "❌ Errore nel parsing della bicicletta: " << e.what() << "\n";
                            }
                        }
                    } else {
                        std::cout << "✅ Nessuna bicicletta prossima alla manutenzione.\n";
                    }
                } else {
                    std::cerr << "❌ Risposta non valida dal server.\n";
                }
            
                break;
            }

            case 5:{
                json response = admin.sendRequest(StoricoManutenzione, json());
                std::vector<Manutenzione> listaManutenzioni;
                
                if (!response.is_null() && response.is_object()) {
                    if (response.contains("manutenzioni") && response["manutenzioni"].is_array()) {
                        const json& manutenzioniArray = response["manutenzioni"];
            
                        for (const auto& elemento : manutenzioniArray) {
                            try {
                                // Parsing della data
                                std::time_t dataInizio = Manutenzione::parseDataOra(elemento["data_inizio"].get<std::string>());
                                std::time_t dataFine = Manutenzione::parseDataOra(elemento["data_fine"].get<std::string>());
            
                                // Crea oggetto Manutenzione
                                Manutenzione m(
                                    elemento["id"].get<int>(),
                                    elemento["id_bicicletta"].get<int>(),
                                    elemento["descrizione"].get<std::string>(),
                                    dataInizio,
                                    dataFine,
                                    Manutenzione::stringToStato(elemento["stato"].get<std::string>())
                                );
                                listaManutenzioni.push_back(m);
                            } catch (const std::exception& e) {
                                std::cerr << "❌ Errore nella conversione JSON → Manutenzione: " << e.what() << std::endl;
                            }
                        }
                    } else {
                        std::cerr << "❌ Risposta non contiene un array 'manutenzioni' valido." << std::endl;
                    }
                } else {
                    std::cerr << "❌ Risposta JSON nulla o non valida." << std::endl;
                }
            
                for (const auto& manutenzione : listaManutenzioni) {
                    manutenzione.printInfo();
                }
                break;
            }

            case 6:
                std::cout << "Tornando al menu principale...\n";
                return;  // Torna al menu principale
            default:
                std::cout << "Opzione non valida. Riprova.\n";
                break;
        }
    }  // Fine ciclo della gestione manutenzione
}

void gestioneNoleggi(Admin& admin) {
    int scelta = 0;

    while (true) {
        std::cout << "\n--- Gestione Noleggi ---\n";
        std::cout << "1. Visualizza Noleggi attivi e programmati\n";
        std::cout << "2. Modifica Noleggio\n";
        std::cout << "3. Visualizza Statistiche Noleggio\n";
        std::cout << "4. Torna al Menu Principale\n";
        std::cout << "Seleziona un'opzione: ";
        std::cin >> scelta;
        std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');

        switch (scelta) {
            case 1: {
                json response = admin.sendRequest(VisualizzaNoleggiAttivi, json());
                std::vector<Noleggio> listaNoleggi;

                if (!response.is_null()) {
                    if (response.is_array()) {
                        for (const auto& elemento : response) {
                            try {
                                std::time_t dataInizio = Noleggio::parseDataOra(elemento["data_inizio"].get<std::string>());
                                std::time_t dataFine = Noleggio::parseDataOra(elemento["data_fine"].get<std::string>());

                                Noleggio n(
                                    elemento["id"].get<int>(),
                                    elemento["id_cliente"].get<int>(),
                                    elemento["id_bicicletta"].get<int>(),
                                    elemento["id_stazione_noleggio"].get<int>(),
                                    dataInizio,
                                    dataFine,
                                    elemento["costo_totale"].get<double>(),
                                    elemento["modifiche_effettuate"].get<int>(),
                                    Noleggio::stringToStato(elemento["stato"].get<std::string>())
                                 
                                );

                                listaNoleggi.push_back(n);
                            } catch (const std::exception& e) {
                                std::cerr << "❌ Errore nella conversione JSON → Noleggio: " << e.what() << std::endl;
                            }
                        }
                    } else {
                        std::cerr << "❌ Risposta JSON non è un array." << std::endl;
                    }
                } else {
                    std::cerr << "❌ Risposta JSON nulla." << std::endl;
                }
                for (const auto& noleggio : listaNoleggi) {
                    noleggio.printInfo();
                }
                break;      
            }

                  case 2: {
                std::string input, dataInizioStr, dataFineStr, statoStr;
                std::time_t dataInizio, dataFine;
                double prezzo_orario;
                int eta_cliente;
                int noleggi_completati;
                int noleggi_attivi_programmati_annullati;
                int id;
            
                std::cout << "Inserisci l'ID del noleggio da visualizzare: ";
                std::cin >> id;
                std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');
            
                Noleggio noleggio(id);
            
                // Invia la richiesta al server con l'ID come parametro URL
                json risposta = admin.sendRequest(VisualizzaNoleggio, noleggio.codificaJsonSoloId());
            
                if (!risposta.is_null()) {
                    try {
                        const auto& elemento = risposta["noleggio"];
                        prezzo_orario = risposta["prezzo_orario"].get<double>();
                        eta_cliente = risposta["eta_cliente"].get<int>();
                        noleggi_completati = risposta["noleggi_completati"].get<int>();
                        noleggi_attivi_programmati_annullati = risposta["noleggi_attivi_programmati_annullati"].get<int>();


            
                        std::time_t dataInizio = Noleggio::parseDataOra(elemento["data_inizio"].get<std::string>());
                        std::time_t dataFine = Noleggio::parseDataOra(elemento["data_fine"].get<std::string>());
            
                        Noleggio n(
                            elemento["id"].get<int>(),
                            elemento["id_cliente"].get<int>(),
                            elemento["id_bicicletta"].get<int>(),
                            elemento["id_stazione_noleggio"].get<int>(),
                            dataInizio,
                            dataFine,
                            elemento["costo_totale"].get<double>(),
                            elemento["modifiche_effettuate"].get<int>(),
                            Noleggio::stringToStato(elemento["stato"].get<std::string>())
                        );
            
                        noleggio = n;
                        noleggio.printInfo();
            
                        std::cout << "Prezzo orario bicicletta: " << prezzo_orario << " €/h\n";
                        std::cout << "Età cliente: " << eta_cliente << " anni\n";
                        std::cout << "Numero noleggi completati: " << noleggi_completati << "\n";
                        std::cout << "Numero noleggi attivi,programmati,annullati: " << noleggi_attivi_programmati_annullati << "\n";
                    } catch (const std::exception& e) {
                        std::cerr << "❌ Errore nella conversione JSON → Noleggio: " << e.what() << std::endl;
                    }
                } else {
                    std::cerr << "Risposta nulla o errore nella richiesta" << std::endl;
                }
            
                std::cout << "Stato attuale: " << Noleggio::statoToString(noleggio.getStato()) << "\n";
            
                if (noleggio.getStato() == Noleggio::attivo) {
                    std::time_t dataInizioCorrente = Noleggio::parseDataOra(noleggio.getDataInizio());
                    std::cout << "Data inizio corrente: " << noleggio.getDataInizio() << "\n";
                    // Solo modifica data fine
                    while (true) {
                        std::cout << "Nuova data fine (YYYY-MM-DD HH:MM:SS): ";
                        std::getline(std::cin, dataFineStr);
                        try {
                            dataFine = Noleggio::parseDataOra(dataFineStr);
                            if (dataFine <= dataInizioCorrente) {
                                std::cout << "❌ La data fine deve essere **successiva** alla data inizio.\n";
                                continue;
                            }
                            noleggio.setDataFine(dataFine);
                            double costoBase = noleggio.calcolaCosto(prezzo_orario);
                            auto risultato = noleggio.calcolaSconto(
                                costoBase,
                                eta_cliente,
                                noleggi_completati,
                                noleggi_attivi_programmati_annullati
                            );
                            noleggio.setCostoTotale(risultato.prezzoFinale);
                            std::cout << "💰 Nuovo costo totale scontato: " << risultato.prezzoFinale << " €\n";
                            std::cout << "🟢 Sconto applicato: " << risultato.percentualeSconto * 100 << "% - " << risultato.motivo << "\n";
                            break;
                        } catch (...) {
                            std::cout << "❌ Formato non valido. Riprova.\n";
                        }
                    }
                    std::cout << "✅ Modificata solo la data fine.\n";
            
                } else if (noleggio.getStato() == Noleggio::programmato) {
                    bool modPeriodo = false;
                    std::time_t now = std::time(nullptr); // Ora corrente
            
                    // Modifica data inizio
                    std::cout << "Data inizio corrente: " << noleggio.getDataInizio() << "\n";
                    while (true) {
                        std::cout << "Nuova data inizio (YYYY-MM-DD HH:MM:SS) (Invio per mantenere): ";
                        std::getline(std::cin, dataInizioStr);
                        if (dataInizioStr.empty()) {
                            break;
                        }
                        try {
                            dataInizio = Noleggio::parseDataOra(dataInizioStr);
                            if (dataInizio < now) {
                                std::cout << "❌ La data inizio non può essere precedente alla data attuale.\n";
                                continue;
                            }
                            noleggio.setDataInizio(dataInizio);
                            modPeriodo = true;
                            break;
                        } catch (...) {
                            std::cout << "❌ Data non valida. Mantengo la precedente.\n";
                        }
                    }
            
                    // Ottieni data inizio aggiornata
                    std::time_t dataInizioCorrente = Noleggio::parseDataOra(noleggio.getDataInizio());
            
                    // Modifica data fine
                    std::cout << "Data fine corrente: " << noleggio.getDataFine() << "\n";
                    while (true) {
                        std::cout << "Nuova data fine (YYYY-MM-DD HH:MM:SS) (Invio per mantenere): ";
                        std::getline(std::cin, dataFineStr);
                        if (dataFineStr.empty()) {
                            break; // Mantieni la data fine attuale
                        }
                        try {
                            std::time_t nuovaDataFine = Noleggio::parseDataOra(dataFineStr);
            
                            if (nuovaDataFine <= dataInizioCorrente) {
                                std::cout << "❌ La data fine deve essere successiva alla data inizio.\n";
                                continue;
                            }
                            noleggio.setDataFine(nuovaDataFine);
                            modPeriodo = true;
                            break;
                        } catch (...) {
                            std::cout << "❌ Data non valida. Riprova.\n";
                        }
                    }
            
                    // Modifica stazione
                    std::cout << "ID stazione corrente: " << noleggio.getIdStazioneNoleggio() << "\n";
                    std::cout << "Nuovo ID stazione (Invio per mantenere): ";
                    std::getline(std::cin, input);
                    if (!input.empty()) {
                        noleggio.setIdStazioneNoleggio(std::stoi(input));
                    }
            
                    // Richiesta biciclette disponibili
                    json j = {
                        {"id_stazione_noleggio", noleggio.getIdStazioneNoleggio()},
                        {"data_inizio", noleggio.getDataInizio()},
                        {"data_fine", noleggio.getDataFine()},
                        {"id_noleggio_corrente", noleggio.getId()}
                    };
                    json response = admin.sendRequest(VisualizzaBicicletteDisponibili, j);
            
                    if (!response.is_null()) {
                        if (response.empty()) {
                            std::cout << "❌ Nessuna bicicletta disponibile in questo intervallo.\n";
                        } else {
                            std::cout << "🚲 Biciclette disponibili:\n";
                            for (const auto& b : response) {
                                std::cout << "ID: " << b["id"].get<int>()
                                          << ", Modello: " << b["modello"].get<std::string>()
                                          << ", Numero noleggi: " << b["numero_noleggi"].get<int>() << "\n";
                            }
                        }
                    } else {
                        std::cout << "❌ Errore o risposta vuota dal server.\n";
                    }
            
                    int idBiciCorrente = noleggio.getIdBicicletta();
            
                    // Modifica bicicletta
                    while (true) {
                        std::cout << "ID bicicletta corrente: " << noleggio.getIdBicicletta() << "\n";
                        std::cout << "Nuovo ID bicicletta (Invio per mantenere): ";
                        std::getline(std::cin, input);
            
                        if (!input.empty()) {
                            int nuovoId = std::stoi(input);
                            bool idValido = false;
                            for (const auto& b : response) {
                                if (b["id"].get<int>() == nuovoId) {
                                    idValido = true;
                                    break;
                                }
                            }
            
                            if (idValido) {
                                noleggio.setIdBicicletta(nuovoId);
                                break;
                            } else {
                                std::cout << "❌ ID bicicletta non valido. Mantengo il precedente.\n";
                                continue;
                            }
                        } else {
                            // Mantieni la bici attuale solo se è ancora disponibile
                            bool biciAttualeDisponibile = false;
                            for (const auto& b : response) {
                                if (b["id"].get<int>() == noleggio.getIdBicicletta()) {
                                    biciAttualeDisponibile = true;
                                    break;
                                }
                            }
            
                            if (biciAttualeDisponibile) {
                                break;
                            } else {
                                std::cout << "❌ La bicicletta attuale non è più disponibile. Inserisci un nuovo ID.\n";
                                continue;
                            }
                        }
                    }
            
                    // Ricalcolo costo se bicicletta o date sono cambiate
                    if (noleggio.getIdBicicletta() != idBiciCorrente || modPeriodo) {
                        try {
                            
                            double costoBase = noleggio.calcolaCosto(prezzo_orario);
                            auto risultato = noleggio.calcolaSconto(
                                costoBase,
                                eta_cliente,
                                noleggi_completati,
                                noleggi_attivi_programmati_annullati
                            );
                            noleggio.setCostoTotale(risultato.prezzoFinale);
                            std::cout << "✅ Costo ricalcolato per ";
                            if (noleggio.getIdBicicletta() != idBiciCorrente && modPeriodo)
                                std::cout << "nuovo modello e nuove date.\n";
                            else if (noleggio.getIdBicicletta() != idBiciCorrente)
                                std::cout << "nuovo modello.\n";
                            else
                                std::cout << "nuove date.\n";
            
                            std::cout << "💰 Nuovo costo totale scontato: " << risultato.prezzoFinale << " €\n";
                            std::cout << "🟢 Sconto applicato: " << risultato.percentualeSconto * 100 << "% - " << risultato.motivo << "\n";
                        } catch (const std::exception& e) {
                            std::cout << "❌ Errore nel calcolo del costo: " << e.what() << "\n";
                        }
                    } else {
                        std::cout << "Costo invariato (nessuna modifica a bici o date).\n";
                    }
            
                    std::cout << "✅ Modificati i campi per stato 'programmato'.\n";
            
                } else {
                    std::cout << "❌ Modifica non consentita per questo stato.\n";
                    break;
                }
            
                noleggio.setModificheEffettuate(noleggio.getModificheEffettuate() + 1);
                json jsonAggiornato = noleggio.codificaJson();
                json esito = admin.sendRequest(ModificaNoleggio, jsonAggiornato);
                //std::cout << "📤 Modifica inviata al server.\n";
                break;
            }
             
            case 3: {
                json response = admin.sendRequest(StatisticheNoleggio, json());
                std::vector<Noleggio> listaNoleggi;

                if (!response.is_null() && response.is_array()) {
                    for (const auto& elem : response) {
                        try {
                            std::time_t dataInizio = Noleggio::parseDataOra(elem["data_inizio"].get<std::string>());
                            std::time_t dataFine = Noleggio::parseDataOra(elem["data_fine"].get<std::string>());

                            Noleggio n(
                                elem["id"].get<int>(),
                                elem["id_cliente"].get<int>(),
                                elem["id_bicicletta"].get<int>(),
                                elem["id_stazione_noleggio"].get<int>(),
                                dataInizio,
                                dataFine,
                                elem["costo_totale"].get<double>(),
                                elem["modifiche_effettuate"].get<int>(),
                                Noleggio::stringToStato(elem["stato"].get<std::string>())
                               
                            );

                            listaNoleggi.push_back(n);
                        } catch (const std::exception& e) {
                            std::cerr << "❌ Errore nella conversione JSON → Noleggio: " << e.what() << std::endl;
                        }
                    }

                    // Calcolo statistiche
                    int totaleNoleggi = listaNoleggi.size();
                    int noleggiAttivi = 0;
                    int noleggiProgrammati = 0;
                    int noleggiCompletati = 0;
                    int noleggiAnnullati = 0;
                    double ricaviTotali = 0.0;

                    // Mappe per conteggi e ricavi
                    std::map<int, int> biciCount;
                    std::map<int, int> stazioneCount;
                    std::map<int, double> stazioneRicavi;

                    double durataTotaleSecondi = 0.0;

                    for (const auto& n : listaNoleggi) {
                        switch (n.getStato()) {
                            case Noleggio::attivo: noleggiAttivi++; break;
                            case Noleggio::programmato: noleggiProgrammati++; break;
                            case Noleggio::completato: noleggiCompletati++; break;
                            case Noleggio::annullato: noleggiAnnullati++; break;
                        }

                        ricaviTotali += n.getCostoTotale();

                        // Conteggi bici e stazioni
                        int idBici = n.getIdBicicletta();
                        int idStazione = n.getIdStazioneNoleggio();
                        biciCount[idBici]++;
                        stazioneCount[idStazione]++;
                        stazioneRicavi[idStazione] += n.getCostoTotale();

                        // Durata noleggio in secondi (data_fine - data_inizio)
                        if (n.getStato() == Noleggio::completato) {
                            durataTotaleSecondi += std::difftime(n.getDataFine().empty() ? 0 : Noleggio::parseDataOra(n.getDataFine()),
                                                                n.getDataInizio().empty() ? 0 : Noleggio::parseDataOra(n.getDataInizio()));
                        }
                    }

                    // Media durata noleggio (in minuti)
                    double mediaDurataMinuti = 0.0;
                    if (noleggiCompletati > 0) {
                        mediaDurataMinuti = durataTotaleSecondi / 60.0 / noleggiCompletati;
                    }

                    // Media costo noleggio
                    double mediaCosto = (totaleNoleggi > 0) ? (ricaviTotali / totaleNoleggi) : 0.0;

                    // Biciclette più noleggiate (possono essere più di una)
                    std::vector<int> biciTop;
                    int maxBiciCount = 0;
                    for (std::map<int, int>::const_iterator it = biciCount.begin(); it != biciCount.end(); ++it) {
                        if (it->second > maxBiciCount) {
                            maxBiciCount = it->second;
                            biciTop.clear();
                            biciTop.push_back(it->first);
                        } else if (it->second == maxBiciCount) {
                            biciTop.push_back(it->first);
                        }
                    }

                    // Stazioni con più noleggi (possono essere più di una)
                    std::vector<int> stazioniTopNoleggi;
                    int maxNoleggiStazione = 0;
                    for (std::map<int, int>::const_iterator it = stazioneCount.begin(); it != stazioneCount.end(); ++it) {
                        if (it->second > maxNoleggiStazione) {
                            maxNoleggiStazione = it->second;
                            stazioniTopNoleggi.clear();
                            stazioniTopNoleggi.push_back(it->first);
                        } else if (it->second == maxNoleggiStazione) {
                            stazioniTopNoleggi.push_back(it->first);
                        }
                    }

                    // Stazioni con ricavi più alti (possono essere più di una)
                    std::vector<int> stazioniTopRicavi;
                    double maxRicaviStazione = 0.0;
                    for (std::map<int, double>::const_iterator it = stazioneRicavi.begin(); it != stazioneRicavi.end(); ++it) {
                        if (it->second > maxRicaviStazione) {
                            maxRicaviStazione = it->second;
                            stazioniTopRicavi.clear();
                            stazioniTopRicavi.push_back(it->first);
                        } else if (it->second == maxRicaviStazione) {
                            stazioniTopRicavi.push_back(it->first);
                        }
                    }

                    // Stampa risultati
                    std::cout << "\n📊 Statistiche Noleggi:\n"
                            << "- Totale noleggi: " << totaleNoleggi << "\n"
                            << "- Noleggi attivi: " << noleggiAttivi << "\n"
                            << "- Noleggi Programmati: " << noleggiProgrammati << "\n"
                            << "- Noleggi completati: " << noleggiCompletati << "\n"
                            << "- Noleggi annullati: " << noleggiAnnullati << "\n"
                            << "- Ricavi totali: €" << ricaviTotali << "\n"
                            << "- Media durata noleggio: " << mediaDurataMinuti << " minuti\n"
                            << "- Media costo noleggio: €" << mediaCosto << "\n";

                    std::cout << "- Biciclette più noleggiate (ID): ";
                    for (size_t i = 0; i < biciTop.size(); ++i) {
                        std::cout << biciTop[i];
                        if (i < biciTop.size() - 1)
                            std::cout << ", ";
                    }
                    std::cout << " (" << maxBiciCount << " noleggi)\n";

                    std::cout << "- Stazioni con più noleggi (ID): ";
                    for (size_t i = 0; i < stazioniTopNoleggi.size(); ++i) {
                        std::cout << stazioniTopNoleggi[i];
                        if (i < stazioniTopNoleggi.size() - 1)
                            std::cout << ", ";
                    }
                    std::cout << " (" << maxNoleggiStazione << " noleggi)\n";

                    std::cout << "- Stazioni con ricavi più alti (ID): ";
                    for (size_t i = 0; i < stazioniTopRicavi.size(); ++i) {
                        std::cout << stazioniTopRicavi[i];
                        if (i < stazioniTopRicavi.size() - 1)
                            std::cout << ", ";
                    }
                    std::cout << " (€" << maxRicaviStazione << ")\n";

                } else {
                    std::cerr << "❌ Risposta JSON non valida o nulla per statistiche.\n";
                }
                break;
            }

            case 4:
                std::cout << "Tornando al menu principale...\n";
                return;

            default:
                std::cout << "Opzione non valida. Riprova.\n";
                break;
        }
    }
}
void ModeraNuoveRecensioni() {
    std::cout << "\n--- 🔍 MODERAZIONE NUOVE RECENSIONI ---" << std::endl;
    std::cout << "Recupero le recensioni da moderare..." << std::endl;

    // Chiama Admin per recuperare le recensioni in attesa dal server Go
    json reviews = admin.sendRequest(TypeRequest::GoGetNuoveRecensioni);

    if (reviews.empty() || !reviews.is_array()) {
        std::cout << "✅ Nessuna nuova recensione in attesa di moderazione al momento." << std::endl;
        return;
    }

    std::cout << "Trovate " << reviews.size() << " nuove recensioni da moderare." << std::endl;

    for (auto& review : reviews) {
        std::cout << "\n-------------------------------------------------" << std::endl;
        std::cout << "📄 Dettagli Recensione:" << std::endl;
        std::cout << "  Id: " << review["id"] << std::endl;
        std::cout << "  Id Cliente: " << review["idCliente"] << std::endl;
        std::cout << "  Id Noleggio: " << review["idNoleggio"] << std::endl;
        std::cout << "  Id Modello: " << review["idModello"] << std::endl;
        std::cout << "  Voto: " << review["voto"] << std::endl;
        std::cout << "  Testo: " << review["testo"] << std::endl;

        // Esegue i controlli automatici tramite la classe Admin
        bool passedAutoChecks = admin.validateReviewContentForAdmin(review);
        std::string choiceStr;
        bool validInput = false;

        if (!passedAutoChecks) {
            std::cout << "\n🚫 **VALIDAZIONE AUTOMATICA: FALLITA**" << std::endl;
            std::cout << "   (Motivo: Contenuto potenzialmente problematico/spam o formattazione errata)" << std::endl;
            std::cout << "   Vuoi comunque **APPROVARE** la recensione (si) o **RIFIUTARLA** (no)? ";
        } else {
            std::cout << "\n✅ **VALIDAZIONE AUTOMATICA: SUPERATA**" << std::endl;
            std::cout << "   Vuoi **APPROVARE** la recensione (si) o **RIFIUTARLA** (no)? ";
        }

        do {
            std::cin >> choiceStr;
            std::transform(choiceStr.begin(), choiceStr.end(), choiceStr.begin(), ::tolower);
            if (choiceStr == "si" || choiceStr == "no") {
                validInput = true;
            } else {
                std::cout << "Input non valido. Inserisci 'si' o 'no': ";
            }
            std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n'); // Pulisce il buffer
        } while (!validInput);

        bool approved = (choiceStr == "si");
        std::string rejectReason = "";

        if (!approved) {
            do {
                std::cout << "✍️ Inserisci il motivo del rifiuto: ";
                std::getline(std::cin, rejectReason);
                if (rejectReason.empty()) {
                    std::cout << "⚠️ Il motivo del rifiuto non può essere vuoto." << std::endl;
                }
            } while (rejectReason.empty());
            std::cout << "❌ Recensione respinta." << std::endl;
        } else {
            std::cout << "✅ Recensione approvata." << std::endl;
        }
        // Invia la decisione di moderazione tramite la classe Admin
        // Passiamo 'true' per isNewReview perché stiamo moderando nuove recensioni
        bool success = admin.sendReviewDecision(review["id"].get<int>(), approved, rejectReason, review, true);

        if (success) {
            std::cout << "👍 Decisione inviata con successo per la recensione con Id: " << review["id"] << std::endl;
        } else {
            std::cerr << "👎 Errore nell'invio della decisione per la recensione ID: " << review["id"] << ". Riprova." << std::endl;

        }
        std::cout << "-------------------------------------------------" << std::endl;
    }
    std::cout << "\n--- Moderazione nuove recensioni completata. ---" << std::endl;
}

// Funzione per gestire la moderazione delle RECENSIONI MODIFICATE in attesa
void ModeraRecensioniModificate() {
    std::cout << "\n--- 🔍 MODERAZIONE RECENSIONI MODIFICATE ---" << std::endl;
    std::cout << "Recupero le recensioni modificate da moderare..." << std::endl;

    // Chiama Admin per recuperare le recensioni modificate in attesa dal server Go
    json reviews = admin.sendRequest(TypeRequest::GoGetRecensioniModificate);

    if (reviews.empty() || !reviews.is_array()) {
        std::cout << "✅ Nessuna recensione modificata in attesa di moderazione al momento." << std::endl;
        return;
    }

    std::cout << "Trovate " << reviews.size() << " recensioni modificate da moderare." << std::endl;

    for (auto& review : reviews) {
        std::cout << "\n-------------------------------------------------" << std::endl;
        std::cout << "📄 Dettagli Recensione Modificata:" << std::endl;
        std::cout << "  Id: " << review["id"] << std::endl;
        std::cout << "  Id Cliente: " << review["idCliente"] << std::endl;
        std::cout << "  Id Noleggio: " << review["idNoleggio"] << std::endl;
        std::cout << "  Id Modello: " << review["idModello"] << std::endl;
        std::cout << "  Voto: " << review["voto"] << std::endl;
        std::cout << "  Testo: " << review["testo"] << std::endl;

        // Esegue i controlli automatici tramite la classe Admin
        bool passedAutoChecks = admin.validateReviewContentForAdmin(review);
        std::string choiceStr;
        bool validInput = false;

        if (!passedAutoChecks) {
            std::cout << "\n🚫 **VALIDAZIONE AUTOMATICA: FALLITA**" << std::endl;
            std::cout << "   (Motivo: Contenuto potenzialmente problematico/spam o formattazione errata)" << std::endl;
            std::cout << "   Vuoi comunque **APPROVARE** la recensione (si) o **RIFIUTARLA** (no)? ";
        } else {
            std::cout << "\n✅ **VALIDAZIONE AUTOMATICA: SUPERATA**" << std::endl;
            std::cout << "   Vuoi **APPROVARE** la recensione (si) o **RIFIUTARLA** (no)? ";
        }

        do {
            std::cin >> choiceStr;
            std::transform(choiceStr.begin(), choiceStr.end(), choiceStr.begin(), ::tolower);
            if (choiceStr == "si" || choiceStr == "no") {
                validInput = true;
            } else {
                std::cout << "Input non valido. Inserisci 'si' o 'no': ";
            }
            std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n'); // Pulisce il buffer
        } while (!validInput);

        bool approved = (choiceStr == "si");
        std::string rejectReason = "";

        if (!approved) {
            do {
                std::cout << "✍️ Inserisci il motivo del rifiuto: ";
                std::getline(std::cin, rejectReason);
                if (rejectReason.empty()) {
                    std::cout << "⚠️ Il motivo del rifiuto non può essere vuoto." << std::endl;
                }
            } while (rejectReason.empty());
            std::cout << "❌ Recensione respinta." << std::endl;
        } else {
            std::cout << "✅ Recensione approvata." << std::endl;
        }

        // Invia la decisione di moderazione tramite la classe Admin
        // Passiamo 'false' per isNewReview perché stiamo moderando recensioni modificate
        bool success = admin.sendReviewDecision(review["id"].get<int>(), approved, rejectReason, review, false);

        if (success) {
            std::cout << "👍 Decisione inviata con successo per la recensione ID: " << review["id"] << std::endl;
        } else {
            std::cerr << "👎 Errore nell'invio della decisione per la recensione ID: " << review["id"] << ". Riprova." << std::endl;
           
        }
        std::cout << "-------------------------------------------------" << std::endl;
    }
    std::cout << "\n--- Moderazione recensioni modificate completata. ---" << std::endl;
}

void gestioneRecensioni(Admin& admin) {
    int scelta = 0;

    while (true) {
        std::cout << "\n--- Gestione Recensioni ---\n";
        std::cout << "1. Modera nuove recensioni\n";
        std::cout << "2. Modera recensioni da modificare\n";
        std::cout << "3. Visualizza tutte le recensioni dei clienti\n";
        std::cout << "4. Torna al menu principale\n";
        std::cout << "Seleziona un'opzione: ";
        std::cin >> scelta;
        std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');

        switch (scelta) {
            case 1:
               ModeraNuoveRecensioni();
                break;

            case 2:
              ModeraRecensioniModificate();
                break;

            case 3: {
                json response = admin.sendRequest(VisualizzaTutteRecensioni, json());
                if (!response.is_null() && response.is_array()) {
                    for (const auto& recensione : response) {
                        try {
                            int id = recensione["id"].get<int>();
                            int id_noleggio = recensione["id_noleggio"].get<int>();
                            int id_cliente = recensione["id_cliente"].get<int>();
                            int id_modello = recensione["id_modello"].get<int>();
                            std::string testo = recensione["testo"].get<std::string>();
                            int voto = recensione["voto"].get<int>();
                            std::string data_recensione = recensione["data_recensione"].get<std::string>();

                            // Stampa le informazioni della recensione
                            std::cout << "ID: " << id
                                      << ", ID Noleggio: " << id_noleggio
                                      << ", ID Cliente: " << id_cliente
                                      << ", ID Modello: " << id_modello
                                      << ", Testo: " << testo
                                      << ", Voto: " << voto
                                      << ", Data: " << data_recensione << "\n";
                        } catch (const std::exception& e) {
                            std::cerr << "❌ Errore nel parsing della recensione: " << e.what() << "\n";
                        }
                    }
                } else {        
                    std::cerr << "❌ Nessuna recensione trovata.\n";
                }
                
                break;  
            }
              case 4:
                std::cout << "Tornando al menu principale...\n";
                return;

            default:
                std::cout << "Opzione non valida. Riprova.\n";
                break;      
    }
  }
}

void menu() {
   // Admin admin;
    int scelta = 0;

    while (scelta != 6) {  // Ciclo principale del menu
        std::cout << "\n--- Menù di Gestione Amministratore ---\n";
        std::cout << "1. Gestione Flotta Biciclette\n";
        std::cout << "2. Gestione Stazioni\n";
        std::cout << "3. Gestione Manutenzione\n";
        std::cout << "4. Gestione Noleggi\n";
        std::cout << "5. Gestisci recensioni in arrivo\n";
        std::cout << "6. Esci\n";
        std::cout << "Seleziona un'opzione: ";
        std::cin >> scelta;
        std::cin.ignore(std::numeric_limits<std::streamsize>::max(), '\n');

        switch (scelta) {
            case 1:
                gestioneFlotta(admin);  // Vai alla gestione della flotta
                break;
            case 2: {
                gestioneStazioni(admin);
                break;
            }
            case 3:{
                gestioneManutenzione(admin);  // Vai alla gestione della manutenzione
                break;
            }
            case 4:{
                gestioneNoleggi(admin);
                break;
            }
            case 5: {
            gestioneRecensioni(admin);  // Vai alla gestione delle recensioni
            break;
            }
              case 6:
                std::cout << "Uscita dal sistema.\n";
                break;
            default:
                std::cout << "Opzione non valida. Riprova.\n";
                break;
            }
        }  // Fine ciclo principale
    }

