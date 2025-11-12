#include "modelloBicicletta.h"
#include <iostream>

// Costruttore completo con ID
ModelloBicicletta::ModelloBicicletta(int id, const std::string& nome, const std::string& codiceModello, double prezzoOrario)
    : id(id), nome(nome), codiceModello(codiceModello), prezzoOrario(prezzoOrario) {}

// Costruttore senza ID (per nuovi modelli che ancora non sono nel database)
ModelloBicicletta::ModelloBicicletta(const std::string& nome, const std::string& codiceModello, double prezzoOrario)
    : id(-1), nome(nome), codiceModello(codiceModello), prezzoOrario(prezzoOrario) {}


    
// Getter
int ModelloBicicletta::getId() const {
    return id;
}

std::string ModelloBicicletta::getNome() const {
    return nome;
}

std::string ModelloBicicletta::getCodiceModello() const {
    return codiceModello;
}

double ModelloBicicletta::getPrezzoOrario() const {
    return prezzoOrario;
}

// Setter
void ModelloBicicletta::setNome(const std::string& nome) {
    this->nome = nome;
}

void ModelloBicicletta::setCodiceModello(const std::string& codiceModello) {
    this->codiceModello = codiceModello;
}

void ModelloBicicletta::setPrezzoOrario(double prezzoOrario) {
    this->prezzoOrario = prezzoOrario;
}

// Metodo per stampare i dettagli del modello
void ModelloBicicletta::printInfo() const {
    std::cout << "ID: " << id
              << ", Nome: " << nome
              << ", Codice Modello: " << codiceModello
              << ", Prezzo Orario: " << prezzoOrario << " €/ora"
              << "\n";
}
