using Newtonsoft.Json;
namespace Bike_rental
{
    public class DatiCliente
    {
        [JsonProperty("username")]
        public string Username { get; set; }

        [JsonProperty("nome")]
        public string Nome { get; set; }

        [JsonProperty("cognome")]
        public string Cognome { get; set; }

        [JsonProperty("email")]
        public string Email { get; set; }


        [JsonProperty("età")]
        public int Età { get; set; }

        [JsonProperty("numeroNoleggiCompletati")]
        public int NumeroNoleggiCompletati { get; set; }
        [JsonProperty("numero_noleggi_attivi_programmati_annullati")]
        public int NumeroNoleggiAttiviProgrammatiAnnullati { get; set; }


    }
}
