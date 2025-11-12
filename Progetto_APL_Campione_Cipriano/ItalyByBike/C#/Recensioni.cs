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
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bike_rental
{
    public partial class Recensioni : Form
    {
        private TokenService tokenService;
        private HttpClient httpClient;
        private DatiCliente currentUserData;
        //hash set che contiene i noleggi che hanno recensione in attesa di moderazione
        private HashSet<int> pendingReviewNoleggi = new HashSet<int>();
        public Recensioni(TokenService tokenService, HttpClient httpClient, DatiCliente currentUserData)
        {
            InitializeComponent();
            this.tokenService = tokenService;
            this.httpClient = httpClient;
            this.currentUserData = currentUserData;
        }

        private async void Recensioni_Load(object sender, EventArgs e)
        {
            if (tokenService == null || httpClient == null || currentUserData == null)
            {
                ShowLoginForm("Errore: dati sessione non disponibili. Effettua di nuovo il login.");
                return;
            }

            Nomelabel.Text = "Nome: " + currentUserData.Nome;
            Cognomelabel.Text = "Cognome: " + currentUserData.Cognome;
            await LoadCompletedRental();
            await LoadPendingReviews();
            

        }

        private void Recensioni_SizeChanged(object sender, EventArgs e)
        {
            // Ottieni l'altezza attuale del panel1 (la sidebar)
            int panel1Height = panel1.Height;

            // Calcola le nuove posizioni Verticali (Top)
            // Ogni controllo sarà posizionato a una certa percentuale dell'altezza totale del panel1.
            // Questo li sposterà verso il basso all'aumentare dell'altezza.

            label1.Top = (int)(panel1Height * 0.05f); // Esempio: 5% dall'alto del panel1
            label4.Top = (int)(panel1Height * 0.20f); // Esempio: 15% dall'alto del panel1

            // Posiziona nomeLabel
            Nomelabel.Top = (int)(panel1Height * 0.40f); // Esempio: 30% dall'alto del panel1

            // Posiziona cognomeLabel
            Cognomelabel.Top = (int)(panel1Height * 0.52f); // Esempio: 40% dall'alto del panel1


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

        private async Task LoadCompletedRental()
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

                // Qui aggiungo il filtro per lo stato "completato"
                string fullUrl = $"{apiUrl}/{ClientId}?stato=completato";

                HttpResponseMessage response = await httpClient.GetAsync(fullUrl);
                string json = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var noleggi = JsonConvert.DeserializeObject<List<InfoNoleggi>>(json);
                    if (noleggi != null)
                    {


                        dataGridView1.DataSource = noleggi;
                        //seleziono le righe da non mostrare nel datagrid
                        string[] colonneDaNascondere = {"PrezzoOrario", "IdBicicletta", "IdStazioneNoleggio",
                         "ModificheEffettuate", "IdModello"};

                        foreach (var col in colonneDaNascondere)
                        {
                            if (dataGridView1.Columns.Contains(col))
                            {
                                dataGridView1.Columns[col].Visible = false;
                            }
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
            catch (JsonException jsonEx)
            {
                MessageBox.Show($"Errore durante la deserializzazione JSON delle noleggi: {jsonEx.Message}", "Errore Dati", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (HttpRequestException httpEx)
            {
                MessageBox.Show($"Errore di rete o HTTP: {httpEx.Message}");
                dataGridView1.DataSource = null; // Pulisci il DataGridView in caso di errore
            }
            catch (Exception ex)
            {
                MessageBox.Show("Si è verificato un errore durante il caricamento dei noleggi: " + ex.Message);
                dataGridView1.DataSource = null; // Pulisci il DataGridView in caso di errore
            }
        }

        private void buttonRecensione_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0)
            {
                MessageBox.Show("Seleziona un noleggio per lasciare una recensione.", "Selezione Noleggio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedRow = dataGridView1.SelectedRows[0];
            var selectedNoleggio = selectedRow.DataBoundItem as InfoNoleggi;

            if (selectedNoleggio == null)
            {
                MessageBox.Show("Errore durante il recupero del noleggio.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (pendingReviewNoleggi.Contains(selectedNoleggio.Id))
            {
                MessageBox.Show("Hai già inviato una recensione per questo noleggio. Attendi l'esito prima di inviarne un'altra.", "Recensione in attesa", MessageBoxButtons.OK, MessageBoxIcon.Information);
                textBoxRecensione.Clear();
                ClearVoteRadioButtons();
                panel4.Visible = false;
                label5.Visible = false;
                return;
            }

            // Mostra pannello recensione
            panel4.Visible = true;
            panel4.BringToFront();
            label5.Visible = true;
            label5.BringToFront();
            label7.Visible = false;

            textBoxRecensione.Clear();
            ClearVoteRadioButtons();
        }
        private void ClearVoteRadioButtons()
        {
            foreach (Control control in groupBoxVoto.Controls)
            {
                if (control is RadioButton radioButton)
                {
                    radioButton.Checked = false;
                }
            }
        }
        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            if (!panel4.Visible || dataGridView1.SelectedRows.Count == 0)
                return;

            var selectedRow = dataGridView1.SelectedRows[0];
            var selectedNoleggio = selectedRow.DataBoundItem as InfoNoleggi;

            if (selectedNoleggio != null && pendingReviewNoleggi.Contains(selectedNoleggio.Id))
            {
                MessageBox.Show("Hai selezionato un noleggio per cui è già in attesa una recensione Non puoi pubblicarne un altra.", "Recensione in attesa", MessageBoxButtons.OK, MessageBoxIcon.Information);

                panel4.Visible = false;
                label5.Visible = false;
                ClearVoteRadioButtons();
                textBoxRecensione.Clear();
            }
        }
        //pubblica la recensione
        private async void buttonPubblica_Click(object sender, EventArgs e)

        {
            string jwtToken = await tokenService.GetValidJwtToken();
            if (string.IsNullOrEmpty(jwtToken))
            {
                ShowLoginForm("Per favore effettua il login di nuovo.");
                return;
            }
            var payloadJson = tokenService.DecodeJwtPayload(jwtToken);
            if (payloadJson != null)
            {
                int clienteId = tokenService.GetClientId();


                if (string.IsNullOrWhiteSpace(textBoxRecensione.Text))
                {
                    MessageBox.Show("Inserisci il testo della recensione.", "Testo Recensione Mancante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                //  Recupera il voto dai Radio Button 
                int voto = 0;
                bool votoSelezionato = false;
                foreach (Control control in groupBoxVoto.Controls)
                {
                    if (control is RadioButton radioButton)
                    {
                        if (radioButton.Checked)
                        {

                            if (int.TryParse(radioButton.Tag?.ToString(), out int parsedVoto))
                            {
                                voto = parsedVoto;
                                votoSelezionato = true;
                                break;
                            }

                        }
                    }
                }

                if (!votoSelezionato || voto < 1 || voto > 5)
                {
                    MessageBox.Show("Seleziona un voto per la recensione (da 1 a 5 stelle).", "Voto Mancante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Recupera l'ID del modello dalla riga selezionata
                var selectedRow = dataGridView1.SelectedRows[0];
                var selectedNoleggio = selectedRow.DataBoundItem as InfoNoleggi;

                if (selectedNoleggio == null)
                {
                    MessageBox.Show("Errore: impossibile recuperare i dettagli del noleggio selezionato.", "Errore Dati", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                int idNoleggio = selectedNoleggio.Id;
                int idModello = selectedNoleggio.IdModello;
                string testoRecensione = textBoxRecensione.Text;

                //  Prepara l'oggetto della recensione
                var recensione = new recensione
                {
                    IdNoleggio = idNoleggio,
                    IdModello = idModello,
                    IdCliente = clienteId,
                    Testo = testoRecensione,
                    Voto = voto,
                  
                };
                Console.WriteLine($"Dati inviati al microservio: {JsonConvert.SerializeObject(recensione)}");
                var recensioneRequest = new Request<recensione>("CreateReview", recensione);
                Console.WriteLine($"Dati inviati al microservio: {JsonConvert.SerializeObject(recensioneRequest)}");
                var content = new StringContent(JsonConvert.SerializeObject(recensioneRequest), Encoding.UTF8, "application/json");
                try
                {
                    httpClient.DefaultRequestHeaders.Clear();
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);

                    string apiUrlRecensioni = ConfigurationManager.AppSettings["ApiUrlInviaRecensioni"];
                    if (string.IsNullOrEmpty(apiUrlRecensioni))
                    {
                        MessageBox.Show("L'URL per le recensioni non è configurato.", "Errore di Configurazione", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    HttpResponseMessage response = await httpClient.PostAsync(apiUrlRecensioni, content);
                    string responseJson = await response.Content.ReadAsStringAsync();


                    //  Gestisci la risposta
                    if (response.IsSuccessStatusCode)
                    {
                        var jsonObject = JObject.Parse(responseJson);

                        string serverMessage = jsonObject["message"]?.ToString();
                        int reviewId = jsonObject["review_id"]?.ToObject<int>() ?? -1;

                        if (!string.IsNullOrEmpty(serverMessage) && reviewId > 0)
                        {
                            MessageBox.Show(serverMessage, "Recensione inviata per moderazione", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            Console.WriteLine($"review_id: {reviewId}");
                           
                            textBoxRecensione.Clear();
                            ClearVoteRadioButtons();
                            panel4.Visible = false;
                            label5.Visible = false;
                         
                            pendingReviewNoleggi.Add(idNoleggio);
                            await CheckReviewStatusPolling(reviewId,idNoleggio);
                        }
                        else
                        {
                            string errorMessage = jsonObject["error"]?["message"]?.ToString() ?? "Errore sconosciuto durante la pubblicazione della recensione.";
                            MessageBox.Show($"Errore durante la pubblicazione della recensione: {errorMessage}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                    }
                catch (HttpRequestException httpEx)
                {
                    MessageBox.Show($"Errore di rete o HTTP durante la pubblicazione della recensione: {httpEx.Message}", "Errore di Connessione", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Si è verificato un errore inatteso durante la pubblicazione della recensione: " + ex.Message, "Errore Generico", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private bool isPolling = false;

        //polling
        private async Task CheckReviewStatusPolling(int reviewId,int idNoleggio, int intervalSeconds = 5)
        {
            if (isPolling) return;  // evita doppio avvio
            isPolling = true;

            try
            {
                while (true)
                {
                    // Esegui la richiesta di stato
                    bool done = await CheckReviewStatus(reviewId,idNoleggio);

                    if (done)
                    {
                        // Se recensione approvata o respinta, esci dal polling
                        break;
                    }

                    // Attendi intervallo prima di riprovare
                    await Task.Delay(intervalSeconds * 1000);
                }
            }
            finally
            {
                isPolling = false;
            }
        }
        //recupera stato delle recensioni da go 
        private async Task<bool> CheckReviewStatus(int reviewId,int idNoleggio)
        {
            try
            {
                string jwtToken = await tokenService.GetValidJwtToken();
                if (string.IsNullOrEmpty(jwtToken))
                {
                    ShowLoginForm("Per favore effettua il login di nuovo.");
                    return true; // interrompi polling se token non valido
                }

                httpClient.DefaultRequestHeaders.Clear();
                httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);

                string apiUrlStatus = ConfigurationManager.AppSettings["ApiUrlControllaStatoRecensione"];
                if (string.IsNullOrEmpty(apiUrlStatus))
                {
                    MessageBox.Show("URL controllo stato recensione non configurato.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return true;
                }

                var requestUrl = $"{apiUrlStatus}?review_id={reviewId}";
                HttpResponseMessage response = await httpClient.GetAsync(requestUrl);
                string responseJson = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var jsonResponse = JsonConvert.DeserializeObject<Dictionary<string, string>>(responseJson);
                    if (jsonResponse != null)
                    {
                        if (jsonResponse.TryGetValue("message", out string msg))
                        {
                            pendingReviewNoleggi.Remove(idNoleggio);
                            Console.WriteLine(msg);
                            await LoadCompletedRental();
                            return true;
                          
                        }
                        else if (jsonResponse.TryGetValue("error", out string err))
                        {
                            pendingReviewNoleggi.Remove(idNoleggio);
                            Console.WriteLine(err);
                            return true;
                         
                            
                        }
                        else
                        {
                            MessageBox.Show("Risposta sconosciuta dal server.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return false;
                        }
                    }
                }
                else
                {
                    MessageBox.Show("Errore nella risposta dal server.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false; // puoi continuare polling o fermarti qui
                }
            }
            catch (HttpRequestException httpEx)
            {
                MessageBox.Show($"Errore di rete o HTTP durante la pubblicazione della recensione: {httpEx.Message}", "Errore di Connessione", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Errore durante il recupero dello stato: " + ex.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            return false;
        }

        private async void buttonAggiornaNoleggi_Click(object sender, EventArgs e)
        {
            await LoadCompletedRental();
        }

        private void Annulla_Click(object sender, EventArgs e)
        {
            panel4.Visible = false;
            label5.Visible = false;
        }
        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {

            this.Hide();

            Dashboard dashboardForm = new Dashboard(tokenService, httpClient);
            dashboardForm.Show();
            this.Close();
        }
        //recupero noleggi in attesa di recensione
        private async Task LoadPendingReviews()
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

                string apiUrlPending = ConfigurationManager.AppSettings["ApiUrlRecuperaNoleggiPerRecensioni"];
                if (string.IsNullOrEmpty(apiUrlPending))
                {
                    MessageBox.Show("URL per noleggi con recensione in attesa non configurato.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                HttpResponseMessage response = await httpClient.GetAsync(apiUrlPending);
                string json = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var pendingNoleggi = JsonConvert.DeserializeObject<List<int>>(json); // Supponendo che la risposta sia lista di ID noleggio
                    if (pendingNoleggi != null)
                    {
                        pendingReviewNoleggi = new HashSet<int>(pendingNoleggi);
                    }
                }
                else
                {
                    MessageBox.Show("Errore durante il caricamento dei noleggi in attesa di recensione.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Errore nel caricamento noleggi in attesa di recensione: " + ex.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


    }
}

