using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Net.Http;
using System.Configuration;
using System.Windows.Forms;

namespace Bike_rental
{
    public class TokenService
    {
        private static int ClientId=0;
        // Decodifica del token JWT e restituisce il payload come un dizionario
        public Dictionary<string, object> DecodeJwtPayload(string jwtToken)
        {
            try
            {
                string[] parts = jwtToken.Split('.');
                if (parts.Length != 3)
                {
                    throw new Exception("Token JWT non valido.");
                }

                string payload = parts[1];
                payload += new string('=', (4 - payload.Length % 4) % 4);  // Aggiungi padding

                // Decodifica il payload in base64
                string decodedPayload = Encoding.UTF8.GetString(Convert.FromBase64String(payload));

                // Deserializza il payload in un dizionario
                var payloadJson = JsonConvert.DeserializeObject<Dictionary<string, object>>(decodedPayload);
                if (payloadJson.ContainsKey("id"))

                {
                    object idValue = payloadJson["id"];
                    ClientId =Convert.ToInt32(idValue);
                    }
              
                else
                {
                    throw new Exception("id non trovato nel token.");
                }

                return payloadJson;
                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Errore nella decodifica del JWT: {ex.Message}");
                return null;
            }
        }
        public int GetClientId()
        {
            return ClientId;
        }
        public void ClearClientId()
        {
            ClientId = 0;
        }

        // Salvataggio del token e refresh token in modo sicuro
        public void SaveToken(string token, string refreshToken)
        {
            byte[] tokenBytes = Encoding.UTF8.GetBytes(token);
            byte[] encryptedToken = ProtectedData.Protect(tokenBytes, null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes("encrypted_token.dat", encryptedToken);

            byte[] refreshTokenBytes = Encoding.UTF8.GetBytes(refreshToken);
            byte[] encryptedRefreshToken = ProtectedData.Protect(refreshTokenBytes, null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes("encrypted_refresh_token.dat", encryptedRefreshToken);
        }

        // Pulizia dei token salvati
        public void ClearTokens()
        {
            try
            {
                if (File.Exists("encrypted_token.dat"))
                {
                    File.Delete("encrypted_token.dat");
                }

                if (File.Exists("encrypted_refresh_token.dat"))
                {
                    File.Delete("encrypted_refresh_token.dat");
                }

                Console.WriteLine("Token e RefreshToken eliminati con successo.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Errore durante la pulizia dei token: {ex.Message}");
            }
        }

        // Caricamento dei token salvati
        public (string, string) LoadTokens()
        {
            try
            {
                byte[] encryptedToken = File.ReadAllBytes("encrypted_token.dat");
                byte[] encryptedRefreshToken = File.ReadAllBytes("encrypted_refresh_token.dat");

                string token = Encoding.UTF8.GetString(ProtectedData.Unprotect(encryptedToken, null, DataProtectionScope.CurrentUser));
                string refreshToken = Encoding.UTF8.GetString(ProtectedData.Unprotect(encryptedRefreshToken, null, DataProtectionScope.CurrentUser));

                return (token, refreshToken);
            }
            catch
            {
                return (null, null);  // Se non ci sono token salvati
            }
        }

        // Verifica se il JWT è scaduto
        public bool IsJwtExpired(string jwtToken)
        {
            string[] parts = jwtToken.Split('.');
            if (parts.Length != 3)
                return true;

            string payload = parts[1];
            payload += new string('=', (4 - payload.Length % 4) % 4);  // Aggiungi padding
            string decodedPayload = Encoding.UTF8.GetString(Convert.FromBase64String(payload));

            var payloadJson = JsonConvert.DeserializeObject<Dictionary<string, object>>(decodedPayload);
            if (payloadJson.ContainsKey("exp"))
            {
                long exp = Convert.ToInt64(payloadJson["exp"]);
                DateTime expDate = DateTimeOffset.FromUnixTimeSeconds(exp).DateTime;

                return DateTime.Now > expDate; // Controlla se la scadenza è passata
            }

            return true;
        }

        // Refresh del token
        public async Task<string> RefreshJwtToken(string refreshToken)
        {
            string apiUrl = ConfigurationManager.AppSettings["ApiUrlRefreshToken"];
            if (string.IsNullOrWhiteSpace(apiUrl))
            {
                throw new Exception("API URL per il Refresh Token non configurato correttamente.");
            }

            using (HttpClient client = new HttpClient())
            {
                var refreshRequest = new Dictionary<string, string>
                {
                    { "refreshToken", refreshToken }
                };

                var content = new StringContent(JsonConvert.SerializeObject(refreshRequest), Encoding.UTF8, "application/json");

                try
                {
                    Console.WriteLine(" Tentativo di refresh del token...");
                    HttpResponseMessage response = await client.PostAsync(apiUrl, content);
                    string responseContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($" API Response: {response.StatusCode} - {responseContent}");

                    if (response.IsSuccessStatusCode)
                    {
                        var result = JsonConvert.DeserializeObject<dynamic>(responseContent);
                        string newJwtToken = result.token;  // Ottieni il nuovo JWT
                        if (string.IsNullOrEmpty(newJwtToken))
                        {
                            Console.WriteLine(" Il token ottenuto è vuoto!");
                            throw new Exception("Il token ottenuto dal refresh è vuoto.");
                        }

                        SaveToken(newJwtToken, refreshToken); // Salva il nuovo JWT
                        Console.WriteLine(" Token aggiornato con successo!");
                        return newJwtToken;
                    }
                    else
                    {
                        Console.WriteLine($" Errore: API ha restituito {response.StatusCode}");
                        throw new Exception("Impossibile ottenere un nuovo token.");
                    }
                }
                catch (Exception ex)
                {
                    throw new Exception($"Errore durante il refresh del token: {ex.Message}");
                }
            }
        }

        // Ottieni un JWT valido (controlla se è scaduto, e se sì, usa il refreshToken)
        public event Action<string> OnLoginRequired;

        // Metodo che invoca l'evento per notificare che è necessario fare il login
        private void NotifyLogin(string error)
        {
            OnLoginRequired?.Invoke(error); // Se qualcuno si è iscritto a questo evento, viene chiamato
        }

        public async Task<string> GetValidJwtToken()
        {
            var (jwtToken, refreshToken) = LoadTokens();
            //Console.WriteLine($"Nuovo JWT Token: {jwtToken}");
            //Console.WriteLine($"Refresh Token: {refreshToken}");

            if (string.IsNullOrEmpty(jwtToken))
            {
                // Token JWT non trovato, lancia eccezione
                NotifyLogin("Token JWT non trovato. Effettua il login.");
                return null; // Restituisci null per indicare che il token non è valido
            }

            // Se il JWT è scaduto, controlliamo se abbiamo un refresh token
            if (IsJwtExpired(jwtToken))
            {
                // Controlliamo prima se abbiamo il refresh token
                if (string.IsNullOrEmpty(refreshToken))
                {
                    NotifyLogin("Refresh Token non trovato. Effettua il login.");
                    return null; // Restituisci null per indicare che il token non è valido
                }

                // Otteniamo un nuovo JWT tramite il refresh token 
                try
                {
                    jwtToken = await RefreshJwtToken(refreshToken);

                    // Verifica se il nuovo token è valido
                    if (string.IsNullOrEmpty(jwtToken))
                    {
                        NotifyLogin("Impossibile ottenere un nuovo token. Effettua il login.");
                        return null; // Restituisci null per indicare che il token non è valido
                    }
                }
                catch (Exception ex)
                {
                    NotifyLogin($"Errore durante il refresh del token: {ex.Message}. Effettua il login.");
                    return null; // Restituisci null per indicare che il token non è valido
                }
            }

            return jwtToken; // Restituisci il token valido
        }
    }
}