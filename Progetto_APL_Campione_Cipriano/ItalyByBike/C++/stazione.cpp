#include "stazione.h"
#include <iostream>
#include <stdexcept>


//Stazione::Stazione(const std::string& nome_stazione, const std::string& indirizzo,int capacita_max)
    //:id(-1),nome_stazione(nome_stazione), indirizzo(indirizzo),capacita_max(capacita_max) {}

Stazione::Stazione(const std::string& nome_stazione, const std::string& indirizzo)
    :id(-1),nome_stazione(nome_stazione), indirizzo(indirizzo),capacita_max(10) {}

Stazione::Stazione(const std::string& nome_stazione)
    : id(-1), nome_stazione(nome_stazione), indirizzo(""), capacita_max(10) {}

Stazione::Stazione(int id) : id(id), nome_stazione(""), indirizzo(""),capacita_max(10){}

std::string Stazione::getNome() const {
    return nome_stazione;
}

std::string Stazione::getIndirizzo() const {
    return indirizzo;
}

int Stazione::getCapacitaMax() const {
    return capacita_max;
}

json Stazione::codificaJson() const {
    //controllo sullo stato bicicletta
     // if stato . . .
      // Controllo se il nome della stazione non è vuoto, usa il costruttore con solo il nome
      json j;

      if (id != -1 && nome_stazione.empty() && indirizzo.empty()) {
          j["id"] = id;
      } else {
          j["nome_stazione"] = nome_stazione;
          j["indirizzo"] = indirizzo;
          j["capacita_max"] = capacita_max;
      }
  
      return j; 
}

