from sqlalchemy import Column, Integer, String,DateTime,func
from sqlalchemy.ext.declarative import declarative_base

Base = declarative_base()

class Cliente(Base):
    __tablename__ = "Cliente"
    
    id = Column(Integer, primary_key=True, index=True)
    nome = Column(String(50))
    cognome = Column(String(50))
    età = Column(Integer)
    email = Column(String(100), unique=True, index=True)
    username = Column(String(50), unique=True, index=True)
    password = Column(String(255))  # Password hash
    created_at = Column(DateTime, default=func.now())    
def __repr__(self):
        return f"<Cliente(id={self.id}, nome={self.nome}, cognome={self.cognome}, email={self.email})>"