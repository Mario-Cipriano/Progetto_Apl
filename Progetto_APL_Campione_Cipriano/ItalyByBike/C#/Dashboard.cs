using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;


namespace Bike_rental
{
    public partial class Dashboard : Form
    {
        private TokenService tokenService; // Campo per l'istanza passata
        private HttpClient httpClient;   // Campo per l'istanza passata
        private DatiCliente currentUserData;

        public Dashboard(TokenService tokenService, HttpClient httpClient)
        {
            InitializeComponent();
            this.tokenService = tokenService; // Assegna l'istanza passata
            this.httpClient = httpClient;

        }
        private void Dashboard_SizeChanged(object sender, EventArgs e)
        {
            // Ottieni l'altezza attuale del panel1 (la sidebar)
            int panel1Height = panel1.Height;

            label2.Top = (int)(panel1Height * 0.05f);

            // Posiziona nomeLabel
            nomeLabel.Top = (int)(panel1Height * 0.20f);

            // Posiziona cognomeLabel
            cognomeLabel.Top = (int)(panel1Height * 0.30f); 
            // Posiziona usernameLabel
            usernameLabel.Top = (int)(panel1Height * 0.40f); 

        }
        

        private async void Dashboard_Load(object sender, EventArgs e)
        {
           
            await LoadUserData();
        }

        private async Task LoadUserData()
        {
            string jwtToken = await tokenService.GetValidJwtToken();
           
            if (string.IsNullOrEmpty(jwtToken))
            {
                ShowLoginForm(" Per favore effettua di nuovo il login.");
                return; 
            }
            
                // Decodifica il JWT e ottieni i dati
            var payloadJson = tokenService.DecodeJwtPayload(jwtToken);
            if (payloadJson == null)
            {
                ShowLoginForm("Token non valido, effettua di nuovo il login.");
                return; //  Interrompi anche se payload non valido
            }

                DatiCliente info_cliente = await GetClientData(jwtToken,httpClient);
                    if (info_cliente != null)
                    {
                        this.currentUserData = info_cliente;
                      
                        // Aggiorna la UI
                        usernameLabel.Text = "Username: " +this.currentUserData.Username;
                        nomeLabel.Text = "Nome: " + this.currentUserData.Nome;
                        cognomeLabel.Text = "Cognome: " + this.currentUserData.Cognome;
                        label4.Text = $"Benvenuto, {this.currentUserData.Nome}!";
                        
                    }
                    else
                    {
                        Console.WriteLine(" info_cliente è NULL!");
                        MessageBox.Show("Errore: Impossibile recuperare i dati cliente.");
                       
                    }
            
        }
        private async Task<DatiCliente> GetClientData(string jwtToken,HttpClient client)
        {
            try
            {
                
                
                    // Imposta il token nell'header Authorization
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);

                    // Recupera l'ID utente estratto dal token
                    int ClientId = tokenService.GetClientId();
                    if (ClientId == 0) 
                    {
                        MessageBox.Show("ID cliente non trovato.");
                        return null;
                    }

                    // Costruisci l'URL dell'endpoint API utilizzando l'ID utente
                    string ClientInfoUrl = ConfigurationManager.AppSettings["ClientInfoUrl"];

                    HttpResponseMessage response = await client.GetAsync($"{ClientInfoUrl}/{ClientId}");
                    string jsonResponse = await response.Content.ReadAsStringAsync();
                if (response.IsSuccessStatusCode)
                {

                    Console.WriteLine("JSON ricevuto: " + jsonResponse);
                    DatiCliente userData = JsonConvert.DeserializeObject<DatiCliente>(jsonResponse);
                    return userData;
                }
                else
                {
                    var errorObject = JObject.Parse(jsonResponse);
                    string errorMessage = errorObject["error"]?["message"]?.ToString() ?? "Errore sconosciuto dal server.";
                    MessageBox.Show($"Errore: {errorMessage}", "Errore ", MessageBoxButtons.OK, MessageBoxIcon.Error);

                }
            } 
            catch (Exception ex)
            {
                MessageBox.Show("Errore durante la richiesta al server: " + ex.Message);
            }
            return null;
        }
        private void ShowLoginForm(string message)
        {
            MessageBox.Show(message);
            if (tokenService != null)
            {
                tokenService.ClearTokens();
                tokenService.ClearClientId();
            }
            this.currentUserData = null;
            // SessionManager.CurrentUser = null;
            this.Hide();
            LoginForm loginForm = new LoginForm();
            loginForm.ShowDialog();
            this.Close();
   
        }

        private void Logout()
        {
            try
            {
                // Gestisci il logout dell'utente
                ShowLoginForm("Sei stato disconnesso. Effettua il login.");
              
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Errore durante il logout: {ex.Message}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Centralizza la logica di controllo del token
        private async Task NavigateToDashboard(Func<Form> formFactory)
        {
            string jwtToken = await tokenService.GetValidJwtToken();
            if (string.IsNullOrEmpty(jwtToken))
            {
                ShowLoginForm( "Per favore effettua di nuovo il login.");
                return;
            }
            else
            {
                this.Hide();
                Form form = formFactory();
                form.Show();

            }
        }

        private async void linkLabelNoleggi_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            await NavigateToDashboard(() => new Noleggi(tokenService, httpClient, currentUserData));
        }

        private async void linkLabelStoricoNoleggi_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            await NavigateToDashboard(() => new StoricoNoleggi(tokenService, httpClient, currentUserData));
        }

        private async void linkLabelAvvisi_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            await NavigateToDashboard(() => new Avvisi(tokenService, httpClient, currentUserData));
        }

        private async void linkLabelRecensioni_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            await NavigateToDashboard(() => new Recensioni(tokenService, httpClient, currentUserData));
        }
        private async void linkLabelMieRecensioni_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            await NavigateToDashboard(() => new MieRecensioni(tokenService, httpClient, currentUserData));
        }
        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Logout();
        }

       
    }
}
