using Microsoft.Reporting.WinForms;
using Saobracaj.Theme;
using Saobracaj.Zeleznicki.Podaci;
using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Zeleznicki.Forme
{
    // Teretnice (Amtegra ZelTeretniceHome, 103). Kartica „Spisak“ (sve teretnice) i kartica „Teretnica“ (zaglavlje i kola).
    // Teretnica se pravi ručno ili prenosom iz TrainList-a (nova teretnica sa zaglavljem iz pravca ili dopuna FO teretnice). Menja se dok je FO;
    // „Zaključi“ je prevodi u RE i posle toga je zaključana. Redosled kola: gore/dole (FO, van izmene). Izabrana kola se kopiraju u drugu FO teretnicu.
    // Neispravan UIC broj kola je upozorenje (D-11). Mase u tonama; neto uključuje taru kontejnera (D-05). Štampa: Izvestaji\rptZelTeretnica.rdlc.
    public class frmZelTeretnice : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");
        const int Kolona = 230, Razmak = 14, Levo = 16;
        const int KolonaKola = (4 * Kolona + 3 * Razmak - 5 * Razmak) / 6;

        // Polje na formi: oznaka iznad, kontrola, napomena ispod (opciono); Sirina = broj kolona koje zauzima
        class Celija
        {
            public Label Oznaka, Napomena; public Control Polje; public int Sirina = 1;
            public Celija(Label o, Control p, Label n = null, int sirina = 1) { Oznaka = o; Polje = p; Napomena = n; Sirina = sirina; }
        }

        // Toolbar i poruka
        Button btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnPrenos, btnKopiraj, btnZakljuci, btnStampa, btnObrisi, btnOsvezi;
        Label lblNaslov, lblPoruka;

        // Kartice
        TabControl tabovi;
        TabPage tabSpisak, tabTeretnica;

        // Spisak
        TextBox txtPretraga;
        DataGridView dgvSpisak;
        DataTable tabela;

        // Zaglavlje
        Panel pnlDetalji, pnlVrsta;
        Label lblIzabran, lblAudit, lblKola, lblUic, lblZbirovi, lblNeispravna;
        TextBox txtBroj, txtStatus, txtTrain, txtZakljucena, txtBrojVoza, txtBrojLista, txtNapomena;
        ComboBox cboPopisa, cboOd, cboDo;
        DateTimePicker dtpOd, dtpDo;
        CheckBox chkPrijemna, chkPredajna, chkPrevozna, chkCarinska;
        readonly List<Celija[]> redoviZaglavlja = new List<Celija[]>();

        // Unos kola (samo u izmeni)
        TextBox txtKola, txtSerija, txtOsovine, txtDuzina, txtTara, txtNeto, txtG, txtP, txtR, txtRR, txtRucna, txtVrnp, txtReon, txtRid, txtDokument, txtPrimedba;
        ComboBox cboOtpravna, cboUputna, cboUvrstena, cboOtkacena, cboUvozna, cboIzvozna;
        readonly List<Celija[]> redoviKola = new List<Celija[]>();
        Button btnPredlog, btnPrimeni, btnIzmeniKola, btnUkloni, btnGore, btnDole;
        DataGridView dgvKola;

        // Stanje
        List<ZelTeretnica> spisak = new List<ZelTeretnica>();
        ZelTeretnica model = new ZelTeretnica(), original = new ZelTeretnica();
        ZelTeretnicaStavka uredjujem;   // stavka koja se menja u unosu kola (null = nova)
        DataTable stanice;
        bool menjam, punim;
        readonly int otvori;

        public frmZelTeretnice() : this(0) { }

        // Otvara se i sa izabranom teretnicom (npr. posle „Nova teretnica“ u TrainList-u)
        public frmZelTeretnice(int teretnicaId)
        {
            otvori = teretnicaId;
            Text = "Teretnice";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1380, 860);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            foreach (var l in new[] { lblIzabran, lblKola }) { l.Font = SavaTheme.SubtitleFont; l.ForeColor = SavaTheme.Text; }
            foreach (var l in new[] { lblZbirovi, lblNeispravna, lblUic, lblPoruka }) l.ForeColor = SavaTheme.Text;
            // Širina po tekstu tek posle teme (font dugmadi je tada 10 pt)
            foreach (var b in new[] { btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnPrenos, btnKopiraj, btnZakljuci, btnStampa, btnObrisi, btnOsvezi,
                btnPredlog, btnPrimeni, btnIzmeniKola, btnUkloni, btnGore, btnDole }) ThemeHelper.SirinaPoTekstu(b);
            // Tema ne menja izgled onemogućenog glavnog dugmeta: Sačuvaj van izmene je sivo, ne plavo
            btnSacuvaj.EnabledChanged += (s, e) =>
            {
                btnSacuvaj.BackColor = btnSacuvaj.Enabled ? SavaTheme.Primary : SavaTheme.Line;
                btnSacuvaj.ForeColor = btnSacuvaj.Enabled ? Color.White : SavaTheme.Label;
            };
            Load += (s, e) =>
            {
                if (!Radi(() => { UcitajStanice(); UcitajSpisak(otvori > 0 ? otvori : (int?)null); })) Prikazi(null);
                if (otvori > 0 && model.Id == otvori) tabovi.SelectedTab = tabTeretnica;
            };
        }

        #region Izgled

        static DataGridView Tabela()
        {
            var t = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                AllowUserToResizeRows = false
            };
            t.RowTemplate.MinimumHeight = SavaTheme.GridRowHeight;
            return t;
        }

        static Label Oznaka(string tekst) { return new Label { Text = tekst, AutoSize = true }; }
        static TextBox Broj() { return new TextBox { TextAlign = HorizontalAlignment.Right }; }
        static ComboBox Izbor()
        {
            return Saobracaj.Pomocni.ComboPretraga.Ukljuci(new ComboBox { DropDownStyle = ComboBoxStyle.DropDown });
        }

        void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnNovi = new Button { Text = "Novi", Height = 32 };
            btnIzmeni = new Button { Text = "Izmeni", Height = 32 };
            btnSacuvaj = new Button { Text = "Sačuvaj", Height = 32, Tag = "primary" };
            btnOtkazi = new Button { Text = "Otkaži", Height = 32 };
            btnPrenos = new Button { Text = "Prenos iz TrainList-a", Height = 32 };
            btnKopiraj = new Button { Text = "Kopiraj izabrana kola", Height = 32 };
            btnZakljuci = new Button { Text = "Zaključi", Height = 32 };
            btnStampa = new Button { Text = "Štampaj", Height = 32 };
            btnObrisi = new Button { Text = "Obriši", Height = 32, Tag = "danger" };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = "Teretnice", AutoSize = true };
            var dugmad = new[] { btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnPrenos, btnKopiraj, btnZakljuci, btnStampa, btnObrisi, btnOsvezi };
            foreach (var b in dugmad) traka.Controls.Add(b);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            foreach (var b in dugmad) ThemeHelper.SirinaPoTekstu(b);
            ThemeHelper.PoredjajLevo(traka, dugmad);
            traka.Layout += (s, e) => { lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12); lblNaslov.Visible = lblNaslov.Right < traka.ClientSize.Width - 8; };

            lblPoruka = new Label { Dock = DockStyle.Bottom, Height = 28, AutoSize = false, Padding = new Padding(20, 6, 20, 0), AutoEllipsis = true };

            tabovi = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
            tabSpisak = new TabPage("Spisak") { BackColor = SavaTheme.Surface };
            tabTeretnica = new TabPage("Teretnica") { BackColor = SavaTheme.Surface };
            tabovi.TabPages.Add(tabSpisak);
            tabovi.TabPages.Add(tabTeretnica);

            // Spisak teretnica
            var okvir = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 8) };
            var gore = new Panel { Dock = DockStyle.Top, Height = 40 };
            var lblPretraga = Oznaka("Pretraga");
            txtPretraga = new TextBox { Width = 240 };
            var lblHint = new Label { AutoSize = true, ForeColor = SavaTheme.Label, Text = "Dvoklik otvara teretnicu." };
            gore.Controls.AddRange(new Control[] { lblPretraga, txtPretraga, lblHint });
            gore.Layout += (s, e) =>
            {
                lblPretraga.Location = new Point(0, 11);
                txtPretraga.Location = new Point(lblPretraga.Right + 8, 6);
                lblHint.Location = new Point(txtPretraga.Right + 24, 11);
            };
            dgvSpisak = Tabela();
            okvir.Controls.Add(dgvSpisak);
            okvir.Controls.Add(gore);
            tabSpisak.Controls.Add(okvir);

            NapraviDetalje();

            Controls.Add(tabovi);
            Controls.Add(lblPoruka);
            Controls.Add(traka);

            btnNovi.Click += (s, e) => Novi();
            btnIzmeni.Click += (s, e) => Izmeni();
            btnSacuvaj.Click += (s, e) => Sacuvaj();
            btnOtkazi.Click += (s, e) => Otkazi();
            btnPrenos.Click += (s, e) => PrenosIzTrainList();
            btnKopiraj.Click += (s, e) => KopirajKola();
            btnZakljuci.Click += (s, e) => Zakljuci();
            btnStampa.Click += (s, e) => Stampaj();
            btnObrisi.Click += (s, e) => Obrisi();
            btnOsvezi.Click += (s, e) =>
            {
                if (Radi(() => { UcitajStanice(); UcitajSpisak(model.Id > 0 ? model.Id : (int?)null); })) lblPoruka.Text = "Spisak je osvežen.";
            };
            txtPretraga.TextChanged += (s, e) => Filtriraj();
            dgvSpisak.SelectionChanged += (s, e) =>
            {
                int? id = IzabraniID(dgvSpisak);
                if (punim || menjam || !id.HasValue || id == model.Id) return;
                Radi(() => Prikazi(ZelTeretniceServis.Teretnica(id.Value)));
            };
            dgvSpisak.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0 && model.Id > 0) tabovi.SelectedTab = tabTeretnica; };
            tabovi.Selecting += (s, e) => { if (menjam && e.TabPage == tabSpisak) e.Cancel = true; };
            FormClosing += (s, e) => { if (menjam) e.Cancel = !Saobracaj.Servis.SERDijalog.Potvrdi(this, "Izmena teretnice nije sačuvana. Zatvoriti bez čuvanja?", "Teretnice"); };
        }

        void NapraviDetalje()
        {
            pnlDetalji = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            lblIzabran = new Label { AutoSize = false, Height = 24, AutoEllipsis = true };
            lblAudit = new Label { AutoSize = false, Height = 18, ForeColor = SavaTheme.Label, AutoEllipsis = true };
            pnlDetalji.Controls.AddRange(new Control[] { lblIzabran, lblAudit });

            txtBroj = new TextBox { ReadOnly = true }; txtStatus = new TextBox { ReadOnly = true }; txtTrain = new TextBox { ReadOnly = true }; txtZakljucena = new TextBox { ReadOnly = true };
            txtBrojVoza = new TextBox { MaxLength = 50 }; txtBrojLista = new TextBox { MaxLength = 20 };
            cboPopisa = Izbor(); cboOd = Izbor(); cboDo = Izbor();
            dtpOd = Vreme(); dtpDo = Vreme();
            txtNapomena = new TextBox { MaxLength = 300, Multiline = true, Height = 44, ScrollBars = ScrollBars.Vertical };
            pnlVrsta = new Panel { Height = 52 };
            chkPrijemna = new CheckBox { Text = ZelTeretnicePravila.Prijemna, AutoSize = true, Location = new Point(0, 2) };
            chkPredajna = new CheckBox { Text = ZelTeretnicePravila.Predajna, AutoSize = true, Location = new Point(110, 2) };
            chkPrevozna = new CheckBox { Text = ZelTeretnicePravila.Prevozna, AutoSize = true, Location = new Point(0, 28) };
            chkCarinska = new CheckBox { Text = ZelTeretnicePravila.Carinska, AutoSize = true, Location = new Point(110, 28) };
            pnlVrsta.Controls.AddRange(new Control[] { chkPrijemna, chkPredajna, chkPrevozna, chkCarinska });

            Zaglavlje(new Celija(Oznaka("Broj"), txtBroj), new Celija(Oznaka("Status"), txtStatus), new Celija(Oznaka(ZelTeretnicePravila.TrainPravac), txtTrain),
                new Celija(Oznaka(ZelTeretnicePravila.Zakljucena), txtZakljucena));
            Zaglavlje(new Celija(Oznaka(ZelTeretnicePravila.BrojVoza), txtBrojVoza), new Celija(Oznaka(ZelTeretnicePravila.BrojLista), txtBrojLista),
                new Celija(Oznaka(ZelTeretnicePravila.StanicaPopisa), cboPopisa), new Celija(Oznaka(ZelTeretnicePravila.Vrsta), pnlVrsta));
            Zaglavlje(new Celija(Oznaka(ZelTeretnicePravila.StanicaOd), cboOd), new Celija(Oznaka(ZelTeretnicePravila.StanicaDo), cboDo),
                new Celija(Oznaka(ZelTeretnicePravila.VremeOd), dtpOd), new Celija(Oznaka(ZelTeretnicePravila.VremeDo), dtpDo));
            Zaglavlje(new Celija(Oznaka(ZelTeretnicePravila.Napomena), txtNapomena, null, 4));

            lblKola = new Label { AutoSize = false, Height = 24, Text = ZelTeretnicePravila.Kola };
            pnlDetalji.Controls.Add(lblKola);

            // Unos kola
            txtKola = new TextBox { MaxLength = 30 }; txtSerija = new TextBox { MaxLength = 20 };
            txtOsovine = Broj(); txtDuzina = Broj(); txtTara = Broj(); txtNeto = Broj(); txtG = Broj(); txtP = Broj(); txtR = Broj(); txtRR = Broj(); txtRucna = Broj();
            txtVrnp = new TextBox { MaxLength = 20 }; txtReon = new TextBox { MaxLength = 20 }; txtRid = new TextBox { MaxLength = 30 }; txtDokument = new TextBox { MaxLength = 50 };
            txtPrimedba = new TextBox { MaxLength = 50 };
            cboOtpravna = Izbor(); cboUputna = Izbor(); cboUvrstena = Izbor(); cboOtkacena = Izbor(); cboUvozna = Izbor(); cboIzvozna = Izbor();
            lblUic = new Label { AutoSize = false, BackColor = Color.FromArgb(255, 244, 229), Padding = new Padding(4, 2, 4, 2), Font = new Font("Segoe UI", 8f),
                Text = "⚠ " + ZelTeretnicePravila.UpozorenjeUic };
            Kola(new Celija(Oznaka(ZelTeretnicePravila.BrojKola + " *"), txtKola, lblUic, 2), new Celija(Oznaka(ZelTeretnicePravila.Serija), txtSerija),
                new Celija(Oznaka(ZelTeretnicePravila.Osovine), txtOsovine), new Celija(Oznaka(ZelTeretnicePravila.DuzinaM), txtDuzina), new Celija(Oznaka(ZelTeretnicePravila.TaraT), txtTara));
            Kola(new Celija(Oznaka(ZelTeretnicePravila.NetoT), txtNeto), new Celija(Oznaka(ZelTeretnicePravila.KocnaG), txtG), new Celija(Oznaka(ZelTeretnicePravila.KocnaP), txtP),
                new Celija(Oznaka(ZelTeretnicePravila.KocnaR), txtR), new Celija(Oznaka(ZelTeretnicePravila.KocnaRR), txtRR), new Celija(Oznaka(ZelTeretnicePravila.RucnaKocnica), txtRucna));
            Kola(new Celija(Oznaka(ZelTeretnicePravila.Vrnp), txtVrnp), new Celija(Oznaka(ZelTeretnicePravila.Otpravna), cboOtpravna), new Celija(Oznaka(ZelTeretnicePravila.Uputna), cboUputna),
                new Celija(Oznaka(ZelTeretnicePravila.Uvrstena), cboUvrstena), new Celija(Oznaka(ZelTeretnicePravila.Otkacena), cboOtkacena), new Celija(Oznaka(ZelTeretnicePravila.Uvozna), cboUvozna));
            Kola(new Celija(Oznaka(ZelTeretnicePravila.Izvozna), cboIzvozna), new Celija(Oznaka(ZelTeretnicePravila.Reon), txtReon), new Celija(Oznaka(ZelTeretnicePravila.Rid), txtRid),
                new Celija(Oznaka(ZelTeretnicePravila.Dokument), txtDokument), new Celija(Oznaka(ZelTeretnicePravila.Primedba), txtPrimedba, null, 2));
            btnPredlog = new Button { Text = "Predlog za kola", Height = 32 };
            btnPrimeni = new Button { Text = "Dodaj kola", Height = 32 };
            btnIzmeniKola = new Button { Text = "Izmeni izabrana", Height = 32 };
            btnUkloni = new Button { Text = "Ukloni izabrana", Height = 32 };
            btnGore = new Button { Text = "↑ Gore", Height = 32 };
            btnDole = new Button { Text = "↓ Dole", Height = 32 };
            pnlDetalji.Controls.AddRange(new Control[] { btnPredlog, btnPrimeni, btnIzmeniKola, btnUkloni, btnGore, btnDole });

            dgvKola = Tabela();
            dgvKola.Dock = DockStyle.None;
            dgvKola.MultiSelect = true;
            lblZbirovi = new Label { AutoSize = false, Height = 20 };
            lblNeispravna = new Label { AutoSize = false, BackColor = Color.FromArgb(255, 244, 229), Padding = new Padding(6, 4, 6, 4) };
            pnlDetalji.Controls.AddRange(new Control[] { dgvKola, lblZbirovi, lblNeispravna });
            tabTeretnica.Controls.Add(pnlDetalji);
            pnlDetalji.Resize += (s, e) => Rasporedi();

            txtKola.TextChanged += (s, e) => { if (!punim) { PrikaziUic(); Rasporedi(); } };
            btnPredlog.Click += (s, e) => Predlog();
            btnPrimeni.Click += (s, e) => PrimeniKola();
            btnIzmeniKola.Click += (s, e) => IzmeniKola();
            btnUkloni.Click += (s, e) => UkloniKola();
            btnGore.Click += (s, e) => Pomeri(-1);
            btnDole.Click += (s, e) => Pomeri(1);
            dgvKola.SelectionChanged += (s, e) => { if (!punim) DugmadKola(); };
        }

        static DateTimePicker Vreme()
        {
            return new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy. HH:mm", ShowCheckBox = true, Checked = false };
        }

        void Zaglavlje(params Celija[] red)
        {
            foreach (var c in red) Dodaj(c);
            redoviZaglavlja.Add(red);
        }

        void Kola(params Celija[] red)
        {
            foreach (var c in red) Dodaj(c);
            redoviKola.Add(red);
        }

        void Dodaj(Celija c)
        {
            pnlDetalji.Controls.Add(c.Oznaka); pnlDetalji.Controls.Add(c.Polje);
            if (c.Napomena != null) pnlDetalji.Controls.Add(c.Napomena);
        }

        static int Visina(Label l, int sirina)
        {
            if (string.IsNullOrEmpty(l.Text)) return 0;
            return TextRenderer.MeasureText(l.Text, l.Font, new Size(Math.Max(50, sirina - l.Padding.Horizontal), int.MaxValue), TextFormatFlags.WordBreak).Height + l.Padding.Vertical + 2;
        }

        int Red(Celija[] red, int y, int kolona, bool vidljiv)
        {
            int visina = 0, k = 0;
            foreach (var c in red)
            {
                foreach (var x in new Control[] { c.Oznaka, c.Polje }) x.Visible = vidljiv;
                // Visible se čita kao false dok kartica nije prikazana, pa se odluka pamti u promenljivoj
                bool napomena = c.Napomena != null && vidljiv && c.Napomena.Tag == null;
                if (c.Napomena != null) c.Napomena.Visible = napomena;
                if (!vidljiv) continue;
                int x0 = Levo + k * (kolona + Razmak);
                int w = c.Sirina * kolona + (c.Sirina - 1) * Razmak;
                c.Oznaka.Location = new Point(x0, y);
                c.Polje.Location = new Point(x0, y + 20); c.Polje.Width = w;
                int h = 20 + c.Polje.Height;
                if (napomena)
                {
                    int hn = Math.Max(16, Visina(c.Napomena, w));
                    c.Napomena.SetBounds(x0, y + 22 + c.Polje.Height, w, hn); h += hn + 2;
                }
                visina = Math.Max(visina, h);
                k += c.Sirina;
            }
            return vidljiv ? y + visina + 10 : y;
        }

        // Raspored odozgo nadole: zaglavlje, naslov „Kola“, unos kola (samo u izmeni) ili gore/dole, tabela kola, zbirovi i upozorenje
        void Rasporedi()
        {
            if (pnlDetalji == null) return;
            pnlDetalji.SuspendLayout();
            int sirina = 4 * Kolona + 3 * Razmak;
            int pun = Math.Max(sirina, pnlDetalji.ClientSize.Width - 2 * Levo);
            int y0 = pnlDetalji.AutoScrollPosition.Y, y = 8 + y0;
            lblIzabran.SetBounds(Levo, y, pun, 24); y += 26;
            lblAudit.SetBounds(Levo, y, pun, 18); y += 24;
            foreach (var red in redoviZaglavlja) y = Red(red, y, Kolona, true);
            y += 4;
            lblKola.SetBounds(Levo, y, sirina, 24); y += 30;
            foreach (var red in redoviKola) y = Red(red, y, KolonaKola, menjam);
            bool sacuvanaFo = model.Id > 0 && ZelTeretnicePravila.Izmenljiva(model.Status) && !menjam;
            foreach (var b in new[] { btnPredlog, btnPrimeni, btnIzmeniKola, btnUkloni }) b.Visible = menjam;
            btnGore.Visible = btnDole.Visible = sacuvanaFo;
            var dugmad = menjam ? new[] { btnPredlog, btnPrimeni, btnIzmeniKola, btnUkloni } : sacuvanaFo ? new[] { btnGore, btnDole } : new Button[0];
            int x = Levo;
            foreach (var b in dugmad) { b.Location = new Point(x, y); x = b.Right + 8; }
            if (dugmad.Length > 0) y += 42;
            int ostatak = pnlDetalji.ClientSize.Height - (y - y0) - 64;
            dgvKola.SetBounds(Levo, y, pun, Math.Max(menjam ? 200 : 240, ostatak)); y = dgvKola.Bottom + 6;
            lblZbirovi.SetBounds(Levo, y, pun, 20); y += 24;
            bool upozorenje = !string.IsNullOrEmpty(lblNeispravna.Text);
            lblNeispravna.Visible = upozorenje;
            if (upozorenje) { int h = Visina(lblNeispravna, pun); lblNeispravna.SetBounds(Levo, y, pun, h); y += h + 6; }
            pnlDetalji.ResumeLayout();
        }

        static void Kolone(DataGridView dgv, params object[] opis)
        {
            for (int i = 0; i + 2 < opis.Length; i += 3)
            {
                var ime = (string)opis[i];
                if (!dgv.Columns.Contains(ime)) continue;
                var c = dgv.Columns[ime];
                int w = (int)opis[i + 1];
                if (w > 0) c.Width = w;
                else { c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; c.MinimumWidth = 140; }
                if (opis[i + 2] is string f)
                {
                    c.DefaultCellStyle.Format = f;
                    c.DefaultCellStyle.FormatProvider = Sr;
                    c.DefaultCellStyle.Alignment = f.StartsWith("dd") ? DataGridViewContentAlignment.MiddleLeft : DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        #endregion

        #region Spisak i prikaz

        void UcitajStanice()
        {
            stanice = ZelTrainServis.Izbor(ZelTrainServis.SifStanice);
            foreach (var cb in new[] { cboPopisa, cboOd, cboDo, cboOtpravna, cboUputna, cboUvrstena, cboOtkacena, cboUvozna, cboIzvozna })
            {
                cb.Items.Clear();
                cb.Items.AddRange(stanice.Rows.Cast<DataRow>().Where(r => Convert.ToBoolean(r["Aktivan"]))
                    .Select(r => (object)new ZelIzbor(Convert.ToString(r["ID"], CultureInfo.InvariantCulture), Convert.ToString(r["Naziv"]).Trim())).ToArray());
            }
        }

        // Spisak; izabrana ostaje ista teretnica (ili data), inače prva
        void UcitajSpisak(int? izabrati)
        {
            spisak = ZelTeretniceServis.Teretnice();
            punim = true;
            try
            {
                tabela = new DataTable();
                tabela.Columns.Add("ID", typeof(int)); tabela.Columns.Add("Datum", typeof(DateTime)); tabela.Columns.Add("Status"); tabela.Columns.Add("Voz broj");
                tabela.Columns.Add("Relacija"); tabela.Columns.Add("Train / pravac"); tabela.Columns.Add("TrainList", typeof(int)); tabela.Columns.Add("Broj kola", typeof(int));
                tabela.Columns.Add("Bruto (t)", typeof(decimal)); tabela.Columns.Add("Korisnik");
                foreach (var t in spisak)
                    tabela.Rows.Add(t.Id, t.Datum, t.StatusText, t.BrojVoza, t.Relacija, t.TrainText, (object)t.TrainListID ?? DBNull.Value, t.BrojKola, t.BrutoT, t.Korisnik);
                dgvSpisak.DataSource = tabela.DefaultView;
                Kolone(dgvSpisak, "ID", 60, "N0", "Datum", 100, "dd.MM.yyyy", "Status", 100, null, "Voz broj", 100, null, "Relacija", 0, null, "Train / pravac", 120, null,
                    "TrainList", 85, "N0", "Broj kola", 85, "N0", "Bruto (t)", 105, "N3", "Korisnik", 120, null);
                Filtriraj();
            }
            finally { punim = false; }
            tabSpisak.Text = "Spisak (" + spisak.Count + ")";
            int? id = izabrati.HasValue && spisak.Any(t => t.Id == izabrati.Value) ? izabrati : spisak.Select(t => (int?)t.Id).FirstOrDefault();
            IzaberiRed(id);
            Prikazi(id.HasValue ? ZelTeretniceServis.Teretnica(id.Value) : null);
        }

        void Filtriraj()
        {
            if (tabela == null) return;
            string t = txtPretraga.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            tabela.DefaultView.RowFilter = t == "" ? "" : string.Join(" OR ", tabela.Columns.Cast<DataColumn>()
                .Select(c => "CONVERT([" + c.ColumnName + "], 'System.String') LIKE '%" + t + "%'"));
        }

        static int? IzabraniID(DataGridView dgv)
        {
            if (dgv.SelectedRows.Count == 0 || !dgv.Columns.Contains("ID")) return null;
            return Convert.ToInt32(dgv.SelectedRows[0].Cells["ID"].Value);
        }

        void IzaberiRed(int? id)
        {
            bool bilo = punim;
            punim = true;
            try
            {
                dgvSpisak.ClearSelection();
                if (!id.HasValue) return;
                foreach (DataGridViewRow r in dgvSpisak.Rows)
                    if (Convert.ToInt32(r.Cells["ID"].Value) == id.Value)
                    {
                        dgvSpisak.CurrentCell = r.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                        break;
                    }
            }
            finally { punim = bilo; }
        }

        // Prikaz teretnice (ili prazno)
        void Prikazi(ZelTeretnica t)
        {
            pnlDetalji.AutoScrollPosition = Point.Empty;
            model = t == null ? new ZelTeretnica() : t.Kopija();
            original = model.Kopija();
            menjam = false;
            uredjujem = null;
            PostaviPolja();
            PrikaziKola();
            OcistiUnos();
            Rezim(false);
        }

        static string Datum(DateTime? d) { return d.HasValue ? d.Value.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture) : ""; }

        void PostaviPolja()
        {
            punim = true;
            try
            {
                bool ima = model.Id > 0;
                lblIzabran.Text = ima ? "Teretnica " + model.Id + " · " + model.StatusText + " · " + model.Relacija
                    : menjam ? "Nova teretnica" : "Izaberite teretnicu iz spiska ili napravite novu";
                lblAudit.Text = !ima ? "" : "Datum " + model.Datum.ToString("dd.MM.yyyy.", CultureInfo.InvariantCulture) + " · kreirao " + model.CreatedBy + ", " + Datum(model.CreatedAt)
                    + (model.ModifiedAt.HasValue ? " · izmenio " + model.ModifiedBy + ", " + Datum(model.ModifiedAt) : "");
                txtBroj.Text = ima ? model.Id.ToString(CultureInfo.InvariantCulture) : "(nova)";
                txtStatus.Text = ima ? model.StatusText : "";
                txtTrain.Text = model.TrainText + (model.TrainListID.HasValue ? " · TrainList " + model.TrainListID.Value.ToString(CultureInfo.InvariantCulture) : "");
                txtZakljucena.Text = Datum(model.DatumZakljucenja);
                txtBrojVoza.Text = model.BrojVoza ?? ""; txtBrojLista.Text = model.BrojLista ?? "";
                PostaviIzbor(cboPopisa, model.StanicaPopisaID); PostaviIzbor(cboOd, model.StanicaOdID); PostaviIzbor(cboDo, model.StanicaDoID);
                PostaviVreme(dtpOd, model.VremeOd); PostaviVreme(dtpDo, model.VremeDo);
                chkPrijemna.Checked = model.Prijemna; chkPredajna.Checked = model.Predajna; chkPrevozna.Checked = model.Prevozna; chkCarinska.Checked = model.Carinska;
                txtNapomena.Text = model.Napomena ?? "";
            }
            finally { punim = false; }
        }

        static void PostaviVreme(DateTimePicker d, DateTime? v)
        {
            d.Value = v ?? DateTime.Today;
            d.Checked = v.HasValue;
        }

        static DateTime? UzmiVreme(DateTimePicker d)
        {
            return d.Checked ? new DateTime(d.Value.Year, d.Value.Month, d.Value.Day, d.Value.Hour, d.Value.Minute, 0) : (DateTime?)null;
        }

        // Tabela kola (redosled po RB); skrivena kolona „#“ je mesto stavke u modelu (nova stavka još nema ID)
        void PrikaziKola()
        {
            var dt = new DataTable();
            dt.Columns.Add("#", typeof(int)); dt.Columns.Add("RB", typeof(int)); dt.Columns.Add("Broj kola"); dt.Columns.Add("UIC", typeof(bool)); dt.Columns.Add("Serija kola");
            dt.Columns.Add("Osovine", typeof(int)); dt.Columns.Add("Dužina (m)", typeof(decimal)); dt.Columns.Add("Tara (t)", typeof(decimal)); dt.Columns.Add("Neto (t)", typeof(decimal));
            dt.Columns.Add("Bruto (t)", typeof(decimal)); dt.Columns.Add("Kočna G (t)", typeof(decimal)); dt.Columns.Add("Kočna P (t)", typeof(decimal));
            dt.Columns.Add("Otpravna stanica"); dt.Columns.Add("Uputna stanica"); dt.Columns.Add("RID"); dt.Columns.Add("Primedba");
            Func<decimal?, object> d = v => v.HasValue ? (object)v.Value : DBNull.Value;
            foreach (var s in model.Stavke.Select((s, i) => new { s, i }).OrderBy(x => x.s.RB))
                dt.Rows.Add(s.i, s.s.RB, s.s.BrojKolaText, ZelTrainListPravila.UicIspravan(s.s.BrojKola), s.s.Serija, s.s.BrojOsovina.HasValue ? (object)(int)s.s.BrojOsovina.Value : DBNull.Value,
                    d(s.s.DuzinaM), d(s.s.TaraT), d(s.s.NetoT), s.s.BrutoT, d(s.s.KocnaG), d(s.s.KocnaP), NazivStanice(s.s.OtpravnaID), NazivStanice(s.s.UputnaID), s.s.RID, s.s.Primedba);
            punim = true;
            try
            {
                dgvKola.DataSource = dt;
                dgvKola.Columns["#"].Visible = false;
                Kolone(dgvKola, "RB", 50, "N0", "Broj kola", 140, null, "UIC", 50, null, "Serija kola", 90, null, "Osovine", 75, "N0", "Dužina (m)", 90, "N2", "Tara (t)", 90, "N3",
                    "Neto (t)", 90, "N3", "Bruto (t)", 95, "N3", "Kočna G (t)", 95, "N3", "Kočna P (t)", 95, "N3", "Otpravna stanica", 140, null, "Uputna stanica", 140, null,
                    "RID", 80, null, "Primedba", 0, null);
                dgvKola.ClearSelection();
            }
            finally { punim = false; }
            tabTeretnica.Text = model.Id > 0 ? "Teretnica " + model.Id : menjam ? "Nova teretnica" : "Teretnica";
            lblKola.Text = ZelTeretnicePravila.Kola + " (" + model.Stavke.Count + ")";
            lblZbirovi.Text = ZelTeretnicePravila.TekstZbirova(ZelTeretnicePravila.Zbirovi(model.Stavke));
            var lose = ZelTeretnicePravila.NeispravnaKola(model.Stavke);
            lblNeispravna.Text = lose.Count > 0 ? "⚠ " + ZelTeretnicePravila.TekstNeispravnih(lose) : "";
            DugmadKola();
            Rasporedi();
        }

        string NazivStanice(int? id)
        {
            if (!id.HasValue || stanice == null) return null;
            string vr = id.Value.ToString(CultureInfo.InvariantCulture);
            return stanice.Rows.Cast<DataRow>().Where(r => Convert.ToString(r["ID"], CultureInfo.InvariantCulture) == vr).Select(r => Convert.ToString(r["Naziv"]).Trim()).FirstOrDefault() ?? "#" + vr;
        }

        // Izabrane stavke u tabeli kola (redom po RB)
        List<ZelTeretnicaStavka> IzabranaKola()
        {
            return dgvKola.SelectedRows.Cast<DataGridViewRow>().Select(r => Convert.ToInt32(r.Cells["#"].Value)).Where(i => i >= 0 && i < model.Stavke.Count)
                .Select(i => model.Stavke[i]).OrderBy(s => s.RB).ToList();
        }

        ZelTeretnicaStavka TekucaKola()
        {
            var r = dgvKola.CurrentRow;
            if (r == null || !r.Selected) return IzabranaKola().FirstOrDefault();
            int i = Convert.ToInt32(r.Cells["#"].Value);
            return i >= 0 && i < model.Stavke.Count ? model.Stavke[i] : null;
        }

        void PostaviIzbor(ComboBox cb, int? id)
        {
            if (!id.HasValue) { cb.SelectedItem = null; cb.Text = ""; return; }
            string vr = id.Value.ToString(CultureInfo.InvariantCulture);
            var stavka = cb.Items.Cast<ZelIzbor>().FirstOrDefault(i => i.Vrednost == vr);
            // Neaktivna stanica nije na spisku za izbor, ali postojeća vrednost ostaje
            if (stavka == null)
            {
                stavka = new ZelIzbor(vr, (NazivStanice(id) ?? "#" + vr) + " (neaktivna)");
                cb.Items.Add(stavka);
            }
            cb.SelectedItem = stavka;
            cb.SelectionLength = 0;
        }

        // Izabrana vrednost (ili null); tekst koji nije na spisku daje -1
        static int? IzabranID(ComboBox cb)
        {
            string tekst = cb.Text.Trim();
            if (tekst == "") return null;
            var stavka = cb.SelectedItem as ZelIzbor;
            if (stavka == null || !string.Equals(stavka.Tekst.Trim(), tekst, StringComparison.CurrentCultureIgnoreCase))
                stavka = cb.Items.Cast<ZelIzbor>().FirstOrDefault(i => string.Equals(i.Tekst.Trim(), tekst, StringComparison.CurrentCultureIgnoreCase));
            return stavka == null ? -1 : int.Parse(stavka.Vrednost, CultureInfo.InvariantCulture);
        }

        void Rezim(bool izmena)
        {
            menjam = izmena;
            bool ima = model.Id > 0, fo = ZelTeretnicePravila.Izmenljiva(model.Status);
            foreach (var c in new Control[] { txtBrojVoza, txtBrojLista, cboPopisa, cboOd, cboDo, dtpOd, dtpDo, chkPrijemna, chkPredajna, chkPrevozna, chkCarinska, txtNapomena })
                c.Enabled = izmena;
            btnNovi.Enabled = !izmena;
            btnIzmeni.Enabled = !izmena && ima && fo;
            btnSacuvaj.Enabled = btnOtkazi.Enabled = izmena;
            btnPrenos.Enabled = !izmena;
            btnKopiraj.Enabled = !izmena && ima && model.Stavke.Count > 0;
            btnZakljuci.Enabled = !izmena && ima && fo;
            btnStampa.Enabled = !izmena && ima;
            btnObrisi.Enabled = !izmena && ima && fo;
            btnOsvezi.Enabled = !izmena;
            txtPretraga.Enabled = dgvSpisak.Enabled = !izmena;
            if (izmena) lblIzabran.Text = ima ? "Izmena teretnice " + model.Id : "Nova teretnica";
            DugmadKola();
            Rasporedi();
        }

        void DugmadKola()
        {
            bool izabrana = dgvKola.SelectedRows.Count > 0;
            btnIzmeniKola.Enabled = btnUkloni.Enabled = menjam && izabrana;
            btnPrimeni.Enabled = btnPredlog.Enabled = menjam && txtKola.Text.Trim().Length > 0;
            btnGore.Enabled = btnDole.Enabled = !menjam && izabrana;
            if (btnKopiraj != null) btnKopiraj.Enabled = !menjam && model.Id > 0 && model.Stavke.Count > 0;
        }

        #endregion

        #region Izmena zaglavlja i kola

        void Novi()
        {
            if (menjam) return;
            pnlDetalji.AutoScrollPosition = Point.Empty;
            model = new ZelTeretnica();
            original = model.Kopija();
            tabovi.SelectedTab = tabTeretnica;
            punim = true;
            try { dgvSpisak.ClearSelection(); } finally { punim = false; }
            menjam = true;
            PostaviPolja();
            PrikaziKola();
            OcistiUnos();
            Rezim(true);
            txtBrojVoza.Focus();
        }

        void Izmeni()
        {
            if (menjam || model.Id == 0 || !ZelTeretnicePravila.Izmenljiva(model.Status)) return;
            original = model.Kopija();
            tabovi.SelectedTab = tabTeretnica;
            OcistiUnos();
            Rezim(true);
            PrikaziKola();
        }

        void Otkazi()
        {
            if (!menjam) return;
            model = original.Kopija();
            menjam = false;
            if (model.Id == 0)
            {
                int? id = IzabraniID(dgvSpisak) ?? spisak.Select(t => (int?)t.Id).FirstOrDefault();
                if (id.HasValue) { IzaberiRed(id); Radi(() => Prikazi(ZelTeretniceServis.Teretnica(id.Value))); return; }
            }
            Prikazi(model);
        }

        void OcistiUnos()
        {
            punim = true;
            try
            {
                uredjujem = null;
                foreach (var t in new[] { txtKola, txtSerija, txtOsovine, txtDuzina, txtTara, txtNeto, txtG, txtP, txtR, txtRR, txtRucna, txtVrnp, txtReon, txtRid, txtDokument, txtPrimedba })
                    t.Text = "";
                foreach (var cb in new[] { cboOtpravna, cboUputna, cboUvrstena, cboOtkacena, cboUvozna, cboIzvozna }) PostaviIzbor(cb, null);
                btnPrimeni.Text = "Dodaj kola";
            }
            finally { punim = false; }
            ThemeHelper.SirinaPoTekstu(btnPrimeni);
            PrikaziUic();
            DugmadKola();
        }

        // Upozorenje ispod broja kola: neispravan UIC kontrolni broj (teretnica se može sačuvati)
        void PrikaziUic()
        {
            string b = txtKola.Text.Trim();
            lblUic.Tag = b.Length > 0 && !ZelTrainListPravila.UicIspravan(ZelTeretnicePravila.NormalizujBrojKola(b)) ? null : (object)"skriveno";
            DugmadKola();
        }

        static string Dec(decimal? v, string format) { return v.HasValue ? v.Value.ToString(format, Sr) : ""; }

        void IzmeniKola()
        {
            var s = TekucaKola();
            if (!menjam || s == null) return;
            punim = true;
            try
            {
                uredjujem = s;
                txtKola.Text = s.BrojKolaText; txtSerija.Text = s.Serija ?? "";
                txtOsovine.Text = s.BrojOsovina.HasValue ? s.BrojOsovina.Value.ToString(CultureInfo.InvariantCulture) : "";
                txtDuzina.Text = Dec(s.DuzinaM, "0.##"); txtTara.Text = Dec(s.TaraT, "0.###"); txtNeto.Text = Dec(s.NetoT, "0.###");
                txtG.Text = Dec(s.KocnaG, "0.###"); txtP.Text = Dec(s.KocnaP, "0.###"); txtR.Text = Dec(s.KocnaR, "0.###"); txtRR.Text = Dec(s.KocnaRR, "0.###");
                txtRucna.Text = Dec(s.RucnaKocnicaT, "0.###");
                txtVrnp.Text = s.VRNP ?? ""; txtReon.Text = s.Reon ?? ""; txtRid.Text = s.RID ?? ""; txtDokument.Text = s.Dokument ?? ""; txtPrimedba.Text = s.Primedba ?? "";
                PostaviIzbor(cboOtpravna, s.OtpravnaID); PostaviIzbor(cboUputna, s.UputnaID); PostaviIzbor(cboUvrstena, s.UvrstenaID);
                PostaviIzbor(cboOtkacena, s.OtkacenaID); PostaviIzbor(cboUvozna, s.UvoznaID); PostaviIzbor(cboIzvozna, s.IzvoznaID);
                btnPrimeni.Text = "Primeni izmenu";
            }
            finally { punim = false; }
            ThemeHelper.SirinaPoTekstu(btnPrimeni);
            PrikaziUic();
            Rasporedi();
            txtKola.Focus();
        }

        // Kola iz polja unosa (nova ili izmena izabranih); null i poruka kad unos nije ispravan
        ZelTeretnicaStavka ProcitajKola()
        {
            var s = uredjujem != null ? uredjujem.Kopija() : new ZelTeretnicaStavka();
            s.BrojKola = ZelTeretnicePravila.NormalizujBrojKola(txtKola.Text);
            if (s.BrojKola.Length == 0) { Poruka("Polje " + ZelTeretnicePravila.BrojKola + " je obavezno."); txtKola.Focus(); return null; }
            s.BrojKolaIspravan = ZelTrainListPravila.UicIspravan(s.BrojKola);
            s.Serija = txtSerija.Text; s.VRNP = txtVrnp.Text; s.Reon = txtReon.Text; s.RID = txtRid.Text; s.Dokument = txtDokument.Text; s.Primedba = txtPrimedba.Text;
            decimal? d;
            if (!Decimalni(txtOsovine, ZelTeretnicePravila.Osovine, out d)) return null;
            if (d.HasValue && (d.Value != decimal.Truncate(d.Value) || d.Value < 0 || d.Value > 255))
            { Poruka(ZelTeretnicePravila.Osovine + ": vrednost mora biti između 0 i 255."); txtOsovine.Focus(); return null; }
            s.BrojOsovina = d.HasValue ? (byte)d.Value : (byte?)null;
            if (!Decimalni(txtDuzina, ZelTeretnicePravila.DuzinaM, out d)) return null; s.DuzinaM = d;
            if (!Decimalni(txtTara, ZelTeretnicePravila.TaraT, out d)) return null; s.TaraT = d;
            if (!Decimalni(txtNeto, ZelTeretnicePravila.NetoT, out d)) return null; s.NetoT = d;
            if (!Decimalni(txtG, ZelTeretnicePravila.KocnaG, out d)) return null; s.KocnaG = d;
            if (!Decimalni(txtP, ZelTeretnicePravila.KocnaP, out d)) return null; s.KocnaP = d;
            if (!Decimalni(txtR, ZelTeretnicePravila.KocnaR, out d)) return null; s.KocnaR = d;
            if (!Decimalni(txtRR, ZelTeretnicePravila.KocnaRR, out d)) return null; s.KocnaRR = d;
            if (!Decimalni(txtRucna, ZelTeretnicePravila.RucnaKocnica, out d)) return null; s.RucnaKocnicaT = d;
            int? v;
            if (!Uzmi(cboOtpravna, ZelTeretnicePravila.Otpravna, out v)) return null; s.OtpravnaID = v;
            if (!Uzmi(cboUputna, ZelTeretnicePravila.Uputna, out v)) return null; s.UputnaID = v;
            if (!Uzmi(cboUvrstena, ZelTeretnicePravila.Uvrstena, out v)) return null; s.UvrstenaID = v;
            if (!Uzmi(cboOtkacena, ZelTeretnicePravila.Otkacena, out v)) return null; s.OtkacenaID = v;
            if (!Uzmi(cboUvozna, ZelTeretnicePravila.Uvozna, out v)) return null; s.UvoznaID = v;
            if (!Uzmi(cboIzvozna, ZelTeretnicePravila.Izvozna, out v)) return null; s.IzvoznaID = v;
            try { ZelTeretnicePravila.ProveriOpsege(s); }
            catch (ArgumentException ex) { Poruka(ex.Message); return null; }
            return s;
        }

        // Dodaj kola ili primeni izmenu izabranih; isti broj kola dva puta se odbija
        void PrimeniKola()
        {
            if (!menjam) return;
            var s = ProcitajKola();
            if (s == null) return;
            var postojeca = uredjujem != null && model.Stavke.Contains(uredjujem) ? uredjujem : null;
            if (model.Stavke.Any(x => x != postojeca && string.Equals(x.BrojKola, s.BrojKola, StringComparison.OrdinalIgnoreCase)))
            {
                Poruka("Kola " + s.BrojKolaText + " su već u teretnici.");
                return;
            }
            if (postojeca != null) model.Stavke[model.Stavke.IndexOf(postojeca)] = s;
            else { s.RB = model.Stavke.Count == 0 ? 1 : model.Stavke.Max(x => x.RB) + 1; model.Stavke.Add(s); }
            OcistiUnos();
            PrikaziKola();
            lblPoruka.Text = "";
            txtKola.Focus();
        }

        void UkloniKola()
        {
            var s = TekucaKola();
            if (!menjam || s == null) return;
            model.Stavke.Remove(s);
            OcistiUnos();
            PrikaziKola();
        }

        // Predlog iz poslednje teretnice istih kola, inače iz šifarnika serija; popunjava samo prazna polja
        void Predlog()
        {
            if (!menjam || txtKola.Text.Trim().Length == 0) return;
            ZelTeretnicaStavka p = null;
            if (!Radi(() => p = ZelTeretniceServis.Predlog(txtKola.Text))) return;
            if (p == null) { lblPoruka.Text = ZelTeretnicePravila.NemaPredloga; return; }
            Action<TextBox, string> popuni = (t, v) => { if (t.Text.Trim().Length == 0 && v != null) t.Text = v; };
            popuni(txtSerija, p.Serija);
            popuni(txtOsovine, p.BrojOsovina.HasValue ? p.BrojOsovina.Value.ToString(CultureInfo.InvariantCulture) : null);
            popuni(txtDuzina, p.DuzinaM.HasValue ? Dec(p.DuzinaM, "0.##") : null);
            popuni(txtTara, p.TaraT.HasValue ? Dec(p.TaraT, "0.###") : null);
            popuni(txtP, p.KocnaP.HasValue ? Dec(p.KocnaP, "0.###") : null);
            popuni(txtRucna, p.RucnaKocnicaT.HasValue ? Dec(p.RucnaKocnicaT, "0.###") : null);
        }

        // Vrednosti zaglavlja iz polja u kopiju modela (sa kolima iz tabele); null i poruka kad unos nije ispravan
        ZelTeretnica Procitaj()
        {
            var m = model.Kopija();
            int? v;
            m.BrojVoza = txtBrojVoza.Text; m.BrojLista = txtBrojLista.Text; m.Napomena = txtNapomena.Text;
            if (!Uzmi(cboPopisa, ZelTeretnicePravila.StanicaPopisa, out v)) return null; m.StanicaPopisaID = v;
            if (!Uzmi(cboOd, ZelTeretnicePravila.StanicaOd, out v)) return null; m.StanicaOdID = v;
            if (!Uzmi(cboDo, ZelTeretnicePravila.StanicaDo, out v)) return null; m.StanicaDoID = v;
            m.VremeOd = UzmiVreme(dtpOd); m.VremeDo = UzmiVreme(dtpDo);
            m.Prijemna = chkPrijemna.Checked; m.Predajna = chkPredajna.Checked; m.Prevozna = chkPrevozna.Checked; m.Carinska = chkCarinska.Checked;
            return m;
        }

        void Sacuvaj()
        {
            if (!menjam) return;
            // Kola upisana u polja, a nisu dodata, ne čuvaju se bez pitanja
            if (txtKola.Text.Trim().Length > 0 &&
                !Saobracaj.Servis.SERDijalog.Potvrdi(this, "Kola u polju za unos nisu dodata u teretnicu. Sačuvati bez njih?", "Sačuvaj")) return;
            var m = Procitaj();
            if (m == null) return;
            ZelTeretnica sacuvana = null;
            if (!Radi(() => sacuvana = ZelTeretniceServis.Sacuvaj(m))) return;
            PosleUpisa(sacuvana.Id, "Podaci su sačuvani.");
        }

        // Spisak se osvežava, a teretnica ostaje izabrana
        void PosleUpisa(int id, string poruka)
        {
            menjam = false;
            if (!Radi(() => UcitajSpisak(id))) return;
            lblPoruka.Text = poruka;
        }

        void Pomeri(int smer)
        {
            var s = TekucaKola();
            if (menjam || s == null || s.Id <= 0) return;
            int stavkaId = s.Id;
            ZelTeretnica t = null;
            if (!Radi(() => t = ZelTeretniceServis.Pomeri(model.Id, stavkaId, smer, model.RowVersion))) return;
            Prikazi(t);
            punim = true;
            try
            {
                foreach (DataGridViewRow r in dgvKola.Rows)
                {
                    int i = Convert.ToInt32(r.Cells["#"].Value);
                    if (model.Stavke[i].Id == stavkaId) { dgvKola.CurrentCell = r.Cells["RB"]; r.Selected = true; break; }
                }
            }
            finally { punim = false; }
            DugmadKola();
        }

        #endregion

        #region Obrada (prenos, kopiranje, zaključenje, brisanje, štampa)

        // Prenos iz TrainList-a: nova teretnica (zaglavlje iz pravca) ili dopuna FO teretnice istog TrainList-a (ili bez TrainList-a)
        void PrenosIzTrainList()
        {
            if (menjam) return;
            List<ZelTrainListZaTeretnicu> izbor = null;
            if (!Radi(() => izbor = ZelTeretniceServis.TrainListZaPrenos())) return;
            if (izbor.Count == 0) { Poruka("Nema TrainList-a sa stavkama. Prvo uvezite TrainList (Dokumenta → TrainList)."); return; }
            var cboTl = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cboTl.Items.AddRange(izbor.Cast<object>().ToArray());
            var cboCilj = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            const string nova = "Nova teretnica (zaglavlje iz pravca)";
            Action ciljevi = () =>
            {
                var tl = cboTl.SelectedItem as ZelTrainListZaTeretnicu;
                cboCilj.Items.Clear();
                cboCilj.Items.Add(new ZelIzbor("0", nova));
                if (tl != null)
                    foreach (var t in spisak.Where(h => ZelTeretnicePravila.Izmenljiva(h.Status) && (h.TrainListID == tl.TrainListID || !h.TrainListID.HasValue)))
                        cboCilj.Items.Add(new ZelIzbor(t.Id.ToString(CultureInfo.InvariantCulture), t.Id + " · " + t.Relacija + " · " + (t.BrojVoza ?? "")));
                cboCilj.SelectedIndex = 0;
            };
            cboTl.SelectedIndexChanged += (s, e) => ciljevi();
            var izabranTl = model.TrainListID.HasValue ? izbor.FirstOrDefault(x => x.TrainListID == model.TrainListID.Value) : null;
            cboTl.SelectedItem = izabranTl ?? izbor[0];
            if (!Dijalog("Prenos iz TrainList-a", "Prenesi", new[] { "TrainList *", "Teretnica" }, new Control[] { cboTl, cboCilj }, null)) return;
            var izabran = (ZelTrainListZaTeretnicu)cboTl.SelectedItem;
            int cilj = int.Parse(((ZelIzbor)cboCilj.SelectedItem).Vrednost, CultureInfo.InvariantCulture);
            Prenesi(izabran.TrainListID, cilj > 0 ? cilj : (int?)null);
        }

        // Prenos bez pitanja (dijalog ga postavlja PrenosIzTrainList)
        public void Prenesi(int trainListId, int? teretnicaId)
        {
            ZelTeretnicaPrenos p = null;
            if (!Radi(() => p = ZelTeretniceServis.IzTrainList(trainListId, teretnicaId))) return;
            PosleUpisa(p.Teretnica.Id, "");
            tabovi.SelectedTab = tabTeretnica;
            lblPoruka.Text = string.Format(Sr, "Teretnica {0}: preneto {1} kola iz TrainList-a.", p.Teretnica.Id, p.Dodato) + Preskoceno(p);
        }

        static string Preskoceno(ZelTeretnicaPrenos p)
        {
            return p.Preskoceno.Count > 0 ? " Preskočeno: " + string.Join("; ", p.Preskoceno) + "." : "";
        }

        void KopirajKola()
        {
            if (menjam) return;
            if (model.Id == 0) { Poruka(ZelTeretnicePravila.PrvoSacuvajte); return; }
            var ids = IzabranaKola().Select(s => s.Id).Where(x => x > 0).ToList();
            if (ids.Count == 0) { Poruka(ZelTeretnicePravila.NistaIzabrano); return; }
            var cboCilj = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (var t in spisak.Where(h => h.Id != model.Id && ZelTeretnicePravila.Izmenljiva(h.Status)))
                cboCilj.Items.Add(new ZelIzbor(t.Id.ToString(CultureInfo.InvariantCulture), t.Id + " · " + t.Relacija + " · " + (t.BrojVoza ?? "")));
            if (cboCilj.Items.Count == 0) { Poruka("Nema druge formirane (FO) teretnice u koju se kola mogu kopirati."); return; }
            cboCilj.SelectedIndex = 0;
            if (!Dijalog("Kopiraj izabrana kola · " + model.Id, "Kopiraj", new[] { "Teretnica *" }, new Control[] { cboCilj },
                "Kopirati " + ids.Count + " izabranih kola u teretnicu:")) return;
            Kopiraj(ids, int.Parse(((ZelIzbor)cboCilj.SelectedItem).Vrednost, CultureInfo.InvariantCulture));
        }

        // Kopiranje bez pitanja (dijalog ga postavlja KopirajKola)
        public void Kopiraj(IList<int> stavke, int ciljId)
        {
            ZelTeretnicaPrenos p = null;
            if (!Radi(() => p = ZelTeretniceServis.KopirajStavke(model.Id, stavke, ciljId))) return;
            PosleUpisa(model.Id, "");
            lblPoruka.Text = string.Format(Sr, "Kopirano {0} kola u teretnicu {1}.", p.Dodato, p.Teretnica.Id) + Preskoceno(p);
        }

        void Zakljuci()
        {
            if (menjam) return;
            if (model.Id == 0) { Poruka(ZelTeretnicePravila.PrvoSacuvajte); return; }
            if (!ZelTeretnicePravila.Izmenljiva(model.Status)) { Poruka(ZelTeretnicePravila.Zakljucana); return; }
            if (model.Stavke.Count == 0) { Poruka(ZelTeretnicePravila.Prazna); return; }
            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Zaključiti teretnicu? Posle zaključenja se ne menja.", "Zaključi teretnicu · " + model.Id)) return;
            ZakljuciBezPitanja();
        }

        public void ZakljuciBezPitanja()
        {
            int id = model.Id; byte[] verzija = model.RowVersion;
            if (!Radi(() => ZelTeretniceServis.Zakljuci(id, verzija))) return;
            PosleUpisa(id, "Teretnica " + id + " je zaključena.");
        }

        void Obrisi()
        {
            if (menjam) return;
            if (model.Id == 0) { Poruka(ZelTeretnicePravila.PrvoSacuvajte); return; }
            if (!ZelTeretnicePravila.Izmenljiva(model.Status)) { Poruka(ZelTeretnicePravila.Zakljucana); return; }
            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Obrisati teretnicu sa svim kolima?", "Obriši teretnicu · " + model.Id)) return;
            int id = model.Id; byte[] verzija = model.RowVersion;
            if (!Radi(() => ZelTeretniceServis.Obrisi(id, verzija))) return;
            model = new ZelTeretnica();
            Radi(() => UcitajSpisak(null));
            lblPoruka.Text = "Teretnica " + id + " je obrisana.";
        }

        void Stampaj()
        {
            if (menjam) return;
            if (model.Id == 0) { Poruka(ZelTeretnicePravila.PrvoSacuvajte); return; }
            int id = model.Id;
            Radi(() => ZelTeretnicaStampa.Otvori(this, id));
        }

        // Mali dijalog sa izborom (oznaka iznad polja); true kad je potvrđen
        bool Dijalog(string naslov, string potvrda, string[] oznake, Control[] polja, string pitanje)
        {
            using (var f = new Form
            {
                Text = naslov, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false,
                StartPosition = FormStartPosition.CenterParent, BackColor = SavaTheme.Surface, AutoScaleMode = AutoScaleMode.None, Font = new Font("Segoe UI", 9f)
            })
            {
                int y = 20;
                if (pitanje != null)
                {
                    var l = new Label { Text = pitanje, AutoSize = true, Location = new Point(24, y) };
                    f.Controls.Add(l); y += 30;
                }
                for (int i = 0; i < polja.Length; i++)
                {
                    var l = Oznaka(oznake[i]); l.Location = new Point(24, y);
                    polja[i].SetBounds(24, y + 20, 560, 28);
                    f.Controls.Add(l); f.Controls.Add(polja[i]);
                    y += 62;
                }
                var da = new Button { Text = potvrda, Height = 32, Tag = "primary", DialogResult = DialogResult.OK };
                var ne = new Button { Text = "Odustani", Height = 32, DialogResult = DialogResult.Cancel };
                f.Controls.Add(da); f.Controls.Add(ne);
                ThemeHelper.Apply(f);
                ThemeHelper.SirinaPoTekstu(da); ThemeHelper.SirinaPoTekstu(ne);
                ne.Location = new Point(24 + 560 - ne.Width, y + 8);
                da.Location = new Point(ne.Left - 8 - da.Width, y + 8);
                f.AcceptButton = da; f.CancelButton = ne;
                f.ClientSize = new Size(24 + 560 + 24, da.Bottom + 20);
                return f.ShowDialog(this) == DialogResult.OK;
            }
        }

        #endregion

        #region Pomoćno

        void Poruka(string tekst)
        {
            MessageBox.Show(this, tekst, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        bool Uzmi(ComboBox cb, string oznaka, out int? id)
        {
            id = IzabranID(cb);
            if (id == -1)
            {
                Poruka(oznaka + ": izaberite vrednost sa liste.");
                cb.Focus();
                id = null;
                return false;
            }
            return true;
        }

        bool Decimalni(TextBox t, string oznaka, out decimal? v)
        {
            v = null;
            string s = t.Text.Trim().Replace(" ", "");
            if (s == "") return true;
            decimal d;
            // „1.250,5“ (srpski zapis), „1250,5“ ili „1250.5“
            if (!(decimal.TryParse(s, NumberStyles.Number, Sr, out d) || decimal.TryParse(s.Replace('.', ','), NumberStyles.Number, Sr, out d)
                  || decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out d)))
            {
                Poruka(oznaka + ": unesite broj.");
                t.Focus();
                return false;
            }
            v = d;
            return true;
        }

        // Radnja sa kursorom čekanja; greška se prikazuje, a izmenjen ili obrisan zapis osvežava spisak. Vraća true ako je uspela.
        bool Radi(Action radnja)
        {
            lblPoruka.Text = "";
            var kursor = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                radnja();
                return true;
            }
            catch (DBConcurrencyException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                menjam = false;
                try { UcitajSpisak(model.Id > 0 ? model.Id : (int?)null); } catch { }
                return false;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ZelTeretniceServis.Poruka(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            finally
            {
                Cursor.Current = kursor;
            }
        }

        #endregion
    }

    // Štampa teretnice (Amtegra DocumentReportDialog, vrsta ZTR): Izvestaji\rptZelTeretnica.rdlc, ugrađeni resurs, A4 položeno.
    // Skupovi podataka: Zaglavlje (jedan red: firma, logo, naslov, zbirovi, napomena, upozorenje, referent), Polja (po tri para oznaka–vrednost u redu), Stavke.
    public static class ZelTeretnicaStampa
    {
        public const string Izvestaj = "Saobracaj.Izvestaji.rptZelTeretnica.rdlc";

        public static DataTable[] Tabele(ZelTeretnicaIzvestaj c, string firma, byte[] logo)
        {
            var z = new DataTable("Zaglavlje");
            z.Columns.Add("Firma"); z.Columns.Add("Logo", typeof(byte[]));
            foreach (var k in new[] { "Naslov", "Napomena", "Upozorenje", "Referent", "Zbirovi", "ZbirKola", "ZbirOsovine", "ZbirDuzina", "ZbirTara", "ZbirNeto", "ZbirBruto" })
                z.Columns.Add(k);
            Func<string, string> zbir = k => c.Zbirovi.Where(x => x.Key == k).Select(x => x.Value).FirstOrDefault() ?? "";
            z.Rows.Add(firma ?? "", logo, c.Naslov + (c.Id > 0 ? " #" + c.Id.ToString(CultureInfo.InvariantCulture) : ""), c.Napomena ?? "", string.Join(Environment.NewLine, c.Upozorenja),
                "Referent: " + (c.Referent ?? ""), string.Join(" · ", c.Zbirovi.Select(x => x.Key + ": " + x.Value)),
                zbir(ZelTeretnicePravila.BrojKola), zbir(ZelTeretnicePravila.Osovine), zbir(ZelTeretnicePravila.DuzinaM), zbir(ZelTeretnicePravila.TaraT),
                zbir(ZelTeretnicePravila.NetoT), zbir(ZelTeretnicePravila.BrutoT));

            var p = new DataTable("Polja");
            foreach (var k in new[] { "Oznaka1", "Vrednost1", "Oznaka2", "Vrednost2", "Oznaka3", "Vrednost3" }) p.Columns.Add(k);
            for (int i = 0; i < c.Polja.Count; i += 3)
            {
                var red = p.NewRow();
                for (int j = 0; j < 3 && i + j < c.Polja.Count; j++)
                {
                    red["Oznaka" + (j + 1)] = c.Polja[i + j].Key;
                    red["Vrednost" + (j + 1)] = c.Polja[i + j].Value;
                }
                p.Rows.Add(red);
            }

            var s = new DataTable("Stavke");
            foreach (var k in new[] { "RB", "BrojKola", "Serija", "Osovine", "Duzina", "Tara", "Neto", "Bruto", "KocnaG", "KocnaP", "Otpravna", "Uputna", "RID", "Primedba" })
                s.Columns.Add(k);
            foreach (var r in c.Redovi) s.Rows.Add(r.Cast<object>().ToArray());
            return new[] { z, p, s };
        }

        // Naziv firme na svim izveštajima modula Železnički transport (teretnica, nalog za prevoz). Kod Legeta prevoz radi OBL Logistic;
        // ostale firme imaju svoj naziv iz Config.cs.
        internal static string NazivFirme()
        {
            return Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget" ? "OBL LOGISTIC DOO SREMSKA MITROVICA"
                : Saobracaj.MainLeget.PrijemIOtpremaKamiona.PregledacIzvestaji.NazivFirme();
        }

        // Logo na istim izveštajima: kod Legeta logo OBL Logistic (Zeleznicki\Slike\OBLLogistic.png, ugrađeni resurs);
        // ostale firme nemaju logo u resursima. null = bez logotipa.
        internal static byte[] Logo()
        {
            if (Saobracaj.Sifarnici.frmLogovanje.Firma != "Leget")
                return null;
            try
            {
                using (var s = typeof(ZelTeretnicaStampa).Assembly.GetManifestResourceStream("Saobracaj.Zeleznicki.Slike.OBLLogistic.png"))
                {
                    if (s == null) return null;
                    using (var ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        return ms.ToArray();
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        // Izveštaj sa podacima teretnice (koristi ga prozor za pregled i štampu)
        public static void Postavi(LocalReport r, int teretnicaId)
        {
            var c = ZelTeretniceServis.Izvestaj(teretnicaId);
            var t = Tabele(c, NazivFirme(), Logo());
            r.ReportEmbeddedResource = Izvestaj;
            r.DataSources.Clear();
            foreach (var d in t) r.DataSources.Add(new ReportDataSource(d.TableName, d));
        }

        // Prozor sa izveštajem: pregled pa štampa ili PDF iz trake izveštaja
        public static void Otvori(IWin32Window vlasnik, int teretnicaId)
        {
            var f = new Form { Text = "Teretnica " + teretnicaId, Size = new Size(1200, 860), StartPosition = FormStartPosition.CenterParent, ShowIcon = false, BackColor = Color.White };
            var rv = new ReportViewer { Dock = DockStyle.Fill };
            f.Controls.Add(rv);
            f.Load += (s, e) =>
            {
                try
                {
                    rv.Reset();
                    rv.ProcessingMode = ProcessingMode.Local;
                    Postavi(rv.LocalReport, teretnicaId);
                    rv.SetDisplayMode(DisplayMode.PrintLayout);
                    rv.ZoomMode = ZoomMode.PageWidth;
                    rv.RefreshReport();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(f, ZelTeretniceServis.Poruka(ex), f.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            f.Show(vlasnik);
        }
    }
}
