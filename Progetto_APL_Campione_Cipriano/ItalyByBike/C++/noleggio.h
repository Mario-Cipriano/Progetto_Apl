#ifndef NOLEGGIO_H
#define NOLEGGIO_H

#include <string>
#include <ctime>
#include <sstream>
#include <iostream>
#include <iomanip>
#include "json.hpp"

using json = nlohmann::json;

struct RisultatoSconto {
    double prezzoFinale;
    double percentualeSconto;
    std::string motivo;
};

class Noleggio {

struct RisultatoSconto {
    double prezzoFinale;
    double percentualeSconto;
    std::string motivo;
    };
    
public:
    enum Stato { attivo, programmato, completato, annullato };

private:
    int id;
    int id_cliente;
    int id_bicicletta;
    int id_stazione_noleggio;
    std::time_t data_inizio;
    std::time_t data_fine;
    double costo_totale;
    int modifiche_effettuate; 
    Stato stato;
  

    std::string formattaData(std::time_t data) const;

public:
    // Costruttori
    Noleggio(int id);
    Noleggio(int id_cliente, int id_bicicletta, int id_stazione, std::time_t data_fine, double costo_totale);
    Noleggio(int id, int id_cliente, int id_bicicletta, int id_stazione,
             std::time_t data_inizio, std::time_t data_fine, double costo_totale, int modifiche_effettuate,Stato stato); 

    // Getters
    int getId() const;
    int getIdCliente() const;
    int getIdBicicletta() const;
    int getIdStazioneNoleggio() const;
    std::string getDataInizio() const;
    std::string getDataFine() const;
    double getCostoTotale() const;
    int getModificheEffettuate() const; // ✅ Getter nuovo
    Stato getStato() const;
   

    // Setters
    void setDataInizio(std::time_t data);
    void setDataFine(std::time_t data);
    void setStato(Stato s);
    void setCostoTotale(double costo);
    void setModificheEffettuate(int modifiche); // ✅ Setter nuovo
    void setIdBicicletta(int id);
    void setIdStazioneNoleggio(int id);

    // Utility
    double calcolaCosto(double prezzoOrario) const;
    void printInfo() const;
    static std::string statoToString(Stato stato);
    static Stato stringToStato(const std::string& statoStr);
    static std::time_t parseDataOra(const std::string& dataStr);
    RisultatoSconto calcolaSconto(double prezzoBase,int etaCliente,int noleggiCompletati,int noleggiAttiviProgrammatiAnnullati) const;

    // Codifica JSON
    json codificaJson() const;
    json codificaJsonAggiunta() const;
    json codificaJsonModifica() const;
    json codificaJsonSoloId() const;
};

#endif // NOLEGGIO_H





  
