#ifndef STAZIONE_H
#define STAZIONE_H

#include <string>
#include "json.hpp"
using json = nlohmann::json;

class Stazione {
private:
    int id;
    std::string nome_stazione;
    std::string indirizzo;
    int capacita_max;

public:
    Stazione(const std::string& nome_stazione, const std::string& indirizzo); // default 10
    Stazione(const std::string& nome_stazione);
    Stazione(int id);
    int getCapacitaMax() const; 
    std::string getNome() const;
    std::string getIndirizzo() const;
    json codificaJson() const;
};

#endif // STAZIONE_H
