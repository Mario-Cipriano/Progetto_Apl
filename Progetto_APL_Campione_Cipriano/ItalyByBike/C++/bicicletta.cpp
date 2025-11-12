#include "bicicletta.h"
#include <iostream>
#include <stdexcept>


// Costruttore senza ID
Bicicletta::Bicicletta(const std::string& modello, const std::string& stazione, StatoBicicletta stato, int numero_noleggi)
    : id(-1), modello(modello), stazione(stazione), stato(stato),numero_noleggi(numero_noleggi){}

// Costruttore con ID
Bicicletta::Bicicletta(int id, const std::string& modello, const std::string& stazione, StatoBicicletta stato,int numero_noleggi)
    : id(id), modello(modello), stazione(stazione), stato(stato),numero_noleggi(numero_noleggi) {}

Bicicletta::Bicicletta(int id) : id(id), modello(""), stazione(""), stato(StatoBicicletta::disponibile), numero_noleggi(0) {}

int Bicicletta::getId() const {
    return id;
}

std::string Bicicletta::getModello() const {
    return modello;
}

std::string Bicicletta::getStazione() const {
    return stazione;
}

StatoBicicletta Bicicletta::getStato() const {
    return stato;
}

int Bicicletta::getNumeroNoleggi() const {
    return numero_noleggi;
}

void Bicicletta::setStato(StatoBicicletta nuovoStato) {
    stato = nuovoStato;
}

void Bicicletta::setStazione(const std::string& stazione) {
    this->stazione = stazione;
}

// Incrementa il numero di noleggi
void Bicicletta::incrementaNoleggi() {
    numero_noleggi++;
}


// Metodo per stampare le informazioni
void Bicicletta::printInfo() const {
    std::cout << "ID: " << id 
              << ", Modello: " << modello 
              << ", Stazione: " << stazione 
              << ", Stato: " << statoToString(stato)
              << ", Numero di noleggi: " << numero_noleggi
              << "\n";
}

// Metodo statico per convertire StatoBicicletta in stringa
std::string Bicicletta::statoToString(StatoBicicletta stato) {
    switch (stato) {
        case StatoBicicletta::disponibile: return "disponibile";
        case StatoBicicletta::in_manutenzione: return "In Manutenzione";
        case StatoBicicletta::prenotata: return "prenotata";
        case StatoBicicletta::noleggiata: return "noleggiata";
        default: return "Sconosciuto";
    }
}

StatoBicicletta Bicicletta::stringToStato(std::string stato) {
    if(stato=="disponibile") return StatoBicicletta::disponibile;
    else if(stato=="in_manutenzione") return StatoBicicletta::in_manutenzione;
    else if(stato=="prenotata") return StatoBicicletta::prenotata;
    else if(stato=="noleggiata")  return StatoBicicletta::noleggiata;
    else return StatoBicicletta::sconosciuto;
}


json Bicicletta::codificaJson() const {
    //controllo sullo stato bicicletta
    json j;
    // if stato . . .
      if (id != -1 && modello.empty() && stazione.empty()) {
        j["id"] = id;
    } else {
      j["modello"] = modello;
      j["stazione"] = stazione;
      j["stato"]= statoToString(stato);
      j["numero_noleggi"] = numero_noleggi;
    }
      return j;
}

