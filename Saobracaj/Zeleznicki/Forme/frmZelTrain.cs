using Saobracaj.Theme;
using Saobracaj.Zeleznicki.Podaci;
using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Zeleznicki.Forme
{
    // Train (Amtegra ZelTrainHome, 101/102). Zaglavlje: partneri, tip, status, stanice 1/2/3, otpravna i uputna, ETD. Pravac 1 = stanica 1 -> 2 (ili 3),
    // pravac 2 = stanica 2 -> 3 (samo sa stanicom 2); roba i zbirovi po pravcu (ručno ili iz TrainList-a). Istorija izmena („polje: staro → novo“) je kartica forme.
    // Train sa zatvorenim statusom (Predato, Otkazano) vidi se samo uz „Svi (i zatvoreni)“. Dugme „TrainList pravca N“ uz sačuvan pravac otvara TrainList tog pravca.
    public class frmZelTrain : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");
        const int Kolona = 210, Razmak = 14, Levo = 16;

        // Polje na formi: oznaka iznad, kontrola, napomena ispod (opciono); Sirina = broj kolona koje zauzima
        class Celija
        {
            public Label Oznaka, Napomena; public Control Polje; public int Sirina = 1;
            public Celija(Label o, Control p, Label n = null, int sirina = 1) { Oznaka = o; Polje = p; Napomena = n; Sirina = sirina; }
        }

        // Toolbar i poruka
        Button btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnKopiraj, btnZalepi, btnNalog, btnObrisi, btnOsvezi;
        Label lblNaslov, lblPoruka;

        // Spisak
        CheckBox chkSvi;
        TextBox txtPretraga;
        DataGridView dgvSpisak;
        DataTable tabela;

        // Detalji
        TabControl tabovi;
        TabPage tabPodaci, tabIstorija;
        Panel pnlDetalji;
        Label lblIzabran, lblAudit, lblBezEtd;
        TextBox txtBroj, txtNapomena, txtOznaka;
        ComboBox cboSmer, cboStatus, cboTip, cboPlatilac, cboOrganizator, cboPreuzima, cboPredaje, cboOtpravna, cboStanica1, cboStanica2, cboStanica3, cboUputna;
        DateTimePicker dtpEtd;
        readonly List<Celija[]> redoviZaglavlja = new List<Celija[]>();
        DataGridView dgvIstorija;

        // Pravci (uvek dva reda u formi; pravac 2 se šalje samo uz stanicu 2)
        readonly Label[] lblPravac = new Label[2], lblPravacHint = new Label[2], lblRidHint = new Label[2];
        readonly ComboBox[] cboNhm = new ComboBox[2], cboSerija = new ComboBox[2];
        readonly TextBox[] txtBruto = new TextBox[2], txtNeto = new TextBox[2], txtTara = new TextBox[2], txtKola = new TextBox[2], txtDuzina = new TextBox[2],
            txtRid = new TextBox[2], txtOm = new TextBox[2], txtIzvor = new TextBox[2];
        readonly Button[] btnTrainList = new Button[2];
        readonly List<Celija[]>[] redoviPravca = { new List<Celija[]>(), new List<Celija[]>() };

        // Stanje
        List<ZelTrain> spisak = new List<ZelTrain>();
        ZelTrain model = new ZelTrain();
        ZelTrainPravac[] pravci = NoviPravci();
        ZelTrain kopija;   // Kopiraj / Zalepi
        readonly Dictionary<string, DataTable> sifarnici = new Dictionary<string, DataTable>();
        bool menjam, punim;

        public frmZelTrain()
        {
            Text = "Train";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1320, 800);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblIzabran.Font = SavaTheme.SubtitleFont;
            foreach (var l in lblPravac) { l.Font = SavaTheme.SubtitleFont; l.ForeColor = SavaTheme.Text; }
            foreach (var l in new[] { lblIzabran, lblPoruka }) l.ForeColor = SavaTheme.Text;
            foreach (var l in new[] { lblBezEtd, lblRidHint[0], lblRidHint[1] }) l.ForeColor = SavaTheme.Text;
            foreach (var t in txtBruto.Concat(txtNeto).Concat(txtTara).Concat(txtKola).Concat(txtDuzina)) t.TextAlign = HorizontalAlignment.Right;
            foreach (var b in btnTrainList) ThemeHelper.SirinaPoTekstu(b);
            int sirinaNaloga = btnNalog.Width;
            ThemeHelper.SirinaPoTekstu(btnNalog);   // posle teme, jer je font dugmeta veći
            lblNaslov.Left += btnNalog.Width - sirinaNaloga;
            // Tema ne menja izgled onemogućenog glavnog dugmeta: Sačuvaj van izmene je sivo, ne plavo
            btnSacuvaj.EnabledChanged += (s, e) =>
            {
                btnSacuvaj.BackColor = btnSacuvaj.Enabled ? SavaTheme.Primary : SavaTheme.Line;
                btnSacuvaj.ForeColor = btnSacuvaj.Enabled ? Color.White : SavaTheme.Label;
            };
            Load += (s, e) => { if (!Radi(() => { UcitajSifarnike(); UcitajSpisak(); })) Prikazi(null); };
        }

        static ZelTrainPravac[] NoviPravci() { return new[] { new ZelTrainPravac { Pravac = 1 }, new ZelTrainPravac { Pravac = 2 } }; }

        #region Izgled

        static DataGridView Tabela()
        {
            var t = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                AllowUserToResizeRows = false
            };
            t.RowTemplate.MinimumHeight = SavaTheme.GridRowHeight;   // i kad se visina reda računa po sadržaju
            return t;
        }

        static Label Oznaka(string tekst) { return new Label { Text = tekst, AutoSize = true }; }
        static Label Napomena(string tekst = "") { return new Label { Text = tekst, AutoSize = false, ForeColor = SavaTheme.Label, Font = new Font("Segoe UI", 8f), Height = 16 }; }

        static ComboBox Izbor()
        {
            return Saobracaj.Pomocni.ComboPretraga.Ukljuci(new ComboBox { DropDownStyle = ComboBoxStyle.DropDown });
        }

        static TextBox Broj() { return new TextBox { TextAlign = HorizontalAlignment.Right }; }

        void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnNovi = new Button { Text = "Novi", Height = 32 };
            btnIzmeni = new Button { Text = "Izmeni", Height = 32 };
            btnSacuvaj = new Button { Text = "Sačuvaj", Height = 32, Tag = "primary" };
            btnOtkazi = new Button { Text = "Otkaži", Height = 32 };
            btnKopiraj = new Button { Text = "Kopiraj", Height = 32 };
            btnZalepi = new Button { Text = "Zalepi", Height = 32 };
            btnNalog = new Button { Text = "Nalog za prevoz", Height = 32 };
            btnObrisi = new Button { Text = "Obriši", Height = 32, Tag = "danger" };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = "Train", AutoSize = true };
            var dugmad = new[] { btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnKopiraj, btnZalepi, btnNalog, btnObrisi, btnOsvezi };
            foreach (var b in dugmad) traka.Controls.Add(b);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            foreach (var b in dugmad) ThemeHelper.SirinaPoTekstu(b);
            ThemeHelper.PoredjajLevo(traka, dugmad);
            lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12);

            lblPoruka = new Label { Dock = DockStyle.Bottom, Height = 28, AutoSize = false, Padding = new Padding(20, 6, 20, 0), AutoEllipsis = true };

            var podela = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 6, FixedPanel = FixedPanel.Panel2 };
            // Levo: spisak
            var levo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 8, 8, 8) };
            var gore = new Panel { Dock = DockStyle.Top, Height = 40 };
            chkSvi = new CheckBox { Text = "Svi (i zatvoreni)", AutoSize = true, Location = new Point(0, 8) };
            var lblPretraga = Oznaka("Pretraga");
            txtPretraga = new TextBox { Width = 200 };
            gore.Controls.AddRange(new Control[] { chkSvi, lblPretraga, txtPretraga });
            gore.Layout += (s, e) =>
            {
                lblPretraga.Location = new Point(chkSvi.Right + 24, 11);
                txtPretraga.Location = new Point(lblPretraga.Right + 8, 6);
            };
            dgvSpisak = Tabela();
            levo.Controls.Add(dgvSpisak);
            levo.Controls.Add(gore);
            podela.Panel1.Controls.Add(levo);

            // Desno: kartice Train i Istorija izmena
            tabovi = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
            tabPodaci = new TabPage("Train") { BackColor = SavaTheme.Surface };
            tabIstorija = new TabPage("Istorija izmena") { BackColor = SavaTheme.Surface };
            tabovi.TabPages.Add(tabPodaci);
            tabovi.TabPages.Add(tabIstorija);
            NapraviDetalje();
            var okvirIstorije = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 8) };
            dgvIstorija = Tabela();
            okvirIstorije.Controls.Add(dgvIstorija);
            tabIstorija.Controls.Add(okvirIstorije);
            podela.Panel2.Controls.Add(tabovi);

            Controls.Add(podela);
            Controls.Add(lblPoruka);
            Controls.Add(traka);
            // Desni deo ima stalnu širinu (tri kolone polja), levi dobija ostatak
            Shown += (s, e) => { try { podela.SplitterDistance = Math.Max(320, podela.Width - (3 * Kolona + 2 * Razmak + 2 * Levo + 40)); } catch { } };
            Shown += (s, e) => BeginInvoke((Action)BezOznake);

            btnNovi.Click += (s, e) => Novi();
            btnIzmeni.Click += (s, e) => { if (model.Id > 0 && !menjam) { tabovi.SelectedTab = tabPodaci; Rezim(true); } };
            btnSacuvaj.Click += (s, e) => Sacuvaj();
            btnOtkazi.Click += (s, e) => Otkazi();
            btnKopiraj.Click += (s, e) => { if (model.Id > 0 && !menjam) { kopija = model.Kopija(); Rezim(false); lblPoruka.Text = "Train " + model.BrojText + " je kopiran; Zalepi pravi nov Train sa istim podacima."; } };
            btnZalepi.Click += (s, e) => Zalepi();
            btnNalog.Click += (s, e) => OtvoriNaloge();
            btnObrisi.Click += (s, e) => Obrisi();
            btnOsvezi.Click += (s, e) => { if (Radi(() => { UcitajSifarnike(); UcitajSpisak(); })) lblPoruka.Text = "Spisak je osvežen."; };
            chkSvi.CheckedChanged += (s, e) => { if (!menjam) Radi(UcitajSpisak); };
            txtPretraga.TextChanged += (s, e) => Filtriraj();
            dgvSpisak.SelectionChanged += (s, e) =>
            {
                int? id = IzabraniID(dgvSpisak);
                if (punim || menjam || !id.HasValue || id == model.Id) return;
                var red = spisak.FirstOrDefault(t => t.Id == id.Value);
                Radi(() => Prikazi(red));
            };
            tabovi.Selecting += (s, e) => { if (menjam && e.TabPage == tabIstorija) e.Cancel = true; };
        }

        void NapraviDetalje()
        {
            pnlDetalji = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            lblIzabran = new Label { AutoSize = false, Height = 24, AutoEllipsis = true };
            lblAudit = new Label { AutoSize = false, Height = 18, ForeColor = SavaTheme.Label, AutoEllipsis = true };
            pnlDetalji.Controls.AddRange(new Control[] { lblIzabran, lblAudit });

            txtBroj = new TextBox { ReadOnly = true };
            cboStatus = Izbor(); cboTip = Izbor(); cboPlatilac = Izbor(); cboOrganizator = Izbor(); cboPreuzima = Izbor(); cboPredaje = Izbor();
            cboOtpravna = Izbor(); cboStanica1 = Izbor(); cboStanica2 = Izbor(); cboStanica3 = Izbor(); cboUputna = Izbor();
            txtOznaka = new TextBox { MaxLength = 50 };
            cboSmer = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cboSmer.Items.AddRange(new object[] { new ZelIzbor("", ""), new ZelIzbor(ZelTrainPravila.Dolazni, "Dolazni"), new ZelIzbor(ZelTrainPravila.Odlazni, "Odlazni") });
            dtpEtd = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy. HH:mm", ShowCheckBox = true, Checked = false };
            txtNapomena = new TextBox { MaxLength = 1000, Multiline = true, Height = 48, ScrollBars = ScrollBars.Vertical };

            Zaglavlje(new Celija(Oznaka("Broj"), txtBroj), new Celija(Oznaka("Status *"), cboStatus), new Celija(Oznaka(ZelTrainPravila.TipPrevoza), cboTip));
            Zaglavlje(new Celija(Oznaka(ZelTrainPravila.Platilac), cboPlatilac), new Celija(Oznaka(ZelTrainPravila.Organizator), cboOrganizator), new Celija(Oznaka(ZelTrainPravila.Etd), dtpEtd));
            Zaglavlje(new Celija(Oznaka(ZelTrainPravila.PreuzimaOd), cboPreuzima), new Celija(Oznaka(ZelTrainPravila.PredajeOperateru), cboPredaje),
                new Celija(Oznaka(ZelTrainPravila.Otpravna), cboOtpravna));
            Zaglavlje(new Celija(Oznaka(ZelTrainPravila.Stanica1 + " *"), cboStanica1),
                new Celija(Oznaka(ZelTrainPravila.Stanica2), cboStanica2, Napomena("Istovar ili utovar između; sa njom Train ima dva pravca.")),
                new Celija(Oznaka(ZelTrainPravila.Stanica3 + " *"), cboStanica3));
            Zaglavlje(new Celija(Oznaka(ZelTrainPravila.Uputna), cboUputna), new Celija(Oznaka(ZelTrainPravila.InternaOznaka), txtOznaka), new Celija(Oznaka(ZelTrainPravila.Smer), cboSmer));
            Zaglavlje(new Celija(Oznaka(ZelTrainPravila.Napomena), txtNapomena, null, 3));
            lblBezEtd = new Label { AutoSize = false, BackColor = Color.FromArgb(255, 244, 229), Padding = new Padding(6, 4, 6, 4), Text = "ETD nije unet; Train se može sačuvati i bez njega." };
            pnlDetalji.Controls.Add(lblBezEtd);

            for (int i = 0; i < 2; i++)
            {
                int k = i;
                lblPravac[i] = new Label { AutoSize = false, Height = 24, AutoEllipsis = true };
                lblPravacHint[i] = new Label { AutoSize = false, Height = 18, ForeColor = SavaTheme.Label, Text = "Pravac 2 postoji samo kad je uneta stanica 2." };
                pnlDetalji.Controls.AddRange(new Control[] { lblPravac[i], lblPravacHint[i] });
                cboNhm[i] = Izbor(); cboSerija[i] = Izbor();
                txtBruto[i] = Broj(); txtNeto[i] = Broj(); txtTara[i] = Broj(); txtKola[i] = Broj(); txtDuzina[i] = Broj();
                txtRid[i] = new TextBox { MaxLength = 50 }; txtOm[i] = new TextBox { MaxLength = 50 }; txtIzvor[i] = new TextBox { ReadOnly = true };
                lblRidHint[i] = new Label { AutoSize = false, BackColor = Color.FromArgb(255, 244, 229), Padding = new Padding(4, 2, 4, 2), Font = new Font("Segoe UI", 8f),
                    Text = "NHM je u šifarniku označen kao RID roba; upišite RID broj (broj odobrenja). Ne preuzima se iz TrainList-a." };
                Pravac(i, new Celija(Oznaka(ZelTrainPravila.Nhm), cboNhm[i]), new Celija(Oznaka(ZelTrainPravila.BrutoT), txtBruto[i]), new Celija(Oznaka(ZelTrainPravila.NetoT), txtNeto[i]));
                Pravac(i, new Celija(Oznaka(ZelTrainPravila.TaraT), txtTara[i]), new Celija(Oznaka(ZelTrainPravila.BrojKola), txtKola[i]), new Celija(Oznaka(ZelTrainPravila.DuzinaM), txtDuzina[i]));
                Pravac(i, new Celija(Oznaka(ZelTrainPravila.SerijaKola), cboSerija[i]), new Celija(Oznaka(ZelTrainPravila.RidBroj), txtRid[i]), new Celija(Oznaka(ZelTrainPravila.OmBroj), txtOm[i]));
                Pravac(i, new Celija(Oznaka(ZelTrainPravila.IzvorZbirova), txtIzvor[i]));
                pnlDetalji.Controls.Add(lblRidHint[i]);
                btnTrainList[i] = new Button { Text = "TrainList pravca " + (i + 1), Height = 32 };
                btnTrainList[i].Click += (s, e) => OtvoriTrainList(k);
                pnlDetalji.Controls.Add(btnTrainList[i]);
            }
            tabPodaci.Controls.Add(pnlDetalji);
            pnlDetalji.Resize += (s, e) => Rasporedi();
            // Promena stanica menja pravce (naslov, pravac 2)
            foreach (var cb in new[] { cboStanica1, cboStanica2, cboStanica3 })
            {
                cb.SelectedIndexChanged += (s, e) => { if (!punim) Rasporedi(); };
                cb.TextChanged += (s, e) => { if (!punim) Rasporedi(); };
            }
            dtpEtd.ValueChanged += (s, e) => { if (!punim) Rasporedi(); };
        }

        void Zaglavlje(params Celija[] red)
        {
            foreach (var c in red) { pnlDetalji.Controls.Add(c.Oznaka); pnlDetalji.Controls.Add(c.Polje); if (c.Napomena != null) pnlDetalji.Controls.Add(c.Napomena); }
            redoviZaglavlja.Add(red);
        }

        void Pravac(int i, params Celija[] red)
        {
            foreach (var c in red) { pnlDetalji.Controls.Add(c.Oznaka); pnlDetalji.Controls.Add(c.Polje); if (c.Napomena != null) pnlDetalji.Controls.Add(c.Napomena); }
            redoviPravca[i].Add(red);
        }

        // Visina teksta koji se prelama u datoj širini
        static int Visina(Label l, int sirina)
        {
            if (string.IsNullOrEmpty(l.Text)) return 0;
            return TextRenderer.MeasureText(l.Text, l.Font, new Size(sirina - l.Padding.Horizontal, int.MaxValue), TextFormatFlags.WordBreak).Height + l.Padding.Vertical + 2;
        }

        int Red(Celija[] red, int y, bool vidljiv)
        {
            int visina = 0, kolona = 0;
            foreach (var c in red)
            {
                foreach (var k in new Control[] { c.Oznaka, c.Polje, c.Napomena }) if (k != null) k.Visible = vidljiv;
                if (!vidljiv) continue;
                int x = Levo + kolona * (Kolona + Razmak);
                int w = c.Sirina * Kolona + (c.Sirina - 1) * Razmak;
                c.Oznaka.Location = new Point(x, y);
                c.Polje.Location = new Point(x, y + 20); c.Polje.Width = w;
                int h = 20 + c.Polje.Height;
                if (c.Napomena != null)
                {
                    int hn = Math.Max(16, Visina(c.Napomena, w));
                    c.Napomena.SetBounds(x, y + 22 + c.Polje.Height, w, hn); h += hn + 2;
                }
                visina = Math.Max(visina, h);
                kolona += c.Sirina;
            }
            return vidljiv ? y + visina + 10 : y;
        }

        // Raspored detalja odozgo nadole (pravac 2 i upozorenja se pojavljuju i nestaju)
        void Rasporedi()
        {
            if (pnlDetalji == null) return;
            pnlDetalji.SuspendLayout();
            int sirina = 3 * Kolona + 2 * Razmak;
            int y = 8 + pnlDetalji.AutoScrollPosition.Y;
            lblIzabran.SetBounds(Levo, y, sirina, 24); y += 26;
            lblAudit.SetBounds(Levo, y, sirina, 18); y += 24;
            foreach (var red in redoviZaglavlja) y = Red(red, y, true);
            lblBezEtd.Visible = menjam && !dtpEtd.Checked;
            if (lblBezEtd.Visible) { int h = Visina(lblBezEtd, sirina); lblBezEtd.SetBounds(Levo, y, sirina, h); y += h + 10; }

            bool sacuvan = model.Id > 0 && !menjam;
            bool imaStanicu2 = IzabranID(cboStanica2) != null;
            for (int i = 0; i < 2; i++)
            {
                bool aktivan = i == 0 || imaStanicu2;
                y += 6;
                lblPravac[i].Text = "Pravac " + (i + 1) + ": " + RelacijaPravca(i + 1);
                lblPravac[i].SetBounds(Levo, y, sirina, 24); y += 28;
                lblPravacHint[i].Visible = !aktivan;
                if (!aktivan) { lblPravacHint[i].SetBounds(Levo, y, sirina, 18); y += 24; }
                foreach (var red in redoviPravca[i]) y = Red(red, y, aktivan);
                var p = pravci[i];
                lblRidHint[i].Visible = aktivan && p.NhmRid && string.IsNullOrWhiteSpace(txtRid[i].Text);
                if (lblRidHint[i].Visible) { int h = Visina(lblRidHint[i], sirina); lblRidHint[i].SetBounds(Levo, y, sirina, h); y += h + 8; }
                btnTrainList[i].Visible = aktivan && sacuvan && p.Id > 0;
                if (btnTrainList[i].Visible) { btnTrainList[i].Location = new Point(Levo, y); y += 42; }
            }
            pnlDetalji.ResumeLayout();
        }

        string NazivStanice(ComboBox cb)
        {
            var izbor = cb.SelectedItem as ZelIzbor;
            string t = izbor != null ? izbor.Tekst : cb.Text.Trim();
            return t.Length == 0 ? "—" : t;
        }

        string RelacijaPravca(int pravac)
        {
            return pravac == 1
                ? NazivStanice(cboStanica1) + " → " + NazivStanice(IzabranID(cboStanica2) != null ? cboStanica2 : cboStanica3)
                : NazivStanice(cboStanica2) + " → " + NazivStanice(cboStanica3);
        }

        // Kolone tabele: zaglavlje, širina (0 = popunjava ostatak), format broja (desno poravnat)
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

        void UcitajSifarnike()
        {
            foreach (var k in new[] { ZelTrainServis.SifStatusi, ZelTrainServis.SifTipoviPrevoza, ZelTrainServis.SifPartneri, ZelTrainServis.SifStanice, ZelTrainServis.SifNhm, ZelTrainServis.SifSerije })
                sifarnici[k] = ZelTrainServis.Izbor(k);
            Popuni(cboStatus, ZelTrainServis.SifStatusi);
            Popuni(cboTip, ZelTrainServis.SifTipoviPrevoza);
            foreach (var cb in new[] { cboPlatilac, cboOrganizator, cboPreuzima, cboPredaje }) Popuni(cb, ZelTrainServis.SifPartneri);
            foreach (var cb in new[] { cboOtpravna, cboStanica1, cboStanica2, cboStanica3, cboUputna }) Popuni(cb, ZelTrainServis.SifStanice);
            foreach (var cb in cboNhm) Popuni(cb, ZelTrainServis.SifNhm);
            foreach (var cb in cboSerija) Popuni(cb, ZelTrainServis.SifSerije);
        }

        // Spisak za izbor: samo aktivne stavke
        void Popuni(ComboBox cb, string sifarnik)
        {
            cb.Items.Clear();
            cb.Items.AddRange(sifarnici[sifarnik].Rows.Cast<DataRow>().Where(r => Convert.ToBoolean(r["Aktivan"]))
                .Select(r => (object)new ZelIzbor(Convert.ToString(r["ID"], CultureInfo.InvariantCulture), Convert.ToString(r["Naziv"]).Trim())).ToArray());
            cb.Tag = sifarnik;
        }

        void UcitajSpisak()
        {
            spisak = ZelTrainServis.Trainovi(chkSvi.Checked);
            punim = true;
            try
            {
                tabela = new DataTable();
                tabela.Columns.Add("ID", typeof(int)); tabela.Columns.Add("Broj"); tabela.Columns.Add("Interna oznaka"); tabela.Columns.Add("Smer"); tabela.Columns.Add("Relacija"); tabela.Columns.Add("ETD", typeof(DateTime));
                tabela.Columns.Add("Status"); tabela.Columns.Add("Platilac"); tabela.Columns.Add("Bruto (t)", typeof(decimal)); tabela.Columns.Add("Broj kola", typeof(int));
                foreach (var t in spisak)
                    tabela.Rows.Add(t.Id, t.BrojText, t.InternaOznaka, t.SmerText, t.Relacija, (object)t.ETD ?? DBNull.Value, t.Status, t.Platilac, (object)t.BrutoT ?? DBNull.Value, (object)t.BrojKola ?? DBNull.Value);
                dgvSpisak.DataSource = tabela.DefaultView;
                Kolone(dgvSpisak, "ID", 55, null, "Broj", 70, null, "Interna oznaka", 115, null, "Smer", 75, null, "Relacija", 0, null, "ETD", 125, "dd.MM.yyyy. HH:mm", "Status", 110, null, "Platilac", 140, null,
                    "Bruto (t)", 90, "N3", "Broj kola", 75, "N0");
                Filtriraj();
            }
            finally { punim = false; }
            // Ostaje izabran isti Train; inače prvi u spisku
            var tekuci = (model.Id > 0 ? spisak.FirstOrDefault(t => t.Id == model.Id) : null) ?? spisak.FirstOrDefault();
            IzaberiRed(tekuci == null ? (int?)null : tekuci.Id);
            Prikazi(tekuci);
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

        // Prikaz izabranog Train-a (ili prazno) sa istorijom
        void Prikazi(ZelTrain red)
        {
            pnlDetalji.AutoScrollPosition = Point.Empty;
            model = red == null ? new ZelTrain() : red.Kopija();
            pravci = new[] { 1, 2 }.Select(p => { var d = model.Pravci.FirstOrDefault(x => x.Pravac == p); return d != null ? d.Kopija() : new ZelTrainPravac { Pravac = (byte)p }; }).ToArray();
            menjam = false;
            PostaviPolja();
            PrikaziIstoriju();
            Rezim(false);
        }

        void PrikaziIstoriju()
        {
            var dt = new DataTable();
            dt.Columns.Add("ID", typeof(int)); dt.Columns.Add("Datum", typeof(DateTime)); dt.Columns.Add("Korisnik"); dt.Columns.Add("Akcija"); dt.Columns.Add("Opis");
            if (model.Id > 0)
                foreach (var l in ZelTrainServis.Istorija(model.Id)) dt.Rows.Add(l.Id, l.Vreme, l.Korisnik, l.AkcijaText, l.Opis);
            dgvIstorija.DataSource = dt;
            Kolone(dgvIstorija, "ID", 55, null, "Datum", 125, "dd.MM.yyyy. HH:mm", "Korisnik", 100, null, "Akcija", 85, null, "Opis", 0, null);
            dgvIstorija.Columns["Opis"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvIstorija.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            tabIstorija.Text = "Istorija izmena (" + dt.Rows.Count + ")";
        }

        void PostaviPolja()
        {
            punim = true;
            try
            {
                bool ima = model.Id > 0;
                lblIzabran.Text = ima ? "Train " + model.BrojText + " · " + model.Relacija : menjam ? "Nov Train" : "Izaberite Train iz spiska ili napravite nov";
                lblAudit.Text = !ima ? "" : (model.Status ?? "") + " · kreirao " + model.CreatedBy + ", " + model.CreatedAt.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture)
                    + (model.ModifiedAt.HasValue ? " · izmenio " + model.ModifiedBy + ", " + model.ModifiedAt.Value.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture) : "");
                txtBroj.Text = ima ? model.BrojText : "";
                PostaviIzbor(cboStatus, model.StatusID > 0 ? model.StatusID : (int?)null);
                PostaviIzbor(cboTip, model.TipPrevozaID);
                PostaviIzbor(cboPlatilac, model.PlatilacID);
                PostaviIzbor(cboOrganizator, model.OrganizatorID);
                PostaviIzbor(cboPreuzima, model.PreuzimaOdID);
                PostaviIzbor(cboPredaje, model.PredajeOperateruID);
                PostaviIzbor(cboOtpravna, model.OtpravnaID);
                PostaviIzbor(cboStanica1, model.Stanica1ID > 0 ? model.Stanica1ID : (int?)null);
                PostaviIzbor(cboStanica2, model.Stanica2ID);
                PostaviIzbor(cboStanica3, model.Stanica3ID > 0 ? model.Stanica3ID : (int?)null);
                PostaviIzbor(cboUputna, model.UputnaID);
                dtpEtd.Value = model.ETD ?? DateTime.Today;
                dtpEtd.Checked = model.ETD.HasValue;
                txtNapomena.Text = model.Napomena ?? "";
                txtOznaka.Text = model.InternaOznaka ?? "";
                cboSmer.SelectedIndex = model.Smer == ZelTrainPravila.Dolazni ? 1 : model.Smer == ZelTrainPravila.Odlazni ? 2 : 0;
                for (int i = 0; i < 2; i++)
                {
                    var p = pravci[i];
                    PostaviIzbor(cboNhm[i], p.NHMID);
                    PostaviIzbor(cboSerija[i], p.SerijaVagonaID);
                    txtBruto[i].Text = Tekst(p.BrutoT); txtNeto[i].Text = Tekst(p.NetoT); txtTara[i].Text = Tekst(p.TaraT);
                    txtKola[i].Text = p.BrojKola.HasValue ? p.BrojKola.Value.ToString(CultureInfo.InvariantCulture) : "";
                    txtDuzina[i].Text = Tekst(p.DuzinaM);
                    txtRid[i].Text = p.RIDBroj ?? ""; txtOm[i].Text = p.OMBroj ?? "";
                    txtIzvor[i].Text = p.IzvorText;
                }
            }
            finally { punim = false; }
        }

        // Polje sa izborom ne prikazuje izabran (plavi) tekst kad nije u fokusu ili je onemogućeno
        void BezOznake()
        {
            foreach (var cb in pnlDetalji.Controls.OfType<ComboBox>())
                if (cb.IsHandleCreated && !cb.Focused) cb.SelectionLength = 0;
        }

        static string Tekst(decimal? v) { return v.HasValue ? v.Value.ToString("#,##0.###", Sr) : ""; }

        void PostaviIzbor(ComboBox cb, int? id)
        {
            if (!id.HasValue) { cb.SelectedItem = null; cb.Text = ""; return; }
            string vr = id.Value.ToString(CultureInfo.InvariantCulture);
            var stavka = cb.Items.Cast<ZelIzbor>().FirstOrDefault(i => i.Vrednost == vr);
            // Neaktivna stavka nije na spisku za izbor, ali postojeća vrednost ostaje
            if (stavka == null)
            {
                string naziv = null;
                DataTable dt;
                if (cb.Tag is string s && sifarnici.TryGetValue(s, out dt))
                    naziv = dt.Rows.Cast<DataRow>().Where(r => Convert.ToString(r["ID"], CultureInfo.InvariantCulture) == vr).Select(r => Convert.ToString(r["Naziv"]).Trim()).FirstOrDefault();
                stavka = new ZelIzbor(vr, (naziv ?? "#" + vr) + " (neaktivna)");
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
            foreach (var c in new Control[] { cboStatus, cboTip, cboPlatilac, cboOrganizator, cboPreuzima, cboPredaje, cboOtpravna, cboStanica1, cboStanica2, cboStanica3, cboUputna, dtpEtd, txtNapomena, txtOznaka, cboSmer })
                c.Enabled = izmena;
            for (int i = 0; i < 2; i++)
                foreach (var c in new Control[] { cboNhm[i], cboSerija[i], txtBruto[i], txtNeto[i], txtTara[i], txtKola[i], txtDuzina[i], txtRid[i], txtOm[i] })
                    c.Enabled = izmena;
            btnNovi.Enabled = !izmena;
            btnIzmeni.Enabled = !izmena && model.Id > 0;
            btnSacuvaj.Enabled = izmena;
            btnOtkazi.Enabled = izmena;
            btnKopiraj.Enabled = !izmena && model.Id > 0;
            btnZalepi.Enabled = !izmena && kopija != null;
            btnNalog.Enabled = !izmena && model.Id > 0;
            btnObrisi.Enabled = !izmena && model.Id > 0;
            btnOsvezi.Enabled = !izmena;
            chkSvi.Enabled = txtPretraga.Enabled = dgvSpisak.Enabled = !izmena;
            if (!izmena) PostaviPolja(); else lblIzabran.Text = model.Id > 0 ? "Izmena Train-a " + model.BrojText : "Nov Train";
            Rasporedi();
            BezOznake();
        }

        #endregion

        #region Radnje

        void Novi()
        {
            if (menjam) return;
            pnlDetalji.AutoScrollPosition = Point.Empty;
            // Status prazan: servis postavlja prvi aktivan status po redosledu (Najava)
            model = new ZelTrain();
            pravci = NoviPravci();
            tabovi.SelectedTab = tabPodaci;
            punim = true;
            try { dgvSpisak.ClearSelection(); } finally { punim = false; }
            PostaviPolja();
            PrikaziIstoriju();
            Rezim(true);
            cboStatus.Focus();
        }

        // Kopija za sličan posao (iste stanice i partneri, nov ETD); pravci bez zbirova, bez istorije
        void Zalepi()
        {
            if (kopija == null || menjam) return;
            Novi();
            model = kopija.Kopija();
            model.Id = 0; model.RowVersion = null; model.IzvorniID = null; model.ETD = null; model.InternaOznaka = null; model.Pravci = new List<ZelTrainPravac>();
            model.CreatedBy = model.ModifiedBy = null; model.ModifiedAt = null;
            pravci = NoviPravci();
            PostaviPolja();
            Rezim(true);
        }

        void Otkazi()
        {
            int id = model.Id;
            Prikazi(id > 0 ? spisak.FirstOrDefault(t => t.Id == id) : spisak.FirstOrDefault(t => t.Id == IzabraniID(dgvSpisak)));
            if (id == 0) IzaberiRed(model.Id > 0 ? model.Id : (int?)null);
        }

        // Vrednosti iz polja u kopiju modela; null i poruka kad unos nije ispravan
        ZelTrain Procitaj()
        {
            var m = model.Kopija();
            int? v;
            if (!Uzmi(cboStatus, "Status", out v)) return null; m.StatusID = v ?? 0;
            if (!Uzmi(cboTip, ZelTrainPravila.TipPrevoza, out v)) return null; m.TipPrevozaID = v;
            if (!Uzmi(cboPlatilac, ZelTrainPravila.Platilac, out v)) return null; m.PlatilacID = v;
            if (!Uzmi(cboOrganizator, ZelTrainPravila.Organizator, out v)) return null; m.OrganizatorID = v;
            if (!Uzmi(cboPreuzima, ZelTrainPravila.PreuzimaOd, out v)) return null; m.PreuzimaOdID = v;
            if (!Uzmi(cboPredaje, ZelTrainPravila.PredajeOperateru, out v)) return null; m.PredajeOperateruID = v;
            if (!Uzmi(cboOtpravna, ZelTrainPravila.Otpravna, out v)) return null; m.OtpravnaID = v;
            if (!Uzmi(cboStanica1, ZelTrainPravila.Stanica1, out v)) return null; m.Stanica1ID = v ?? 0;
            if (!Uzmi(cboStanica2, ZelTrainPravila.Stanica2, out v)) return null; m.Stanica2ID = v;
            if (!Uzmi(cboStanica3, ZelTrainPravila.Stanica3, out v)) return null; m.Stanica3ID = v ?? 0;
            if (!Uzmi(cboUputna, ZelTrainPravila.Uputna, out v)) return null; m.UputnaID = v;
            m.ETD = dtpEtd.Checked ? new DateTime(dtpEtd.Value.Year, dtpEtd.Value.Month, dtpEtd.Value.Day, dtpEtd.Value.Hour, dtpEtd.Value.Minute, 0) : (DateTime?)null;
            m.Napomena = txtNapomena.Text;
            m.InternaOznaka = txtOznaka.Text;
            m.Smer = ((ZelIzbor)cboSmer.SelectedItem).Vrednost;
            var lista = new List<ZelTrainPravac>();
            for (int i = 0; i < 2; i++)
            {
                if (i == 1 && !m.Stanica2ID.HasValue) continue;
                var p = pravci[i].Kopija();
                string pre = "Pravac " + (i + 1) + ", ";
                decimal? d;
                if (!Uzmi(cboNhm[i], pre + ZelTrainPravila.Nhm, out v)) return null; p.NHMID = v;
                if (!Uzmi(cboSerija[i], pre + ZelTrainPravila.SerijaKola, out v)) return null; p.SerijaVagonaID = v;
                if (!Decimalni(txtBruto[i], pre + ZelTrainPravila.BrutoT, out d)) return null; p.BrutoT = d;
                if (!Decimalni(txtNeto[i], pre + ZelTrainPravila.NetoT, out d)) return null; p.NetoT = d;
                if (!Decimalni(txtTara[i], pre + ZelTrainPravila.TaraT, out d)) return null; p.TaraT = d;
                if (!Decimalni(txtDuzina[i], pre + ZelTrainPravila.DuzinaM, out d)) return null; p.DuzinaM = d;
                if (!Decimalni(txtKola[i], pre + ZelTrainPravila.BrojKola, out d)) return null;
                if (d.HasValue && d.Value != decimal.Truncate(d.Value)) { Poruka(pre + ZelTrainPravila.BrojKola + ": unesite ceo broj."); txtKola[i].Focus(); return null; }
                p.BrojKola = d.HasValue ? (int)Math.Min(d.Value, int.MaxValue) : (int?)null;
                p.RIDBroj = txtRid[i].Text; p.OMBroj = txtOm[i].Text;
                lista.Add(p);
            }
            m.Pravci = lista;
            return m;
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

        void Sacuvaj()
        {
            if (!menjam) return;
            var m = Procitaj();
            if (m == null) return;
            ZelTrain sacuvan = null;
            if (!Radi(() => sacuvan = ZelTrainServis.Sacuvaj(m))) return;
            PosleUpisa(sacuvan.Id, "Podaci su sačuvani.");
        }

        // Spisak se osvežava, a Train ostaje izabran (i kad ima zatvoren status)
        void PosleUpisa(int id, string poruka)
        {
            menjam = false;
            model = new ZelTrain { Id = id };
            if (!Radi(UcitajSpisak)) return;
            if (model.Id != id) Radi(() => Prikazi(ZelTrainServis.Train(id)));
            lblPoruka.Text = poruka;
        }

        void Obrisi()
        {
            if (menjam || model.Id <= 0) return;
            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Obrisati Train " + model.BrojText + " sa pravcima? Istorija ostaje.", "Obriši Train")) return;
            int id = model.Id; byte[] verzija = model.RowVersion;
            if (!Radi(() => ZelTrainServis.Obrisi(id, verzija))) return;
            model = new ZelTrain();
            Radi(UcitajSpisak);
            lblPoruka.Text = "Train je obrisan.";
        }

        // Nalozi za prevoz ovog Train-a; kad ih nema, forma odmah počinje nov nalog sa podacima Train-a
        void OtvoriNaloge()
        {
            if (menjam || model.Id <= 0) return;
            using (var f = new frmZelNalozi(model.Id) { StartPosition = FormStartPosition.CenterParent })
                f.ShowDialog(this);
        }

        // TrainList pravca; posle uvoza, prenosa ili brisanja pravac se ponovo čita
        void OtvoriTrainList(int i)
        {
            if (menjam || pravci[i].Id <= 0) return;
            int id = model.Id;
            using (var f = new frmZelTrainList(pravci[i].Id))
            {
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowDialog(this);
                if (!f.Promenjeno) return;
            }
            PosleUpisa(id, "");
        }

        #endregion

        #region Pomoćno

        void Poruka(string tekst)
        {
            MessageBox.Show(this, tekst, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                try { UcitajSpisak(); } catch { }
                return false;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ZelTrainServis.Poruka(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            finally
            {
                Cursor.Current = kursor;
            }
        }

        #endregion
    }
}
