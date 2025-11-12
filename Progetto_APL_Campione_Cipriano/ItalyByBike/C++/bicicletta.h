#ifndef BICICLETTA_H
#define BICICLETTA_H

#include <string>
#include "json.hpp"
using json = nlohmann::json;


enum class StatoBicicletta { disponibile, in_manutenzione, prenotata ,noleggiata, sconosciuto };


class Bicicletta {
private:
    int id;
    std::string modello;
    std::string stazione;
    StatoBicicletta stato;
    int numero_noleggi;

public:
    Bicicletta(const std::string& modello, const std::string& stazione, StatoBicicletta stato = StatoBicicletta::disponibile,int numero_noleggi=0);
    Bicicletta(int id, const std::string& modello, const std::string& stazione, StatoBicicletta stato = StatoBicicletta::disponibile,int numero_noleggi=0);
    Bicicletta(int id);

    int getId() const;
    std::string getModello() const;
    std::string getStazione() const;
    StatoBicicletta getStato() const;
    int getNumeroNoleggi() const; 

    void setStato(StatoBicicletta nuovoStato);
    void setStazione(const std::string& stazione);
    // Incrementa il numero di noleggi
    void incrementaNoleggi();
    void printInfo() const;
     // Metodi di conversione statici
    json codificaJson() const;
    static std::string statoToString(StatoBicicletta stato);
    static StatoBicicletta stringToStato(std::string stato);
};

#endif // BICICLETTA_H
