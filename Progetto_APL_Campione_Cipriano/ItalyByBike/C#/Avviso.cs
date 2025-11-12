using System;

namespace Bike_rental
{
    public class Avviso
    {
            public int Id { get; set; }
            public int Id_Cliente { get; set; }
            public string Titolo { get; set; }
            public string Messaggio { get; set; }
            public string Inviato_da { get; set; }
            public string Stato_Lettura { get; set; } // "letto" o "non_letto"
            public DateTime Data_Invio { get; set; }
            public bool Letto { get; set; }
            public bool Cancellato { get; set; }


    }
}