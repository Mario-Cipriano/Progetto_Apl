using Newtonsoft.Json;
namespace Bike_rental {
    public class ModelloBici
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("nome")]
        public string Nome { get; set; }

    }
   
}
    

