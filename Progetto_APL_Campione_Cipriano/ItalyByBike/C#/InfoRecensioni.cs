using Newtonsoft.Json;
using System;


namespace Bike_rental
{
    public class InfoRecensioni
    {
        [JsonProperty("Id")]
        public int Id { get; set; }

        [JsonProperty("IdModello")] // ID del modello di bicicletta recensito
        public int IdModello { get; set; }

        [JsonProperty("IdNoleggio")]
        public int IdNoleggio { get; set; }

        [JsonProperty("Modello")]
        public string Modello{ get; set; }

        [JsonProperty("IdCliente")] // ID del cliente che ha scritto la recensione
        public int IdCliente { get; set; }

        [JsonProperty("Testo")]
        public string Testo { get; set; }

        [JsonProperty("Voto")] // Il voto da 1 a 5
        public int Voto { get; set; }

        [JsonProperty("DataRecensione")]
        public DateTime DataRecensione { get; set; } // Data e ora di pubblicazione

        [JsonProperty("Autore")] //autore recensione
        public string Autore{ get; set; }
    }
}
