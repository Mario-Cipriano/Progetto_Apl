#file init.py per rendere il pacchetto modulabile e facilmente esportabile all'interno del progetto
from .Register import RegisterHandler
from .Login import LoginHandler
from .Refresh_token import RefreshTokenHandler
from .Noleggio import Noleggio__Handler
from .GetBike import GetBikeHandler
from .GetStations import StazioniHandler
from .GetClient_Info import ClientHandler
from .GetNoleggi import GetNoleggiHandler
from .ModificaNoleggio import ModificaNoleggioHandler
from .AnnullaNoleggio import AnnullaNoleggioHandler
from .Notifiche import AvvisiHandler
from .Recensioni import RecensioniHandler
from .BiciclettaHandler import BiciclettaHandlerAdmin
from .ManutenzioneHandler import ManutenzioneHandlerAdmin
from .Noleggio_Handler import NoleggioHandlerAdmin
from .StazioneHandler import StazioneHandlerAdmin
from .RecensioneHandler import RecensioneHandlerAdmin
