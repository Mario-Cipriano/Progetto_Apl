using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Bike_rental
{
    public class InfoModello
    {
        [JsonProperty("id_modello")]
        public int IdModello { get; set; }

        [JsonProperty("modello")]
        public string Modello { get; set; }

        [JsonProperty("prezzo_orario")]
        public decimal PrezzoOrario { get; set; }

        [JsonProperty("totale_bici")]
        public int TotaleBici { get; set; }

        [JsonProperty("disponibilita")]
        public int Disponibilita { get; set; } // Numero di disponibili

        [JsonProperty("stato")]
        public string Stato { get; set; } // "disponibile" o "non disponibile"

        [JsonProperty("available_ids")]
        public List<int> AvailableIds { get; set; } // Lista degli ID specifici disponibili

        // Proprietà calcolata per il display nel ComboBox
        public string DisplayText => $"{Modello} ({Disponibilita} disponibili)";
    }
}
