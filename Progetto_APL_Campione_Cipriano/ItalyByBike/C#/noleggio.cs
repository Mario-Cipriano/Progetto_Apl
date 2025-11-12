using System;
namespace Bike_rental
{
    public class noleggio
    {
        // Campi privati

        private int _idCliente;
        private int _idBicicletta;
        private int _idStazioneNoleggio;
        private DateTime _dataInizio;
        private DateTime _dataFine;
        private decimal _costoTotale;


        // Costruttore
        public noleggio() { }

        public noleggio(int id, int idCliente, int idBicicletta, int idStazioneNoleggio, DateTime dataInizio, DateTime dataFine, decimal costoTotale, string stato)
        {
         
            _idCliente = idCliente;
            _idBicicletta = idBicicletta;
            _idStazioneNoleggio = idStazioneNoleggio;
            _dataInizio = (dataInizio);
            _dataFine = (dataFine);
            _costoTotale = costoTotale;
     
        }

        // Proprietà pubbliche per accedere ai campi privati
      
        public int id_cliente { get { return _idCliente; } set { _idCliente = value; } }
        public int id_bicicletta { get { return _idBicicletta; } set { _idBicicletta = value; } }
        public int id_stazione_noleggio { get { return _idStazioneNoleggio; } set { _idStazioneNoleggio = value; } }
        public string data_inizio
        {
            get { return _dataInizio.ToString("yyyy-MM-dd HH:mm:ss"); }
            set { _dataInizio = DateTime.Parse(value); }
        }

        public string data_fine
        {
            get { return _dataFine.ToString("yyyy-MM-dd HH:mm:ss"); }
            set { _dataFine = DateTime.Parse(value); }
        }
        public decimal costo_totale { get { return _costoTotale; } set { _costoTotale = value; } }
 

    }
}