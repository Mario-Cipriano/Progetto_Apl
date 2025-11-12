using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;
using System.Configuration;
using System.Security.Cryptography;
using System.Collections.Generic;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace Bike_rental
{
    public partial class LoginForm : Form
    {
        private int failedAttempts = 0;  // Variabile per tracciare i tentativi falliti
        private TokenService tokenService;
        private HttpClient httpClient;
        private Timer lockoutTimer;
      
        public LoginForm()
        {
            InitializeComponent();
            progressBar1.Visible = false;
            tokenService = new TokenService(); 
            httpClient = new HttpClient();
            tokenService.OnLoginRequired += TokenService_OnLogin;

            lockoutTimer = new System.Windows.Forms.Timer();
            lockoutTimer.Interval = 60000; // 1 minuto
            lockoutTimer.Tick += (s, e) => ResetFailedAttempts();
        }

       
        // funzione per centrare i controlli
        private void CenterControlHorizontally(Control ctrl)
        {
            ctrl.Left = (this.ClientSize.Width - ctrl.Width) / 2;
        }
        //calcola l'hash SHA256 (Secure Hash Algorithm 256-bit) di una stringa di password.
        private string ComputeSHA256Hash(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (var b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString();
            }
        }
        private void TokenService_OnLogin(string errorMessage)
        {
            // Questo metodo viene chiamato quando il token non è valido o è scaduto
            // Visualizza il messaggio di errore
            MessageBox.Show(errorMessage, "Errore di sessione", MessageBoxButtons.OK, MessageBoxIcon.Error);

            // Chiudi la finestra corrente
            this.Close();

            // Mostra il form di login
            LoginForm loginForm = new LoginForm();
            loginForm.ShowDialog();
        }
        // tasto login
        private async void button1_Click_1(object sender, EventArgs e)
        {
            linkLabel1.Enabled = false;

            if (CheckFailedAttempts())
            {
                return;
            }

            string username = this.textBox1.Text;
            string password = this.textBox2.Text;
        

            if (ValidateInputs(username, password))
            {
                button1.Enabled = false;
                progressBar1.Visible = true;
                progressBar1.Style = ProgressBarStyle.Marquee;

                DisableTextBoxes();
                string hashedPassword = ComputeSHA256Hash(password);


                bool isAuthenticated = await AuthenticateUser(username, hashedPassword);
                if (isAuthenticated)
                {
                    NavigateToDashboard();
                }
           
            }
            progressBar1.Visible = false;
            linkLabel1.Enabled = true;
            EnableTextBoxes();
            button1.Enabled = true;

        }

        //controlla il numero di tentativi e avvia time se supero i 3 tentativi falliti
        private bool CheckFailedAttempts()
        {
            if (failedAttempts >= 3)
            {
                MessageBox.Show("Troppi tentativi falliti. Riprova tra un minuto.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                lockoutTimer.Start();
                button1.Enabled = false;
                return true;
            }
            return false;
        }
        private void ResetFailedAttempts()
        {
            failedAttempts = 0;
            lockoutTimer.Stop();
            button1.Enabled=true;
            MessageBox.Show("Puoi provare a fare login di nuovo.", "Accesso sbloccato", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private bool ValidateInputs(string username, string password)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Username e password sono obbligatori.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            return true;
        }
        //gestione dei tentativi falliti di login
        private void HandleFailedLogin()
        {
         int tentativi_rimasti = 3 - failedAttempts;
         if (failedAttempts > 0)
        {
        MessageBox.Show($"Credenziali non valide. Tentativi rimanenti: {tentativi_rimasti}.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        else {
        MessageBox.Show("Troppi tentativi falliti. Riprova tra un minuto.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
           }      
         }

        //funzione per mandare richiesta di login
        private async Task<bool> AuthenticateUser(string username, string hashedPassword)
        {
            string apiUrl = ConfigurationManager.AppSettings["ApiUrlLogin"];
            if (string.IsNullOrWhiteSpace(apiUrl))
            {
                MessageBox.Show("API URL non configurato correttamente.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            Console.WriteLine($"Invio richiesta a {apiUrl} con username: {username}");

            
                //httpClient.Timeout = TimeSpan.FromMinutes(2);
                var credentials = new Dictionary<string, string>
        {
            { "Username", username },
            { "Password", hashedPassword }
        };

                Console.WriteLine($"Dati inviati: {JsonConvert.SerializeObject(credentials)}");
                var request = new Request<Dictionary<string, string>>("login", credentials);

                string json = JsonConvert.SerializeObject(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                try
                {
                    HttpResponseMessage response = await httpClient.PostAsync(apiUrl, content);
                    Console.WriteLine($"Status Code: {response.StatusCode}");

                    string responseContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"Risposta server: {responseContent}");

                    if (response.IsSuccessStatusCode)
                    {
                        // Prova a deserializzare la risposta come successo
                        var result = JsonConvert.DeserializeObject<Dictionary<string, string>>(responseContent);
                        if (result.ContainsKey("message") && result.ContainsKey("token") && result.ContainsKey("refreshToken"))
                        {
                            string message = result["message"];
                            string token = result["token"];
                            string refreshToken = result["refreshToken"];

                            if (!string.IsNullOrEmpty(token) && !string.IsNullOrEmpty(refreshToken))
                            {
                                tokenService.SaveToken(token, refreshToken);
                                tokenService.DecodeJwtPayload(token);
                                MessageBox.Show(message, "Successo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                return true;
                            }
                            else
                            {
                                MessageBox.Show("Token o refresh token vuoto.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                return false;
                            }
                        }
                    }
                    else
                    {
                        // Se la struttura della risposta non è quella attesa, prova a deserializzare un errore
                        var errorResponse = JsonConvert.DeserializeObject<dynamic>(responseContent);
                        string errorCode = errorResponse?.error?.code?.ToString();
                        string errorMessage = errorResponse?.error?.message?.ToString();

                        if (!string.IsNullOrEmpty(errorMessage))
                        {
                            switch (errorCode)
                            {
                                case "USER_NOT_FOUND":
                                    MessageBox.Show("Non sei registrato. Per favore registrati prima di effettuare il login.",
                                        "Errore di accesso", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                    break;
                                case "INVALID_CREDENTIALS":
                                    MessageBox.Show("Username o password errati. Riprova.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                    failedAttempts++;
                                    HandleFailedLogin();
                                    break;
                                default:
                                    MessageBox.Show(errorMessage, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                    break;
                            }
                        }
                    }
                }
                catch (TaskCanceledException)
                {
                    MessageBox.Show("La connessione ha impiegato troppo tempo. Riprova più tardi.",
                        "Errore di connessione", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch (HttpRequestException)
                {
                    MessageBox.Show("Impossibile connettersi al server. Controlla la tua connessione a Internet.",
                        "Errore di rete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Si è verificato un errore imprevisto: {ex.Message}",
                        "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            

            return false;
        }



        //funzione per aprire la dashboard se login ok
        private void NavigateToDashboard()
        {
            this.DialogResult = DialogResult.OK;  // Segnala che il login è andato a buon fine
            this.Hide();  // Chiude il LoginForm
            Dashboard dashboard = new Dashboard(tokenService, httpClient);
            dashboard.Show();  

        }

        private void linkLabel1_LinkClicked_1(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // Nascondi il form di login
            this.Hide();

            // mostra il form di registrazione
            RegisterForm registerForm = new RegisterForm();
            registerForm.ShowDialog();

            
        }

        private void pictureBox2_Click(object sender, EventArgs e)
        {
            TogglePasswordVisibility();
        }

        private void TogglePasswordVisibility()
        {
            textBox2.UseSystemPasswordChar = !textBox2.UseSystemPasswordChar;
            pictureBox2.Image = textBox2.UseSystemPasswordChar
                ? Properties.Resources.eye_open1  // Icona occhio chiuso
                : Properties.Resources.eye_close1; // Icona occhio aperto
        }

        private void DisableTextBoxes()
        {
            textBox1.Enabled = false;
            textBox2.Enabled = false;
        }

        private void EnableTextBoxes()
        {
            textBox1.Enabled = true;
            textBox2.Enabled = true;
        }
    }
}