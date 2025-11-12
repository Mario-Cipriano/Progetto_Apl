#include "noleggio.h"
#include "bicicletta.h"
#include "modelloBicicletta.h"
#include <iostream>
#include <iomanip>
#include <sstream>
#include <stdexcept>
#include <ctime>
#include <algorithm> 





// Costruttore per ID solo
Noleggio::Noleggio(int id)
    : id(id), id_cliente(0), id_bicicletta(0), id_stazione_noleggio(0),
      data_inizio(0), data_fine(0), costo_totale(0.0),modifiche_effettuate(0),stato(attivo){}

// Costruttore per inserimento
Noleggio::Noleggio(int id_cliente, int id_bicicletta, int id_stazione, std::time_t data_fine, double costo)
    : id_cliente(id_cliente), id_bicicletta(id_bicicletta), id_stazione_noleggio(id_stazione),
      data_inizio(std::time(nullptr)), data_fine(data_fine), costo_totale(costo),modifiche_effettuate(0),stato(attivo){}

// Costruttore completo
Noleggio::Noleggio(int id, int id_cliente, int id_bicicletta, int id_stazione,
                   std::time_t data_inizio, std::time_t data_fine, double costo,
                   int modifiche,Stato stato)
    : id(id), id_cliente(id_cliente), id_bicicletta(id_bicicletta),
      id_stazione_noleggio(id_stazione), data_inizio(data_inizio),
      data_fine(data_fine), costo_totale(costo),modifiche_effettuate(modifiche),stato(stato){}
      

std::string Noleggio::formattaData(std::time_t data) const {
    if (data == 0) return "N/A";
    std::tm* tm_info = std::gmtime(&data);
    std::ostringstream oss;
    oss << std::put_time(tm_info, "%Y-%m-%d %H:%M:%S");
    return oss.str();
}

// Getters
int Noleggio::getId() const { return id; }
int Noleggio::getIdCliente() const { return id_cliente; }
int Noleggio::getIdBicicletta() const { return id_bicicletta; }
int Noleggio::getIdStazioneNoleggio() const { return id_stazione_noleggio; }
std::string Noleggio::getDataInizio() const { return formattaData(data_inizio); }
std::string Noleggio::getDataFine() const { return formattaData(data_fine); }
double Noleggio::getCostoTotale() const { return costo_totale; }
Noleggio::Stato Noleggio::getStato() const { return stato; }
int Noleggio::getModificheEffettuate() const { return modifiche_effettuate; }

// Setters
void Noleggio::setDataInizio(std::time_t data) { data_inizio = data; }
void Noleggio::setDataFine(std::time_t data) { data_fine = data; }
void Noleggio::setStato(Stato s) { stato = s; }
void Noleggio::setCostoTotale(double costo) { costo_totale = costo;}
void Noleggio::setModificheEffettuate(int modifiche) { modifiche_effettuate = modifiche; }
void Noleggio::setIdBicicletta(int id) {id_bicicletta = id;}
void Noleggio::setIdStazioneNoleggio(int id) {id_stazione_noleggio = id;}

// Print info
void Noleggio::printInfo() const {
    std::cout << "Noleggio ID: " << id << "\n"
              << "Cliente: " << id_cliente << "\n"
              << "Bicicletta: " << id_bicicletta << "\n"
              << "Stazione di noleggio: " << id_stazione_noleggio << "\n"
              << "Data di inizio: " << getDataInizio() << "\n"
              << "Data di fine: " << getDataFine() << "\n"
              << "Costo totale: €" << costo_totale << "\n"
              << "Stato: " << statoToString(stato) << "\n"
              << "Modifiche effettuate: " << modifiche_effettuate << "\n\n";
}



    

// Stato <-> Stringa
std::string Noleggio::statoToString(Stato stato) {
    switch (stato) {
        case attivo: return "attivo";
        case programmato: return "programmato";
        case completato: return "completato";
        case annullato: return "annullato";
        default: return "sconosciuto";
    }
}

Noleggio::Stato Noleggio::stringToStato(const std::string& statoStr) {
    if (statoStr == "attivo") return attivo;
    if (statoStr == "programmato") return programmato;
    if (statoStr == "completato") return completato;
    if (statoStr == "annullato") return annullato;
    throw std::invalid_argument("Stato non valido: " + statoStr);
}
//calcolaCosto
double Noleggio::calcolaCosto(double prezzoOrario) const {
    if (data_fine <= data_inizio) {
        throw std::logic_error("La data di fine è precedente o uguale alla data di inizio.");
    }

    double ore = std::difftime(data_fine, data_inizio) / 3600.0;
    return ore * prezzoOrario;
}

// Data parsing
std::time_t Noleggio::parseDataOra(const std::string& dataStr) {
    std::tm tm = {};
    std::istringstream ss(dataStr);
    ss >> std::get_time(&tm, "%Y-%m-%d %H:%M:%S");
    if (ss.fail()) {
        throw std::runtime_error("Formato data non valido: " + dataStr);
    }
    return timegm(&tm);
}

Noleggio::RisultatoSconto Noleggio::calcolaSconto(
    double prezzoBase,
    int etaCliente,
    int noleggiCompletati,
    int noleggiAttiviProgrammatiAnnullati
) const
{
    // Sconto per età
    double ageDiscount = 0.0;
    std::string ageReason;

    if (etaCliente < 18) {
        ageDiscount = 0.20;
        ageReason = "Sconto Under 18";
    }
    else if (etaCliente >= 18 && etaCliente <= 25) {
        ageDiscount = 0.10;
        ageReason = "Sconto Giovani 18-25";
    }
    else if (etaCliente >= 65) {
        ageDiscount = 0.15;
        ageReason = "Sconto Anziani";
    }

    // Sconto fedeltà
    double loyaltyDiscount = 0.0;
    std::string loyaltyReason;

    if (noleggiCompletati >= 10) {
        loyaltyDiscount = 0.20;
        loyaltyReason = "Sconto Fedeltà (10+ Noleggi)";
    }
    else if (noleggiCompletati >= 6) {
        loyaltyDiscount = 0.15;
        loyaltyReason = "Sconto Fedeltà (5+ Noleggi)";
    }
    else if (noleggiCompletati >= 4) {
        loyaltyDiscount = 0.10;
        loyaltyReason = "Sconto Fedeltà (3-4 Noleggi)";
    }

    // Sconto Benvenuto
    double welcomeDiscount = 0.0;
    std::string welcomeReason;

    if ((noleggiCompletati + noleggiAttiviProgrammatiAnnullati) == 0) {
        welcomeDiscount = 0.25;
        welcomeReason = "Sconto Benvenuto (Primo Noleggio)";
    }

    // Miglior sconto
    double bestDiscount = ageDiscount;
    std::string bestReason = ageReason;

    if (loyaltyDiscount > bestDiscount) {
        bestDiscount = loyaltyDiscount;
        bestReason = loyaltyReason;
    }
    if (welcomeDiscount > bestDiscount) {
        bestDiscount = welcomeDiscount;
        bestReason = welcomeReason;
    }

    if (bestDiscount == 0.0) {
        bestReason = "Nessun Sconto Applicato";
    }

    double prezzoFinale = prezzoBase * (1.0 - bestDiscount);
    if (prezzoFinale < 0.0) prezzoFinale = 0.0;

    RisultatoSconto risultato;
    risultato.prezzoFinale = prezzoFinale;
    risultato.percentualeSconto = bestDiscount;
    risultato.motivo = bestReason;

    return risultato;
}

// JSON completo
json Noleggio::codificaJson() const {
    json j;
    j["id"] = id;
    j["id_cliente"] = id_cliente;
    j["id_bicicletta"] = id_bicicletta;
    j["id_stazione_noleggio"] = id_stazione_noleggio;
    j["data_inizio"] = getDataInizio();
    j["data_fine"] = getDataFine();
    j["costo_totale"] = costo_totale;
    j["stato"] = statoToString(stato);
    j["modifiche_effettuate"] = modifiche_effettuate;
    return j;
}

// JSON per modifica noleggio
json Noleggio::codificaJsonModifica() const {
    json j;
    j["id"] = id;
    j["data_fine"] = getDataFine();
    j["stato"] = statoToString(stato);
    j["modifiche_effettuate"] = modifiche_effettuate;
    return j;
}

// JSON per aggiunta
json Noleggio::codificaJsonAggiunta() const {
    json j;
    j["id_cliente"] = id_cliente;
    j["id_bicicletta"] = id_bicicletta;
    j["id_stazione_noleggio"] = id_stazione_noleggio;
    j["data_fine"] = getDataFine(); // opzionale se calcolata lato server
    j["costo_totale"] = costo_totale;
    j["modifiche_effettuate"] = modifiche_effettuate;
    return j;
}

json Noleggio::codificaJsonSoloId() const {
    json j;
    j["id"] = id;
    return j;
}