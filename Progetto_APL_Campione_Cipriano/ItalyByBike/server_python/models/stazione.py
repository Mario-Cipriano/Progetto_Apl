# models/stazione.py
from . import db

class Stazione(db.Model):
    __tablename__ = 'stazione'
    id = db.Column(db.Integer, primary_key=True)
    nome_stazione = db.Column(db.String(100))
    indirizzo = db.Column(db.String(100))
    

   