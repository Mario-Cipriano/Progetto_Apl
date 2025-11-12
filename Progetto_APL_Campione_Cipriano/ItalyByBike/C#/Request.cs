using System;
using System.Collections.Generic;
using System.Text;

namespace Bike_rental
{
    public class Request<T>
    {
        public string Type { get; set; }
        public T Data { get; set; } // Dati specifici per la richiesta

        // Costruttore che riceve il tipo e i dati
        public Request(string type, T data)
        {
            Type = type;
            Data = data;
        }

        // Metodo per rappresentare la richiesta come stringa (utile per il debug o il logging)
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Type: {Type}");

            if (Data is Dictionary<string, object> dictionary)
            {
                foreach (var pair in dictionary)
                {
                    sb.AppendLine($"Key: {pair.Key}, Value: {pair.Value}");
                }
            }
            else
            {
                sb.AppendLine($"Data: {Data}");
            }

            return sb.ToString();
        }
    }
}
