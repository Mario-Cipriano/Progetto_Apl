# models/modello.py
from . import db

class ModelloBicicletta(db.Model):
    __tablename__ = 'modello_bicicletta'
    id = db.Column(db.Integer, primary_key=True)
    nome = db.Column(db.String(50), nullable=False)
    codice_modello = db.Column(db.String(20), unique=True, nullable=False)
    prezzo_orario = db.Column(db.Float, nullable=False)