
# models/prenotazione.py
from . import db
import datetime

class Prenotazione(db.Model):
    __tablename__ = 'prenotazione'
    id = db.Column(db.Integer, primary_key=True)
    id_utente = db.Column(db.Integer, db.ForeignKey('utente.id'), nullable=False)
    id_bicicletta = db.Column(db.Integer, db.ForeignKey('bicicletta.id'), nullable=False)
    data_inizio = db.Column(db.DateTime, default=datetime.datetime.now, nullable=False)
    data_fine = db.Column(db.DateTime, nullable=False)
    costo_totale = db.Column(db.Float, nullable=False)
    stato = db.Column(db.String(20), default='attiva')
    utente = db.relationship('Utente')
    bicicletta = db.relationship('Bicicletta')