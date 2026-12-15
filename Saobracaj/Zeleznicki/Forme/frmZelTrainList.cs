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
    // TrainList pravca Train-a (Amtegra ZelTrainListHome, 102). Otvara se iz Train-a (dugme „TrainList pravca N“) ili iz menija, uz izbor Train-a i pravca.
    // Uvoz .xlsx (proba bez upisa -> potvrda, zamenjuje sve stavke), kartice Stavke / Zbirno po kolima / Greške, liste izabrane stavke (NHM, UN, MRN, plombe),
    // prenos zbirova na pravac i brisanje TrainList-a. Zaglavlje (vreme polaska, napomena) se menja kroz traku alata.
    public class frmZelTrainList : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");
        const int Kolona = 230, Razmak = 16;

        // Toolbar i poruka
        Button btnIzmeni, btnSacuvaj, btnOtkazi, btnOsvezi, btnNazad;
        Label lblNaslov, lblPoruka;

        // Gornji deo: izbor pravca, zaglavlje, zbirovi, radnje
        Panel pnlGore;
        Label lblIzbor, lblTrainList, lblVreme, lblFajl, lblUvezeno, lblNapomena, lblBezZaglavlja, lblStavke, lblZbirovi, lblIzvor, lblUpozorenje;
        ComboBox cboPravac;
        CheckBox chkSvi;
        DateTimePicker dtpPolazak;
        TextBox txtFajl, txtUvezeno, txtNapomena;
        Button btnPrenos, btnTeretnica, btnObrisi;

        // Kartice
        TabControl tabovi;
        TabPage tabStavke, tabKola, tabGreske, tabUvoz;
        DataGridView dgvStavke, dgvKola, dgvGreske, dgvPregled;
        Panel pnlStavka;
        readonly List<KeyValuePair<Label, TextBox>> poljaStavke = new List<KeyValuePair<Label, TextBox>>();
        TextBox txtRelacija, txtStranke, txtRoba, txtNhm, txtUn, txtMrn, txtPlombe, txtT1, txtKocnice;

        // Uvoz
        Panel pnlUvozGore;
        Label lblUvozNaslov, lblUvozHint, lblSazetak;
        Button btnIzaberi, btnProveri, btnPotvrdi, btnOdustani;

        // Stanje
        readonly bool izTrainA;
        int pravacId;
        ZelTrainListPrikaz prikaz;
        ZelTrainListPregled pregled;
        byte[] sadrzaj;
        string nazivFajla = "";
        bool menjam, punim;

        /// <summary>Pravac je promenjen (uvoz, prenos ili brisanje); Train posle zatvaranja ponovo čita pravac.</summary>
        public bool Promenjeno { get; private set; }

        public frmZelTrainList() : this(0) { }

        public frmZelTrainList(int trainPravacId)
        {
            izTrainA = trainPravacId > 0;
            pravacId = trainPravacId;
            Text = "TrainList";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1280, 800);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            foreach (var l in new[] { lblTrainList, lblUvozNaslov }) l.Font = SavaTheme.SubtitleFont;
            lblStavke.Font = SavaTheme.SectionFont;
            foreach (var l in new[] { lblTrainList, lblUvozNaslov, lblStavke, lblZbirovi, lblIzvor, lblUpozorenje, lblSazetak, lblPoruka }) l.ForeColor = SavaTheme.Text;
            foreach (var b in new[] { btnPrenos, btnTeretnica, btnObrisi, btnIzaberi, btnProveri, btnPotvrdi, btnOdustani }) ThemeHelper.SirinaPoTekstu(b);
            btnSacuvaj.EnabledChanged += (s, e) =>
            {
                btnSacuvaj.BackColor = btnSacuvaj.Enabled ? SavaTheme.Primary : SavaTheme.Line;
                btnSacuvaj.ForeColor = btnSacuvaj.Enabled ? Color.White : SavaTheme.Label;
            };
            Load += (s, e) =>
            {
                if (!izTrainA) Radi(UcitajPravce);
                else Radi(Ucitaj);
                PrikaziUvoz();
                Rezim(false);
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
            t.RowTemplate.MinimumHeight = SavaTheme.GridRowHeight;   // i kad se visina reda računa po sadržaju
            return t;
        }

        static Label Oznaka(string tekst) { return new Label { Text = tekst, AutoSize = true }; }
        static Label Tekst() { return new Label { AutoSize = false, ForeColor = SavaTheme.Text }; }

        void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnIzmeni = new Button { Text = "Izmeni", Height = 32 };
            btnSacuvaj = new Button { Text = "Sačuvaj", Height = 32, Tag = "primary" };
            btnOtkazi = new Button { Text = "Otkaži", Height = 32 };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            btnNazad = new Button { Text = "← Nazad na Train", Height = 32 };
            lblNaslov = new Label { Text = "TrainList", AutoSize = true };
            var dugmad = izTrainA ? new[] { btnNazad, btnIzmeni, btnSacuvaj, btnOtkazi, btnOsvezi } : new[] { btnIzmeni, btnSacuvaj, btnOtkazi, btnOsvezi };
            foreach (var b in dugmad) traka.Controls.Add(b);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            foreach (var b in dugmad) ThemeHelper.SirinaPoTekstu(b);
            ThemeHelper.PoredjajLevo(traka, dugmad);
            lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12);

            lblPoruka = new Label { Dock = DockStyle.Bottom, Height = 28, AutoSize = false, Padding = new Padding(20, 6, 20, 0), AutoEllipsis = true };

            // Gornji deo
            pnlGore = new Panel { Dock = DockStyle.Top, Height = 300, Padding = new Padding(20, 8, 20, 0) };
            lblIzbor = Oznaka("Train i pravac");
            cboPravac = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 620 };
            chkSvi = new CheckBox { Text = "Svi (i zatvoreni)", AutoSize = true };
            lblTrainList = new Label { AutoSize = false, Height = 24, AutoEllipsis = true };
            lblVreme = Oznaka("Vreme polaska");
            dtpPolazak = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy. HH:mm", ShowCheckBox = true, Checked = false, Width = Kolona };
            lblFajl = Oznaka("Uvezen fajl");
            txtFajl = new TextBox { ReadOnly = true, Width = Kolona };
            lblUvezeno = Oznaka("Uvezeno");
            txtUvezeno = new TextBox { ReadOnly = true, Width = Kolona };
            lblNapomena = Oznaka("Napomena");
            txtNapomena = new TextBox { MaxLength = 500, Multiline = true, Height = 44, ScrollBars = ScrollBars.Vertical };
            lblBezZaglavlja = new Label { AutoSize = false, ForeColor = SavaTheme.Label, Text = "TrainList ovog pravca još nije uvezen. Izaberite .xlsx fajl (kartica Uvoz TrainList-a)." };
            lblStavke = Tekst(); lblZbirovi = Tekst(); lblIzvor = Tekst();
            btnPrenos = new Button { Text = "Prenos zbirova na pravac", Height = 32 };
            // 103: „Nova teretnica“ pravi teretnicu iz stavki (zaglavlje iz pravca); otvara se u Dokumenta → Teretnice.
            btnTeretnica = new Button { Text = "Nova teretnica", Height = 32 };
            btnObrisi = new Button { Text = "Obriši TrainList", Height = 32, Tag = "danger" };
            lblUpozorenje = new Label { AutoSize = false, BackColor = Color.FromArgb(255, 244, 229), Padding = new Padding(6, 4, 6, 4) };
            pnlGore.Controls.AddRange(new Control[] { lblIzbor, cboPravac, chkSvi, lblTrainList, lblVreme, dtpPolazak, lblFajl, txtFajl, lblUvezeno, txtUvezeno, lblNapomena, txtNapomena,
                lblBezZaglavlja, lblStavke, lblZbirovi, lblIzvor, btnPrenos, btnTeretnica, btnObrisi, lblUpozorenje });
            pnlGore.Resize += (s, e) => Rasporedi();

            // Kartice
            tabovi = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
            tabStavke = new TabPage("Stavke") { BackColor = SavaTheme.Surface };
            tabKola = new TabPage("Zbirno po kolima") { BackColor = SavaTheme.Surface };
            tabGreske = new TabPage("Greške") { BackColor = SavaTheme.Surface };
            tabUvoz = new TabPage("Uvoz TrainList-a") { BackColor = SavaTheme.Surface };
            tabovi.TabPages.AddRange(new[] { tabStavke, tabKola, tabGreske, tabUvoz });

            dgvStavke = Tabela(); dgvKola = Tabela(); dgvGreske = Tabela();
            pnlStavka = new Panel { Dock = DockStyle.Bottom, Height = 160, Padding = new Padding(0, 6, 0, 0) };
            txtRelacija = PoljeStavke("Otpravna → uputna"); txtStranke = PoljeStavke("Pošiljalac / primalac / klijent"); txtRoba = PoljeStavke("Roba");
            txtNhm = PoljeStavke("NHM"); txtUn = PoljeStavke("UN"); txtMrn = PoljeStavke("MRN"); txtPlombe = PoljeStavke("Plombe"); txtT1 = PoljeStavke("T1 / Booking");
            txtKocnice = PoljeStavke("Kočne mase (t) i osovine");
            pnlStavka.Resize += (s, e) => RasporediStavku();
            tabStavke.Controls.Add(Okvir(dgvStavke, pnlStavka));
            tabKola.Controls.Add(Okvir(dgvKola));
            tabGreske.Controls.Add(Okvir(dgvGreske));
            NapraviUvoz();

            Controls.Add(tabovi);
            Controls.Add(pnlGore);
            Controls.Add(lblPoruka);
            Controls.Add(traka);

            btnIzmeni.Click += (s, e) => { if (prikaz != null && prikaz.TrainList != null && !menjam) Rezim(true); };
            btnSacuvaj.Click += (s, e) => SacuvajZaglavlje();
            btnOtkazi.Click += (s, e) => { PostaviZaglavlje(); Rezim(false); };
            btnOsvezi.Click += (s, e) => { if (Radi(() => { if (!izTrainA) UcitajPravce(); else Ucitaj(); })) lblPoruka.Text = "Spisak je osvežen."; };
            btnNazad.Click += (s, e) => Close();
            btnPrenos.Click += (s, e) => Prenos();
            btnTeretnica.Click += (s, e) => NovaTeretnica(true);
            btnObrisi.Click += (s, e) => Obrisi();
            chkSvi.CheckedChanged += (s, e) => Radi(UcitajPravce);
            cboPravac.SelectedIndexChanged += (s, e) =>
            {
                var izbor = cboPravac.SelectedItem as ZelTrainPravacIzbor;
                if (punim || izbor == null || izbor.PravacID == pravacId) return;
                pravacId = izbor.PravacID;
                Odbaci();
                PrikaziUvoz();
                Radi(Ucitaj);
            };
            dgvStavke.SelectionChanged += (s, e) => PrikaziStavku();
            tabovi.Selecting += (s, e) => { if (menjam) e.Cancel = true; };
            FormClosing += (s, e) => { if (menjam) e.Cancel = !Saobracaj.Servis.SERDijalog.Potvrdi(this, "Izmena zaglavlja nije sačuvana. Zatvoriti bez čuvanja?", "TrainList"); };
        }

        static Panel Okvir(params Control[] kontrole)
        {
            var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 8) };
            foreach (var k in kontrole) p.Controls.Add(k);
            return p;
        }

        TextBox PoljeStavke(string oznaka)
        {
            var l = Oznaka(oznaka);
            var t = new TextBox { ReadOnly = true };
            pnlStavka.Controls.Add(l); pnlStavka.Controls.Add(t);
            poljaStavke.Add(new KeyValuePair<Label, TextBox>(l, t));
            return t;
        }

        void NapraviUvoz()
        {
            var okvir = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 8) };
            pnlUvozGore = new Panel { Dock = DockStyle.Top, Height = 160 };
            lblUvozNaslov = new Label { Text = "Uvoz TrainList-a", AutoSize = false, Height = 24 };
            btnIzaberi = new Button { Text = "Izaberi TrainList (.xlsx)", Height = 32 };
            btnProveri = new Button { Text = "Ponovo proveri", Height = 32 };
            btnPotvrdi = new Button { Text = "Potvrdi uvoz", Height = 32 };
            btnOdustani = new Button { Text = "Odustani", Height = 32 };
            lblUvozHint = new Label
            {
                AutoSize = false, ForeColor = SavaTheme.Label,
                Text = "Prvi list, zaglavlje u 1. redu, kolone A–AA (pozicija, broj kola, serija, tara kola, G, P, dužina, osovine, kontejner, tip, tara kontejnera, neto, NHM, UN, "
                     + "RID masa, komada, CIM, otpravna, uputna, pošiljalac, primalac, roba, T1, MRN, klijent, plombe, booking). Mase u kg. Potvrda zamenjuje sve stavke."
            };
            lblSazetak = new Label { AutoSize = false };
            pnlUvozGore.Controls.AddRange(new Control[] { lblUvozNaslov, btnIzaberi, btnProveri, btnPotvrdi, btnOdustani, lblUvozHint, lblSazetak });
            pnlUvozGore.Resize += (s, e) => RasporediUvoz();
            dgvPregled = Tabela();
            okvir.Controls.Add(dgvPregled);
            okvir.Controls.Add(pnlUvozGore);
            tabUvoz.Controls.Add(okvir);
            btnIzaberi.Click += (s, e) => IzaberiFajl();
            btnProveri.Click += (s, e) => Radi(Proveri);
            btnPotvrdi.Click += (s, e) => PotvrdiUvoz();
            btnOdustani.Click += (s, e) => { Odbaci(); PrikaziUvoz(); };
        }

        static int Visina(Label l, int sirina)
        {
            if (string.IsNullOrEmpty(l.Text)) return 0;
            return TextRenderer.MeasureText(l.Text, l.Font, new Size(Math.Max(50, sirina - l.Padding.Horizontal), int.MaxValue), TextFormatFlags.WordBreak).Height + l.Padding.Vertical + 2;
        }

        // Raspored gornjeg dela odozgo nadole (izbor pravca samo iz menija; zbirovi i radnje samo uz uvezen TrainList)
        void Rasporedi()
        {
            if (pnlGore == null) return;
            pnlGore.SuspendLayout();
            int x0 = pnlGore.Padding.Left, sirina = Math.Max(500, pnlGore.ClientSize.Width - pnlGore.Padding.Horizontal);
            int y = pnlGore.Padding.Top;
            foreach (var c in new Control[] { lblIzbor, cboPravac, chkSvi }) c.Visible = !izTrainA;
            if (!izTrainA)
            {
                lblIzbor.Location = new Point(x0, y);
                cboPravac.Location = new Point(x0, y + 20);
                cboPravac.Width = Math.Min(620, sirina - chkSvi.Width - 24);
                chkSvi.Location = new Point(cboPravac.Right + 16, y + 22);
                y += 20 + cboPravac.Height + 12;
            }
            lblTrainList.SetBounds(x0, y, sirina, 24); y += 30;
            int x = x0;
            foreach (var par in new[] { new Control[] { lblVreme, dtpPolazak }, new Control[] { lblFajl, txtFajl }, new Control[] { lblUvezeno, txtUvezeno } })
            {
                par[0].Location = new Point(x, y); par[1].Location = new Point(x, y + 20); par[1].Width = Kolona;
                x += Kolona + Razmak;
            }
            lblNapomena.Location = new Point(x, y);
            txtNapomena.SetBounds(x, y + 20, Math.Max(Kolona, x0 + sirina - x), 44);
            y += 20 + txtNapomena.Height + 8;
            bool ima = prikaz != null && prikaz.TrainList != null;
            bool stavke = ima && prikaz.Stavke.Count > 0;
            lblBezZaglavlja.Visible = prikaz != null && !ima;
            if (lblBezZaglavlja.Visible) { lblBezZaglavlja.SetBounds(x0, y, sirina, 18); y += 22; }
            lblStavke.Visible = prikaz != null;
            if (lblStavke.Visible) { lblStavke.SetBounds(x0, y, sirina, 20); y += 22; }
            lblZbirovi.Visible = lblIzvor.Visible = stavke;
            if (stavke)
            {
                lblZbirovi.SetBounds(x0, y, sirina, 18); y += 20;
                lblIzvor.SetBounds(x0, y, sirina, 18); y += 22;
            }
            btnPrenos.Visible = btnTeretnica.Visible = btnObrisi.Visible = ima && !menjam;
            if (btnPrenos.Visible)
            {
                btnPrenos.Location = new Point(x0, y);
                btnTeretnica.Location = new Point(btnPrenos.Right + 8, y);
                btnObrisi.Location = new Point(btnTeretnica.Right + 8, y);
                y += 38;
            }
            lblUpozorenje.Visible = ima && !menjam && prikaz.Greske > 0;
            if (lblUpozorenje.Visible) { int h = Visina(lblUpozorenje, sirina); lblUpozorenje.SetBounds(x0, y, sirina, h); y += h + 6; }
            pnlGore.Height = y + 4;
            pnlGore.ResumeLayout();
        }

        void RasporediStavku()
        {
            int w = Math.Max(150, (pnlStavka.ClientSize.Width - 2 * Razmak) / 3);
            for (int i = 0; i < poljaStavke.Count; i++)
            {
                int x = (i % 3) * (w + Razmak), y = 6 + (i / 3) * 50;
                // Oznaka iznad polja (polja samo za čitanje)
                var l = poljaStavke[i].Key; var t = poljaStavke[i].Value;
                l.Location = new Point(x, y);
                t.SetBounds(x, y + 19, w, t.Height);
            }
            pnlStavka.Height = 6 + ((poljaStavke.Count + 2) / 3) * 50 + 4;
        }

        void RasporediUvoz()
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
            h = Visina(lblSazetak, sirina);
            lblSazetak.Visible = h > 0;
            if (h > 0) { lblSazetak.SetBounds(0, y, sirina, h); y += h + 8; }
            pnlUvozGore.Height = y;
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
                else { c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; c.MinimumWidth = 160; }
                if (opis[i + 2] is string f)
                {
                    c.DefaultCellStyle.Format = f;
                    c.DefaultCellStyle.FormatProvider = Sr;
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        #endregion

        #region Prikaz

        void UcitajPravce()
        {
            var lista = ZelTrainListServis.Pravci(chkSvi.Checked);
            punim = true;
            try
            {
                cboPravac.Items.Clear();
                cboPravac.Items.AddRange(lista.Cast<object>().ToArray());
                var izbor = lista.FirstOrDefault(p => p.PravacID == pravacId) ?? lista.FirstOrDefault();
                cboPravac.SelectedItem = izbor;
                pravacId = izbor == null ? 0 : izbor.PravacID;
            }
            finally { punim = false; }
            if (lista.Count == 0) lblPoruka.Text = "Nema Train-a sa pravcem. Prvo napravite Train (Dokumenta → Train).";
            Ucitaj();
        }

        void Ucitaj()
        {
            prikaz = pravacId > 0 ? ZelTrainListServis.Prikaz(pravacId) : null;
            menjam = false;
            PostaviZaglavlje();
            PrikaziStavke();
            Rezim(false);
        }

        static string Datum(DateTime? d) { return d.HasValue ? d.Value.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture) : "—"; }
        static string Kg(decimal v) { return v.ToString("N2", Sr); }
        static string Num(decimal? v) { return v.HasValue ? v.Value.ToString("0.##", Sr) : "—"; }

        void PostaviZaglavlje()
        {
            var v = prikaz;
            var h = v == null ? null : v.TrainList;
            lblTrainList.Text = v == null ? "Izaberite Train i pravac" : "TrainList · Train " + v.TrainBroj + " · pravac " + v.Pravac + ": " + v.Relacija;
            dtpPolazak.Value = h != null && h.VremePolaska.HasValue ? h.VremePolaska.Value : DateTime.Today;
            dtpPolazak.Checked = h != null && h.VremePolaska.HasValue;
            txtFajl.Text = h == null ? "—" : h.OriginalniNaziv ?? "—";
            txtUvezeno.Text = h == null ? "—" : Datum(h.Uvezeno);
            txtNapomena.Text = h == null ? "" : h.Napomena ?? "";
            if (v != null)
            {
                var z = v.Zbir;
                lblStavke.Text = string.Format(Sr, "Stavke: {0} · kola: {1} · kontejnera: {2} · sa greškom: {3}", v.Stavke.Count, z.BrojKola, z.BrojKontejnera, v.Greske);
                lblZbirovi.Text = Zbirovi(z);
                lblIzvor.Text = "Izvor zbirova pravca: " + ZelTrainPravila.NazivIzvora(v.IzvorZbirova) + " · zbirovi preneti: " + Datum(h == null ? null : h.ZbiroviPreneti);
                lblUpozorenje.Text = "⚠ " + v.Greske + " stavki ima grešku; prenos ih uključuje u zbirove.";
                btnPrenos.Enabled = btnTeretnica.Enabled = v.Stavke.Count > 0;
            }
        }

        static string Zbirovi(ZelTrainListZbir z)
        {
            return "Neto " + Kg(z.NetoKg) + " kg · tara kontejnera " + Kg(z.TaraKontejneraKg) + " kg · tara kola " + Kg(z.TaraKolaKg) + " kg · bruto " + Kg(z.BrutoKg)
                + " kg · dužina " + Kg(z.DuzinaM) + " m";
        }

        DataTable TabelaStavki(IEnumerable<ZelTrainListStavka> stavke)
        {
            var dt = new DataTable();
            dt.Columns.Add("RB", typeof(int)); dt.Columns.Add("Pozicija", typeof(int)); dt.Columns.Add("Broj kola"); dt.Columns.Add("Serija kola"); dt.Columns.Add("Kontejner");
            dt.Columns.Add("Tip"); dt.Columns.Add("Neto (kg)", typeof(decimal)); dt.Columns.Add("Tara kont. (kg)", typeof(decimal)); dt.Columns.Add("NHM"); dt.Columns.Add("UN");
            dt.Columns.Add("CIM"); dt.Columns.Add("Greška");
            foreach (var s in stavke)
                dt.Rows.Add(s.RB, s.PozicijaKola, s.BrojKolaText, s.SerijaKola, s.BrojKontejnera, s.TipKontejneraTekst, (object)s.NetoKg ?? DBNull.Value,
                    (object)s.TaraKontejneraKg ?? DBNull.Value, s.NHMText, s.UNText, s.CIM, s.Greska);
            return dt;
        }

        void KoloneStavki(DataGridView dgv)
        {
            Kolone(dgv, "RB", 45, "N0", "Pozicija", 65, "N0", "Broj kola", 140, null, "Serija kola", 85, null, "Kontejner", 115, null, "Tip", 70, null,
                "Neto (kg)", 95, "N0", "Tara kont. (kg)", 105, "N0", "NHM", 100, null, "UN", 70, null, "CIM", 90, null, "Greška", 0, null);
        }

        void PrikaziStavke()
        {
            var stavke = prikaz == null ? new List<ZelTrainListStavka>() : prikaz.Stavke;
            dgvStavke.DataSource = TabelaStavki(stavke);
            KoloneStavki(dgvStavke);
            var greske = stavke.Where(x => x.ImaGresku).ToList();
            dgvGreske.DataSource = TabelaStavki(greske);
            KoloneStavki(dgvGreske);
            dgvGreske.Columns["Greška"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvGreske.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            tabGreske.Text = "Greške (" + greske.Count + ")";
            tabStavke.Text = "Stavke (" + stavke.Count + ")";

            var dt = new DataTable();
            dt.Columns.Add("Pozicija", typeof(int)); dt.Columns.Add("Broj kola"); dt.Columns.Add("Serija kola"); dt.Columns.Add("Tara kola (kg)", typeof(decimal));
            dt.Columns.Add("Dužina (m)", typeof(decimal)); dt.Columns.Add("Kontejnera", typeof(int)); dt.Columns.Add("Neto (kg)", typeof(decimal));
            dt.Columns.Add("Tara kont. (kg)", typeof(decimal)); dt.Columns.Add("Bruto (kg)", typeof(decimal));
            foreach (var k in ZelTrainListPravila.PoKolima(stavke))
                dt.Rows.Add(k.PozicijaKola, k.BrojKolaText, k.Serija, k.TaraKolaKg, k.DuzinaM, k.BrojKontejnera, k.NetoKg, k.TaraKontejneraKg, k.BrutoKg);
            dgvKola.DataSource = dt;
            Kolone(dgvKola, "Pozicija", 70, "N0", "Broj kola", 150, null, "Serija kola", 100, null, "Tara kola (kg)", 115, "N0", "Dužina (m)", 95, "N2", "Kontejnera", 90, "N0",
                "Neto (kg)", 110, "N0", "Tara kont. (kg)", 115, "N0", "Bruto (kg)", 110, "N0");
            PrikaziStavku();
        }

        void PrikaziStavku()
        {
            ZelTrainListStavka s = null;
            if (prikaz != null && dgvStavke.SelectedRows.Count > 0)
            {
                int rb = Convert.ToInt32(dgvStavke.SelectedRows[0].Cells["RB"].Value);
                s = prikaz.Stavke.FirstOrDefault(x => x.RB == rb);
            }
            pnlStavka.Visible = s != null;
            if (s == null) return;
            txtRelacija.Text = (s.OtpravnaTekst ?? "") + " → " + (s.UputnaTekst ?? "");
            txtStranke.Text = string.Join(" / ", new[] { s.Posiljalac, s.Primalac, s.Klijent }.Where(x => !string.IsNullOrEmpty(x)));
            txtRoba.Text = s.Roba ?? "";
            txtNhm.Text = s.NHMText; txtUn.Text = s.UNText; txtMrn.Text = s.MRNText; txtPlombe.Text = s.PlombeText;
            txtT1.Text = (s.T1 ?? "") + " / " + (s.Booking ?? "");
            txtKocnice.Text = "G " + Num(s.KocnaMasaG) + " · P " + Num(s.KocnaMasaP) + " · " + (s.BrojOsovina.HasValue ? s.BrojOsovina.Value.ToString(CultureInfo.InvariantCulture) : "—");
            RasporediStavku();
        }

        void Rezim(bool izmena)
        {
            menjam = izmena;
            bool ima = prikaz != null && prikaz.TrainList != null;
            dtpPolazak.Enabled = txtNapomena.Enabled = izmena;
            btnIzmeni.Enabled = !izmena && ima;
            btnSacuvaj.Enabled = izmena;
            btnOtkazi.Enabled = izmena;
            btnOsvezi.Enabled = btnNazad.Enabled = !izmena;
            cboPravac.Enabled = chkSvi.Enabled = !izmena;
            btnIzaberi.Enabled = !izmena && prikaz != null;
            Rasporedi();
        }

        #endregion

        #region Zaglavlje, prenos, brisanje

        void SacuvajZaglavlje()
        {
            if (!menjam || prikaz == null || prikaz.TrainList == null) return;
            var m = prikaz.TrainList.Kopija();
            m.VremePolaska = dtpPolazak.Checked ? new DateTime(dtpPolazak.Value.Year, dtpPolazak.Value.Month, dtpPolazak.Value.Day, dtpPolazak.Value.Hour, dtpPolazak.Value.Minute, 0) : (DateTime?)null;
            m.Napomena = txtNapomena.Text;
            if (!Radi(() => ZelTrainListServis.SacuvajZaglavlje(m))) return;
            Radi(Ucitaj);
            lblPoruka.Text = "Podaci su sačuvani.";
        }

        void Prenos()
        {
            if (menjam || prikaz == null || prikaz.TrainList == null) return;
            ZelTrainPravac pravac = null;
            if (!Radi(() => pravac = ZelTrainListServis.PrenesiZbirove(pravacId))) return;
            Promenjeno = true;
            Radi(Ucitaj);
            lblPoruka.Text = "Zbirovi su preneti na pravac: bruto " + ZelTrainPravila.Broj(pravac.BrutoT) + " t, " + (pravac.BrojKola ?? 0) + " kola.";
        }

        // 103 (Amtegra „Nova teretnica“): teretnica iz stavki TrainList-a sa zaglavljem iz pravca; posle toga se TrainList ne uvozi ponovo i ne briše
        // dok teretnica postoji. Uz „otvori“ se nudi otvaranje teretnice (Dokumenta → Teretnice).
        public void NovaTeretnica(bool otvori)
        {
            if (menjam || prikaz == null || prikaz.TrainList == null) return;
            ZelTeretnicaPrenos p = null;
            if (!Radi(() => p = ZelTeretniceServis.IzTrainList(prikaz.TrainList.Id, null))) return;
            Promenjeno = true;
            Radi(Ucitaj);
            string poruka = string.Format(Sr, "Napravljena je teretnica {0} sa {1} kola (Dokumenta → Teretnice).", p.Teretnica.Id, p.Dodato)
                + (p.Preskoceno.Count > 0 ? " Preskočeno: " + string.Join("; ", p.Preskoceno) + "." : "");
            lblPoruka.Text = poruka;
            if (otvori && Saobracaj.Servis.SERDijalog.Potvrdi(this, poruka + Environment.NewLine + Environment.NewLine + "Otvoriti teretnicu?", "Nova teretnica"))
                using (var f = new frmZelTeretnice(p.Teretnica.Id) { StartPosition = FormStartPosition.CenterParent })
                    f.ShowDialog(this);
        }

        void Obrisi()
        {
            if (menjam || prikaz == null || prikaz.TrainList == null) return;
            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Obrisati TrainList sa " + prikaz.Stavke.Count + " stavki? Pravac zadržava zbirove kao ručne.", "Obriši TrainList")) return;
            var h = prikaz.TrainList;
            if (!Radi(() => ZelTrainListServis.Obrisi(h.Id, h.RowVersion))) return;
            Promenjeno = true;
            Radi(Ucitaj);
            if (!izTrainA) Radi(UcitajPravce);
            lblPoruka.Text = "TrainList je obrisan.";
        }

        #endregion

        #region Uvoz

        void IzaberiFajl()
        {
            if (prikaz == null) return;
            using (var dlg = new OpenFileDialog { Title = "TrainList", Filter = "Excel (*.xlsx)|*.xlsx" })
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

        // Novi fajl: odmah proba bez upisa
        public void UcitajFajl(string naziv, byte[] bajtovi)
        {
            sadrzaj = bajtovi; nazivFajla = naziv; pregled = null;
            tabovi.SelectedTab = tabUvoz;
            PrikaziUvoz();
            Proveri();
        }

        ZelTrainListUvoz Uvoz() { return new ZelTrainListUvoz { TrainPravacID = pravacId, NazivFajla = nazivFajla, Sadrzaj = sadrzaj }; }

        void Proveri()
        {
            if (sadrzaj == null) return;
            pregled = null;
            try
            {
                pregled = ZelTrainListServis.Proba(Uvoz());
                lblPoruka.Text = "Provera je završena bez upisa. Pregledajte rezultat i potvrdite uvoz.";
            }
            finally { PrikaziUvoz(); }
        }

        void PrikaziUvoz()
        {
            btnProveri.Enabled = btnOdustani.Enabled = sadrzaj != null;
            btnPotvrdi.Enabled = pregled != null;
            var p = pregled;
            if (p == null)
            {
                lblSazetak.Text = sadrzaj == null ? "" : nazivFajla;
                dgvPregled.DataSource = null;
                RasporediUvoz();
                return;
            }
            var z = p.Zbir;
            var linije = new List<string>
            {
                string.Format(Sr, "Fajl {0}: {1} stavki, {2} kola, {3} kontejnera, {4} sa greškom, {5} preskočenih redova (bez pozicije).", nazivFajla, p.Stavke.Count, z.BrojKola, z.BrojKontejnera, p.Greske, p.Preskoceno),
                Zbirovi(z)
            };
            if (p.PrethodnoStavki > 0) linije.Add(string.Format(Sr, "⚠ Potvrda briše postojećih {0} stavki ({1} kola).", p.PrethodnoStavki, p.PrethodnoKola));
            if (p.IstiFajl) linije.Add("⚠ Ista datoteka je već uvezena (isti SHA-256).");
            lblSazetak.Text = string.Join(Environment.NewLine, linije);

            var dt = new DataTable();
            dt.Columns.Add("RB", typeof(int)); dt.Columns.Add("Red", typeof(int)); dt.Columns.Add("Pozicija", typeof(int)); dt.Columns.Add("Broj kola"); dt.Columns.Add("Kontejner");
            dt.Columns.Add("Neto (kg)", typeof(decimal)); dt.Columns.Add("Greška");
            foreach (var s in p.Stavke) dt.Rows.Add(s.RB, s.Red, s.PozicijaKola, s.BrojKolaText, s.BrojKontejnera, (object)s.NetoKg ?? DBNull.Value, s.Greska);
            dgvPregled.DataSource = dt;
            Kolone(dgvPregled, "RB", 45, "N0", "Red", 50, "N0", "Pozicija", 65, "N0", "Broj kola", 140, null, "Kontejner", 115, null, "Neto (kg)", 95, "N0", "Greška", 0, null);
            dgvPregled.Columns["Greška"].DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvPregled.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            RasporediUvoz();
        }

        void PotvrdiUvoz()
        {
            if (sadrzaj == null || pregled == null) return;
            string pitanje = string.Format(Sr, "Uvesti {0}: {1} stavki, {2} kola, {3} sa greškom? Postojećih {4} stavki se briše.",
                nazivFajla, pregled.Stavke.Count, pregled.Zbir.BrojKola, pregled.Greske, pregled.PrethodnoStavki);
            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, pitanje, "Potvrdi uvoz")) return;
            Potvrdi();
        }

        // Potvrda bez pitanja (pitanje postavlja PotvrdiUvoz)
        public void Potvrdi()
        {
            ZelTrainListPregled rezultat = null;
            if (!Radi(() => rezultat = ZelTrainListServis.Potvrdi(Uvoz()))) return;
            Odbaci();
            PrikaziUvoz();
            Promenjeno = true;
            tabovi.SelectedTab = tabStavke;
            Radi(Ucitaj);
            if (!izTrainA) Radi(UcitajPravce);
            lblPoruka.Text = string.Format(Sr, "TrainList je uvezen: {0} stavki, {1} kola, {2} sa greškom.", rezultat.Stavke.Count, rezultat.Zbir.BrojKola, rezultat.Greske);
        }

        void Odbaci() { sadrzaj = null; pregled = null; nazivFajla = ""; }

        #endregion

        #region Pomoćno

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
                try { Ucitaj(); } catch { }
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
