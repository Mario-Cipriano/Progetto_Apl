drop database noleggio_biciclette;
create database noleggio_biciclette;
use noleggio_biciclette;
 
CREATE TABLE Cliente (
    id INTEGER PRIMARY KEY AUTO_INCREMENT,
    nome VARCHAR(100) NOT NULL,
    cognome VARCHAR(100) NOT NULL,
    età Integer,
	email VARCHAR(100) UNIQUE NOT NULL, 
    username VARCHAR(100) NOT NULL,
    password VARCHAR(255),
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    numeroNoleggiCompletati INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE ModelloBicicletta (
    id INTEGER PRIMARY KEY AUTO_INCREMENT,
    nome VARCHAR(50) NOT NULL,              
    codice_modello VARCHAR(20) UNIQUE NOT NULL, 
    prezzo_orario DECIMAL(10, 2) NOT NULL  
);

CREATE TABLE Stazioni (
    id INTEGER PRIMARY KEY AUTO_INCREMENT,          
    nome_stazione VARCHAR(100) NOT NULL,            
    indirizzo VARCHAR(255) NOT NULL,                
    capacita_max INTEGER NOT NULL DEFAULT 10        
);
 CREATE TABLE Bicicletta (
    id INTEGER PRIMARY KEY AUTO_INCREMENT,
    id_modello INTEGER NOT NULL,
    stato ENUM('disponibile', 'in_manutenzione', 'noleggiata','prenotata')default 'disponibile',
    id_stazione INTEGER,
	numero_noleggi INTEGER DEFAULT 0,
     FOREIGN KEY (id_modello) REFERENCES ModelloBicicletta(id) ON DELETE CASCADE,
    FOREIGN KEY (id_stazione) REFERENCES stazioni(id)
    
);
CREATE TABLE Noleggio (
    id INTEGER PRIMARY KEY AUTO_INCREMENT,          
    id_cliente INTEGER NOT NULL,                     
    id_bicicletta INTEGER NOT NULL,                 
    id_stazione_noleggio INTEGER NOT NULL,          
    data_inizio DATETIME NOT NULL,                  
    data_fine DATETIME NOT NULL,                    
    costo_totale DECIMAL(10, 2) NOT NULL,           
    stato ENUM('attivo', 'completato', 'annullato','programmato'),  
    modifiche_effettuate INT DEFAULT 0,
    FOREIGN KEY (id_cliente) REFERENCES Cliente(id),  
    FOREIGN KEY (id_bicicletta) REFERENCES Bicicletta(id), 
    FOREIGN KEY (id_stazione_noleggio) REFERENCES stazioni(id) 
);
CREATE TABLE StoricoNoleggi (
    id INTEGER PRIMARY KEY AUTO_INCREMENT,
    id_noleggio INTEGER NOT NULL,
    data_modifica DATETIME NOT NULL,
    stato_precedente VARCHAR(20) NOT NULL,
    stato_attuale VARCHAR(20) NOT NULL,
    FOREIGN KEY (id_noleggio) REFERENCES Noleggio(id) ON DELETE CASCADE
);
CREATE TABLE Manutenzione (
    id INTEGER PRIMARY KEY AUTO_INCREMENT,       
    id_bicicletta INTEGER NOT NULL,              
    descrizione TEXT NOT NULL,                   
    data_inizio DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP, 
    data_fine DATETIME,                          
    stato ENUM('in_corso', 'completata') DEFAULT 'in_corso', 
    FOREIGN KEY (id_bicicletta) REFERENCES Bicicletta(id) ON DELETE CASCADE  
);
CREATE TABLE Avviso (
    id INTEGER PRIMARY KEY AUTO_INCREMENT,
    id_cliente INTEGER NOT NULL,
    titolo VARCHAR(150) NOT NULL,
    messaggio TEXT NOT NULL,
    inviato_da VARCHAR(100) NOT NULL,
    stato_lettura ENUM('letto', 'non_letto') DEFAULT 'non_letto',
    data_invio DATETIME DEFAULT CURRENT_TIMESTAMP,
    cancellato BOOLEAN DEFAULT FALSE,
   FOREIGN KEY (id_cliente) REFERENCES Cliente(id) ON DELETE CASCADE
);
 CREATE TABLE Recensione (
    id INT PRIMARY KEY AUTO_INCREMENT,
    id_noleggio INT NOT NULL,
    id_cliente INT NOT NULL,
    id_modello INT NOT NULL,
    testo TEXT NOT NULL,
    voto INT NOT NULL CHECK (voto BETWEEN 1 AND 5),
    data_recensione DATETIME DEFAULT CURRENT_TIMESTAMP,

    FOREIGN KEY (id_cliente) REFERENCES Cliente(id) ON DELETE CASCADE,
	FOREIGN KEY (id_noleggio) REFERENCES Noleggio(id) ON DELETE CASCADE,
    FOREIGN KEY (id_modello) REFERENCES ModelloBicicletta(id) ON DELETE CASCADE
);

-- INSERT NELLA TABELLA CLIENTE PER TEST --
INSERT INTO Cliente (nome, cognome, età, email, username, password)
VALUES ('Luca', 'Rossi', 28, 'luca.rossi@example.org', 'cliente1','0b14d501a594442a01c6859541bcb3e8164d183d32937b851835442f69d5c94e');-- la password da inserire lato C# è password1 --
 
INSERT INTO Cliente (nome, cognome, età, email, username, password)
VALUES ('Giuseppe', 'Rossi', 28, 'giuseppe.rossi@example.org', 'cliente2','0b14d501a594442a01c6859541bcb3e8164d183d32937b851835442f69d5c94e'); -- la password da inserire lato C# è password1 --

select*from cliente;

-- INSERT NELLA TABELLA MODELLO BICICLETTA
INSERT INTO ModelloBicicletta (nome, codice_modello, prezzo_orario)
VALUES ('Bicicletta da corsa', 'BC123', 6.00);

INSERT INTO ModelloBicicletta (nome, codice_modello, prezzo_orario)
VALUES ('Mountain Bike', 'MB456', 7.00);

INSERT INTO ModelloBicicletta (nome, codice_modello, prezzo_orario)
VALUES ('Bicicletta elettrica', 'BE789', 8.00);

INSERT INTO ModelloBicicletta (nome, codice_modello, prezzo_orario)
VALUES ('Bicicletta pieghevole', 'BP101', 4.00);

INSERT INTO ModelloBicicletta (nome, codice_modello, prezzo_orario)
VALUES ('Bicicletta da città', 'BC202', 5.00);

select*from ModelloBicicletta;

-- INSERT NELLA TABELLA STAZIONI --
INSERT INTO Stazioni (nome_stazione, indirizzo, capacita_max)
VALUES ('Stazione Centrale', 'Piazza Duca , Milano', 20);

INSERT INTO Stazioni (nome_stazione, indirizzo, capacita_max)
VALUES ('Stazione Porta Garibaldi', 'Viale della Liberazione, Milano', 15);

INSERT INTO Stazioni (nome_stazione, indirizzo, capacita_max)
VALUES ('Stazione Roma Termini', 'Piazza dei Cinquecento, Roma', 25);

INSERT INTO Stazioni (nome_stazione, indirizzo, capacita_max)
VALUES ('Stazione Firenze Santa Maria Novella', 'Piazza della Stazione, Firenze', 18);

INSERT INTO Stazioni (nome_stazione, indirizzo, capacita_max)
VALUES ('Stazione Cagliari Centrale', 'Piazza Garibaldi, Cagliari', 30);

select*from stazioni;

-- INSERT NELLA TABELLA BICICLETTA --
INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (1, 'disponibile', 1);

INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (4, 'disponibile', 1);

INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (1, 'disponibile', 1);

INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (1, 'disponibile', 2);

INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (4, 'disponibile', 2);

INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (4, 'disponibile', 2);

INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (1, 'disponibile', 1);

INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (4, 'disponibile', 3);

INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (5, 'disponibile', 5);

INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (5, 'disponibile', 4);

INSERT INTO Bicicletta (id_modello, stato, id_stazione)
VALUES (5, 'disponibile', 4); 

select*from Bicicletta;

 -- INSERT NELLA TABELLA NOLEGGIO PER TEST --
 
 INSERT INTO Noleggio (id_cliente,id_bicicletta,id_stazione_noleggio,data_inizio,data_fine,costo_totale,stato)
 VALUES(1,3,1,'2025-07-16 10:00:00','2025-07-16 12:00:00',8.00,'completato');
 
 select*from Noleggio;
 
-- INSERT NELLA TABELLA RECENSIONE PER TEST,OVVIAMENETE CI DEVONO ESSERE DEI NOLEGGI COMPLETATI PER IL CLIENTE --
INSERT INTO Recensione (id_noleggio,id_cliente, id_modello, testo, voto) VALUES
(1, 1, 4, 'Ottima bici, molto comoda per la città e facile da noleggiare. Consigliatissima!', 5);
  
INSERT INTO Recensione (id_noleggio,id_cliente, id_modello, testo, voto) VALUES
(1,1, 4, 'Bici robusta e performante, ideale per i percorsi più lunghi. Un piacere',4);

select*from recensione;