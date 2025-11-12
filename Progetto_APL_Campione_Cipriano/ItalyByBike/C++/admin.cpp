#include "admin.h"
#include <iostream>
#include <iomanip>
#include <sstream>
#include <curl/curl.h>
#include <string>
#include <limits>
#include <algorithm>
#include <cctype>
#include <regex>
#include <vector>
enum class HttpMethod {
    GET,
    POST,
    PUT
    // altri metodi se servono
};
// Funzione di callback per leggere la risposta della richiesta HTTP
size_t scrivi_risposta(void* contenuto, size_t size, size_t nmemb, void* userp) {
    ((std::string*)userp)->append((char*)contenuto, size * nmemb);
    return size * nmemb;
}

// Aggiornato per riflettere i nomi degli endpoint Go richiesti
std::string Admin::typeRequestToString(TypeRequest type) {
    switch (type) {
        case AggiungiBicicletta: return "aggiungi_bicicletta";
        case RimuoviBicicletta: return "rimuovi_bicicletta";
        case VisualizzaBiciclette: return "visualizza_biciclette";
        case OttieniBicicletta: return "ottieni_bicicletta";
        case AggiungiStazione: return "aggiungi_stazione";
        case RimuoviStazione: return "rimuovi_stazione";
        case AggiungiManutenzione: return "aggiungi_manutenzione";
        case CompletaManutenzione: return "completa_manutenzione";
        case ProssimaManutenzione: return "prossima_manutenzione";
        case VisualizzaManutenzione: return "visualizza_manutenzione";
        case VisualizzaNoleggiAttivi: return "visualizza_noleggi";
        case StoricoManutenzione: return "storico_manutenzione";
        case VisualizzaNoleggio: return "visualizza_noleggio";
        case ModificaNoleggio: return "modifica_noleggio";
        case VisualizzaBicicletteDisponibili: return "visualizza_biciclette_disponibili";
        case StatisticheNoleggio: return "statistiche_noleggio";
        case InviaRecensione: return "invia_recensione";
        case ModificaRecensione: return "modifica_recensione";
        case VisualizzaTutteRecensioni: return "visualizza_recensioni";
        // Endpoint Go richiesti
        case GoGetNuoveRecensioni: return "recensioni_in_attesa";
        case GoGetRecensioniModificate : return "recensioni_da_modificare_in_attesa";
        case GoAggiornaStatoRecensioniPubblicate: return "recensioni_moderate";
        case GoAggiornaStatoRecensioniModificate: return "recensioni_da_modificare_moderate";
        default: return "tipo non presente";
    }
}

// Funzione helper per ottenere il metodo HTTP
HttpMethod getHttpMethodForRequest(TypeRequest typeRequest) {
    switch (typeRequest) {
        case TypeRequest::AggiungiBicicletta:
        case TypeRequest::RimuoviBicicletta:
        case TypeRequest::AggiungiStazione:
        case TypeRequest::RimuoviStazione:
        case TypeRequest::AggiungiManutenzione:
        case TypeRequest::CompletaManutenzione:
        case TypeRequest::InviaRecensione:
        case TypeRequest::VisualizzaBicicletteDisponibili:
            return HttpMethod::POST;

        case TypeRequest::ModificaNoleggio:
        case TypeRequest::ModificaRecensione:
        case TypeRequest::GoAggiornaStatoRecensioniPubblicate:   
        case TypeRequest::GoAggiornaStatoRecensioniModificate: 
            return HttpMethod::PUT;

        case TypeRequest::VisualizzaBiciclette:
        case TypeRequest::OttieniBicicletta:
        case TypeRequest::VisualizzaManutenzione:
        case TypeRequest::ProssimaManutenzione:
        case TypeRequest::StoricoManutenzione:
        case TypeRequest::VisualizzaNoleggiAttivi:
        case TypeRequest::VisualizzaNoleggio:
        case TypeRequest::StatisticheNoleggio:
        case TypeRequest::VisualizzaTutteRecensioni:
        case TypeRequest::GoGetNuoveRecensioni:             
        case TypeRequest::GoGetRecensioniModificate:    
            return HttpMethod::GET;

        default:
            return HttpMethod::GET;
    }
}

TypeResponse Admin::stringToTypeResponse(const std::string& typeStr) {
    if (typeStr == "aggiungi_bicicletta" || typeStr=="rimuovi_bicicletta" ||
        typeStr=="aggiungi_stazione" || typeStr=="rimuovi_stazione" ||
        typeStr=="aggiungi_manutenzione"||typeStr=="modifica_noleggio"||
        typeStr=="invia_recensione"||typeStr=="modifica_recensione"||
        typeStr=="recensioni_moderate" || typeStr=="recensioni_da_modificare_moderate") return ResponseOk; // Aggiunto il nuovo endpoint di update Go
    else if (typeStr == "visualizza_biciclette" || typeStr=="ottieni_bicicletta") return ResponseVisualizzaBicicletta;
    else if(typeStr== "visualizza_biciclette_disponibili") return ResponseVisualizzaBicicletteDisponibili;
    else if (typeStr == "visualizza_noleggio") return ResponseVisualizzaNoleggio;
    else if (typeStr == "completa_manutenzione") return ResponseManutenzione;
    else if (typeStr == "visualizza_manutenzione" || typeStr == "storico_manutenzione" || typeStr == "prossima_manutenzione") return ResponseVisualizzaManutenzioni;
    else if (typeStr == "visualizza_noleggi" || typeStr == "statistiche_noleggio" ) return ResponseVisualizzaNoleggi;
    else if (typeStr == "visualizza_recensioni" || typeStr == "recensioni_in_attesa" || typeStr == "recensioni_da_modificare_in_attesa") return ResponseVisualizzaTutteRecensioni;
    else throw std::invalid_argument("Tipo richiesta non valido: " + typeStr);
}

std::string Admin::url_encode(const std::string& value) {
    std::ostringstream escaped;
    escaped.fill('0');
    escaped << std::hex;

    for (char c : value) {
        if (isalnum(static_cast<unsigned char>(c)) || c == '-' || c == '_' || c == '.' || c == '~') {
            escaped << c;
        } else {
            escaped << '%' << std::setw(2) << std::uppercase << int(static_cast<unsigned char>(c));
        }
    }
    return escaped.str();
}

json Admin::sendRequest(TypeRequest typeRequest, const json& datiJson) {
    CURL* curl;
    CURLcode res;
    curl = curl_easy_init();

    if (curl) {
        curl_easy_setopt(curl, CURLOPT_ACCEPT_ENCODING, "");

        std::string typeStr = typeRequestToString(typeRequest);
        std::string url;

        // Determina l'URL base in base al tipo di richiesta (Go o Python)
        if (typeRequest == GoGetNuoveRecensioni||
            typeRequest == GoGetRecensioniModificate ||
            typeRequest == GoAggiornaStatoRecensioniPubblicate || // Nuovo endpoint di update Go
            typeRequest == GoAggiornaStatoRecensioniModificate) { // Nuovo endpoint di update Go
            url = "http://localhost:9000/" + typeStr; // URL per il server Go
        } else {
            url = "http://127.0.0.1:8080/api/admin/" + typeStr; // URL per il server Python
        }
        json oggetto_json; // Payload per Python (con "Type" e "Data")
        struct curl_slist* headers = nullptr;
        headers = curl_slist_append(headers, "Content-Type: application/json; charset=utf-8");

        HttpMethod httpMethod = getHttpMethodForRequest(typeRequest);
        std::string json_string_to_send; // Il JSON finale da inviare nel body della richiesta

        if (httpMethod == HttpMethod::POST || httpMethod == HttpMethod::PUT) {
            // Per le richieste di moderazione a Go (PUT GoUpdateNewReviewStatus/GoUpdateModifiedReviewStatus),
            // il payload è datiJson diretto.
            if (typeRequest == GoAggiornaStatoRecensioniPubblicate || typeRequest ==GoAggiornaStatoRecensioniModificate ) {
                json_string_to_send = datiJson.dump();
            }
            // Per le richieste a Python (POST/PUT), il payload è incapsulato in "Type" e "Data"
            else {
                oggetto_json["Type"] = typeStr;
                oggetto_json["Data"] = datiJson;
                json_string_to_send = oggetto_json.dump();
            }

            // Aggiungi ID alla fine dell’URL per PUT/GET se necessario (solo per Python)
            if ((typeRequest == ModificaRecensione) && datiJson.contains("id")) {
                url += "/" + std::to_string(datiJson["id"].get<int>());
            }
            curl_easy_setopt(curl, CURLOPT_URL, url.c_str());
            curl_easy_setopt(curl, CURLOPT_HTTPHEADER, headers);
            if (httpMethod == HttpMethod::POST) {
                curl_easy_setopt(curl, CURLOPT_CUSTOMREQUEST, "POST");
            } else if (httpMethod == HttpMethod::PUT) {
                curl_easy_setopt(curl, CURLOPT_CUSTOMREQUEST, "PUT");
            }
            curl_easy_setopt(curl, CURLOPT_POSTFIELDS, json_string_to_send.c_str());
            curl_easy_setopt(curl, CURLOPT_POSTFIELDSIZE, json_string_to_send.size());
            std::cout << "📤 JSON inviato al server (" << url << "):\n" << json_string_to_send << std::endl; // Log di debug
        } else if (httpMethod == HttpMethod::GET) {
            // Espandi l’URL per le richieste GET Python se necessario
            if (typeStr == "visualizza_biciclette" && datiJson.contains("nome_stazione")) {
                std::string nome_stazione = datiJson["nome_stazione"].get<std::string>();
                url += "/" + url_encode(nome_stazione);
            } else if (typeStr == "visualizza_noleggio" && datiJson.contains("id")) {
                int id_noleggio = datiJson["id"].get<int>();
                url += "/" + std::to_string(id_noleggio);
            }
            // Le richieste GET a Go (recensioni in attesa/modificate) non hanno dati nel URL, solo l'endpoint
            curl_easy_setopt(curl, CURLOPT_URL, url.c_str());
            curl_easy_setopt(curl, CURLOPT_HTTPHEADER, headers); // Gli headers sono necessari anche per GET
        }
        std::string risposta;
        curl_easy_setopt(curl, CURLOPT_WRITEFUNCTION, scrivi_risposta);
        curl_easy_setopt(curl, CURLOPT_WRITEDATA, &risposta);
        // Debug output
        std::cout << "🔵 URL della richiesta: " << url << std::endl;
        res = curl_easy_perform(curl);
        if (res != CURLE_OK) {
            std::cerr << "❌ Errore nella richiesta: " << curl_easy_strerror(res) << std::endl;
            curl_easy_cleanup(curl);
            if (headers) curl_slist_free_all(headers);
            return json();
        } else {
            long http_code = 0;
            curl_easy_getinfo(curl, CURLINFO_RESPONSE_CODE, &http_code);

            if (http_code == 200 || http_code == 201 || http_code == 204) {
                if (risposta.empty() && (http_code == 200 || http_code == 204)) {
                    std::cout << "✅ Risposta dal server (HTTP " << http_code << " - OK/No Content).\n";
                    curl_easy_cleanup(curl);
                    if (headers) curl_slist_free_all(headers);
                    return json({});
                }
                json risposta_json;
                try {
                    risposta_json = json::parse(risposta);
                } catch (const std::exception& e) {
                    std::cerr << "❌ Errore nel parsing JSON della risposta: " << e.what()
                                << "\nContenuto ricevuto: " << risposta << std::endl;
                    curl_easy_cleanup(curl);
                    if (headers) curl_slist_free_all(headers);
                    return json();
                }
                // Gestione specifica delle risposte dal server Go
                if (typeRequest ==GoGetNuoveRecensioni  || typeRequest == GoGetRecensioniModificate) {
                    if (risposta_json.is_array()) {
                        std::cout << "✅ Recensioni recuperate da Go.\n";
                        return risposta_json;
                    } else {
                        std::cerr << "❌ Risposta da Go inattesa (non un array di recensioni): " << risposta_json.dump(2) << std::endl;
                        return json();
                    }
                } else if (typeRequest == GoAggiornaStatoRecensioniPubblicate || typeRequest == GoAggiornaStatoRecensioniModificate) {
                    std::cout << "✅ Stato recensione aggiornato in Go. Risposta: " << risposta_json.dump() << "\n";
                    return risposta_json;
                }
                // Gestione delle risposte dal server Python (formato "type", "message")
                if (!risposta_json.contains("type") || !risposta_json.contains("message")) {
                    std::cerr << "❌ Risposta non valida dal server Python: manca 'type' o 'message'. Contenuto: "
                                << risposta_json.dump(2) << std::endl;
                    curl_easy_cleanup(curl);
                    if (headers) curl_slist_free_all(headers);
                    return json();
                }
                json arrayjson = risposta_json["message"];
                switch (stringToTypeResponse(risposta_json["type"].get<std::string>())) {
                    case ResponseOk:
                        std::cout << "✅ Operazione completata. Risposta: " << risposta_json["message"] << std::endl;
                        return json({});
                    case ResponseVisualizzaBicicletta:
                    case ResponseVisualizzaManutenzioni:
                    case ResponseVisualizzaNoleggio:
                    case ResponseVisualizzaNoleggi:
                    case ResponseVisualizzaBicicletteDisponibili:
                    case ResponseVisualizzaTutteRecensioni:
                        return arrayjson;
                    case ResponseManutenzione:
                        std::cout << "✅ Manutenzione completata. Risposta: " << risposta_json["message"] << std::endl;
                        return json({});
                    default:
                        std::cerr << "❌ Tipo di risposta non gestito: " << risposta_json["type"].get<std::string>() << std::endl;
                        return json();
                }
            } else {
                std::cerr << "⚠️ Errore HTTP: " << http_code << " - Risposta: " << risposta << std::endl;
            }
        }
        curl_easy_cleanup(curl);
        if (headers) curl_slist_free_all(headers);
    }
    return json();
}
// Implementazione modificata: Non stampa più nulla. Restituisce solo l'esito della validazione.
bool Admin::validateReviewContentForAdmin(json& review) {
    // Funzione di normalizzazione per parole camuffate
    auto normalizeText = [](const std::string& input) -> std::string {
        std::string normalized;
        for (char c : input) {
            if (std::isalnum(c)) {
                switch (std::tolower(c)) {
                    case '0': normalized += 'o'; break;
                    case '1': normalized += 'i'; break;
                    case '3': normalized += 'e'; break;
                    case '5': normalized += 's'; break;
                    case '7': normalized += 't'; break;
                    default:  normalized += std::tolower(c); break;
                }
            }
        }
        return normalized;
    };

    // Estrazione e trasformazioni
    std::string reviewText = review["testo"].get<std::string>();
    std::string reviewTextLower = reviewText;
    std::transform(reviewTextLower.begin(), reviewTextLower.end(), reviewTextLower.begin(), ::tolower);
    std::string normalized = normalizeText(reviewText);
    // Controllo lunghezza
    if (reviewText.length() < 10 || reviewText.length() > 500) {
        return false;
    }
    // Parole vietate
    std::vector<std::string> parole_vietate = {
        "truffa", "stupido", "schifo", "idiota", "schifosa", "morire", "morte","scemo"
    };
    // Controllo presenza parole vietate (sia in minuscolo che camuffate)
    for (const std::string& word : parole_vietate) {
        if (reviewTextLower.find(word) != std::string::npos || normalized.find(word) != std::string::npos) {
            return false;
        }
    }
    // Controlli su link, email, numeri di telefono
    std::regex urlRegex(R"(https?://[^\s]+|www\.[^\s]+|\b\w+\.(com|net|org|it|eu|co|biz|info)\b)");
    std::regex emailRegex(R"([a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,})");
    std::regex phoneRegex(R"(\b(?:\+?\d{1,3}[-. ]?)?\(?\d{3}\)?[-. ]?\d{3}[-. ]?\d{4}\b)");

    if (std::regex_search(reviewTextLower, urlRegex) ||
        std::regex_search(reviewTextLower, emailRegex) ||
        std::regex_search(reviewTextLower, phoneRegex)) {
        return false;
    }
 //  Caratteri ripetuti (es. "ooooooo", "!!!!!")
    std::regex repeatedCharRegex(R"((.)\1{5,})");
    if (std::regex_search(reviewTextLower, repeatedCharRegex)) {
        return false;
    }
    // Parole ripetute (es. "ok ok ok ok ok ok")
    std::istringstream stream(reviewTextLower);
    std::unordered_map<std::string, int> wordCount;
    std::string word;
    while (stream >> word) {
        // Rimuove punteggiatura da parole
        word.erase(std::remove_if(word.begin(), word.end(), ::ispunct), word.end());
        if (!word.empty()) wordCount[word]++;
        if (wordCount[word] > 5) {
            return false; // ripetizione eccessiva
        }
    }

    return true;
}
// Implementazione metodo per inviare la decisione di moderazione
// Funzione che invia la decisione finale di moderazione a Go , la recensione a Python
bool Admin::sendReviewDecision(int reviewId, bool approved, const std::string& rejectReason, const json& originalReviewData, bool isNewReview) {
    std::cout << "isNewReview (New vs Modified): " << isNewReview << std::endl;
    json python_payload;
    TypeRequest pythonRequestType;
    // Determina il tipo di richiesta (nuova recensione o recensione modificata)
    if (isNewReview) {
        pythonRequestType = TypeRequest::InviaRecensione;
    } else {
        pythonRequestType = TypeRequest::ModificaRecensione;
    }
    // payload per Python
    if (approved) {
        python_payload = {
            {"id", reviewId},
            {"id_modello", originalReviewData["idModello"]},
            {"id_cliente", originalReviewData["idCliente"]},
            {"id_noleggio", originalReviewData["idNoleggio"]},
            {"voto", originalReviewData["voto"]},
            {"testo", originalReviewData["testo"]}
        };
        std::cout << "📤 Invio recensione approvata al server Python\n";
    } else {
        python_payload = {
            {"id", reviewId},
            {"id_cliente", originalReviewData["idCliente"]},
            {"id_noleggio", originalReviewData["idNoleggio"]},
            {"voto", originalReviewData["voto"]},
            {"testo", originalReviewData["testo"]},
            {"motivoRifiuto", rejectReason}
        };
        std::cout << "📤 Invio recensione respinta al server Python\n";
    }
    // Invio al server Python
    json pythonResponse = sendRequest(pythonRequestType, python_payload);
    if (pythonResponse.is_null()) {
        std::cerr << "❌ Errore nell'invio della recensione al server Python per recensione ID: " << reviewId << ".\n";
        return false;
    }
    // ✅ Aggiorna lo stato su Go
    std::string statoDaInviare = approved ? "Approvata" : "Respinta";
    json goPayload = {
        {"id", reviewId},
        {"stato", statoDaInviare}
    };
    if (!approved) {
        goPayload["motivoRifiuto"] = rejectReason;
    }
    TypeRequest goRequestType = isNewReview ? TypeRequest::GoAggiornaStatoRecensioniPubblicate
                                            : TypeRequest::GoAggiornaStatoRecensioniModificate;
    json response = sendRequest(goRequestType, goPayload);
    // Verifica risposta da Go
    bool success = false;
    if (!response.is_null() && response.contains("review_id") && response.contains("status")) {
        success = true;
        std::cout << "✅ Recensione " << statoDaInviare << " su Go." << std::endl;
    } else {
        std::cerr << "❌ Errore nell'invio dello stato a Go per recensione con ID: " << reviewId << std::endl;
    }
    return success;
}
