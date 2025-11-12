    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;
    using System;
    using System.Collections.Generic;
    using System.Configuration;
    using System.Data;
    using System.Drawing;
    using System.Linq;
    using System.Net.Http;
    using System.Text;
    using System.Threading.Tasks;
    using System.Windows.Forms;
    using static System.Windows.Forms.VisualStyles.VisualStyleElement;

    namespace Bike_rental
    {
        public partial class ModificaNoleggioForm : Form
        {
            private TokenService tokenService;
            private HttpClient httpClient;
            private InfoNoleggi noleggioDaModificare;
            private DatiCliente currentUserData;
            private bool isUpdating = false;
            private string statoNoleggio;
            public ModificaNoleggioForm(InfoNoleggi noleggioDaModificare, TokenService tokenService, HttpClient httpClient, DatiCliente currentUserData)
            {
                InitializeComponent();
                this.noleggioDaModificare = noleggioDaModificare;
                this.tokenService = tokenService;
                this.httpClient = httpClient;
                this.currentUserData = currentUserData;
                this.statoNoleggio = noleggioDaModificare?.Stato?.ToLower();
         
        }
        //resize dei controlli
        private void ModificaNoleggioForm_Resize(object sender, EventArgs e)
        {
            // Calcola la larghezza totale del gruppo di bottoni "Salva Modifiche" e "Annulla Modifiche".
            // Include lo spazio desiderato (20px) tra di loro.
            int groupWidth = buttonSalvaModifiche.Width + buttonAnnullaModifiche.Width + 20; 
            // Calcola la posizione X di partenza per centrare il gruppo di bottoni all'interno di panel4.
            // panel4.ClientSize.Width rappresenta la larghezza interna disponibile di panel4.
            int startX = (panel4.ClientSize.Width - groupWidth) / 2;

            // Posiziona i due bottoni centrati come gruppo
            buttonSalvaModifiche.Left = startX;
            buttonAnnullaModifiche.Left = startX + buttonSalvaModifiche.Width + 20;
            //Centra i controlli orizzontalmente
            CenterControlHorizontallyInPanel(dateTimePicker1, panel4);
            CenterControlHorizontallyInPanel(dateTimePicker2, panel4);
            CenterControlHorizontallyInPanel(comboBox1, panel4);
            CenterControlHorizontallyInPanel(comboBox2, panel4);
            CenterControlHorizontallyInPanel(buttonCalcolaPrezzo, panel4);
            CenterControlHorizontallyInPanel(CostoTotale, panel4);

        }
        //funzione per centrare i controlli
        private void CenterControlHorizontallyInPanel(Control ctrl, Panel containerPanel)
        {
            ctrl.Left = (containerPanel.ClientSize.Width - ctrl.Width) / 2;
        }
        private void ModificaNoleggioForm_SizeChanged(object sender, EventArgs e)
        {
           
            int panel1Height = panel1.Height;
          
            label1.Top = (int)(panel1Height * 0.05f); 
            label3.Top = (int)(panel1Height * 0.20f); 
            // Posiziona nomeLabel
            nomeLabel.Top = (int)(panel1Height * 0.40f); 

            // Posiziona cognomeLabel
            cognomeLabel.Top = (int)(panel1Height * 0.50f); 
            int panel3Height = panel3.Height;
            int panel4Height = panel4.Height;


            label4.Top = (int)(panel3Height * 0.05f); 
            labelStazioneNoleggio.Top = (int)(panel3Height * 0.15f); 
            labelModelloBicicletta.Top = (int)(panel3Height * 0.25f); 
            labelDataInizio.Top = (int)(panel3Height * 0.35f); 
            labelDataFine.Top = (int)(panel3Height * 0.45f); 
            labelCostoAttuale.Top = (int)(panel3Height * 0.55f); 
            labelStato.Top = (int)(panel3Height * 0.65f); 
           

            // Posizionamento con percentuali 
            dateTimePicker1.Top = (int)(panel4Height * 0.25f);
            dateTimePicker2.Top = (int)(panel4Height * 0.32f);
            comboBox2.Top = (int)(panel4Height * 0.40f);
            comboBox1.Top = (int)(panel4Height * 0.47f);
            buttonCalcolaPrezzo.Top = (int)(panel4Height * 0.54f);
           
  
            int groupTop = (int)(panel4Height * 0.65f);
           
            buttonSalvaModifiche.Top = groupTop;
            buttonAnnullaModifiche.Top = groupTop;

            int labelOffsetX = -160; // distanza orizzontale dalla label al controllo
            int labelOffsetY = 3;    // piccolo offset verticale per centrare meglio rispetto al controllo"
            label7.Top = dateTimePicker1.Top + labelOffsetY;
            label7.Left = dateTimePicker1.Left + labelOffsetX;
            label8.Top = dateTimePicker2.Top + labelOffsetY;
            label8.Left = dateTimePicker2.Left + labelOffsetX;
            label5.Top = comboBox2.Top + labelOffsetY;
            label5.Left = comboBox2.Left + labelOffsetX;
            label6.Top = comboBox1.Top + labelOffsetY;
            label6.Left = comboBox1.Left + labelOffsetX;
            CostoTotale.Top = buttonCalcolaPrezzo.Top + labelOffsetY;
            CostoTotale.Left = comboBox2.Left + labelOffsetX;
           
        }

        private async void ModificaNoleggioForm_Load(object sender, EventArgs e)
            {
                if (this.tokenService == null || this.httpClient == null || this.currentUserData == null)
                {
                    Console.WriteLine(" Dipendenze o dati utente non impostati.");
                    ShowLoginForm("Errore: dati sessione non disponibili. Effettua di nuovo il login.");
                    return;
                }
                nomeLabel.Text = "Nome: " + this.currentUserData.Nome;
                cognomeLabel.Text = "Cognome: " + this.currentUserData.Cognome;
                buttonSalvaModifiche.Enabled = false;
                buttonAnnullaModifiche.Enabled = false;

                buttonCalcolaPrezzo.Enabled = false;
                dateTimePicker1.Format = DateTimePickerFormat.Custom;
                dateTimePicker1.CustomFormat = "dd/MM/yyyy HH:mm"; // Giorno/Mese/Anno e Ora:Minuti
                dateTimePicker1.ShowUpDown = false;  // Mostra il calendario, non il selettore orario
                dateTimePicker2.Format = DateTimePickerFormat.Custom;
                dateTimePicker2.CustomFormat = "dd/MM/yyyy HH:mm"; // Giorno/Mese/Anno e Ora:Minuti
                dateTimePicker2.ShowUpDown = false;  // Mostra il calendario, non il selettore orario

            isUpdating = true;

            try
            {
                if (noleggioDaModificare != null)
                {
                    // 2. Tenta di convertire la stringa DataInizio del noleggio in un oggetto DateTime
                    if (DateTime.TryParse(noleggioDaModificare.DataInizio, out DateTime dataInizioParsed))
                    {
                        dateTimePicker1.Value = dataInizioParsed; // Se la conversione ha successo, imposta il DateTimePicker
                    }
                    else
                    {
                        // Gestisci il caso in cui il formato della data non sia valido
                        Console.WriteLine("formato non valido");
                        dateTimePicker1.Value = DateTime.Now; // Fallback: imposta l'ora corrente
                    }

                    // 3. Tenta di convertire la stringa DataFine del noleggio in un oggetto DateTime
                    if (DateTime.TryParse(noleggioDaModificare.DataFine, out DateTime dataFineParsed))
                    {
                        dateTimePicker2.Value = dataFineParsed; // Se la conversione ha successo, imposta il DateTimePicker
                    }
                    else
                    {
                        // Gestisci il caso in cui il formato della data non sia valido
                        Console.WriteLine("formato non valido");
                        dateTimePicker2.Value = dateTimePicker1.Value.AddHours(1); // Fallback: un'ora dopo l'inizio impostato
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Si è verificato un errore durante il caricamento delle date del noleggio: {ex.Message}", "Errore Caricamento Date", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isUpdating = false;
            }

            // Carica stazioni e dati utente
            if (statoNoleggio == "programmato")
                {
                    await LoadAvailableStations();
                }
                GetSelectedRental();


                if (statoNoleggio == "attivo")
                {
                    ModificaNoleggioAttivo();
                }
            }

            private void ModificaNoleggioAttivo()
            {
                comboBox2.Enabled = false;
                comboBox1.Enabled = false;
                dateTimePicker1.Enabled = false;
                dateTimePicker2.Enabled = true;

            }
            private void GetSelectedRental()
            {
                if (noleggioDaModificare != null)
                {
                    // Popola i label con i dati del noleggio 
                    labelModelloBicicletta.Text = $"Modello: {noleggioDaModificare.Modello}";// Mostra la stringa ricevuta dal server
                    labelStazioneNoleggio.Text = $"Stazione: {noleggioDaModificare.Stazione}";
                    labelDataInizio.Text = $"Data Inizio: {noleggioDaModificare.DataInizio}"; 
                    labelDataFine.Text = $"Data Fine: {noleggioDaModificare.DataFine}";
                    labelStato.Text = $"Stato:{noleggioDaModificare.Stato}";
                    labelCostoAttuale.Text = $"Costo totale: {noleggioDaModificare.CostoTotale:F2}€";

                }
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
        //recupera le stazioni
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

                    if (response.IsSuccessStatusCode)
                    {
                        string jsonResponse = await response.Content.ReadAsStringAsync();
                        var stations = JsonConvert.DeserializeObject<List<Stazione>>(jsonResponse);
                        Console.WriteLine(jsonResponse);

                        if (stations == null || !stations.Any())
                        {
                            MessageBox.Show("Nessuna stazione disponibile.");
                            comboBox2.DataSource = null;
                            comboBox2.Items.Clear();
                            return;
                        }
                       
                        comboBox2.DataSource = stations;
                        comboBox2.DisplayMember = "Nome_stazione";
                        comboBox2.ValueMember = "Id";
                        comboBox2.SelectedIndex = -1;
                        
                    }
                    else
                    {
                        string errorMessage = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Errore nel caricare le stazioni. Dettagli: {errorMessage}");
                        ResetStationsComboBox();

                    }

                }
                catch (HttpRequestException httpEx)
                {
                    // Errore a livello di rete o HTTP prima di ricevere una risposta valida
                    MessageBox.Show($"Errore di rete o HTTP durante il caricamento delle stazioni: {httpEx.Message}");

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

                if (response.IsSuccessStatusCode)
                {
                    string jsonResponse = await response.Content.ReadAsStringAsync();
                    Console.WriteLine("Dati Ricevuti: " + jsonResponse);
                    var bicycles = JsonConvert.DeserializeObject<List<ModelloInfo>>(jsonResponse);

                    Console.WriteLine(jsonResponse);
                    if (bicycles == null || !bicycles.Any())
                    {
                        MessageBox.Show("Nessuna bicicletta disponibile per questa stazione.");
                        ResetBicycleComboBox();
                        return;
                    }

                    var orderedModelli = bicycles.OrderBy(m => m.Modello).ToList();

                    // Cancella i dati precedenti dal ComboBox
                    comboBox1.DataSource = null;
                    comboBox1.DataSource = orderedModelli;
                    comboBox1.DisplayMember = "DisplayText";
                    comboBox1.ValueMember = "IdModello";
                    comboBox1.DrawMode = DrawMode.OwnerDrawFixed;
                    comboBox1.SelectedIndex = -1;
                }
                else
                {
                    string errorMessage = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Errore nel caricare le biciclette. Dettagli: {errorMessage}");
                    ResetBicycleComboBox();
                    return;
                }
            }
            catch (HttpRequestException httpEx)
            {
                // Errore a livello di rete o HTTP prima di ricevere una risposta valida
                MessageBox.Show($"Errore di rete o HTTP durante il caricamento delle stazioni: {httpEx.Message}");
                // Pulisci il ComboBox in caso di errore
                ResetBicycleComboBox();

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Errore: {ex.Message}");
                ResetBicycleComboBox();
            }
        }
        private void ResetBicycleComboBox()
        {
            comboBox1.DataSource = null;
            comboBox1.Items.Clear();
        }
    
        // personalizza i combobox
        private void comboBox1_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= comboBox1.Items.Count)
                return;

            var item = comboBox1.Items[e.Index] as ModelloInfo;
            if (item == null)
                return;

            e.DrawBackground();
            //gestisco i colori per visualizzare le bici disponibili e non
            bool isAvailable = item.Disponibilita > 0;
            Color textColor = isAvailable ? Color.Black : Color.Red;
            Font textFont = isAvailable ? e.Font : new Font(e.Font, FontStyle.Strikeout);


            // Se il menu a tendina non è aperto, e stai disegnando la voce selezionata, mostra solo il Modello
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
            if (isUpdating) return;
            // Controlla se la data di inizio è nel passato (rispetto all'ora corrente)
            if (dateTimePicker1.Value < DateTime.Now)
            {
                MessageBox.Show("Inserisci una data e ora di inizio valida .");
                isUpdating = true; // Evita che cambiare dateTimePicker1.Value scateni ValueChanged ricorsivamente
                if (DateTime.TryParse(noleggioDaModificare.DataInizio, out DateTime dataInizioOriginale))
                {
                    dateTimePicker1.Value = dataInizioOriginale;
                }
                else
                {
                    // Fallback nel caso la data originale non sia parsabile (dovrebbe essere raro)
                    dateTimePicker1.Value = DateTime.Now;
                }

                isUpdating = false;
            }
            ValidateForm();
        }
        private void dateTimePicker2_ValueChanged(object sender, EventArgs e)
        {
            if (isUpdating)
                return;

            // Controllo 1: Data fine <= Data inizio 
            if (dateTimePicker2.Value <= dateTimePicker1.Value)
            {
                MessageBox.Show("La data e ora di fine deve essere successiva alla data e ora di inizio.");
                isUpdating = true;
                dateTimePicker2.Value = dateTimePicker1.Value.AddHours(1);
                isUpdating = false;
                ValidateForm(); // Richiama ValidateForm dopo il reset
                return;

            }
            
            if (statoNoleggio == "attivo")
            {
                if (DateTime.TryParse(noleggioDaModificare.DataFine, out DateTime dataFineOriginale))
                {
                    if (dateTimePicker2.Value <= dataFineOriginale)
                    {
                        MessageBox.Show("La nuova data di fine deve essere successiva alla data di fine originale del noleggio .");
                        isUpdating = true;
                        dateTimePicker2.Value =DateTime.Now.AddHours(1); // o un'altra logica che preferisci
                        isUpdating = false;
                        ValidateForm();
                        return;
                    }
                }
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
        private (decimal finalPrice, decimal totalDiscountPercentage, string discountReason) CalculateDiscountedPrice(decimal basePrice, int etaCliente, int noleggiCompletati)
        {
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

            // Scegli lo sconto più vantaggioso
            decimal bestDiscount;
            string bestReason;

            if (ageDiscount >= loyaltyDiscount)
            {
                bestDiscount = ageDiscount;
                bestReason = ageReason;
            }
            else
            {
                bestDiscount = loyaltyDiscount;
                bestReason = loyaltyReason;
            }

            if (bestDiscount == 0)
            {
                bestReason = "Nessun Sconto Applicato";
            }

            decimal finalPrice = basePrice * (1 - bestDiscount);

            return (Math.Max(0, finalPrice), bestDiscount, bestReason);
        }
    

        private void buttonCalcolaPrezzo_Click(object sender, EventArgs e)
        {
            try
            {
                //faccio il parse per convertire la data del noleggio attuale in DateTime
                DateTime dataInizioOriginale;
                if (!DateTime.TryParse(noleggioDaModificare.DataInizio, out dataInizioOriginale))
                {
                    MessageBox.Show("Impossibile leggere la data di inizio del noleggio.", "Errore Data", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                decimal prezzoOrario = 0;
                string stato = noleggioDaModificare?.Stato?.ToLower();

                if (stato == "attivo")
                {
                    // Usa il prezzo orario già noto 
                    prezzoOrario = Convert.ToDecimal(noleggioDaModificare.PrezzoOrario);
                    double durata = (dateTimePicker2.Value - dataInizioOriginale ).TotalHours;
                    decimal prezzoBase = (decimal)durata * prezzoOrario;
                    (decimal prezzoFinale, decimal percentualeScontoApplicata, string ragioneSconto) = CalculateDiscountedPrice(prezzoBase, currentUserData.Età, currentUserData.NumeroNoleggiCompletati);
                    CostoTotale.Text = "Costo:  " + prezzoFinale.ToString("F2") + "€";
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
                else
                {
                    var selectedBicycle = comboBox1.SelectedItem as ModelloInfo;
                    if (selectedBicycle != null)
                    {
                        prezzoOrario = Convert.ToDecimal(selectedBicycle.PrezzoOrario);
                    }
                    else
                    {
                        prezzoOrario= Convert.ToDecimal(noleggioDaModificare.PrezzoOrario);
                    }

                    double durataInOre = (dateTimePicker2.Value - dateTimePicker1.Value).TotalHours;
                    decimal prezzoBase = (decimal)durataInOre * prezzoOrario;
                    (decimal prezzoFinale, decimal percentualeScontoApplicata, string ragioneSconto) = CalculateDiscountedPrice(prezzoBase, currentUserData.Età, currentUserData.NumeroNoleggiCompletati);
                    CostoTotale.Text = "Costo:  " + prezzoFinale.ToString("F2") + "€";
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
              }
            
            catch (Exception ex)
            {
                MessageBox.Show($"Errore: {ex.Message}");
            }
        }
        //invia il noleggio modificato al server
       private async void buttonSalvaModifiche_Click(object sender, EventArgs e)
        {
            noleggio UpdateRental;
            
            try
            {
                // Chiedi conferma all'utente
                DialogResult confirmResult = MessageBox.Show(
                    $"Sei sicuro di voler salvare le modifiche per il noleggio ID {noleggioDaModificare.Id}?",
                    "Conferma Modifica",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (confirmResult == DialogResult.Yes)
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
                        if (statoNoleggio == "attivo")
                        {
                            // Usa i dati esistenti per i campi non modificabili
                            UpdateRental = new noleggio
                            {
                                id_cliente = clienteId,
                                id_bicicletta = noleggioDaModificare.IdBicicletta, 
                                id_stazione_noleggio = noleggioDaModificare.IdStazioneNoleggio,
                                data_inizio = noleggioDaModificare.DataInizio, 
                                data_fine = dateTimePicker2.Value.ToString("yyyy-MM-dd HH:mm:ss"), 
                                costo_totale = costoTotale
                            };
                        }
                        else
                        {
                            int biciclettaId = noleggioDaModificare.IdBicicletta; // Valore di default
                            if (comboBox1.SelectedItem is ModelloInfo selectedBicycle && selectedBicycle.AvailableIds.Any())
                            {
                                biciclettaId = selectedBicycle.AvailableIds.First(); // Se è selezionata una bicicletta, usa quella
                            }

                            int stazioneId = noleggioDaModificare.IdStazioneNoleggio; // Valore di default
                            if (comboBox2.SelectedValue != null)
                            {
                                stazioneId = (int)comboBox2.SelectedValue; // Se è selezionata una stazione, usa quella
                            }
                            string dataInizio = noleggioDaModificare.DataInizio; // Valore di default
                            if ( dateTimePicker1.Value.ToString("yyyy-MM-dd HH:mm:ss") != noleggioDaModificare.DataInizio)
                            {
                                dataInizio = dateTimePicker1.Value.ToString("yyyy-MM-dd HH:mm:ss"); // Se è stata selezionata una nuova data, usa quella
                            }

                            string dataFine = noleggioDaModificare.DataFine; // Valore di default
                            if (dateTimePicker2.Value.ToString("yyyy-MM-dd HH:mm:ss") != noleggioDaModificare.DataFine)
                            {
                                dataFine = dateTimePicker2.Value.ToString("yyyy-MM-dd HH:mm:ss"); // Se è stata selezionata una nuova data, usa quella
                            }

                            UpdateRental = new noleggio
                            {
                                id_cliente = clienteId,
                                id_bicicletta = biciclettaId,
                                id_stazione_noleggio = stazioneId,
                                data_inizio = dataInizio,
                                data_fine = dataFine,
                                costo_totale = costoTotale
                            };
                        }
                        Console.WriteLine($"Dati inviati: {JsonConvert.SerializeObject(UpdateRental)}");
                        var UpdateRequest = new Request<noleggio>("UpdateNoleggio", UpdateRental);
                        var content = new StringContent(JsonConvert.SerializeObject(UpdateRequest), Encoding.UTF8, "application/json");

                        httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwtToken);

                        string apiUrlUpdate = ConfigurationManager.AppSettings["ApiUrlModificaNoleggio"];
                        if (string.IsNullOrEmpty(apiUrlUpdate))
                        {
                            MessageBox.Show("URL per la modifica del noleggio non configurato in App.config.", "Errore di Configurazione", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                        string fullUrl = $"{apiUrlUpdate}/{noleggioDaModificare.Id}";
                        HttpResponseMessage response = await httpClient.PutAsync(fullUrl, content);
                        string responseBody = await response.Content.ReadAsStringAsync();

                        if (response.IsSuccessStatusCode)
                        {
                            var jsonResponse = JsonConvert.DeserializeObject<Dictionary<string, string>>(responseBody);
                            if (jsonResponse != null && jsonResponse.ContainsKey("message"))
                            {
                                // Visualizza il messaggio di successo restituito dal server
                                MessageBox.Show(jsonResponse["message"], "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

    
                                noleggioDaModificare.IdBicicletta = UpdateRental.id_bicicletta;
                                noleggioDaModificare.IdStazioneNoleggio = UpdateRental.id_stazione_noleggio;
                                noleggioDaModificare.DataInizio = UpdateRental.data_inizio;
                                noleggioDaModificare.DataFine = UpdateRental.data_fine;
                                noleggioDaModificare.CostoTotale = UpdateRental.costo_totale;
                                DateTime dataInizio = DateTime.Parse(noleggioDaModificare.DataInizio);
                                DateTime now = DateTime.Now;

                                if (now >= dataInizio)
                                {
                                    noleggioDaModificare.Stato = "attivo";
                                }
                              
                                if (comboBox1.SelectedItem is ModelloInfo selectedBici && comboBox2.SelectedItem is Stazione selectedStazione)
                                {
                                    noleggioDaModificare.Modello = selectedBici.Modello;
                                    noleggioDaModificare.Stazione = selectedStazione.Nome_stazione;
                                }

                         //resetta i campi se noleggio inviato ok
                                GetSelectedRental(); // Ricarica i dati nel form
                                isUpdating = true;
                                dateTimePicker1.Value = DateTime.Now;
                                dateTimePicker2.Value = DateTime.Now.AddHours(1);
                                isUpdating = false;
                                CostoTotale.Text = "Costo:";
                                buttonCalcolaPrezzo.Enabled = false;
                                buttonSalvaModifiche.Enabled = false;
                                buttonAnnullaModifiche.Enabled = false; 
                                ResetBicycleComboBox();
                                ResetStationsComboBox();
                                await LoadAvailableStations(); // Ricarica tutte le stazioni
                               
                            }
                        }
                        else
                        {
                            var errorObject = JObject.Parse(responseBody);
                            string errorMessage = errorObject["error"]?["message"]?.ToString() ?? "Errore sconosciuto dal server.";
                            MessageBox.Show($"Errore nella modifica del noleggio: {errorMessage}", "Errore Noleggio", MessageBoxButtons.OK, MessageBoxIcon.Error);

                       }
                    }
                    else
                    {
                        MessageBox.Show("Errore nell'autenticazione. Il token non è valido o è scaduto.", "Errore Token", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        ShowLoginForm("Sessione non valida. Effettua nuovamente il login.");
                        return;
                    }
                }
                else
                {
                    return;
                }
            }
            catch (HttpRequestException httpEx)
            {
                // Errore a livello di rete o HTTP prima di ricevere una risposta valida
                MessageBox.Show($"Errore di rete o HTTP durante la modifica del noleggio: {httpEx.Message}", "Errore di Rete", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Errore: {ex.Message}");
            }
        }
        private void ValidateForm()
        {
            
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

            if (statoNoleggio == "attivo")
            {
                // La nuova data di fine deve essere > data inizio originale
                if (DateTime.TryParse(noleggioDaModificare.DataFine, out DateTime dataFineOriginale))
                {
                    if (dateTimePicker2.Value > dataFineOriginale)
                    {
                        buttonCalcolaPrezzo.Enabled = true;
                        buttonSalvaModifiche.Enabled = true;
                        buttonAnnullaModifiche.Enabled = true;

                    }
                }
                else
                {

                    // Disabilita se la data non è valida
                    buttonCalcolaPrezzo.Enabled = false;
                    buttonSalvaModifiche.Enabled = false;
                    buttonAnnullaModifiche.Enabled = false;
                    CostoTotale.Text = "Costo:";
                  
                }
                return;
            }
            // Abilita i pulsanti solo se tutte le condizioni sono soddisfatte
            if ( ValideDate && validRentalDuration)
            {
                buttonCalcolaPrezzo.Enabled = true;
                buttonSalvaModifiche.Enabled = true;
                buttonAnnullaModifiche .Enabled = true; 
                
            }
            else
            {
                buttonCalcolaPrezzo.Enabled = false;
                buttonSalvaModifiche.Enabled = false;
                buttonAnnullaModifiche.Enabled=false;
                CostoTotale.Text = "Costo:";
            }
        }
        private void buttonAnnullaModifiche_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
            "Sei sicuro di uscire senza salvare le modifiche?\nLe modifiche non salvate andranno perse.",
            "Conferma Annullamento",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                this.DialogResult = DialogResult.Cancel; // Segnala l'annullamento
                this.Hide();
                StoricoNoleggi storicoNoleggiForm = new StoricoNoleggi(tokenService, httpClient, currentUserData);
                storicoNoleggiForm.Show();

            }
        }
        private void linkLabel1_LinkClicked_1(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Hide();
            StoricoNoleggi storicoNoleggiForm= new StoricoNoleggi(tokenService, httpClient,currentUserData);
            storicoNoleggiForm.Show();

        }
    }
}

