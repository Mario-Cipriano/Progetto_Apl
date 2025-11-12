using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;
using System.Configuration;
using System.Drawing;
using System.Linq;
using Newtonsoft.Json.Linq;


namespace Bike_rental
{
    public partial class Noleggi : Form
    {
        private TokenService tokenService;
        private HttpClient httpClient;
        private DatiCliente currentUserData;
       
        private bool isUpdating = false;
        public Noleggi(TokenService tokenService, HttpClient httpClient, DatiCliente currentUserData)
        {
            InitializeComponent();
            this.tokenService = tokenService;
            this.httpClient = httpClient;
            this.currentUserData = currentUserData;
           
        }
        private void Noleggi_SizeChanged(object sender, EventArgs e)
        {
           
            // Ottieni l'altezza attuale del panel1 (la tua sidebar)
            int panel1Height = panel1.Height;
            int panel4Height = panel4.Height;

            // Ottieni l'altezza attuale del panel1 (la tua sidebar)
      
                label1.Top = (int)(panel1Height * 0.05f);
                label8.Top = (int)(panel1Height * 0.20f);
                // Posiziona nomeLabel
                nomeLabel.Top = (int)(panel1Height * 0.40f);

                // Posiziona cognomeLabel
                cognomeLabel.Top = (int)(panel1Height * 0.50f);

                label9.Top = (int)(panel4Height * 0.05f);
                label10.Top = (int)(panel4Height * 0.20f);
                label11.Top = (int)(panel4Height * 0.30f);
                label12.Top = (int)(panel4Height * 0.40f);
                label13.Top = (int)(panel4Height * 0.50f);
                label14.Top = (int)(panel4Height * 0.60f);


        }
        private async void Noleggi_Load(object sender, EventArgs e)
        {
            if (this.tokenService == null || this.httpClient == null || this.currentUserData == null)
            {
                Console.WriteLine(" Dipendenze o dati utente non impostati.");
                // Usiamo il metodo ShowLoginForm della form attuale per gestire il logout/redirect
                ShowLoginForm("Errore: dati sessione non disponibili. Effettua di nuovo il login.");
                return; // Interrompi l'esecuzione del Load
            }
            nomeLabel.Text = "Nome: " + this.currentUserData.Nome;
            cognomeLabel.Text = "Cognome: " + this.currentUserData.Cognome;


            buttonCalcola_prezzo.Enabled = false;
            buttonCrea_Noleggio.Enabled = false;
            dateTimePicker1.Format = DateTimePickerFormat.Custom;
            dateTimePicker1.CustomFormat = "dd/MM/yyyy HH:mm"; // Giorno/Mese/Anno e Ora:Minuti
            dateTimePicker1.ShowUpDown = false;  // Mostra il calendario, non il selettore orario
            dateTimePicker2.Format = DateTimePickerFormat.Custom;
            dateTimePicker2.CustomFormat = "dd/MM/yyyy HH:mm"; // Giorno/Mese/Anno e Ora:Minuti
            dateTimePicker2.ShowUpDown = false;  // Mostra il calendario, non il selettore orario

            // Carica stazioni e dati utente
            await LoadAvailableStations();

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
        private async Task LoadAvailableStations()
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
                httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwtToken);

                string apiUrlStations = ConfigurationManager.AppSettings["ApiUrlStazioni"];
                HttpResponseMessage response = await httpClient.GetAsync(apiUrlStations);
                string jsonResponse = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {

                    var stations = JsonConvert.DeserializeObject<List<Stazione>>(jsonResponse);
                    Console.WriteLine(jsonResponse);

                    if (stations != null)
                    {

                      
                        comboBox2.DataSource = stations;
                        comboBox2.DisplayMember = "Nome_stazione";
                        comboBox2.ValueMember = "Id";
                        comboBox2.SelectedIndex = -1;
                        
                    }
                    else
                    {
                        var errorObject = JObject.Parse(jsonResponse);
                        string errorMessage = errorObject["error"]?.ToString() ?? "Errore sconosciuto dal server.";
                        MessageBox.Show($"Errore nel caricare le stazioni. Dettagli: {errorMessage}");
                        ResetStationsComboBox();
                    }
                }
            }

            catch (HttpRequestException httpEx)
            {
                // Errore a livello di rete o HTTP prima di ricevere una risposta valida
                MessageBox.Show($"Errore di rete o HTTP durante il caricamento delle stazioni: {httpEx.Message}");
            }
            catch (JsonException jsonEx)
            {
                MessageBox.Show($"Errore durante la deserializzazione JSON delle stazioni: {jsonEx.Message}", "Errore Dati", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Errore: {ex.Message}");

            }
        }
        private void ResetStationsComboBox()
        {
            comboBox2.DataSource = null;
            comboBox2.Items.Clear();
        }
        private async void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox2.SelectedIndex == -1)
            {
                ResetBicycleComboBox();
                return;
            }

            var selectedStation = comboBox2.SelectedItem as Stazione;
            if (selectedStation != null)
            {
                {
                    Console.WriteLine("Stazione selezionata: " + selectedStation.Nome_stazione);
                }
            }

            // Quando cambia la stazione, resetta il ComboBox delle biciclette
            ResetBicycleComboBox();
            await LoadAvailableBicycles(selectedStation.Id);
        }
        private void comboBox1_DropDown(object sender, EventArgs e)
        {
            if (comboBox2.SelectedIndex == -1)
            {
                MessageBox.Show("Seleziona prima una stazione.");
                return;
            }
        }
        private async Task LoadAvailableBicycles(int stationId)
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
                httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwtToken);
                string dataInizioStr = dateTimePicker1.Value.ToString("yyyy-MM-dd HH:mm:ss");
                string dataFineStr = dateTimePicker2.Value.ToString("yyyy-MM-dd HH:mm:ss");

                // Codifica per URL
                string encodedDataInizio = Uri.EscapeDataString(dataInizioStr);
                string encodedDataFine = Uri.EscapeDataString(dataFineStr);

                string apiUrlBicycles = ConfigurationManager.AppSettings["ApiUrlBiciclettePerStazione"];
                HttpResponseMessage response = await httpClient.GetAsync($"{apiUrlBicycles}/{stationId}?data_inizio={encodedDataInizio}&data_fine={encodedDataFine}");
                string jsonResponse = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine("Dati Ricevuti: " + jsonResponse);
                    var bicycles = JsonConvert.DeserializeObject<List<ModelloInfo>>(jsonResponse);

                    Console.WriteLine(jsonResponse);
                    if (bicycles != null)
                    {
                        var orderedModelli = bicycles.OrderBy(m => m.Modello).ToList();

                        // Cancella i dati precedenti dal ComboBox
                        comboBox1.DrawMode = DrawMode.OwnerDrawFixed;
                        comboBox1.DataSource = null;
                        comboBox1.DataSource = orderedModelli;
                        comboBox1.DisplayMember = "DisplayText";
                        comboBox1.ValueMember = "IdModello";
                        comboBox1.SelectedIndex = -1; // Nessuna selezione iniziale
                    }
                    else
                    {
                       
                        var errorObject = JObject.Parse(jsonResponse);
                        string errorMessage = errorObject["error"]?.ToString() ?? "Errore sconosciuto dal server.";
                        MessageBox.Show($"Errore nel caricare le biciclette. Dettagli: {errorMessage}");
                        ResetBicycleComboBox();
                        return;
                    }
                }
            }
            catch (HttpRequestException httpEx)
            {
                // Errore a livello di rete o HTTP prima di ricevere una risposta valida
                MessageBox.Show($"Errore di rete o HTTP durante il caricamento delle stazioni: {httpEx.Message}");
            }
            catch (JsonException jsonEx)
            {
                MessageBox.Show($"Errore durante la deserializzazione JSON delle recensioni: {jsonEx.Message}", "Errore Dati", MessageBoxButtons.OK, MessageBoxIcon.Error);
                
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Errore: {ex.Message}");
               
            }
        }
        private void ResetBicycleComboBox()
        {
            comboBox1.DataSource = null;
            comboBox1.Items.Clear();
        }
        //personalizza i combobox
        private void comboBox1_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= comboBox1.Items.Count)
                return;

            var item = comboBox1.Items[e.Index] as ModelloInfo;
            if (item == null)
                return;

            e.DrawBackground();

            bool isAvailable = item.Disponibilita > 0;
            Color textColor = isAvailable ? Color.Black : Color.Red;
            Font textFont = isAvailable ? e.Font : new Font(e.Font, FontStyle.Strikeout);


            // Se il menu a tendina NON è aperto, e stai disegnando la voce selezionata, mostra solo il Modello
            bool isSelectionBox = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit
                                  || (!comboBox1.DroppedDown && e.Index == comboBox1.SelectedIndex);

            string textToShow = isSelectionBox ? item.Modello : item.DisplayText;

            using (Brush textBrush = new SolidBrush(textColor))
            {
                e.Graphics.DrawString(textToShow, textFont, textBrush, e.Bounds);
            }

            if (!isAvailable && textFont != e.Font)
                textFont.Dispose();

            e.DrawFocusRectangle();
        }

        private void comboBox1_SelectionChangeCommitted(object sender, EventArgs e)
        {
            // Esegui il controllo solo se l'utente ha effettivamente interagito con il ComboBox
            if (comboBox1.SelectedIndex == -1 || comboBox1.SelectedItem == null)
                return;

            var selectedBicycle = comboBox1.SelectedItem as ModelloInfo;
            if (selectedBicycle == null)
                return;

            if (selectedBicycle.Disponibilita <= 0 || selectedBicycle.AvailableIds == null || !selectedBicycle.AvailableIds.Any())
            {
                MessageBox.Show("Attenzione! La bicicletta selezionata non è disponibile per il noleggio.",
                                "Bicicletta Non Disponibile",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                comboBox1.SelectedIndex = -1;
            }
            else
            {
                ValidateForm();
            }
        }
        //tronca le date ai minuti
        private DateTime TruncateToMinute(DateTime dateTime)
        {
            return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, dateTime.Hour, dateTime.Minute, 0);
        }

        private void dateTimePicker1_ValueChanged(object sender, EventArgs e)
        {
            // Controlla se la data di inizio (precisa) è nel passato (rispetto all'ora corrente)
            if (dateTimePicker1.Value < DateTime.Now)
            {
                MessageBox.Show("Inserisci una data e ora di inizio valida .");
                isUpdating = true; // Evita che cambiare dateTimePicker1.Value scateni ValueChanged ricorsivamente
                dateTimePicker1.Value = DateTime.Now;
                isUpdating = false;
            }
            ValidateForm();
        }
        private void dateTimePicker2_ValueChanged(object sender, EventArgs e)
        {
            if (isUpdating)
                return;

            // Controllo 1: Data fine <= Data inizio (usa i valori precisi, va bene così per questo controllo di base)
            if (dateTimePicker2.Value <= dateTimePicker1.Value)
            {
                MessageBox.Show("La data e ora di fine deve essere successiva alla data e ora di inizio.");
                isUpdating = true;
                dateTimePicker2.Value = dateTimePicker1.Value.AddHours(1);
                isUpdating = false;
                ValidateForm(); // Richiama ValidateForm dopo il reset
                return; // Esci dalla funzione dopo aver gestito l'errore
            }
            DateTime startMinute = TruncateToMinute(dateTimePicker1.Value);
            DateTime endMinute = TruncateToMinute(dateTimePicker2.Value);
            TimeSpan durationTruncated = endMinute - startMinute;

            // Usa la durata troncata per il confronto del MessageBox
            if (durationTruncated.TotalMinutes < 60)
            {
                MessageBox.Show("La durata minima del noleggio è di un'ora.");

            }
            ValidateForm();
        }
        //politica di scontistica
        private (decimal finalPrice, decimal totalDiscountPercentage, string discountReason) CalculateDiscountedPrice(decimal basePrice, int etaCliente, int noleggiCompletati,int noleggiAttiviProgrammatiAnnullati)
        {
            // Calcolo sconto per età
            decimal ageDiscount = 0m;
            string ageReason = "";

            if (etaCliente < 18)
            {
                ageDiscount = 0.20m;
                ageReason = "Sconto Under 18";
            }
            else if (etaCliente >= 18 && etaCliente <= 25)
            {
                ageDiscount = 0.10m;
                ageReason = "Sconto Giovani 18-25";
            }
            else if (etaCliente >= 65)
            {
                ageDiscount = 0.15m;
                ageReason = "Sconto Anziani";
            }

            // Calcolo sconto per fedeltà
            decimal loyaltyDiscount = 0m;
            string loyaltyReason = "";

            if (noleggiCompletati >= 10)
            {
                loyaltyDiscount = 0.20m;
                loyaltyReason = "Sconto Fedeltà (10+ Noleggi)";
            }
            else if (noleggiCompletati >= 6)
            {
                loyaltyDiscount = 0.15m;
                loyaltyReason = "Sconto Fedeltà (5+ Noleggi)";
            }
            else if (noleggiCompletati >= 4)
            {
                loyaltyDiscount = 0.10m;
                loyaltyReason = "Sconto Fedeltà (3-4 Noleggi)";
            }

            decimal welcomeDiscount = 0m;
            string welcomeReason = "";

            if ((noleggiCompletati + noleggiAttiviProgrammatiAnnullati) == 0)
            {
                welcomeDiscount = 0.25m; // es. 25% di sconto benvenuto
                welcomeReason = "Sconto Benvenuto (Primo Noleggio)";
            }

            // Trova lo sconto migliore tra i tre
            decimal bestDiscount = ageDiscount;
            string bestReason = ageReason;

            if (loyaltyDiscount > bestDiscount)
            {
                bestDiscount = loyaltyDiscount;
                bestReason = loyaltyReason;
            }
            if (welcomeDiscount > bestDiscount)
            {
                bestDiscount = welcomeDiscount;
                bestReason = welcomeReason;
            }

            if (bestDiscount == 0)
            {
                bestReason = "Nessun Sconto Applicato";
            }

            decimal finalPrice = basePrice * (1 - bestDiscount);

            return (Math.Max(0, finalPrice), bestDiscount, bestReason);
        }
        private void buttonCalcola_prezzo_Click(object sender, EventArgs e)
        {
            try
            {
                var selectedBicycle = comboBox1.SelectedItem as ModelloInfo;
                if (selectedBicycle == null)
                {
                    MessageBox.Show("Seleziona una bicicletta.");
                    return;
                }

                decimal prezzoOrario = selectedBicycle.PrezzoOrario; // Assumendo che PrezzoOrario sia già decimal
                double durataInOre = (dateTimePicker2.Value - dateTimePicker1.Value).TotalHours;
                decimal prezzoBase = (decimal)durataInOre * prezzoOrario;

                // Chiamiamo il metodo e destrutturiamo la tupla per ottenere entrambi i valori
                (decimal prezzoFinale, decimal percentualeScontoApplicata, string ragioneSconto) = CalculateDiscountedPrice(prezzoBase, currentUserData.Età, currentUserData.NumeroNoleggiCompletati,currentUserData.NumeroNoleggiAttiviProgrammatiAnnullati);

                CostoTotale.Text = "Costo: " + prezzoFinale.ToString("F2") + "€";

                // Ora puoi usare percentualeScontoApplicata correttamente
                if (percentualeScontoApplicata > 0)
                {
                    decimal importoSconto = prezzoBase - prezzoFinale;
                    string messaggioSconto = $"Complimenti! Hai ottenuto uno sconto del **{percentualeScontoApplicata:P0}**con la promozione: **{ragioneSconto}**!\n" +
                                             $"\nPrezzo base: {prezzoBase:F2}€\n" +
                                             $"Sconto applicato: -{importoSconto:F2}€\n" +
                                             $"**Prezzo finale: {prezzoFinale:F2}€**";

                    MessageBox.Show(messaggioSconto, "Sconto Applicato!", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"Nessuno sconto applicato per questo noleggio.\nPrezzo finale: {prezzoFinale:F2}€", "Nessuno Sconto", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Si è verificato un errore durante il calcolo: {ex.Message}", "Errore", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private async void buttonCrea_Noleggio_Click(object sender, EventArgs e)
        {
            var selectedBicycle = comboBox1.SelectedItem as ModelloInfo;

            if (selectedBicycle == null)
            {
                MessageBox.Show("Seleziona un modello di bicicletta.", "Modello Mancante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            //  Verifica di nuovo la disponibilità e prendi un id
            if (selectedBicycle.AvailableIds == null || !selectedBicycle.AvailableIds.Any())
            {
                MessageBox.Show($"Il modello '{selectedBicycle.Modello}' selezionato non ha biciclette disponibili al momento. Riprova o scegli un altro modello.", "Nessuna Bici Disponibile", MessageBoxButtons.OK, MessageBoxIcon.Error);

                return;
            }
            var selectedStation = comboBox2.SelectedItem as Stazione;
            if (selectedStation == null)
            {
                MessageBox.Show("Seleziona una stazione di noleggio.", "Stazione Mancante", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // id della bici da noleggiare
            int biciclettaIdDaNoleggiare = selectedBicycle.AvailableIds.First();
            try
            {
                DialogResult result = MessageBox.Show(
                    "Sei sicuro di voler confermare il tuo noleggio?",
                    "Conferma Noleggio",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );

                if (result == DialogResult.Yes)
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

                        if (string.IsNullOrWhiteSpace(CostoTotale.Text) || !decimal.TryParse(CostoTotale.Text.Replace("Costo: ", "").Replace("€", "").Trim(), out decimal costoTotale) || costoTotale <= 0)
                        {
                            MessageBox.Show("Valore del costo totale non valido o assente.");
                            return;
                        }

                        var noleggio = new noleggio
                        {
                            id_cliente = clienteId,
                            id_bicicletta = biciclettaIdDaNoleggiare,
                            id_stazione_noleggio = (int)comboBox2.SelectedValue,
                            data_inizio = dateTimePicker1.Value.ToString("yyyy-MM-dd HH:mm:ss"),
                            data_fine = dateTimePicker2.Value.ToString("yyyy-MM-dd HH:mm:ss"),
                            costo_totale = costoTotale
                        };
                   
                        Console.WriteLine($"Dati inviati: {JsonConvert.SerializeObject(noleggio)}");
                        var noleggioRequest = new Request<noleggio>("CreateNoleggio", noleggio);
                        var content = new StringContent(JsonConvert.SerializeObject(noleggioRequest), Encoding.UTF8, "application/json");

                        httpClient.DefaultRequestHeaders.Clear();
                        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);

                        string apiUrlRentals = ConfigurationManager.AppSettings["ApiUrlNoleggi"];
                        if (string.IsNullOrEmpty(apiUrlRentals))
                        {
                            MessageBox.Show("URL per la creazione del noleggio non configurato in App.config.", "Errore di Configurazione", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                        HttpResponseMessage response = await httpClient.PostAsync(apiUrlRentals, content);
                        string responseBody = await response.Content.ReadAsStringAsync();

                        if (response.IsSuccessStatusCode)
                        {

                            var jsonResponse = JsonConvert.DeserializeObject<Dictionary<string, string>>(responseBody);
                            if (jsonResponse != null && jsonResponse.ContainsKey("message"))
                            {
                                // Visualizza il messaggio di successo restituito dal server
                                MessageBox.Show(jsonResponse["message"], "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                                label10.Text = "Stazione : " + selectedStation.Nome_stazione;
                                label11.Text = "Modello: " + selectedBicycle.Modello;
                                label12.Text = "Data Inizio: " + dateTimePicker1.Value.ToString("dd/MM/yyyy HH:mm");
                                label13.Text = "Data Fine: " + dateTimePicker2.Value.ToString("dd/MM/yyyy HH:mm");
                                label14.Text = "Costo Totale: " + costoTotale.ToString("F2") + "€";

                                isUpdating = true;
                                dateTimePicker1.Value = DateTime.Now;
                                dateTimePicker2.Value = DateTime.Now.AddHours(1);
                                isUpdating = false;
                                CostoTotale.Text = "Costo:";
                                buttonCalcola_prezzo.Enabled = false;
                                buttonCrea_Noleggio.Enabled = false;
                                ResetBicycleComboBox();
                                ResetStationsComboBox();
                                await LoadAvailableStations(); // Ricarica tutte le stazioni
                                currentUserData.NumeroNoleggiAttiviProgrammatiAnnullati += 1;
                              
                            }

                        }
                        else
                        {
                            var errorObject = JObject.Parse(responseBody);
                            string errorMessage = errorObject["error"]?["message"]?.ToString() ?? "Errore sconosciuto dal server.";
                            MessageBox.Show($"Errore: {errorMessage}", "Errore ", MessageBoxButtons.OK, MessageBoxIcon.Error);

                        }
                    }
                }
            }
            catch (HttpRequestException httpEx)
            {
                // Errore a livello di rete o HTTP prima di ricevere una risposta valida
                MessageBox.Show($"Errore di rete o HTTP durante la creazione del noleggio: {httpEx.Message}", "Errore di Rete", MessageBoxButtons.OK, MessageBoxIcon.Error);
                // Potresti voler ricaricare le biciclette per la stazione corrente in caso di errore

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Errore: {ex.Message}");
            }
        }
        private void ValidateForm()
        {
            // Controllo se è selezionata una bicicletta e una stazione
            bool selectedStation = comboBox2.SelectedIndex != -1;
            bool selectedBike = comboBox1.SelectedIndex != -1;

            DateTime startMinute = TruncateToMinute(dateTimePicker1.Value);
            DateTime endMinute = TruncateToMinute(dateTimePicker2.Value);

            // Calcola la durata troncata
            TimeSpan durationTruncated = endMinute - startMinute;

            // Validazione Data/Ora:
            // 1. La data/ora di inizio (troncata al minuto) deve essere uguale o successiva alla data di OGGI (troncata al giorno).
            //    Questo impedisce noleggi che iniziano in giorni passati.
            // 2. La durata troncata deve essere strettamente maggiore di 0 minuti (cioè, fine > inizio troncato).
            bool ValideDate = startMinute.Date >= DateTime.Now.Date && durationTruncated.TotalMinutes > 0;
            bool validRentalDuration = durationTruncated.TotalMinutes >= 60;

            // Abilita i pulsanti solo se tutte le condizioni sono soddisfatte
            if (selectedStation && selectedBike && ValideDate && validRentalDuration)
            {
                buttonCalcola_prezzo.Enabled = true;
                buttonCrea_Noleggio.Enabled = true;
            }
            else
            {
                buttonCalcola_prezzo.Enabled = false;
                buttonCrea_Noleggio.Enabled = false;
                CostoTotale.Text = "Costo:";
            }
        }
        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Hide();
            Dashboard dashboardForm = new Dashboard(tokenService, httpClient);
            dashboardForm.Show();
        }

        private void linkLabel2_LinkClicked_1(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Hide();
            var RecensioneModelli = new RecensioneModelli(tokenService, httpClient, currentUserData);
            RecensioneModelli.Show();
        }
    }
}

