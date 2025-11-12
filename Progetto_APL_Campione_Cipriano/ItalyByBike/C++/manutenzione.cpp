// Manutenzione.cpp
#define _GNU_SOURCE
#include "manutenzione.h"
#include <ctime>
#include <iomanip>
#include <sstream>


// Costruttore
Manutenzione::Manutenzione(int id_bici, const std::string& desc,std::time_t data_fine)
    : id_bicicletta(id_bici), descrizione(desc), stato(in_corso),data_fine(data_fine) {
    data_inizio = std::time(nullptr);
}

// Costruttore con solo ID manutenzione
Manutenzione::Manutenzione(int id_manutenzione) 
    : id(id_manutenzione), id_bicicletta(0), stato(in_corso), data_inizio(0), data_fine(0) {
    descrizione = "N/D"; // Imposta descrizione predefinita
}

Manutenzione::Manutenzione(int id_manutenzione,int id_bici,const std::string& desc,std::time_t data_inizio,std::time_t data_fine,Stato stato)
: id(id_manutenzione),id_bicicletta(id_bici),descrizione(desc),data_inizio(data_inizio),data_fine(data_fine),stato(stato) {}


// Metodo per formattare la data in stringa locale
std::string Manutenzione::formattaData(std::time_t data) const {
    if (data == 0) return "N/A";
    std::tm* tm_info = std::gmtime(&data);
    std::ostringstream oss;
    oss << std::put_time(tm_info, "%Y-%m-%d %H:%M:%S");
    return oss.str();
}

// Getters
int Manutenzione::getId() const { return id; }
int Manutenzione::getIdBicicletta() const { return id_bicicletta; }
std::string Manutenzione::getDescrizione() const { return descrizione; }
std::string Manutenzione::getDataInizio() const { return formattaData(data_inizio); }
std::string Manutenzione::getDataFine() const { return formattaData(data_fine); }
Manutenzione::Stato Manutenzione::getStato() const { return stato; }

// Setters
void Manutenzione::setDataInizio(std::time_t data) {data_inizio = data;}
void Manutenzione::setDataFine(std::time_t data) { data_fine = data; }
void Manutenzione::setStato(Stato new_stato) { stato = new_stato; }

// Metodo per completare la manutenzione
void Manutenzione::completaManutenzione() {
    stato = completata;
}


// Metodo statico per convertire Stato in stringa
std::string Manutenzione::statoToString(Stato stato) {
    switch (stato) {
        case Manutenzione::in_corso: return "in_corso";
        case Manutenzione::completata: return "completata";
        default: return "Sconosciuto";
    }
}

Manutenzione::Stato Manutenzione::stringToStato(const std::string& statoStr) {
    if (statoStr == "in_corso") return in_corso;
    else if (statoStr == "completata") return completata;
    else throw std::invalid_argument("Stato non valido");
}

void Manutenzione::printInfo() const {
    std::cout << " Id: " << id 
              << ",Id Bicicletta: " << id_bicicletta
              << ", Descrizione: " << descrizione
              << ", Data Inizio: " << getDataInizio()
              << ", Data Fine: " << getDataFine()
              << ", Stato: " << statoToString(stato)
              << "\n";
}

std::time_t Manutenzione::parseDataOra(const std::string& dataStr) {
    std::tm tm = {};
    std::istringstream ss(dataStr);
    ss >> std::get_time(&tm, "%Y-%m-%d %H:%M:%S");
    if (ss.fail()) {
        throw std::runtime_error("Formato data non valido: " + dataStr);
    }
   return timegm(&tm);
}


json Manutenzione::codificaJsonAggiunta() const {
    json j;
    j["id_bicicletta"] = id_bicicletta;
    j["descrizione"] = descrizione;
    j["data_fine"] = getDataFine();  // restituisce già stringa nel formato corretto
    return j;
}

json Manutenzione::codificaJsonCompletamento() const {
    json j;
    j["id"] = id;
    return j;
}

json Manutenzione::codificaJson() const {
    json j;
     // Se id è -1, includi anche l'ID della manutenzione
     if (id != -1) {
        j["id"] = id;
    } else { 
     j["id_bicicletta"]= id_bicicletta;
     j["descrizione"]=  descrizione;
     j["stato"]= statoToString(stato);
     j["data_inizio"]=getDataInizio();
     j["data_fine"]= getDataFine();
    }
     return j;
}

