from . import db

class Bicicletta(db.Model):
    __tablename__ = 'bicicletta'
    id = db.Column(db.Integer, primary_key=True, autoincrement=True)
    id_modello = db.Column(db.Integer, db.ForeignKey('modello_bicicletta.id'), nullable=False)
    stato = db.Column(db.Enum('disponibile', 'in_manutenzione', 'noleggiata', name='stato_enum'), default='disponibile')
    id_stazione = db.Column(db.Integer, db.ForeignKey('stazione.id'), nullable=True)
    numero_noleggi = db.Column(db.Integer, default=0)

    # Relazioni con le altre tabelle
    modello = db.relationship('ModelloBicicletta', backref=db.backref('biciclette', lazy=True))
    stazione = db.relationship('Stazione', backref=db.backref('biciclette', lazy=True))

    def __repr__(self):
        return f"<Bicicletta(id={self.id}, modello={self.modello.id}, stato={self.stato}, stazione={self.stazione.id if self.stazione else 'Nessuna'}, noleggi={self.numero_noleggi})>"
