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
    public partial class MieRecensioni : Form
    {
        private TokenService tokenService;
        private HttpClient httpClient;
        private DatiCliente currentUserData;
        private int currentReviewId = 0;
        //hash set che contiene le recensioni in attesa recuperate dal go
        private HashSet<int> pendingReview= new HashSet<int>();
        public MieRecensioni(TokenService tokenService, HttpClient httpClient, DatiCliente currentUserData)
        {
            InitializeComponent();
            this.tokenService = tokenService;
            this.httpClient = httpClient;
            this.currentUserData = currentUserData;
        }

        private async void MieRecensioni_Load(object sender, EventArgs e)
        {
            if (tokenService == null || httpClient == null || currentUserData == null)
            {
                ShowLoginForm("Errore: dati sessione non disponibili. Effettua di nuovo il login.");
                return;
            }

            Nomelabel.Text = "Nome: " + currentUserData.Nome;
            Cognomelabel.Text = "Cognome: " + currentUserData.Cognome;
            Usernamelabel.Text = "Username: " + currentUserData.Username;
            await LoadMyReview();
            await LoadPendingReviews(); 


        }
        private void MieRecensioni_SizeChanged(object sender, EventArgs e)
        {
            // Ottieni l'altezza attuale del panel1 (la sidebar)
            int panel1Height = panel1.Height;

            // Calcola le nuove posizioni Verticali (Top)
            // Ogni controllo sarà posizionato a una certa percentuale dell'altezza totale del panel1.
            // Questo li sposterà verso il basso all'aumentare dell'altezza.

            label1.Top = (int)(panel1Height * 0.05f); // Esempio: 5% dall'alto del panel1
            label2.Top = (int)(panel1Height * 0.20f); // Esempio: 15% dall'alto del panel1

            // Posiziona nomeLabel
            Nomelabel.Top = (int)(panel1Height * 0.40f); // Esempio: 30% dall'alto del panel1

            // Posiziona cognomeLabel
            Cognomelabel.Top = (int)(panel1Height * 0.52f); // Esempio: 40% dall'alto del panel1

            Usernamelabel.Top = (int)(panel1Height * 0.64f); // Esempio: 40% dall'alto del panel1


        }
        //mostra login form quando si verificano errori (resetta i token l'id dell'utente e apre il form di login chiudendo quello corrente)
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
        //recupera le recensioni del cliente
        private async Task LoadMyReview()
        {
            // Pulisci il DataGridView prima di caricare nuovi dati
            dataGridViewMieRecensioni.DataSource = null;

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

                string apiUrl = ConfigurationManager.AppSettings["ApiUrlMieRecensioni"];


                string fullUrl = $"{apiUrl}/{ClientId}";

                HttpResponseMessage response = await httpClient.GetAsync(fullUrl);
                string jsonResponseContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine(jsonResponseContent);
                
                //gestisce la risposta del server

                if (response.IsSuccessStatusCode)
                {
                    var recensioni = JsonConvert.DeserializeObject<List<InfoRecensioni>>(jsonResponseContent);
                    if (recensioni != null && recensioni.Any())
                    {
                        dataGridViewMieRecensioni.DataSource = recensioni;

                        string[] colonneDaNascondere = { "IdCliente", "IdModello", "Autore" };

                        foreach (var col in colonneDaNascondere)
                        {
                            if (dataGridViewMieRecensioni.Columns.Contains(col))
                            {
                                dataGridViewMieRecensioni.Columns[col].Visible = false;
                            }
                        }
                        if (dataGridViewMieRecensioni.Columns.Contains("Testo"))
                        {
                            dataGridViewMieRecensioni.Columns["Testo"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                            dataGridViewMieRecensioni.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

                        }
                    }
                }
                else
                {
                    var errorObject = JObject.Parse(jsonResponseContent);
                    string errorMessage = errorObject["error"]?["message"]?.ToString() ?? "Errore sconosciuto dal server.";
                    MessageBox.Show($"{errorMessage}", "Recensioni non trovate", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                
            }
            catch (HttpRequestException httpEx)
            {
                MessageBox.Show($"Errore di rete o HTTP: {httpEx.Message}");
                dataGridViewMieRecensioni.DataSource = null; // Pulisci il DataGridView in caso di errore
            }
            catch (Exception ex)
            {
                MessageBox.Show("Si è verificato un errore durante il caricamento delle recensioni: " + ex.Message);
                dataGridViewMieRecensioni.DataSource = null; // Pulisci il DataGridView in caso di errore
            }
        }
        private void buttonModifica_Click(object sender, EventArgs e)
        {
            PopulateReview();
           
        }
    //controlli sulla recensione selezionata
        private void PopulateReview()
        {
            if (dataGridViewMieRecensioni.SelectedRows.Count == 0)
            {
                MessageBox.Show("Seleziona una recensione dalla lista per modificarla.", "Selezione Necessaria", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Ottieni l'oggetto InfoRecensioni dalla riga selezionata
            DataGridViewRow selectedRow = dataGridViewMieRecensioni.SelectedRows[0];
            InfoRecensioni selectedReview = selectedRow.DataBoundItem as InfoRecensioni;

            if (selectedReview == null)
            {
                MessageBox.Show("Errore nel recupero dei dati della recensione selezionata.", "Errore Interno", MessageBoxButtons.OK, MessageBoxIcon.Error);
              //  panel3.Visible = false;
               // label4.Visible = false;
                return;
            }
            if (pendingReview.Contains(selectedReview.Id))
            {
                MessageBox.Show("Hai già inviato una modifica per questa recensione.Attendi l'esito prima di inviarne un'altra.", "Modifica in attesa", MessageBoxButtons.OK, MessageBoxIcon.Information);
                textBoxRecensione.Clear();
                ClearVoteRadioButtons();
                panel3.Visible = false;
                label4.Visible = false;
                return;
            }
            // Salva l'ID della recensione che stai modificando
            currentReviewId = selectedReview.Id;

            // Popola il TextBox con il testo della recensione
            textBoxRecensione.Text = selectedReview.Testo;

            SetVoteRadioButtons(selectedReview.Voto);
            panel3.Visible = true;
            panel3.BringToFront(); 
            label4.Visible = true; 
        }

        // Imposta il RadioButton corretto in base al valore del voto
        private void SetVoteRadioButtons(int voto)
        {
            // Itera attraverso tutti i controlli all'interno del GroupBox dei voti
            // Assicurati che 'groupBoxVotoRecensione' sia il nome corretto del tuo GroupBox
            foreach (Control control in groupBoxVoto.Controls)
            {
                if (control is RadioButton radioButton)
                {
                    // Assicurati che la proprietà Tag di ogni RadioButton sia stata impostata
                    // con il valore numerico che rappresenta (es. rbVoto1.Tag = 1, rbVoto5.Tag = 5)
                    if (radioButton.Tag != null && int.TryParse(radioButton.Tag.ToString(), out int rbVoteValue))
                    {
                        radioButton.Checked = (rbVoteValue == voto);
                    }
                    else
                    {
                        radioButton.Checked = false; // Se il Tag non è valido, deseleziona
                    }
                }
            }
        }
        //recupera il valore del radio button
        private int GetSelectedVoteFromRadioButtons()
        {
            foreach (Control control in groupBoxVoto.Controls)
            {
                if (control is RadioButton radioButton && radioButton.Checked)
                {
                    if (radioButton.Tag != null && int.TryParse(radioButton.Tag.ToString(), out int vote))
                    {
                        return vote;
                    }
                }
            }
            return 0;
        }
        //resetta i radio button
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
        private void dataGridViewMieRecensioni_SelectionChanged(object sender, EventArgs e)
        {
            if (!panel4.Visible || dataGridViewMieRecensioni.SelectedRows.Count == 0)
                return;

            var selectedRow = dataGridViewMieRecensioni.SelectedRows[0];
            var selectedReview= selectedRow.DataBoundItem as InfoRecensioni;

            if (selectedReview != null && pendingReview.Contains(selectedReview.Id))
            {
                MessageBox.Show("Hai selezionato una recensione per cui è già in attesa una modifica Non puoi effettuarne un altra.", "Modifica in attesa", MessageBoxButtons.OK, MessageBoxIcon.Information);

                panel3.Visible = false;
                label4.Visible = false;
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

                if (currentReviewId == 0)
                {
                    MessageBox.Show("Nessuna recensione selezionata per la modifica.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string nuovoTesto = textBoxRecensione.Text.Trim();

                int nuovoVoto = GetSelectedVoteFromRadioButtons();

                if (string.IsNullOrEmpty(nuovoTesto))
                {
                    MessageBox.Show("Il testo della recensione non può essere vuoto.", "Input Invalido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (nuovoVoto == 0)
                {
                    MessageBox.Show("Seleziona un voto valido per la recensione.", "Input Invalido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DataGridViewRow selectedRow = dataGridViewMieRecensioni.SelectedRows[0];
                InfoRecensioni selectedReview = selectedRow.DataBoundItem as InfoRecensioni;
                if (selectedReview == null)
                {
                    MessageBox.Show("Errore: impossibile recuperare i dettagli della recensione selezionata.", "Errore Dati", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                int idNoleggio = selectedReview.IdNoleggio;
                int idModello = selectedReview.IdModello;
                var updatedReview = new
                {
                    Id = currentReviewId,
                    IdNoleggio=idNoleggio,
                    IdModello=idModello,
                    IdCliente = clienteId,
                    Testo = nuovoTesto,
                    Voto = nuovoVoto


                };
                Console.WriteLine($"Dati inviati al microservio: {JsonConvert.SerializeObject(updatedReview)}");
                var recensioneRequest = new Request<object>("UpdateReview", updatedReview);
                Console.WriteLine($"Dati inviati al microservio: {JsonConvert.SerializeObject(recensioneRequest)}");
                var content = new StringContent(JsonConvert.SerializeObject(recensioneRequest), Encoding.UTF8, "application/json");
                try
                {

                    httpClient.DefaultRequestHeaders.Clear();
                    httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);

                    string apiUrlUpdateReview = ConfigurationManager.AppSettings["ApiUrlModificaRecensione"];
                    if (string.IsNullOrEmpty(apiUrlUpdateReview))
                    {
                        MessageBox.Show("L'URL per l'aggiornamento delle recensioni non è configurato.", "Errore di Configurazione", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    HttpResponseMessage response = await httpClient.PutAsync($"{apiUrlUpdateReview}/{currentReviewId}", content);
                    string jsonResponse = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        var jsonObject = JObject.Parse(jsonResponse);

                        string serverMessage = jsonObject["message"]?.ToString();
                        int reviewId = jsonObject["review_id"]?.ToObject<int>() ?? -1;
                        if (!string.IsNullOrEmpty(serverMessage) && reviewId > 0)
                        {
                            // Visualizza il messaggio di successo restituito dal server
                            MessageBox.Show(serverMessage, "Recensione Inviata per moderazione", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            textBoxRecensione.Clear();
                            ClearVoteRadioButtons();
                            panel3.Visible = false;
                            label4.Visible = false;
                            pendingReview.Add(reviewId);
                            await CheckReviewStatusPolling(reviewId);
                        }
                        else
                        {
                            var errorObject = JObject.Parse(jsonResponse);
                            string errorMessage = errorObject["error"]?["message"]?.ToString() ?? "Errore sconosciuto durante la pubblicazione della recensione.";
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

       //polling verso go
        private async Task CheckReviewStatusPolling(int reviewId, int intervalSeconds = 5)
        {
            if (isPolling) return;  // evita doppio avvio
            isPolling = true;

            try
            {
                while (true)
                {
                    // Esegui la richiesta di stato
                    bool done = await CheckReviewStatus(reviewId);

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

        //funzione per recuperare lo stato della recensione dal go
        private async Task<bool> CheckReviewStatus(int reviewId)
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

                string apiUrlStatus = ConfigurationManager.AppSettings["ApiUrlControllaStatoModificaRecensione"];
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
                            Console.WriteLine(msg);
                            pendingReview.Remove(reviewId);
                            await LoadMyReview();
                            return true; // fine polling
                        }
                        else if (jsonResponse.TryGetValue("error", out string err))
                        {
                            pendingReview.Remove(reviewId);
                            Console.WriteLine(err);
                            return true; // fine polling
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
        //annulla la modifica della recensione
        private void buttonAnnulla_Click(object sender, EventArgs e)
        {
            panel3.Visible = false;
            label4.Visible = false;
            textBoxRecensione.Clear();
            ClearVoteRadioButtons();
        }
        
        
        //cancella la recensione
        private async void buttonCancella_Click(object sender, EventArgs e)
        {
            // Assicurati che ci sia una riga selezionata e che il pulsante sia abilitato
            if (dataGridViewMieRecensioni.SelectedRows.Count == 0)
            {
                MessageBox.Show("Seleziona un recensione da cancellare.", "Selezione Mancante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Ottieni l'oggetto InfoNoleggi dalla riga selezionata
            DataGridViewRow selectedRow = dataGridViewMieRecensioni.SelectedRows[0];
            InfoRecensioni recensioneDaCancellare = selectedRow.DataBoundItem as InfoRecensioni;

            if (recensioneDaCancellare == null)
            {
                MessageBox.Show("Errore nel recupero dei dati della recensione selezionato.", "Errore Interno", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Chiedi conferma all'utente
            DialogResult confirmResult = MessageBox.Show(
                $"Sei sicuro di voler annullare il la recensione con ID {recensioneDaCancellare.Id}?", // Usa l'ID del noleggio
                "Conferma Annullamento",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirmResult == DialogResult.Yes)
            {
                // Chiama il metodo per annullare il noleggio
                await AnnullaAsync(recensioneDaCancellare.Id); // Passa l'ID del noleggio
            }
        }

        // Metodo asincrono per inviare la richiesta di annullamento al server 
        private async Task AnnullaAsync(int recensioneId)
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


                string apiUrlAnnulla = ConfigurationManager.AppSettings["ApiUrlCancellaRecensione"]; // Esempio di chiave di configurazione
                if (string.IsNullOrEmpty(apiUrlAnnulla))
                {
                    MessageBox.Show("URL per l'annullamento della recensione non configurato.", "Errore di Configurazione", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string fullUrl = $"{apiUrlAnnulla}/{recensioneId}"; // Costruisci l'URL con l'ID

                HttpResponseMessage response = await httpClient.DeleteAsync(fullUrl); // Esempio con DELETE

                string responseBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var jsonResponse = JsonConvert.DeserializeObject<Dictionary<string, string>>(responseBody);
                    if (jsonResponse != null && jsonResponse.ContainsKey("message"))
                    {
                        // Visualizza il messaggio di successo restituito dal server
                        MessageBox.Show(jsonResponse["message"], "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        // Ricarica i noleggi per aggiornare il DataGridView
                        await LoadMyReview();
                       
                    }
                    else
                    {
                        // Gestisci le risposte di errore dal server
                      
                            var errorObject = JObject.Parse(responseBody);
                            string errorMessage = errorObject["error"]?["message"]?.ToString() ?? "Errore sconosciuto dal server.";
                            MessageBox.Show($"Errore nell'annullamento del noleggio (Status: {response.StatusCode}): {errorMessage}", "Errore Annullamento", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
            catch (HttpRequestException httpEx)
            {
                MessageBox.Show($"Errore di rete o HTTP durante l'annullamento del noleggio: {httpEx.Message}", "Errore di Rete", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (JsonException jsonEx)
            {
                MessageBox.Show($"Errore di serializzazione/deserializzazione JSON: {jsonEx.Message}", "Errore Dati", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Si è verificato un errore durante l'annullamento del noleggio: {ex.Message}", "Errore Generico", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private async void buttonAggiorna_Click(object sender, EventArgs e)
        {
            await LoadMyReview();
        }
        //link per tornare alla dashboard e chiudere il form corrente
        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Hide();

            Dashboard dashboardForm = new Dashboard(tokenService, httpClient);
            dashboardForm.Show();
            this.Close();
        }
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

                string apiUrlPending = ConfigurationManager.AppSettings["ApiUrlRecuperaRecensioni"];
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
                        pendingReview = new HashSet<int>(pendingNoleggi);
                    }
                }
                else
                {
                    MessageBox.Show("Errore durante il caricamento dei noleggi in attesa di recensione.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Errore nel caricamento noleggi in attesa: " + ex.Message, "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
    


