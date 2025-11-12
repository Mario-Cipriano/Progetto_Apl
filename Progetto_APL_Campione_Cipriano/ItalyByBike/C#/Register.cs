using System;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Configuration;
using Newtonsoft.Json;
using System.Security.Cryptography;
using System.Collections.Generic;
using Bike_rental;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using BCrypt.Net;

namespace Bike_rental
{
    public partial class RegisterForm : Form
    {
        private static readonly HttpClient client = new HttpClient();

        public RegisterForm()
        {
            InitializeComponent();
            progressBar1.Visible = false;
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

        //eseguo i controlli e se validi mando la richiesta al server
        private async void button1_Click_1(object sender, EventArgs e)
        {
            button1.Enabled = false;
            progressBar1.Visible = false;
            linkLabel1.Enabled = false;
            DisableTextBoxes();

            try
            {
                string nome = textBox1.Text.Trim();
                string cognome = textBox2.Text.Trim();
                string età = textBox3.Text.Trim();
                string email = textBox4.Text.Trim();
                string username = textBox5.Text.Trim();
                string password = textBox6.Text.Trim();
                string confirmPassword = textBox7.Text.Trim();

                if (!AllFieldsFilled())
                {
                    MessageBox.Show("Si prega di compilare tutti i campi obbligatori.");
                    HighlightEmptyFields();
                    return;
                }

                if (!IsValidName(nome) || !IsValidName(cognome))
                {
                    MessageBox.Show("Nome e cognome devono contenere solo lettere e avere almeno 3 caratteri.");
                    textBox1.BackColor = System.Drawing.Color.LightYellow;
                    textBox2.BackColor = System.Drawing.Color.LightYellow;
                    return;
                }
                else
                {
                    textBox1.BackColor = System.Drawing.Color.White;
                    textBox2.BackColor = System.Drawing.Color.White;
                }

                if (!IsValidAge(età))
                {
                    MessageBox.Show("Inserisci un'età valida (numero intero, ad esempio tra 18 e 120).");
                    textBox3.BackColor = System.Drawing.Color.LightYellow;
                    return;
                }
                else
                {
                    textBox3.BackColor = System.Drawing.Color.White;
                }

                if (!IsValidEmail(email))
                {
                    MessageBox.Show("Inserisci un'email valida.");
                    textBox4.BackColor = System.Drawing.Color.LightYellow;
                    return;
                }
                else
                {
                    textBox4.BackColor = System.Drawing.Color.White;
                }

                if (!IsValidUsername(username))
                {
                    MessageBox.Show("Lo username deve essere alfanumerico, contenere almeno 4 e massimo 15 caratteri e almeno una lettera.");
                    textBox5.BackColor = System.Drawing.Color.LightYellow;
                    return;
                }
                else
                {
                    textBox5.BackColor = System.Drawing.Color.White;
                }

                if (!IsValidPassword(password))
                {
                    MessageBox.Show("La password deve contenere almeno 8 caratteri, una lettera maiuscola, una minuscola, un numero e un carattere speciale, senza spazi.");
                    textBox6.BackColor = System.Drawing.Color.LightYellow;
                    return;
                }
                else
                {
                    textBox6.BackColor = System.Drawing.Color.White;
                }

                if (password != confirmPassword)
                {
                    MessageBox.Show("La conferma della password non corrisponde alla password inserita.");
                    textBox7.BackColor = System.Drawing.Color.LightYellow;
                    return;
                }
                else
                {
                    textBox7.BackColor = System.Drawing.Color.White;
                }

                progressBar1.Visible = true;
                progressBar1.Style = ProgressBarStyle.Marquee;
                // Aggiungi una variabile di controllo per la registrazione riuscita
                string hashedPassword = ComputeSHA256Hash(password);

                bool registrationSuccess = await SendData(nome, cognome, età, email, username, hashedPassword);

                // Se la registrazione ha successo, reset dei campi e apertura login form
                if (registrationSuccess)
                {
                    ResetFields();

                    this.Hide();
                    LoginForm loginForm = new LoginForm();
                    loginForm.ShowDialog();
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                // Debug: log degli errori
                Console.WriteLine($"Errore durante la registrazione: {ex.Message}");
            }
            finally
            {
                progressBar1.Visible = false;
                button1.Enabled = true;
                linkLabel1.Enabled = true;
                EnableTextBoxes();
            }
        }
       // La funzione AllFieldsFilled() è un metodo che ha lo scopo di verificare se tutti i campi sono validis 
        private bool AllFieldsFilled()
        {
            return !string.IsNullOrWhiteSpace(textBox1.Text) &&
                   !string.IsNullOrWhiteSpace(textBox2.Text) &&
                   !string.IsNullOrWhiteSpace(textBox3.Text) &&
                   !string.IsNullOrWhiteSpace(textBox4.Text) &&
                   !string.IsNullOrWhiteSpace(textBox5.Text) &&
                   !string.IsNullOrWhiteSpace(textBox6.Text) &&
                   !string.IsNullOrWhiteSpace(textBox7.Text);
        }
        //dopo che si è verificato l'errore il campo dove si è verificato viene evidenziato di giallo
        private void HighlightEmptyFields()
        {
            foreach (var textBox in new[] { textBox1, textBox2, textBox3, textBox4, textBox5, textBox6, textBox7 })
            {
                if (string.IsNullOrWhiteSpace(textBox.Text))
                {
                    textBox.BackColor = System.Drawing.Color.LightYellow;
                }
                else
                {
                    textBox.BackColor = System.Drawing.Color.White;
                }
            }
        }
        private bool IsValidName(string input)
        {
            return input.Length >= 2 && input.All(char.IsLetter);
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
        
        //controlli che vengono appilicati sui vari textBox

        private bool IsValidUsername(string username)
        {
            return !string.IsNullOrWhiteSpace(username) &&
                   username.Length >= 4 &&
                   username.Length <= 15 &&
                   username.All(char.IsLetterOrDigit) &&
                   username.Any(char.IsLetter);
        }

        private bool IsValidPassword(string password)
        {
            return !string.IsNullOrWhiteSpace(password) &&
                   password.Length >= 8 &&
                   password.Any(char.IsUpper) &&
                   password.Any(char.IsLower) &&
                   password.Any(char.IsDigit) &&
                   password.Any(c => "!@#$%^&*()-_=+[]{}|;:'\",.<>?/`~".Contains(c)) &&
                   !password.Any(char.IsWhiteSpace);
        }

        private bool IsValidAge(string età)
        {
            if (int.TryParse(età, out int valoreEtà))
            {
                return valoreEtà >= 14 && valoreEtà <= 120;
            }
            return false;
        }
        private void ResetFields()
        {
            foreach (var textBox in new[] { textBox1, textBox2, textBox3, textBox4, textBox5, textBox6, textBox7 })
            {
                textBox.Clear();
                textBox.BackColor = System.Drawing.Color.White;
            }
        }
        //funzione che manda i dati del cliente al server
        private async Task<bool> SendData(string nome, string cognome, string età, string email, string username, string hashedPassword)
        {
            try
            {
                string apiUrl = ConfigurationManager.AppSettings["ApiUrlRegister"];
                if (string.IsNullOrWhiteSpace(apiUrl))
                {
                    throw new Exception("L'URL dell'API non è configurato correttamente.");
                }

        
                // Crea un oggetto Request con i dati di registrazione
                var requestData = new Dictionary<string, string> {
                { "Nome", nome },
                { "Cognome", cognome },
                { "Età", età },
                { "Email", email },
                { "Username", username },
                { "Password", hashedPassword }
               };

                Console.WriteLine($"Dati inviati: {JsonConvert.SerializeObject(requestData)}");

                var request = new Request<Dictionary<string, string>>("register", requestData);

                // Serializza l'oggetto Request in JSON
                string jsonData = JsonConvert.SerializeObject(request);
                var content = new StringContent(jsonData, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await client.PostAsync(apiUrl, content);
                string responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    // Deserializza la risposta per ottenere il messaggio
                    var responseObject = JsonConvert.DeserializeObject<Dictionary<string, string>>(responseContent);

                    // Se la risposta contiene un messaggio di successo
                    if (responseObject.ContainsKey("message"))
                    {
                        MessageBox.Show(responseObject["message"], "Risposta dal Server", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return true;
                    }
                }
                else
                {
                    // Gestione degli errori provenienti dal server
                    var errorResponse = JsonConvert.DeserializeObject<Dictionary<string, string>>(responseContent);
                    if (errorResponse.ContainsKey("error"))
                    {
                        // Mostra l'errore in un MessageBox
                        MessageBox.Show($"Errore: {errorResponse["error"]}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    else
                    {
                        MessageBox.Show("Si è verificato un errore sconosciuto", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Si è verificato un errore durante l'invio dei dati: {ex.Message}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Console.WriteLine($"Errore durante l'invio dei dati: {ex.Message}");
            }
            return false;
        }


        private void linkLabel1_LinkClicked_1(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Hide();
            LoginForm loginForm = new LoginForm();
            loginForm.ShowDialog();
            // loginForm.Show();
            this.Close();
        }
        //gestisco l'attivaziono e la disattivazione dell'icona per mostrare la password in chiaro
        private void pictureBox1_Click_1(object sender, EventArgs e)
        {
            if (textBox6.UseSystemPasswordChar)
            {
                textBox6.UseSystemPasswordChar = false;
                pictureBox1.Image = Properties.Resources.eye_close1;
            }
            else
            {
                textBox6.UseSystemPasswordChar = true;
                pictureBox1.Image = Properties.Resources.eye_open1;
            }
        }

        private void pictureBox2_Click_1(object sender, EventArgs e)
        {
            if (textBox7.UseSystemPasswordChar)
            {
                textBox7.UseSystemPasswordChar = false;
                pictureBox2.Image = Properties.Resources.eye_close1;
            }
            else
            {
                textBox7.UseSystemPasswordChar = true;
                pictureBox2.Image = Properties.Resources.eye_open1;
            }
        }
        //resetto i campi quando la richiesta di registrazione è ok
        private void DisableTextBoxes()
        {
            textBox1.Enabled = false;
            textBox2.Enabled = false;
            textBox3.Enabled = false;
            textBox4.Enabled = false;
            textBox5.Enabled = false;
            textBox6.Enabled = false;
            textBox7.Enabled = false;
        }
        //riabilita campi per essere riusati o dopo un errore o dopo una registrazione ok
        private void EnableTextBoxes()
        {
            textBox1.Enabled = true;
            textBox2.Enabled = true;
            textBox3.Enabled = true;
            textBox4.Enabled = true;
            textBox5.Enabled = true;
            textBox6.Enabled = true;
            textBox7.Enabled = true;
        }

    }

}






