using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bike_rental
{
    public partial class StoricoNoleggi : Form
    {
        private TokenService tokenService;
        private HttpClient httpClient;
        private DatiCliente currentUserData;
      
        public StoricoNoleggi(TokenService tokenService, HttpClient httpClient, DatiCliente currentUserData)
        {
            InitializeComponent();
            this.tokenService = tokenService;
            this.httpClient = httpClient;
            this.currentUserData = currentUserData;
           
        }
        private void StoricoNoleggi_SizeChanged(object sender, EventArgs e)
        {
            // Ottieni l'altezza attuale del panel1 (la sidebar)
            int panel1Height = panel1.Height;

            // Calcola le nuove posizioni Verticali (Top)
            
          
            label1.Top = (int)(panel1Height * 0.05f); 
            label2.Top = (int)(panel1Height * 0.15f); 
            // Posiziona nomeLabel
            nomeLabel.Top = (int)(panel1Height * 0.30f);
           
            // Posiziona cognomeLabel
            cognomeLabel.Top = (int)(panel1Height * 0.38f);
           
            // Posiziona buttonModificaNoleggio
            buttonModificaNoleggio.Top = (int)(panel1Height * 0.55f); 
            // Centra il bottone orizzontalmente
            buttonModificaNoleggio.Left = (panel1.Width - buttonModificaNoleggio.Width) / 2;

            // Posiziona buttonAnnullaNoleggio
            buttonAnnullaNoleggio.Top = (int)(panel1Height * 0.65f); 
            // Centra il bottone orizzontalmente
            buttonAnnullaNoleggio.Left = (panel1.Width - buttonAnnullaNoleggio.Width) / 2;

        }
        private async void StoricoNoleggi_Load(object sender, EventArgs e)
        {
            if (this.tokenService == null || this.httpClient == null || this.currentUserData == null)
            {
                Console.WriteLine(" Dipendenze o dati utente non impostati.");
                ShowLoginForm("Errore: dati sessione non disponibili. Effettua di nuovo il login.");
                return;
            }
            nomeLabel.Text = "Nome: " + this.currentUserData.Nome;
            cognomeLabel.Text = "Cognome: " + this.currentUserData.Cognome;

            
            await LoadRental();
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
            this.Hide();
            LoginForm loginForm = new LoginForm();
            loginForm.ShowDialog();
            this.Close();
        }

        private async Task LoadRental()
        {
            // Pulisci il DataGridView prima di caricare nuovi dati
            dataGridView1.DataSource = null;
           
            try
            {
                string jwtToken = await tokenService.GetValidJwtToken();
                if (string.IsNullOrEmpty(jwtToken))
                {
                    ShowLoginForm("Per favore effettua il login di nuovo.");
                    return;
                }

                int ClientId = tokenService.GetClientId();

                httpClient.DefaultRequestHeaders.Clear();
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);

                string apiUrl = ConfigurationManager.AppSettings["ApiUrlNoleggiUtente"];
                string fullUrl = $"{apiUrl}/{ClientId}";

                HttpResponseMessage response = await httpClient.GetAsync(fullUrl);
                string json = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var noleggi = JsonConvert.DeserializeObject<List<InfoNoleggi>>(json);
                    if (noleggi != null)
                    {
                        dataGridView1.DataSource = noleggi;

                        if (dataGridView1.Columns.Contains("PrezzoOrario") || dataGridView1.Columns.Contains("IdBicicletta") || dataGridView1.Columns.Contains("IdModello")|| dataGridView1.Columns.Contains("IdStazioneNoleggio")|| dataGridView1.Columns.Contains("Id")|| dataGridView1.Columns.Contains("ModificheEffettuate"))
                        {
                            
                            dataGridView1.Columns["PrezzoOrario"].Visible = false;
                            dataGridView1.Columns["IdBicicletta"].Visible = false;
                            dataGridView1.Columns["IdModello"].Visible = false;
                            dataGridView1.Columns["IdStazioneNoleggio"].Visible = false;
                            dataGridView1.Columns["ModificheEffettuate"].AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells;
                            dataGridView1.Columns["Id"].AutoSizeMode = DataGridViewAutoSizeColumnMode.DisplayedCells; ;
                        }
                    }
                }
                else
                {
                    var errorObject = JObject.Parse(json);
                    string errorMessage = errorObject["error"]?["message"]?.ToString() ?? "Errore sconosciuto dal server.";
                    MessageBox.Show($"{errorMessage}", "Noleggi non trovati", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
            }
            catch (HttpRequestException httpEx)
            {
                MessageBox.Show($"Errore di rete o HTTP: {httpEx.Message}");
                dataGridView1.DataSource = null; // Pulisci il DataGridView in caso di errore
            }
            catch (JsonException jsonEx)
            {
                MessageBox.Show($"Errore durante la deserializzazione JSON dei noleggi: {jsonEx.Message}", "Errore Dati", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Si è verificato un errore durante il caricamento dei noleggi: " + ex.Message);
                dataGridView1.DataSource = null; // Pulisci il DataGridView in caso di errore
            }
        }

        //  Gestore per la selezione delle righe 
        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            // Controlla se almeno una riga è selezionata
            if (dataGridView1.SelectedRows.Count > 0)
            {
                // Ottieni la prima riga selezionata
                DataGridViewRow selectedRow = dataGridView1.SelectedRows[0];

                // Ottieni l'oggetto InfoNoleggi associato alla riga
                InfoNoleggi selectedNoleggio = selectedRow.DataBoundItem as InfoNoleggi;

                if (selectedNoleggio != null)
                {
                    // Abilita i pulsanti se il noleggio è 'attivo' O 'effettuato'
                    string statoNoleggio = selectedNoleggio.Stato?.ToLower(); // Ottieni lo stato in minuscolo

                    bool isModifiableOrCancellable = statoNoleggio == "attivo" || statoNoleggio == "programmato";

                    buttonModificaNoleggio.Enabled = isModifiableOrCancellable;
                    buttonAnnullaNoleggio.Enabled = isModifiableOrCancellable;
                }
                else
                {
                    // Se per qualche motivo non riesci a ottenere l'oggetto, disabilita i pulsanti
                    buttonModificaNoleggio.Enabled = false;
                    buttonAnnullaNoleggio.Enabled = false;
                }
            }
           
        }

        //  Gestore per il pulsante Annulla Noleggio 
        private async void buttonAnnullaNoleggio_Click(object sender, EventArgs e)
        {
            // Assicurati che ci sia una riga selezionata e che il pulsante sia abilitato
            if (dataGridView1.SelectedRows.Count == 0 || !buttonAnnullaNoleggio.Enabled)
            {
                MessageBox.Show("Seleziona un noleggio programmato da annullare.", "Selezione Mancante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Ottieni l'oggetto InfoNoleggi dalla riga selezionata
            DataGridViewRow selectedRow = dataGridView1.SelectedRows[0];
            InfoNoleggi noleggioDaAnnullare = selectedRow.DataBoundItem as InfoNoleggi;

            if (noleggioDaAnnullare == null)
            {
                MessageBox.Show("Errore nel recupero dei dati del noleggio selezionato.", "Errore Interno", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Chiedi conferma all'utente
            DialogResult confirmResult = MessageBox.Show(
                $"Sei sicuro di voler annullare il noleggio ID {noleggioDaAnnullare.Id}?", // Usa l'ID del noleggio
                "Conferma Annullamento",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirmResult == DialogResult.Yes)
            {
                // Chiama il metodo per annullare il noleggio
                await AnnullaNoleggioAsync(noleggioDaAnnullare.Id); // Passa l'ID del noleggio
            }
        }

        //  Metodo asincrono per inviare la richiesta di annullamento al server 
        private async Task AnnullaNoleggioAsync(int noleggioId)
        {
            try
            {
                string jwtToken = await tokenService.GetValidJwtToken();
                if (string.IsNullOrEmpty(jwtToken))
                {
                    ShowLoginForm("Per favore effettua il login di nuovo.");
                    return;
                }

                httpClient.DefaultRequestHeaders.Clear();
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);


                string apiUrlAnnulla = ConfigurationManager.AppSettings["ApiUrlAnnullaNoleggio"]; // Esempio di chiave di configurazione
                if (string.IsNullOrEmpty(apiUrlAnnulla))
                {
                    MessageBox.Show("URL per l'annullamento del noleggio non configurato.", "Errore di Configurazione", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string fullUrl = $"{apiUrlAnnulla}/{noleggioId}"; // Costruisci l'URL con l'ID

                HttpResponseMessage response = await httpClient.DeleteAsync(fullUrl); 

                string responseBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var jsonResponse = JsonConvert.DeserializeObject<Dictionary<string, string>>(responseBody);
                    if (jsonResponse != null && jsonResponse.ContainsKey("message"))
                    {
                        // Visualizza il messaggio di successo restituito dal server
                        MessageBox.Show(jsonResponse["message"], "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        // Ricarica i noleggi per aggiornare il DataGridView
                        await LoadRental();
                        currentUserData.NumeroNoleggiAttiviProgrammatiAnnullati += 1;
                    }
                }
                else
                {
                    // Gestisci le risposte di errore dal server

                    var errorObject = JObject.Parse(responseBody);
                    string errorMessage = errorObject["error"]?["message"]?.ToString() ?? "Errore sconosciuto dal server.";
                    MessageBox.Show($"Errore nell'annullamento del noleggio: {errorMessage}", "Errore Annullamento", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
             
            }
            
            catch (HttpRequestException httpEx)
            {
                MessageBox.Show($"Errore di rete o HTTP durante l'annullamento del noleggio: {httpEx.Message}", "Errore di Rete", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Si è verificato un errore durante l'annullamento del noleggio: {ex.Message}", "Errore Generico", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        // Gestore per il pulsante Modifica Noleggio 
        private void buttonModificaNoleggio_Click(object sender, EventArgs e)
        {
            // Assicurati che ci sia una riga selezionata e che il pulsante sia abilitato
            if (dataGridView1.SelectedRows.Count == 0 || !buttonModificaNoleggio.Enabled)
            {
                MessageBox.Show("Seleziona un noleggio attivo o effettuato da modificare.", "Selezione Mancante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Ottieni l'oggetto InfoNoleggi dalla riga selezionata
            DataGridViewRow selectedRow = dataGridView1.SelectedRows[0];
            InfoNoleggi noleggioDaModificare = selectedRow.DataBoundItem as InfoNoleggi;

            if (noleggioDaModificare == null)
            {
                MessageBox.Show("Errore nel recupero dei dati del noleggio selezionato.", "Errore Interno", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
           
            int maxModificheConsentite = 2; // limite di modifiche

            //Controllo sul numero di modifiche
            if (noleggioDaModificare.ModificheEffettuate >= maxModificheConsentite)
            {
                MessageBox.Show($" Hai raggiunto il limite massimo di modifiche consentite per questo noleggio.Contatta l'admin!!.", "Limite Modifiche Raggiunto",  MessageBoxButtons.OK, MessageBoxIcon.Information);
                return; 
            }
            this.Close();
            ModificaNoleggioForm modificaForm = new ModificaNoleggioForm(noleggioDaModificare, tokenService, httpClient, currentUserData);
            modificaForm.ShowDialog();
        }
        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Hide();
            Dashboard dashboardForm = new Dashboard(tokenService, httpClient);
            dashboardForm.Show();
            this.Close(); 
        }

        private async void buttonAggiorna_Click(object sender, EventArgs e)
        {
            await LoadRental();
        }
    }
}



