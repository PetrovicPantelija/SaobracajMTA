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
    // Trase (Amtegra ZelTraseHome, 099). Kartica Trase: verzije reda vožnje i trase izabrane verzije ili ad hoc trase; izabrana trasa se
    // ispravlja (stanice, vremena), računa joj se ruta, ad hoc se odobrava ili odbija. Kartica Uvoz reda vožnje: .xlsx -> proba bez upisa -> potvrda
    // (godina i period se predlažu iz naslova fajla).
    public class frmZelTrase : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");
        const int Kolona = 230, Razmak = 16, Levo = 12;

        // Toolbar i poruka
        Button btnNova, btnIzmeni, btnSacuvaj, btnOtkazi, btnOsvezi;
        Label lblNaslov, lblPoruka;
        TabControl tabovi;
        TabPage tabTrase, tabUvoz;

        // Kartica Trase
        Button btnRedVoznje, btnAdHoc;
        TextBox txtPretraga;
        Panel pnlVerzije;
        Label lblVerzije, lblTrase;
        DataGridView dgvVerzije, dgvTrase, dgvStanice;
        Panel pnlDetalji;
        Label lblIzabrana, lblAudit, lblGreska, lblHint, lblRuta;
        TextBox txtBrojVoza, txtDani, txtPolazak, txtDolazak, txtMasa, txtDuzina, txtNapomena;
        ComboBox cboPocetna, cboKrajnja;
        Label lblPocetnaNaziv, lblKrajnjaNaziv;
        DateTimePicker dtpAdHocOd, dtpAdHocDo;
        Button btnRuta, btnOdobri, btnOdbij;
        readonly List<Control[]> redoviPolja = new List<Control[]>();   // [oznaka, polje, (napomena)] po redu, za raspored
        Control[] redAdHoc;

        // Kartica Uvoz
        Panel pnlUvozGore;
        Label lblUvozNaslov, lblUvozHint, lblSazetak;
        Button btnIzaberi, btnProveri, btnPotvrdi, btnOdustani;
        Label lblGodina, lblVaziOd, lblVaziDo, lblUvozNapomena;
        TextBox txtGodina, txtUvozNapomena;
        DateTimePicker dtpVaziOd, dtpVaziDo;
        DataGridView dgvPregled;
        Panel pnlUkinute;
        Label lblUkinute;
        ListBox lstUkinute;

        // Stanje
        List<ZelTraseVerzija> verzije = new List<ZelTraseVerzija>();
        List<ZelTrasa> trase = new List<ZelTrasa>();
        DataTable tabelaTrasa;
        List<ZelIzbor> stanice = new List<ZelIzbor>();
        ZelTrasa model = new ZelTrasa();
        int? izabranaVerzija;
        bool prikazAdHoc, menjam, punim;
        byte[] sadrzaj;
        string nazivFajla = "";
        ZelTrasePregled pregled;

        public frmZelTrase()
        {
            Text = "Trase";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1280, 760);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            foreach (var l in new[] { lblVerzije, lblTrase, lblIzabrana, lblUvozNaslov }) l.Font = SavaTheme.SubtitleFont;
            // Tekst poruka, greške i rute je taman (tema oznake boji u sivo)
            foreach (var l in new[] { lblVerzije, lblTrase, lblIzabrana, lblUvozNaslov, lblGreska, lblRuta, lblSazetak, lblPoruka, lblUkinute }) l.ForeColor = SavaTheme.Text;
            foreach (var b in new[] { btnRedVoznje, btnAdHoc, btnRuta, btnOdobri, btnOdbij, btnIzaberi, btnProveri, btnPotvrdi, btnOdustani })
                ThemeHelper.SirinaPoTekstu(b);
            // Tema ne menja izgled onemogućenog glavnog dugmeta: Sačuvaj van izmene je sivo, ne plavo
            btnSacuvaj.EnabledChanged += (s, e) =>
            {
                btnSacuvaj.BackColor = btnSacuvaj.Enabled ? SavaTheme.Primary : SavaTheme.Line;
                btnSacuvaj.ForeColor = btnSacuvaj.Enabled ? Color.White : SavaTheme.Label;
            };
            Load += (s, e) =>
            {
                if (!Radi(() => { UcitajStanice(); UcitajVerzije(); })) Prikazi(null);
                PrikaziUvoz();
            };
        }

        #region Izgled

        private static DataGridView Tabela()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                AllowUserToResizeRows = false
            };
        }

        private static Label Oznaka(string tekst) { return new Label { Text = tekst, AutoSize = true }; }

        private static Label Napomena(Font f = null)
        {
            return new Label { AutoSize = false, ForeColor = SavaTheme.Label, Font = f ?? new Font("Segoe UI", 8f), Height = 16 };
        }

        private void NapraviKontrole()
        {
            // Toolbar: radnje nad trasom (ispravka, nova ad hoc)
            var traka = new Panel { Dock = DockStyle.Top };
            btnNova = new Button { Text = "Nova ad hoc", Height = 32 };
            btnIzmeni = new Button { Text = "Izmeni", Height = 32 };
            btnSacuvaj = new Button { Text = "Sačuvaj", Height = 32, Tag = "primary" };
            btnOtkazi = new Button { Text = "Otkaži", Height = 32 };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = "Trase", AutoSize = true };
            var dugmad = new[] { btnNova, btnIzmeni, btnSacuvaj, btnOtkazi, btnOsvezi };
            foreach (var b in dugmad) traka.Controls.Add(b);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            foreach (var b in dugmad) ThemeHelper.SirinaPoTekstu(b);
            ThemeHelper.PoredjajLevo(traka, dugmad);
            lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12);

            lblPoruka = new Label { Dock = DockStyle.Bottom, Height = 28, AutoSize = false, Padding = new Padding(20, 6, 20, 0), AutoEllipsis = true };

            tabovi = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
            tabTrase = new TabPage("Trase") { BackColor = SavaTheme.Surface };
            tabUvoz = new TabPage("Uvoz reda vožnje") { BackColor = SavaTheme.Surface };
            tabovi.TabPages.Add(tabTrase);
            tabovi.TabPages.Add(tabUvoz);
            NapraviTrase();
            NapraviUvoz();

            Controls.Add(tabovi);
            Controls.Add(lblPoruka);
            Controls.Add(traka);

            btnNova.Click += (s, e) => NovaAdHoc();
            btnIzmeni.Click += (s, e) => { if (model.Id > 0 && !menjam) { tabovi.SelectedTab = tabTrase; Rezim(true); } };
            btnSacuvaj.Click += (s, e) => Sacuvaj();
            btnOtkazi.Click += (s, e) => Otkazi();
            btnOsvezi.Click += (s, e) => Radi(() => { UcitajStanice(); UcitajVerzije(); });
            tabovi.Selecting += (s, e) => { if (menjam) e.Cancel = true; };
        }

        private void NapraviTrase()
        {
            var podela = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 6, FixedPanel = FixedPanel.Panel2 };

            // Levo: izbor prikaza, verzije, trase
            var levo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 8, 8, 8) };
            var gore = new Panel { Dock = DockStyle.Top, Height = 44 };
            btnRedVoznje = new Button { Text = "Red vožnje", Height = 32, Location = new Point(0, 4) };
            btnAdHoc = new Button { Text = "Ad hoc", Height = 32 };
            var lblPretraga = Oznaka("Pretraga");
            txtPretraga = new TextBox { Width = 220 };
            gore.Controls.AddRange(new Control[] { btnRedVoznje, btnAdHoc, lblPretraga, txtPretraga });
            gore.Layout += (s, e) =>
            {
                btnAdHoc.Location = new Point(btnRedVoznje.Right + 8, 4);
                lblPretraga.Location = new Point(btnAdHoc.Right + 24, 12);
                txtPretraga.Location = new Point(lblPretraga.Right + 8, 7);
            };

            pnlVerzije = new Panel { Dock = DockStyle.Top, Height = 176, Padding = new Padding(0, 0, 0, 8) };
            lblVerzije = new Label { Text = "Verzije reda vožnje", Dock = DockStyle.Top, Height = 26, AutoSize = false };
            dgvVerzije = Tabela();
            pnlVerzije.Controls.Add(dgvVerzije);
            pnlVerzije.Controls.Add(lblVerzije);

            lblTrase = new Label { Text = "Trase", Dock = DockStyle.Top, Height = 26, AutoSize = false };
            dgvTrase = Tabela();
            levo.Controls.Add(dgvTrase);
            levo.Controls.Add(lblTrase);
            levo.Controls.Add(pnlVerzije);
            levo.Controls.Add(gore);
            podela.Panel1.Controls.Add(levo);

            // Desno: izabrana trasa
            pnlDetalji = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            lblIzabrana = new Label { AutoSize = false, Height = 24, AutoEllipsis = true };
            lblAudit = new Label { AutoSize = false, Height = 18, ForeColor = SavaTheme.Label, AutoEllipsis = true };
            lblGreska = new Label { AutoSize = false, BackColor = Color.FromArgb(255, 244, 229), ForeColor = SavaTheme.Text, Padding = new Padding(6, 4, 6, 4) };
            pnlDetalji.Controls.AddRange(new Control[] { lblIzabrana, lblAudit, lblGreska });

            txtBrojVoza = new TextBox { MaxLength = 20 };
            txtDani = new TextBox { MaxLength = 50 };
            cboPocetna = Stanica(); cboKrajnja = Stanica();
            lblPocetnaNaziv = Napomena(); lblKrajnjaNaziv = Napomena();
            txtPolazak = new TextBox { MaxLength = 5 };
            txtDolazak = new TextBox { MaxLength = 5 };
            txtMasa = new TextBox { TextAlign = HorizontalAlignment.Right };
            txtDuzina = new TextBox { TextAlign = HorizontalAlignment.Right };
            dtpAdHocOd = Datum(); dtpAdHocDo = Datum();
            txtNapomena = new TextBox { MaxLength = 1000, Multiline = true, Height = 52, ScrollBars = ScrollBars.Vertical };

            DodajRed(Oznaka("Broj voza"), txtBrojVoza, null, Oznaka("Saobraća dana"), txtDani, null);
            DodajRed(Oznaka("Početna stanica *"), cboPocetna, lblPocetnaNaziv, Oznaka("Krajnja stanica *"), cboKrajnja, lblKrajnjaNaziv);
            DodajRed(Oznaka("Polazak (hh:mm)"), txtPolazak, null, Oznaka("Dolazak (hh:mm)"), txtDolazak, null);
            DodajRed(Oznaka("Najveća masa (t)"), txtMasa, null, Oznaka("Najveća dužina (m)"), txtDuzina, null);
            redAdHoc = DodajRed(Oznaka("Važi od"), dtpAdHocOd, null, Oznaka("Važi do"), dtpAdHocDo, null);
            DodajRed(Oznaka("Napomena"), txtNapomena, null, null, null, null);

            btnRuta = new Button { Text = "Izračunaj rutu", Height = 32 };
            btnOdobri = new Button { Text = "Odobri", Height = 32 };
            btnOdbij = new Button { Text = "Odbij", Height = 32 };
            lblHint = new Label { AutoSize = false, ForeColor = SavaTheme.Label,
                Text = "Za odobrenje unesite pravi broj voza, oba vremena i period važenja; za odbijanje unesite razlog u napomenu (pa Izmeni i Sačuvaj, ili direktno Odobri ili Odbij)." };
            lblRuta = new Label { AutoSize = false, ForeColor = SavaTheme.Text };
            dgvStanice = Tabela();
            dgvStanice.Dock = DockStyle.None;
            pnlDetalji.Controls.AddRange(new Control[] { btnRuta, btnOdobri, btnOdbij, lblHint, lblRuta, dgvStanice });
            podela.Panel2.Controls.Add(pnlDetalji);
            pnlDetalji.Resize += (s, e) => Rasporedi();

            tabTrase.Controls.Add(podela);
            // Desni deo ima stalnu širinu (dve kolone polja), levi dobija ostatak
            Shown += (s, e) => { try { podela.SplitterDistance = Math.Max(300, podela.Width - (2 * Kolona + Razmak + Levo + 40)); } catch { } };

            btnRedVoznje.Click += (s, e) => Promeni(false);
            btnAdHoc.Click += (s, e) => Promeni(true);
            txtPretraga.TextChanged += (s, e) => Filtriraj();
            dgvVerzije.SelectionChanged += (s, e) =>
            {
                int? id = IzabraniID(dgvVerzije);
                if (punim || menjam || !id.HasValue || id == izabranaVerzija) return;
                izabranaVerzija = id;
                Radi(UcitajTrase);
            };
            dgvTrase.SelectionChanged += (s, e) =>
            {
                int? id = IzabraniID(dgvTrase);
                if (punim || menjam || !id.HasValue || id == model.Id) return;
                Prikazi(trase.FirstOrDefault(t => t.Id == id.Value));
            };
            btnRuta.Click += (s, e) => Ruta();
            btnOdobri.Click += (s, e) => AdHoc(ZelTrasePravila.Odobrena);
            btnOdbij.Click += (s, e) => AdHoc(ZelTrasePravila.Odbijena);
        }

        private static ComboBox Stanica()
        {
            return new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
        }

        private static DateTimePicker Datum()
        {
            return new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy.", ShowCheckBox = true, Checked = false };
        }

        private Control[] DodajRed(Label o1, Control p1, Label n1, Label o2, Control p2, Label n2)
        {
            var red = new Control[] { o1, p1, n1, o2, p2, n2 };
            foreach (var c in red) if (c != null) pnlDetalji.Controls.Add(c);
            redoviPolja.Add(red);
            return red;
        }

        private void NapraviUvoz()
        {
            var okvir = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 8, 20, 8) };
            pnlUvozGore = new Panel { Dock = DockStyle.Top, Height = 200 };
            lblUvozNaslov = new Label { Text = "Uvoz reda vožnje", AutoSize = false, Height = 24, Location = new Point(0, 4), Width = 400 };
            btnIzaberi = new Button { Text = "Izaberi red vožnje (.xlsx)", Height = 32 };
            btnProveri = new Button { Text = "Ponovo proveri", Height = 32 };
            btnPotvrdi = new Button { Text = "Potvrdi uvoz", Height = 32 };
            btnOdustani = new Button { Text = "Odustani", Height = 32 };
            lblUvozHint = new Label
            {
                AutoSize = false, ForeColor = SavaTheme.Label,
                Text = "Izbor datoteke pokreće proveru bez upisa (list Sheet1, podaci od 7. reda: Od, Do, Broj voza, Polazak, Dolazak, Saobraća dana, Težina, Lokomotive, "
                     + "Dužina, Procenat, Cena, Napomena). Trase sa greškom se upisuju i ispravljaju posle potvrde."
            };
            lblGodina = Oznaka("Godina reda vožnje *");
            txtGodina = new TextBox { Width = 140, MaxLength = 4, TextAlign = HorizontalAlignment.Right };
            lblVaziOd = Oznaka("Važi od *");
            dtpVaziOd = Datum(); dtpVaziOd.Width = 150;
            lblVaziDo = Oznaka("Važi do *");
            dtpVaziDo = Datum(); dtpVaziDo.Width = 150;
            lblUvozNapomena = Oznaka("Napomena uvoza");
            txtUvozNapomena = new TextBox { Width = 420, MaxLength = 500 };
            lblSazetak = new Label { AutoSize = false, ForeColor = SavaTheme.Text };
            pnlUvozGore.Controls.AddRange(new Control[] { lblUvozNaslov, btnIzaberi, btnProveri, btnPotvrdi, btnOdustani, lblUvozHint,
                lblGodina, txtGodina, lblVaziOd, dtpVaziOd, lblVaziDo, dtpVaziDo, lblUvozNapomena, txtUvozNapomena, lblSazetak });
            pnlUvozGore.Resize += (s, e) => RasporediUvoz();

            dgvPregled = Tabela();
            pnlUkinute = new Panel { Dock = DockStyle.Bottom, Height = 130, Padding = new Padding(0, 8, 0, 0) };
            lblUkinute = new Label { Dock = DockStyle.Top, Height = 22, AutoSize = false };
            lstUkinute = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
            pnlUkinute.Controls.Add(lstUkinute);
            pnlUkinute.Controls.Add(lblUkinute);

            okvir.Controls.Add(dgvPregled);
            okvir.Controls.Add(pnlUkinute);
            okvir.Controls.Add(pnlUvozGore);
            tabUvoz.Controls.Add(okvir);

            btnIzaberi.Click += (s, e) => IzaberiFajl();
            btnProveri.Click += (s, e) => Radi(Proveri);
            btnPotvrdi.Click += (s, e) => PotvrdiUvoz();
            btnOdustani.Click += (s, e) => { Odbaci(); PrikaziUvoz(); };
        }

        // Visina teksta koji se prelama u datoj širini
        private static int Visina(Label l, int sirina)
        {
            if (string.IsNullOrEmpty(l.Text)) return 0;
            return TextRenderer.MeasureText(l.Text, l.Font, new Size(sirina - l.Padding.Horizontal, int.MaxValue), TextFormatFlags.WordBreak).Height + l.Padding.Vertical + 2;
        }

        // Raspored desnog dela odozgo nadole (polja se pomeraju kad se deo sakrije: greška, ad hoc period, ruta)
        private void Rasporedi()
        {
            if (pnlDetalji == null) return;
            pnlDetalji.SuspendLayout();
            int sirina = 2 * Kolona + Razmak;
            int x2 = Levo + Kolona + Razmak;
            int y = 8 + pnlDetalji.AutoScrollPosition.Y;
            lblIzabrana.SetBounds(Levo, y, sirina, 24); y += 26;
            lblAudit.SetBounds(Levo, y, sirina, 18); y += 24;
            lblGreska.Visible = !string.IsNullOrEmpty(lblGreska.Text);
            if (lblGreska.Visible) { int h = Visina(lblGreska, sirina); lblGreska.SetBounds(Levo, y, sirina, h); y += h + 10; }
            foreach (var red in redoviPolja)
            {
                bool vidljiv = red != redAdHoc || model.AdHoc;
                foreach (var c in red) if (c != null) c.Visible = vidljiv;
                if (!vidljiv) continue;
                bool siroko = red[3] == null;
                int w = siroko ? sirina : Kolona;
                int visina = 0;
                for (int k = 0; k < 2; k++)
                {
                    var o = red[k * 3]; var p = red[k * 3 + 1]; var n = red[k * 3 + 2];
                    if (o == null) continue;
                    int x = k == 0 ? Levo : x2;
                    o.Location = new Point(x, y);
                    p.Location = new Point(x, y + 20); p.Width = w;
                    int h = 20 + p.Height;
                    if (n != null) { n.SetBounds(x, y + 22 + p.Height, w, 16); h += 18; }
                    visina = Math.Max(visina, h);
                }
                y += visina + 12;
            }
            bool sacuvana = model.Id > 0 && !menjam;
            bool zahtev = sacuvana && model.AdHoc && model.AdHocStatus == ZelTrasePravila.Zahtev;
            btnRuta.Visible = sacuvana;
            btnOdobri.Visible = btnOdbij.Visible = lblHint.Visible = zahtev;
            if (sacuvana)
            {
                btnRuta.Location = new Point(Levo, y);
                btnOdobri.Location = new Point(btnRuta.Right + 8, y);
                btnOdbij.Location = new Point(btnOdobri.Right + 8, y);
                y += 40;
            }
            if (zahtev) { int h = Visina(lblHint, sirina); lblHint.SetBounds(Levo, y, sirina, h); y += h + 6; }
            bool ruta = sacuvana && model.RutaIzracunata.HasValue;
            lblRuta.Visible = dgvStanice.Visible = ruta;
            if (ruta)
            {
                int h = Visina(lblRuta, sirina);
                lblRuta.SetBounds(Levo, y, sirina, h); y += h + 6;
                int ostalo = pnlDetalji.ClientSize.Height - y - 12;
                dgvStanice.SetBounds(Levo, y, sirina, Math.Max(220, ostalo)); y += dgvStanice.Height;
            }
            pnlDetalji.ResumeLayout();
        }

        private void RasporediUvoz()
        {
            if (pnlUvozGore == null) return;
            int sirina = Math.Max(400, pnlUvozGore.ClientSize.Width);
            int y = 0;
            lblUvozNaslov.SetBounds(0, y, sirina, 24); y += 30;
            int x = 0;
            foreach (var b in new[] { btnIzaberi, btnProveri, btnPotvrdi, btnOdustani }) { b.Location = new Point(x, y); x = b.Right + 8; }
            y += 40;
            int h = Visina(lblUvozHint, sirina);
            lblUvozHint.SetBounds(0, y, sirina, h); y += h + 8;
            bool imaFajl = sadrzaj != null;
            foreach (var c in new Control[] { lblGodina, txtGodina, lblVaziOd, dtpVaziOd, lblVaziDo, dtpVaziDo, lblUvozNapomena, txtUvozNapomena }) c.Visible = imaFajl;
            if (imaFajl)
            {
                x = 0;
                foreach (var par in new[] { new Control[] { lblGodina, txtGodina }, new Control[] { lblVaziOd, dtpVaziOd }, new Control[] { lblVaziDo, dtpVaziDo }, new Control[] { lblUvozNapomena, txtUvozNapomena } })
                {
                    par[0].Location = new Point(x, y);
                    par[1].Location = new Point(x, y + 20);
                    x += par[1].Width + Razmak;
                }
                y += 20 + txtGodina.Height + 12;
            }
            h = Visina(lblSazetak, sirina);
            lblSazetak.Visible = h > 0;
            if (h > 0) { lblSazetak.SetBounds(0, y, sirina, h); y += h + 8; }
            pnlUvozGore.Height = y;
        }

        // Kolone tabele: zaglavlje, širina (0 = popunjava ostatak), broj desno
        private static void Kolone(DataGridView dgv, params object[] opis)
        {
            for (int i = 0; i + 2 < opis.Length; i += 3)
            {
                var ime = (string)opis[i];
                if (!dgv.Columns.Contains(ime)) continue;
                var c = dgv.Columns[ime];
                int w = (int)opis[i + 1];
                if (w > 0) c.Width = w;
                else { c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; c.MinimumWidth = 120; }
                if (opis[i + 2] is string f)
                {
                    c.DefaultCellStyle.Format = f;
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    c.DefaultCellStyle.FormatProvider = Sr;
                }
            }
        }

        #endregion

        #region Trase

        private void UcitajStanice()
        {
            stanice = ZelTraseServis.Stanice().Rows.Cast<DataRow>().Where(r => (bool)r["isActive"])
                .Select(r => new ZelIzbor(Convert.ToString(r["ID"], CultureInfo.InvariantCulture), Convert.ToString(r["Naziv"]))).ToList();
            foreach (var cb in new[] { cboPocetna, cboKrajnja })
            {
                cb.Items.Clear();
                cb.Items.AddRange(stanice.Cast<object>().ToArray());
            }
        }

        private void UcitajVerzije()
        {
            verzije = ZelTraseServis.Verzije();
            punim = true;
            try
            {
                var dt = new DataTable();
                dt.Columns.Add("ID", typeof(int)); dt.Columns.Add("Godina", typeof(int)); dt.Columns.Add("Naziv"); dt.Columns.Add("Važi od", typeof(DateTime));
                dt.Columns.Add("Važi do", typeof(DateTime)); dt.Columns.Add("Status"); dt.Columns.Add("Broj trasa", typeof(int)); dt.Columns.Add("Potvrdio");
                dt.Columns.Add("Potvrđeno", typeof(DateTime));
                foreach (var v in verzije)
                    dt.Rows.Add(v.Id, v.Godina, v.Naziv, v.VaziOd, v.VaziDo, v.StatusText, v.BrojTrasa, v.Potvrdio, (object)v.Potvrdjeno ?? DBNull.Value);
                dgvVerzije.DataSource = dt;
                Kolone(dgvVerzije, "ID", 60, null, "Godina", 70, null, "Naziv", 0, null, "Važi od", 95, "dd.MM.yyyy.", "Važi do", 95, "dd.MM.yyyy.",
                    "Status", 80, null, "Broj trasa", 85, "N0", "Potvrdio", 100, null, "Potvrđeno", 130, "dd.MM.yyyy. HH:mm");
                foreach (var ime in new[] { "Važi od", "Važi do", "Potvrđeno" }) dgvVerzije.Columns[ime].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            }
            finally { punim = false; }
            // Prethodno izabrana verzija ili važeća
            if (!prikazAdHoc)
            {
                var izbor = izabranaVerzija.HasValue ? verzije.FirstOrDefault(v => v.Id == izabranaVerzija.Value) : null;
                if (izbor == null) izbor = verzije.FirstOrDefault(v => v.Status == ZelTrasePravila.Vazeca);
                izabranaVerzija = izbor == null ? (int?)null : izbor.Id;
                IzaberiRed(dgvVerzije, izabranaVerzija);
            }
            UcitajTrase();
        }

        private void UcitajTrase()
        {
            trase = prikazAdHoc ? ZelTraseServis.Trase(null) : izabranaVerzija.HasValue ? ZelTraseServis.Trase(izabranaVerzija) : new List<ZelTrasa>();
            punim = true;
            try
            {
                tabelaTrasa = new DataTable();
                tabelaTrasa.Columns.Add("ID", typeof(int)); tabelaTrasa.Columns.Add("Broj voza"); tabelaTrasa.Columns.Add("Relacija"); tabelaTrasa.Columns.Add("Status");
                tabelaTrasa.Columns.Add("Polazak"); tabelaTrasa.Columns.Add("Dolazak"); tabelaTrasa.Columns.Add("Masa (t)", typeof(decimal));
                tabelaTrasa.Columns.Add("Km", typeof(decimal));
                // Ad hoc trasa nema grešku uvoza, pa ni kolonu
                if (!prikazAdHoc) tabelaTrasa.Columns.Add("Greška");
                foreach (var t in trase)
                {
                    var red = tabelaTrasa.Rows.Add(t.Id, t.BrojVoza, t.Relacija, prikazAdHoc ? t.AdHocStatusText : t.StanjeText, t.PolazakText, t.DolazakText,
                        (object)t.MaxMasaT ?? DBNull.Value, (object)t.RastojanjeKm ?? DBNull.Value);
                    if (!prikazAdHoc) red["Greška"] = t.Greska;
                }
                dgvTrase.DataSource = tabelaTrasa.DefaultView;
                Kolone(dgvTrase, "ID", 50, null, "Broj voza", 85, null, "Relacija", 0, null, "Status", 90, null, "Polazak", 65, null, "Dolazak", 70, null,
                    "Masa (t)", 85, "N2", "Km", 70, "N2", "Greška", 260, null);
                dgvTrase.Columns["Relacija"].MinimumWidth = 170;
                Filtriraj();
            }
            finally { punim = false; }
            pnlVerzije.Visible = !prikazAdHoc;
            lblTrase.Text = prikazAdHoc ? "Ad hoc trase (" + trase.Count + ")"
                : izabranaVerzija.HasValue ? "Trase verzije „" + verzije.First(v => v.Id == izabranaVerzija.Value).Naziv + "“ (" + trase.Count + ")" : "Trase";
            foreach (var b in new[] { btnRedVoznje, btnAdHoc })
            {
                bool pritisnuto = (b == btnAdHoc) == prikazAdHoc;
                b.BackColor = pritisnuto ? SavaTheme.SelectedRow : SavaTheme.White;
                b.FlatAppearance.BorderColor = pritisnuto ? SavaTheme.Cyan : SavaTheme.FieldBorder;
            }
            // Ostaje izabrana ista trasa; inače prva u spisku (kao šifarnici)
            var tekuca = (model.Id > 0 ? trase.FirstOrDefault(t => t.Id == model.Id) : null) ?? trase.FirstOrDefault();
            IzaberiRed(dgvTrase, tekuca == null ? (int?)null : tekuca.Id);
            Prikazi(tekuca);
        }

        private void Filtriraj()
        {
            if (tabelaTrasa == null) return;
            string t = txtPretraga.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            tabelaTrasa.DefaultView.RowFilter = t == "" ? "" : string.Join(" OR ", tabelaTrasa.Columns.Cast<DataColumn>()
                .Select(c => "CONVERT([" + c.ColumnName + "], 'System.String') LIKE '%" + t + "%'"));
        }

        // ID izabranog reda (pri programskoj promeni CurrentRow još pokazuje stari red, pa se gleda izbor)
        private static int? IzabraniID(DataGridView dgv)
        {
            if (dgv.SelectedRows.Count == 0 || !dgv.Columns.Contains("ID")) return null;
            return Convert.ToInt32(dgv.SelectedRows[0].Cells["ID"].Value);
        }

        private void IzaberiRed(DataGridView dgv, int? id)
        {
            bool bilo = punim;
            punim = true;
            try
            {
                dgv.ClearSelection();
                if (!id.HasValue) return;
                foreach (DataGridViewRow r in dgv.Rows)
                    if (Convert.ToInt32(r.Cells["ID"].Value) == id.Value)
                    {
                        dgv.CurrentCell = r.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                        break;
                    }
            }
            finally { punim = bilo; }
        }

        private void Promeni(bool adHoc)
        {
            if (menjam) return;
            prikazAdHoc = adHoc;
            model = new ZelTrasa();
            Radi(UcitajTrase);
        }

        // Prikaz izabrane trase (ili prazno)
        private void Prikazi(ZelTrasa red)
        {
            model = red == null ? new ZelTrasa() : red.Kopija();
            menjam = false;
            PostaviPolja();
            dgvStanice.DataSource = null;
            if (red != null && red.RutaIzracunata.HasValue) Radi(() => PrikaziStanice(red.Id));
            Rezim(false);
        }

        private void PostaviPolja()
        {
            bool ima = model.Id > 0;
            lblIzabrana.Text = ima ? "Trasa " + model.BrojVoza + " · " + model.Relacija : model.AdHoc ? "Nova ad hoc trasa (zahtev)" : "Izaberite trasu iz spiska";
            lblAudit.Text = !ima ? "" : "ID " + model.Id + " · " + (model.AdHoc ? "ad hoc, " + model.AdHocStatusText.ToLowerInvariant() : model.StanjeText)
                + " · kreirao " + model.CreatedBy + ", " + model.CreatedAt.ToString("dd.MM.yyyy. HH:mm")
                + (model.ModifiedAt.HasValue ? " · izmenio " + model.ModifiedBy + ", " + model.ModifiedAt.Value.ToString("dd.MM.yyyy. HH:mm") : "");
            lblGreska.Text = model.Greska ?? "";
            txtBrojVoza.Text = ima || model.AdHoc ? model.BrojVoza : "";
            txtDani.Text = model.DaniSaobracaja ?? "";
            PostaviStanicu(cboPocetna, model.PocetnaStanicaID, model.PocetnaStanica);
            PostaviStanicu(cboKrajnja, model.KrajnjaStanicaID, model.KrajnjaStanica);
            // Naziv iz fajla reda vožnje (ostaje i kad se stanica ispravi)
            lblPocetnaNaziv.Text = ima && !model.AdHoc ? "Iz fajla: " + model.PocetnaNaziv : "";
            lblKrajnjaNaziv.Text = ima && !model.AdHoc ? "Iz fajla: " + model.KrajnjaNaziv : "";
            txtPolazak.Text = ZelTrasePravila.Fmt(model.VremePolaska);
            txtDolazak.Text = ZelTrasePravila.Fmt(model.VremeDolaska);
            txtMasa.Text = model.MaxMasaT.HasValue ? model.MaxMasaT.Value.ToString("0.##", Sr) : "";
            txtDuzina.Text = model.MaxDuzinaM.HasValue ? model.MaxDuzinaM.Value.ToString("0.##", Sr) : "";
            PostaviDatum(dtpAdHocOd, model.AdHocVaziOd);
            PostaviDatum(dtpAdHocDo, model.AdHocVaziDo);
            txtNapomena.Text = model.Napomena ?? "";
            lblRuta.Text = !model.RutaIzracunata.HasValue ? "" : string.Format(Sr,
                "Ruta: {0} km (magistralne {1}, regionalne {2}, lokalne {3}, manipulativne {4}; elektrificirano {5}, ostalo {6}); izračunato {7}.",
                Km(model.RastojanjeKm), Km(model.KmMagistralno), Km(model.KmRegionalno), Km(model.KmLokalno), Km(model.KmManipulativno), Km(model.KmElektro), Km(model.KmDizel),
                model.RutaIzracunata.Value.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture))
                + (model.NajmanjiVmax.HasValue ? " Najmanja dozvoljena brzina na ruti: " + model.NajmanjiVmax.Value + " km/h." : "");
        }

        private static string Km(decimal? v) { return (v ?? 0).ToString("N2", Sr); }

        private void PostaviStanicu(ComboBox cb, int? id, string naziv)
        {
            if (!id.HasValue) { cb.SelectedItem = null; cb.Text = ""; return; }
            string vr = id.Value.ToString(CultureInfo.InvariantCulture);
            var stavka = cb.Items.Cast<ZelIzbor>().FirstOrDefault(i => i.Vrednost == vr);
            // Neaktivna stanica nije na spisku za izbor, ali postojeća vrednost ostaje
            if (stavka == null) { stavka = new ZelIzbor(vr, (naziv ?? "#" + vr) + " (neaktivna)"); cb.Items.Add(stavka); }
            cb.SelectedItem = stavka;
            cb.SelectionLength = 0;   // onemogućeno polje ne prikazuje izabran (plavi) tekst
        }

        private static void PostaviDatum(DateTimePicker d, DateTime? v)
        {
            d.Value = v ?? DateTime.Today;
            d.Checked = v.HasValue;
        }

        private void PrikaziStanice(int trasaId)
        {
            var dt = new DataTable();
            dt.Columns.Add("RB", typeof(int)); dt.Columns.Add("Stanica"); dt.Columns.Add("Pruga"); dt.Columns.Add("Km od polaska", typeof(decimal));
            foreach (var s in ZelTraseServis.StaniceTrase(trasaId)) dt.Rows.Add(s.RB, s.Stanica, s.Pruga, s.Km);
            dgvStanice.DataSource = dt;
            Kolone(dgvStanice, "RB", 50, null, "Stanica", 0, null, "Pruga", 90, null, "Km od polaska", 120, "N3");
        }

        private void Rezim(bool izmena)
        {
            menjam = izmena;
            bool brojVoza = model.AdHoc && (model.AdHocStatus == null || model.AdHocStatus == ZelTrasePravila.Zahtev);
            foreach (var c in new Control[] { txtDani, cboPocetna, cboKrajnja, txtPolazak, txtDolazak, txtMasa, txtDuzina, dtpAdHocOd, dtpAdHocDo, txtNapomena })
                c.Enabled = izmena;
            txtBrojVoza.Enabled = izmena && brojVoza;
            btnNova.Enabled = !izmena;
            btnIzmeni.Enabled = !izmena && model.Id > 0;
            btnSacuvaj.Enabled = izmena;
            btnOtkazi.Enabled = izmena;
            btnOsvezi.Enabled = !izmena;
            btnRedVoznje.Enabled = btnAdHoc.Enabled = txtPretraga.Enabled = !izmena;
            dgvTrase.Enabled = dgvVerzije.Enabled = !izmena;
            btnRuta.Enabled = model.Id > 0 && model.PocetnaStanicaID.HasValue && model.KrajnjaStanicaID.HasValue;
            Rasporedi();
        }

        private void NovaAdHoc()
        {
            if (menjam) return;
            tabovi.SelectedTab = tabTrase;
            prikazAdHoc = true;
            model = new ZelTrasa();
            if (!Radi(UcitajTrase)) return;
            punim = true;
            try { dgvTrase.ClearSelection(); } finally { punim = false; }
            model = new ZelTrasa { AdHoc = true };
            dgvStanice.DataSource = null;
            PostaviPolja();
            Rezim(true);
            txtBrojVoza.Focus();
        }

        private void Otkazi()
        {
            int id = model.Id;
            Prikazi(id > 0 ? trase.FirstOrDefault(t => t.Id == id) : null);
        }

        // Vrednosti iz polja u kopiju modela; null i poruka kad unos nije ispravan
        private ZelTrasa Procitaj()
        {
            var m = model.Kopija();
            m.BrojVoza = txtBrojVoza.Text.Trim();
            m.DaniSaobracaja = txtDani.Text;
            int? od, @do;
            if (!Stanica(cboPocetna, "Početna stanica", out od) || !Stanica(cboKrajnja, "Krajnja stanica", out @do)) return null;
            m.PocetnaStanicaID = od; m.KrajnjaStanicaID = @do;
            var p = ZelTrasePravila.Vreme(txtPolazak.Text); var d = ZelTrasePravila.Vreme(txtDolazak.Text);
            if ((txtPolazak.Text.Trim().Length > 0 && p == null) || (txtDolazak.Text.Trim().Length > 0 && d == null))
            {
                Poruka("Vreme se unosi kao hh:mm (npr. 22:30).");
                return null;
            }
            m.VremePolaska = p; m.VremeDolaska = d;
            decimal? masa, duzina;
            if (!Broj(txtMasa, "Najveća masa (t)", out masa) || !Broj(txtDuzina, "Najveća dužina (m)", out duzina)) return null;
            m.MaxMasaT = masa; m.MaxDuzinaM = duzina;
            m.Napomena = txtNapomena.Text;
            if (m.AdHoc)
            {
                m.AdHocVaziOd = dtpAdHocOd.Checked ? dtpAdHocOd.Value.Date : (DateTime?)null;
                m.AdHocVaziDo = dtpAdHocDo.Checked ? dtpAdHocDo.Value.Date : (DateTime?)null;
            }
            return m;
        }

        private bool Stanica(ComboBox cb, string oznaka, out int? id)
        {
            id = null;
            string tekst = cb.Text.Trim();
            if (tekst == "") return true;
            var stavka = cb.SelectedItem as ZelIzbor;
            if (stavka == null || !string.Equals(stavka.Tekst.Trim(), tekst, StringComparison.CurrentCultureIgnoreCase))
                stavka = cb.Items.Cast<ZelIzbor>().FirstOrDefault(i => string.Equals(i.Tekst.Trim(), tekst, StringComparison.CurrentCultureIgnoreCase));
            if (stavka == null)
            {
                Poruka(oznaka + ": izaberite vrednost sa liste.");
                cb.Focus();
                return false;
            }
            id = int.Parse(stavka.Vrednost, CultureInfo.InvariantCulture);
            return true;
        }

        private bool Broj(TextBox t, string oznaka, out decimal? v)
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
            if (d < 0 || d > 99999999m)
            {
                Poruka(oznaka + ": vrednost mora biti između 0 i 99.999.999.");
                t.Focus();
                return false;
            }
            v = d;
            return true;
        }

        private void Sacuvaj()
        {
            if (!menjam) return;
            var m = Procitaj();
            if (m == null) return;
            ZelTrasa sacuvana = null;
            if (!Radi(() => sacuvana = ZelTraseServis.Sacuvaj(m))) return;
            PosleUpisa(sacuvana, "Podaci su sačuvani.");
        }

        // Spisak se osvežava, a sačuvana trasa ostaje izabrana
        private void PosleUpisa(ZelTrasa sacuvana, string poruka)
        {
            model = sacuvana;
            menjam = false;
            if (sacuvana.AdHoc != prikazAdHoc) prikazAdHoc = sacuvana.AdHoc;
            if (!sacuvana.AdHoc && sacuvana.VerzijaID.HasValue) izabranaVerzija = sacuvana.VerzijaID;
            Radi(UcitajTrase);
            if (model.Id != sacuvana.Id) Prikazi(sacuvana);
            lblPoruka.Text = poruka;
        }

        private void Ruta()
        {
            if (menjam || model.Id == 0) return;
            ZelTrasa sacuvana = null;
            if (!Radi(() => sacuvana = ZelTraseServis.IzracunajRutu(model.Id))) return;
            PosleUpisa(sacuvana, "Ruta je izračunata: " + Km(sacuvana.RastojanjeKm) + " km.");
        }

        private void AdHoc(string status)
        {
            if (menjam || model.Id == 0) return;
            // Vrednosti sa ekrana (iste kao sačuvane, jer se van izmene ne menjaju)
            var m = model.Kopija();
            ZelTrasa sacuvana = null;
            if (!Radi(() => sacuvana = ZelTraseServis.PostaviAdHocStatus(m, status))) return;
            PosleUpisa(sacuvana, "Podaci su sačuvani.");
        }

        #endregion

        #region Uvoz

        private void IzaberiFajl()
        {
            using (var dlg = new OpenFileDialog { Title = "Red vožnje", Filter = "Excel (*.xlsx)|*.xlsx" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                Radi(() =>
                {
                    var info = new FileInfo(dlg.FileName);
                    if (info.Length > ZelXlsx.MaxBytes) throw new ArgumentException("Fajl je veći od 10 MB.");
                    // Fajl otvoren u Excel-u se i dalje može pročitati
                    using (var fs = new FileStream(dlg.FileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var ms = new MemoryStream())
                    {
                        fs.CopyTo(ms);
                        UcitajFajl(info.Name, ms.ToArray());
                    }
                });
            }
        }

        // Novi fajl: period se predlaže iz naslova (polja se prazne), odmah proba bez upisa
        public void UcitajFajl(string naziv, byte[] bajtovi)
        {
            sadrzaj = bajtovi; nazivFajla = naziv; pregled = null;
            txtGodina.Text = ""; PostaviDatum(dtpVaziOd, null); PostaviDatum(dtpVaziDo, null);
            PrikaziUvoz();
            Proveri();
        }

        private ZelTraseUvoz Uvoz()
        {
            int? godina = null;
            string g = txtGodina.Text.Trim();
            if (g != "")
            {
                int v;
                if (!int.TryParse(g, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) throw new ArgumentException("Godina reda vožnje: unesite ceo broj.");
                godina = v;
            }
            return new ZelTraseUvoz
            {
                NazivFajla = nazivFajla, Sadrzaj = sadrzaj, Godina = godina,
                VaziOd = dtpVaziOd.Checked ? dtpVaziOd.Value.Date : (DateTime?)null,
                VaziDo = dtpVaziDo.Checked ? dtpVaziDo.Value.Date : (DateTime?)null,
                Napomena = txtUvozNapomena.Text
            };
        }

        private void Proveri()
        {
            if (sadrzaj == null) return;
            pregled = null;
            try
            {
                pregled = ZelTraseServis.Proba(Uvoz());
                txtGodina.Text = pregled.Godina.ToString(CultureInfo.InvariantCulture);
                PostaviDatum(dtpVaziOd, pregled.VaziOd);
                PostaviDatum(dtpVaziDo, pregled.VaziDo);
                lblPoruka.Text = "Provera je završena bez upisa. Pregledajte rezultat i potvrdite uvoz.";
            }
            finally { PrikaziUvoz(); }
        }

        private void PrikaziUvoz()
        {
            btnProveri.Enabled = btnOdustani.Enabled = sadrzaj != null;
            btnPotvrdi.Enabled = pregled != null;
            var p = pregled;
            if (p == null)
            {
                lblSazetak.Text = sadrzaj == null ? "" : nazivFajla;
                dgvPregled.DataSource = null;
                lstUkinute.Items.Clear();
                pnlUkinute.Visible = false;
                RasporediUvoz();
                return;
            }
            var linije = new List<string>
            {
                string.Format(Sr, "{0}: ukupno {1}; nove {2}, izmenjene {3}, iste {4}, sa greškom {5}, ukinute {6}.", nazivFajla, p.Ukupno, p.Nove, p.Izmenjene, p.Iste, p.Greske, p.Ukinute.Count)
            };
            if (p.PrethodnaVerzija != null) linije.Add("Zamenjuje važeću verziju „" + p.PrethodnaVerzija + "“ (prelazi u arhivu).");
            if (p.IstiFajl) linije.Add("⚠ Ista datoteka je već uvezena (isti SHA-256).");
            if (p.BezRute > 0)
                linije.Add("⚠ " + p.BezRute + " trasa počinje ili završava u stanici bez veza u mreži (najčešće granična stanica). Trase se upisuju, ali ruta za njih neće moći "
                    + "da se izračuna dok se u Mreži ne dodaju veze do tih stanica.");
            lblSazetak.Text = string.Join(Environment.NewLine, linije);

            var dt = new DataTable();
            dt.Columns.Add("Red", typeof(int)); dt.Columns.Add("Broj voza"); dt.Columns.Add("Relacija"); dt.Columns.Add("Status");
            dt.Columns.Add("Greška"); dt.Columns.Add("Upozorenje"); dt.Columns.Add("Promena");
            foreach (var r in p.Redovi.OrderBy(x => x.Red)) dt.Rows.Add(r.Red, r.BrojVoza, r.Relacija, r.StanjeText, r.Greska, r.Upozorenje, r.OpisPromene);
            dgvPregled.DataSource = dt;
            Kolone(dgvPregled, "Red", 50, "N0", "Broj voza", 80, null, "Relacija", 260, null, "Status", 90, null, "Greška", 0, null, "Upozorenje", 200, null, "Promena", 220, null);

            lstUkinute.Items.Clear();
            pnlUkinute.Visible = p.Ukinute.Count > 0;
            lblUkinute.Text = "Ukinute trase (" + p.Ukinute.Count + ")";
            foreach (var u in p.Ukinute.Take(300)) lstUkinute.Items.Add(u.ToString());
            RasporediUvoz();
        }

        private void PotvrdiUvoz()
        {
            if (sadrzaj == null || pregled == null) return;
            string pitanje = string.Format(Sr, "Potvrditi red vožnje „{0}“: {1} trasa ({2} sa greškom) za godinu {3}? Dosadašnja važeća verzija te godine prelazi u arhivu.",
                nazivFajla, pregled.Ukupno, pregled.Greske, txtGodina.Text.Trim());
            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, pitanje, "Potvrdi uvoz")) return;
            ZelTrasePregled rezultat = null;
            if (!Radi(() => rezultat = ZelTraseServis.Potvrdi(Uvoz()))) return;
            Odbaci();
            PrikaziUvoz();
            prikazAdHoc = false;
            izabranaVerzija = null;
            model = new ZelTrasa();
            tabovi.SelectedTab = tabTrase;
            Radi(UcitajVerzije);
            lblPoruka.Text = string.Format(Sr, "Red vožnje je potvrđen: {0} trasa ({1} sa greškom), godina {2}.", rezultat.Ukupno, rezultat.Greske, rezultat.Godina);
        }

        private void Odbaci()
        {
            sadrzaj = null; pregled = null; nazivFajla = "";
            txtUvozNapomena.Text = ""; txtGodina.Text = "";
            PostaviDatum(dtpVaziOd, null); PostaviDatum(dtpVaziDo, null);
        }

        #endregion

        #region Pomoćno

        private void Poruka(string tekst)
        {
            MessageBox.Show(this, tekst, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Radnja sa kursorom čekanja; greška se prikazuje, a izmenjen ili obrisan zapis osvežava spisak. Vraća true ako je uspela.
        private bool Radi(Action radnja)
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
                try { UcitajTrase(); } catch { }
                return false;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ZelTraseServis.Poruka(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
