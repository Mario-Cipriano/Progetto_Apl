from sqlalchemy import create_engine, text
from sqlalchemy.orm import sessionmaker
from config import DATABASE_URL

# Crea il motore di connessione al database
engine = create_engine(DATABASE_URL, echo=False)

# Crea una sessione per gestire la connessione
SessionLocal = sessionmaker(bind=engine, autocommit=False, autoflush=False)
#funzione generatrice che restituisce una sessione di database
def get_db():
    """Restituisce una sessione di database"""
    db = SessionLocal()
    try:
        yield db
    finally:
        db.close()  # Chiude la sessione dopo l'uso


