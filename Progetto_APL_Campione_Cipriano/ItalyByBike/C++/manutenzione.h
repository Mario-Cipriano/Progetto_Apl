// Manutenzione.h
#ifndef MANUTENZIONE_H
#define MANUTENZIONE_H

#include <string>
#include <ctime>
#include <sstream>
#include <iostream>
#include <iomanip>
#include "json.hpp"
using json = nlohmann::json;

class Manutenzione {
public:
    enum Stato { in_corso, completata };

private:
    int id;
    int id_bicicletta;
    std::string descrizione;
    std::time_t data_inizio;
    std::time_t data_fine;
    Stato stato;

    // Metodo di supporto per ottenere la data in formato leggibile
    std::string formattaData(std::time_t data) const;

public:
    // Costruttore
    Manutenzione(int id_manutenzione);
    Manutenzione(int id_bici, const std::string& desc,std::time_t dataFine);
    Manutenzione(int id_manutenzione,int id_bici,const std::string& desc,std::time_t data_inizio,std::time_t data_fine,Stato stato);
    
    // Getters
    int getId() const;
    int getIdBicicletta() const;
    std::string getDescrizione() const;
    std::string getDataInizio() const;
    std::string getDataFine() const;
    Stato getStato() const;
    json codificaJson() const;
    json codificaJsonAggiunta() const;
    json codificaJsonCompletamento() const;
    static std::string statoToString(Stato stato);
    static Stato stringToStato(const std::string& statoStr);
    // Setters
    void setDataInizio(std::time_t data);
    void setDataFine(std::time_t data);
    void setStato(Stato stato);

    void printInfo() const;
    static std::time_t parseDataOra(const std::string& dataStr);
    
    // Metodo per completare la manutenzione
    void completaManutenzione();
};

#endif