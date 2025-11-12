
#ifndef ADMIN_H
#define ADMIN_H

#include <vector>
#include <string> 
#include "json.hpp"
using json = nlohmann::json;
using namespace std;

enum TypeRequest { AggiungiBicicletta, RimuoviBicicletta, VisualizzaBiciclette,OttieniBicicletta,AggiungiStazione, RimuoviStazione,AggiungiManutenzione,CompletaManutenzione,ProssimaManutenzione,VisualizzaManutenzione,StoricoManutenzione,VisualizzaNoleggiAttivi, VisualizzaNoleggio,ModificaNoleggio,StatisticheNoleggio,VisualizzaBicicletteDisponibili, InviaRecensione,ModificaRecensione,VisualizzaTutteRecensioni,GoGetNuoveRecensioni,GoGetRecensioniModificate,GoAggiornaStatoRecensioniPubblicate,GoAggiornaStatoRecensioniModificate};
enum TypeResponse{ ResponseOk,ResponseVisualizzaBicicletta,ResponseManutenzione,ResponseVisualizzaManutenzioni,ResponseVisualizzaNoleggio,ResponseVisualizzaNoleggi,ResponseVisualizzaBicicletteDisponibili, ResponseVisualizzaTutteRecensioni };
 

class Admin {
public:
    json sendRequest(TypeRequest typeRequest, const json& datiJson = nullptr);
    std::string typeRequestToString(TypeRequest type);
    TypeResponse stringToTypeResponse(const std::string& typeStr);
    std::string url_encode(const std::string& value);
    bool validateReviewContentForAdmin(json& review);
    // Nuovo metodo per inviare la decisione di moderazione ai server Go e Python
    // Il parametro originalReviewData è necessario per inviare la recensione completa a Python se approvata.
    bool sendReviewDecision(int reviewId, bool approved, const std::string& rejectReason, const json& originalReviewData,bool isNewReview);

};

#endif 
