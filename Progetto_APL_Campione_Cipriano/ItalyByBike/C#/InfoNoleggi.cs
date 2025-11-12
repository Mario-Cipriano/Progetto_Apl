using Newtonsoft.Json;


namespace Bike_rental
{
    public class InfoNoleggi
    {
        [JsonProperty("id")]
        public int Id { get; set; } 

        [JsonProperty("modello")]
        public string Modello { get; set; } // Corrisponde alla chiave JSON

        [JsonProperty("stazione")]
        public string Stazione { get; set; } // Corrisponde alla chiave JSON

        [JsonProperty("data_inizio")]
        public string DataInizio { get; set; } // Corrisponde alla chiave JSON (il server invia stringa)

        [JsonProperty("data_fine")]
        public string DataFine { get; set; } // Corrisponde alla chiave JSON (il server invia stringa)

        [JsonProperty("costo_totale")]
        public decimal CostoTotale { get; set; } // Corrisponde alla chiave JSON (il server invia stringa, ma la deserializzi come decimal)

        [JsonProperty("stato")]
        public string Stato { get; set; } // Corrisponde alla chiave JSON

        [JsonProperty("prezzo_orario")]
        public decimal PrezzoOrario { get; set; }

        [JsonProperty("id_bicicletta")]
        public int IdBicicletta { get; set; }

        [JsonProperty("id_modello")]
        public int IdModello { get; set; }

        [JsonProperty("id_stazione_noleggio")]
        public int IdStazioneNoleggio { get; set; }

        [JsonProperty("modifiche_effettuate")]
        public int ModificheEffettuate { get; set; }

       

    }
}
