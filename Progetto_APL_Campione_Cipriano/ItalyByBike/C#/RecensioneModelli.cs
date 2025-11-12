using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bike_rental
{
    public partial class RecensioneModelli : Form
    {
        private TokenService tokenService;
        private HttpClient httpClient;
        private DatiCliente currentUserData;

        public RecensioneModelli(TokenService tokenService, HttpClient httpClient, DatiCliente currentUserData)
        {
            this.tokenService = tokenService;
            this.httpClient = httpClient;
            this.currentUserData = currentUserData;
            InitializeComponent();
        }

        private async void RecensioneModelli_Load(object sender, EventArgs e)
        {
           
                if (tokenService == null || httpClient == null || currentUserData == null)
                {
                    ShowLoginForm("Errore: dati sessione non disponibili. Effettua di nuovo il login.");
                    return;
                }

               Nomelabel.Text = "Nome: " + currentUserData.Nome;
               Cognomelabel.Text = "Cognome: " + currentUserData.Cognome;
                await LoadModels();

            }
        private void ShowLoginForm(string message)
        {
            MessageBox.Show(message);
            tokenService?.ClearTokens();
            tokenService?.ClearClientId();
            this.currentUserData = null;
            this.Hide();
            LoginForm loginForm = new LoginForm();
            loginForm.ShowDialog();
            this.Close();
        }

        private async void buttonVediRecensioni_Click(object sender, EventArgs e)
        {
            
            await LoadReviewsForModel();
        }
        private async Task LoadModels()
        {
            comboBoxModelli.DataSource = null; // Pulisci la ComboBox
            try
            {
                string jwtToken = await tokenService.GetValidJwtToken();
                if (string.IsNullOrEmpty(jwtToken))
                {
                    MessageBox.Show("Impossibile caricare i modelli di bici. Riprova più tardi.", "Errore di Autenticazione", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                httpClient.DefaultRequestHeaders.Clear();
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);

                string apiUrlModels = ConfigurationManager.AppSettings["ApiUrlModelli"];
                if (string.IsNullOrEmpty(apiUrlModels))
                {
                    MessageBox.Show("L'URL per la lista dei modelli non è configurato.", "Errore di Configurazione", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                HttpResponseMessage response = await httpClient.GetAsync(apiUrlModels);
                string json = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var modelli = JsonConvert.DeserializeObject<List<ModelloBici>>(json);
                    if (modelli != null && modelli.Any())
                    {
                        comboBoxModelli.DisplayMember = "nome"; // Proprietà da mostrare nell'elenco
                        comboBoxModelli.ValueMember = "id";     // Proprietà da usare come valore sottostante
                        comboBoxModelli.DataSource = modelli;
                        comboBoxModelli.SelectedIndex = -1; // Nessun elemento selezionato di default
                    }
                    else
                    {
                        MessageBox.Show("Nessun modello di bici disponibile per la selezione.", "Nessun Modello", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    var errorObject = JObject.Parse(json);
                    string errorMessage = errorObject["error"]?["message"]?.ToString() ?? $"Errore sconosciuto dal server ({response.StatusCode}).";
                    MessageBox.Show($"Errore durante il recupero dei modelli: {errorMessage}", "Errore Caricamento Modelli", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (HttpRequestException httpEx)
            {
                MessageBox.Show($"Errore di rete o HTTP durante il recupero dei modelli: {httpEx.Message}", "Errore di Connessione", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (JsonException jsonEx)
            {
                MessageBox.Show($"Errore durante la deserializzazione JSON dei modelli: {jsonEx.Message}", "Errore Dati", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Si è verificato un errore inatteso durante il caricamento dei modelli: " + ex.Message, "Errore Generico", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task LoadReviewsForModel()
        {
            dataGridViewRecensioni.DataSource = null;

            if (comboBoxModelli.SelectedItem == null)
            {
                MessageBox.Show("Seleziona un modello dalla lista per visualizzare le recensioni.", "Selezione Modello Necessaria", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                dataGridViewRecensioni.DataSource = null;
                return;
            }

            //  Recupera l'ID e il nome del modello direttamente dalla ComboBox
            ModelloBici selectedModel = (ModelloBici)comboBoxModelli.SelectedItem;
            int idModello = selectedModel.Id;
            string nomeModelloSelezionato = selectedModel.Nome;
            label4.Text = "Recensioni su " + nomeModelloSelezionato;
            label4.Visible = true;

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


                string apiUrlRecensioni = ConfigurationManager.AppSettings["ApiUrlRecensioni"];
                if (string.IsNullOrEmpty(apiUrlRecensioni))
                {
                    MessageBox.Show("L'URL per le recensioni non è configurato.", "Errore di Configurazione", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                string fullUrl = $"{apiUrlRecensioni}/{idModello}"; // Usa l'idModello appena recuperato

                HttpResponseMessage response = await httpClient.GetAsync(fullUrl);
                string json = await response.Content.ReadAsStringAsync();
                Console.WriteLine(json);    

                if (response.IsSuccessStatusCode)
                {
                    var recensioni = JsonConvert.DeserializeObject<List<InfoRecensioni>>(json);

                    if (recensioni != null && recensioni.Any())
                    {
                        dataGridViewRecensioni.DataSource = recensioni;

                        // Applica le impostazioni delle colonne
                        string[] colonneDaNascondereRecensioni = { "IdModello", "IdCliente", "IdNoleggio" };
                        foreach (var col in colonneDaNascondereRecensioni)
                        {
                            if (dataGridViewRecensioni.Columns.Contains(col))
                            {
                                dataGridViewRecensioni.Columns[col].Visible = false;
                            }
                        }
                        if (dataGridViewRecensioni.Columns.Contains("Testo"))
                        {
                            dataGridViewRecensioni.Columns["Testo"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                            dataGridViewRecensioni.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

                        }
                    }
                    else
                    {
                        Console.WriteLine("NESSUNA RECENSIONE TROVATA");
                        dataGridViewRecensioni.DataSource = null;
                    }
                }
                else
                {
                    var errorObject = JObject.Parse(json);
                    string errorMessage = errorObject["error"]?["message"]?.ToString() ?? $"Errore sconosciuto dal server ({response.StatusCode}).";
                    MessageBox.Show($"Errore durante il recupero delle recensioni: {errorMessage}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);

                }
            }
            catch (HttpRequestException httpEx)
            {
                MessageBox.Show($"Errore di rete o HTTP durante il recupero delle recensioni: {httpEx.Message}", "Errore di Connessione", MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
            catch (JsonException jsonEx)
            {
                MessageBox.Show($"Errore durante la deserializzazione JSON delle recensioni: {jsonEx.Message}", "Errore Dati", MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
            catch (Exception ex)
            {
                MessageBox.Show("Si è verificato un errore inatteso durante il caricamento delle recensioni: " + ex.Message, "Errore Generico", MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
          
                this.Hide();
                Noleggi noleggi = new Noleggi(tokenService, httpClient,currentUserData);
                noleggi.Show();
        }
        private async void buttonAggiorna_Click(object sender, EventArgs e)
        {

            await LoadReviewsForModel();
            
        }

    }

}

