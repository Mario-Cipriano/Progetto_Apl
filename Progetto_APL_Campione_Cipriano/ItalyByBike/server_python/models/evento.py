from models import db

class Evento(db.Model):
    __tablename__ = 'evento_promozionale'
    
    id = db.Column(db.Integer, primary_key=True)  # Identificativo unico
    descrizione = db.Column(db.String(255), nullable=False)  # Descrizione dell'evento
    data_inizio = db.Column(db.Date, nullable=False)  # Data di inizio
    data_fine = db.Column(db.Date, nullable=False)  # Data di fine
    sconto = db.Column(db.Float, nullable=False)  # Percentuale di sconto applicata (es. 20 per 20%)

    def __init__(self, descrizione, data_inizio, data_fine, sconto):
        self.descrizione = descrizione
        self.data_inizio = data_inizio
        self.data_fine = data_fine
        self.sconto = sconto

   