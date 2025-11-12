using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bike_rental
{
    public partial class Avvisi : Form
    {
        private TokenService tokenService;
        private HttpClient httpClient;
        private DatiCliente currentUserData;

        public Avvisi(TokenService tokenService, HttpClient httpClient, DatiCliente currentUserData)
        {
            InitializeComponent();
            this.tokenService = tokenService;
            this.httpClient = httpClient;
            this.currentUserData = currentUserData;
            
        }
        private void Avvisi_SizeChanged(object sender, EventArgs e)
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
            Cognomelabel.Top = (int)(panel1Height * 0.50f); // Esempio: 40% dall'alto del panel1
        }

            private async void Avvisi_Load(object sender, EventArgs e)
        {
            if (tokenService == null || httpClient == null || currentUserData == null)
            {
                Console.WriteLine(" Dipendenze o dati utente non impostati.");
                ShowLoginForm("Errore: dati sessione non disponibili. Effettua di nuovo il login.");
                return;
            }

            Nomelabel.Text = "Nome: " + currentUserData.Nome;
            Cognomelabel.Text = "Cognome: " + currentUserData.Cognome;

            await LoadNotifications();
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
        //recupero le notifiche
        private async Task LoadNotifications()
        {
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

                string baseUrl = ConfigurationManager.AppSettings["ApiUrlAvvisi"];
                string fullUrl = $"{baseUrl}/{ClientId}";

                string filtro = comboBoxFiltro.SelectedItem?.ToString();
                if (filtro == "Avvisi letti")
                    fullUrl += "?letto=1&cancellato=0";  // solo avvisi letti e non cancellati
                else if (filtro == "Avvisi non letti")
                    fullUrl += "?letto=0&cancellato=0";  // solo avvisi non letti e non cancellati
                else if (filtro == "Avvisi eliminati")
                    fullUrl += "?cancellato=1";          // solo avvisi cancellati
                else
                    fullUrl += "?cancellato=0"; // Questo filtro dovrebbe mostrare tutti gli avvisi non cancellati di default

                HttpResponseMessage response = await httpClient.GetAsync(fullUrl);
                string json = await response.Content.ReadAsStringAsync();
                Console.WriteLine("JSON ricevuto dal server:");
                Console.WriteLine(json);

                if (response.IsSuccessStatusCode)
                {
                    var avvisi = JsonConvert.DeserializeObject<List<Avviso>>(json);
                    if (avvisi != null)
                    {
                        ShowNotifications(avvisi);
                    }
                   
                }
                else
                {
                    var errorObject = JObject.Parse(json);
                    string errorMessage = errorObject["error"]?.ToString() ?? "Errore sconosciuto dal server.";
                    MessageBox.Show($"Errore: {errorMessage}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (HttpRequestException httpEx)
            {
                MessageBox.Show($"Errore di rete o HTTP: {httpEx.Message}");
                listViewAvvisi.Items.Clear();
            }
            catch (JsonException jsonEx)
            {
                MessageBox.Show($"Errore durante la deserializzazione JSON degli avvisi: {jsonEx.Message}", "Errore Dati", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Errore durante il caricamento degli avvisi: {ex.Message}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                listViewAvvisi.Items.Clear();
            }
        }
        //mostra le notifiche 
        private void ShowNotifications(List<Avviso> avvisi)
        {
            listViewAvvisi.Items.Clear();
            richTextBoxMessaggio.Clear();

            // Aggiungi le colonne (solo se non esistono già)
            if (listViewAvvisi.Columns.Count == 0)
            {
                listViewAvvisi.Columns.Add("Titolo", 200);
                listViewAvvisi.Columns.Add("Data Invio", 150);
                listViewAvvisi.Columns.Add("Inviato Da", 150);

            }

            foreach (var avviso in avvisi)
            {
                ListViewItem item = new ListViewItem(avviso.Titolo);

                if (!avviso.Letto && !avviso.Cancellato)
                {
                    item.Font = new Font(listViewAvvisi.Font, FontStyle.Bold);
                }
                else
                {
                    item.Font = new Font(listViewAvvisi.Font, FontStyle.Regular);
                }

                item.SubItems.Add(avviso.Data_Invio.ToString("dd/MM/yyyy HH:mm:ss") ?? "");
                item.SubItems.Add(avviso.Inviato_da ?? "");
                item.Tag = avviso;

                listViewAvvisi.Items.Add(item);
            }
        }


        private async void listViewAvvisi_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listViewAvvisi.SelectedItems.Count > 0)
            {
                var selectedItem = listViewAvvisi.SelectedItems[0];
                var avviso = selectedItem.Tag as Avviso;
                if (avviso == null)
                    return;

                richTextBoxMessaggio.Visible = true;
                richTextBoxMessaggio.Text = avviso.Messaggio;

                // Se l'avviso è già stato letto, non c'è bisogno di fare la PATCH
                if (avviso.Letto)
                    return;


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

                    string baseUrl = ConfigurationManager.AppSettings["ApiUrlAvvisi"];
                    string patchUrl = $"{baseUrl}/{avviso.Id}";

                    // JSON per aggiornare solo il campo "letto" a 1 (true)
                    var patchContent = new StringContent("{\"letto\":1}", System.Text.Encoding.UTF8, "application/json");

                    var request = new HttpRequestMessage(new HttpMethod("PATCH"), patchUrl)
                    {
                        Content = patchContent
                    };

                    HttpResponseMessage response = await httpClient.SendAsync(request);

                    if (response.IsSuccessStatusCode)
                    {
                        
                        avviso.Letto=true;
                        // 2. Rimuovi il grassetto dall'elemento ListViewItem selezionato
                        selectedItem.Font = new Font(listViewAvvisi.Font, FontStyle.Regular);
                    }
                    else
                    {
                        string errorContent = await response.Content.ReadAsStringAsync();
                        var errorObj = JObject.Parse(errorContent);
                        string errorMessage = errorObj["error"]?.ToString() ?? "Errore sconosciuto dal server.";
                        MessageBox.Show($"Errore durante la marcatura come letto: {errorMessage}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Errore di rete o sistema: {ex.Message}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void comboBoxFiltro_SelectedIndexChanged(object sender, EventArgs e)
        {
            richTextBoxMessaggio.Visible = false;
            richTextBoxMessaggio.Clear();
            string filtro = comboBoxFiltro.SelectedItem?.ToString();
            buttonElimina.Enabled = filtro != "Eliminati";
            await LoadNotifications(); 
        }

        private async void buttonAggiorna_Click(object sender, EventArgs e)
        {
            richTextBoxMessaggio.Visible = false;
            richTextBoxMessaggio.Clear();
            await LoadNotifications(); 
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Hide();
            Dashboard dashboardForm = new Dashboard(tokenService, httpClient);
            dashboardForm.Show();
            this.Close();
        }

        private void pictureBox2_Click(object sender, EventArgs e)
        {
            if (currentUserData != null && !string.IsNullOrEmpty(currentUserData.Email))
            {
                emailLabel.Text = "Email: " + currentUserData.Email;
                panelTendina.Visible = true;
                panelTendina.BringToFront();
            }
            else
            {
                MessageBox.Show("Email del cliente non disponibile.", "Informazione", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void linkLabel3_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            panelTendina.Visible = false;
        }

        private async void buttonElimina_Click(object sender, EventArgs e)
        {
            if (listViewAvvisi.SelectedItems.Count == 0)
            {
                MessageBox.Show("Seleziona un avviso da eliminare.", "Attenzione", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var avviso = listViewAvvisi.SelectedItems[0].Tag as Avviso;
            if (avviso == null)
            {
                MessageBox.Show("Avviso selezionato non valido.", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var conferma = MessageBox.Show($"Sei sicuro di voler spostare l'avviso \"{avviso.Titolo}\" nel cestino?",
                                          "Conferma eliminazione", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (conferma == DialogResult.Yes)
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

                    string baseUrl = ConfigurationManager.AppSettings["ApiUrlAvvisi"];
                    string patchUrl = $"{baseUrl}/{avviso.Id}";

                    // JSON per aggiornare solo il campo "cancellato" a 1 (true)
                    var patchContent = new StringContent("{\"cancellato\":1}", System.Text.Encoding.UTF8, "application/json");

                    var request = new HttpRequestMessage(new HttpMethod("PATCH"), patchUrl)
                    {
                        Content = patchContent
                    };

                    HttpResponseMessage response = await httpClient.SendAsync(request);

                    if (response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Avviso spostato nel cestino con successo.", "Eliminazione", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        await LoadNotifications(); // Ricarica la lista aggiornata
                    }
                    else
                    {
                        string errorContent = await response.Content.ReadAsStringAsync();
                        var errorObj = JObject.Parse(errorContent);
                        string errorMessage = errorObj["error"]?["message"]?.ToString() ?? "Errore sconosciuto dal server.";
                        MessageBox.Show($"Errore durante l'eliminazione: {errorMessage}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Errore di rete o sistema: {ex.Message}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}

