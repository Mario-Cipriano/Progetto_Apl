#ifndef MODELLOBICICLETTA_H
#define MODELLOBICICLETTA_H

#include <string>

class ModelloBicicletta {
private:
    int id;
    std::string nome;
    std::string codiceModello; // Codice unico del modello
    double prezzoOrario;       // Prezzo per ora di utilizzo

public:
    // Costruttori
    ModelloBicicletta(int id, const std::string& nome, const std::string& codiceModello, double prezzoOrario);
    ModelloBicicletta(const std::string& nome, const std::string& codiceModello, double prezzoOrario);

    // Getter
    int getId() const;
    std::string getNome() const;
    std::string getCodiceModello() const;
    double getPrezzoOrario() const;

    // Setter
    void setNome(const std::string& nome);
    void setCodiceModello(const std::string& codiceModello);
    void setPrezzoOrario(double prezzoOrario);

    // Metodo per stampare i dettagli del modello
    void printInfo() const;
};

#endif // MODELLOBICICLETTA_H
