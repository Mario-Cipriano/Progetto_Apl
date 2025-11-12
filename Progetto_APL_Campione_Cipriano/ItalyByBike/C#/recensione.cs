using Newtonsoft.Json;

namespace Bike_rental
{
   
    public class recensione
    { 
        
        [JsonProperty("IdNoleggio")]
        public int IdNoleggio { get; set; }

        [JsonProperty("IdModello")] // ID del modello di bicicletta recensito
        public int IdModello { get; set; }

        [JsonProperty("IdCliente")] // ID del cliente che ha scritto la recensione
        public int IdCliente { get; set; }

        [JsonProperty("Testo")]
        public string Testo { get; set; }

        [JsonProperty("Voto")] // Il voto da 1 a 5
        public int Voto { get; set; }

      
        public recensione() { }

        
        public recensione(int idNoleggio ,int idModello, int idCliente, string testo, int voto)
        {
            IdNoleggio = idNoleggio;
            IdModello = idModello;
            IdCliente = idCliente;
            Testo = testo;
            Voto = voto;
            //DataRecensione = DateTime.UtcNow; // Imposta la data al momento della creazione
        }
    }
}