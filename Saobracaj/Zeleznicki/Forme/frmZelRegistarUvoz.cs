using Saobracaj.Servis;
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
    // Uvoz nove verzije Registra pruga iz .xlsx (Amtegra ZelRegistarHome, 085). Izbor fajla -> provera (proba bez upisa: povezivanje mesta,
    // razlike prema važećoj verziji, nove stanice i veze, kritična odstupanja) -> ručno povezivanje mesta bez stanice -> potvrda
    // (nova važeća verzija, stara u arhivu). Otvara se iz forme Registar pruga.
    public class frmZelRegistarUvoz : Form
    {
        const string NaslovPotvrde = "Potvrdi uvoz";

        Button btnIzaberi, btnProveri, btnPotvrdi, btnOdustani, btnPovezi, btnUkloni;
        Label lblNaslov, lblUputstvo, lblPoruka, lblIstiFajl, lblRucno, lblStanica;
        TextBox txtPruge, txtMesta, txtPovezano, txtNoveStanice, txtVeze, txtRazlike, txtNapomena;
        ComboBox cboStanica;
        TabControl kartice;
        TabPage tabNepovezana, tabRazlike, tabKriticno, tabProblemi;
        DataGridView dgvNepovezana, dgvRazlike, dgvKriticno, dgvProblemi;

        byte[] sadrzaj;
        string nazivFajla = "";
        ZelRegistarPregled pregled;
        readonly Dictionary<string, int> rucno = new Dictionary<string, int>();
        readonly Dictionary<int, string> naziviStanica = new Dictionary<int, string>();
        bool staniceUcitane;

        public frmZelRegistarUvoz()
        {
            Text = "Uvoz Registra pruga";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1200, 760);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterParent;
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            foreach (var b in new[] { btnIzaberi, btnProveri, btnPotvrdi, btnOdustani }) ThemeHelper.SirinaPoTekstu(b);
            foreach (var b in new[] { btnPovezi, btnUkloni }) ThemeHelper.SirinaPoTekstu(b);
            btnUkloni.Left = btnPovezi.Right + 8;
            lblRucno.Left = btnUkloni.Right + 16;
            lblUputstvo.ForeColor = SavaTheme.Label;
            lblPoruka.Font = SavaTheme.SubtitleFont;
            lblIstiFajl.ForeColor = SavaTheme.Danger;
            Osvezi();
        }

        // ---------------- Kontrole ----------------

        private static DataGridView Tabela()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
        }

        private TextBox Polje(Panel p, string oznaka, int x, int y, int sirina)
        {
            p.Controls.Add(new Label { Text = oznaka, AutoSize = true, Location = new Point(x, y) });
            var t = new TextBox { Location = new Point(x, y + 20), Width = sirina, ReadOnly = true, TabStop = false, TextAlign = HorizontalAlignment.Right };
            p.Controls.Add(t);
            return t;
        }

        private void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnIzaberi = new Button { Text = "Izaberi Registar (.xlsx)", Height = 32 };
            btnProveri = new Button { Text = "Ponovo proveri", Height = 32 };
            btnPotvrdi = new Button { Text = "Potvrdi uvoz", Height = 32, Tag = "primary" };
            btnOdustani = new Button { Text = "Odustani", Height = 32 };
            lblNaslov = new Label { Text = "Uvoz Registra pruga", AutoSize = true };
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            foreach (var b in new[] { btnIzaberi, btnProveri, btnPotvrdi, btnOdustani }) { b.Font = SavaTheme.ButtonFont; ThemeHelper.SirinaPoTekstu(b); }
            ThemeHelper.PoredjajLevo(traka, btnIzaberi, btnProveri, btnPotvrdi, btnOdustani);

            var info = new Panel { Dock = DockStyle.Top, Height = 62, Padding = new Padding(20, 8, 20, 0) };
            lblUputstvo = new Label
            {
                Text = "Izbor fajla odmah pokreće proveru bez upisa. Mesta bez stanice se pri potvrdi upisuju kao nove stanice, osim ako im ručno izaberete "
                    + "postojeću stanicu. Kritično odstupanje sprečava potvrdu.",
                Dock = DockStyle.Top, AutoSize = false, Height = 22
            };
            lblPoruka = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 26 };
            info.Controls.Add(lblPoruka);
            info.Controls.Add(lblUputstvo);

            var zbir = new Panel { Dock = DockStyle.Top, Height = 116, Padding = new Padding(20, 0, 20, 0) };
            txtPruge = Polje(zbir, "Pruge", 20, 4, 90);
            txtMesta = Polje(zbir, "Mesta", 126, 4, 90);
            txtPovezano = Polje(zbir, "Povezano (Registar / naziv / UIC / ručno)", 232, 4, 270);
            txtNoveStanice = Polje(zbir, "Nove stanice", 518, 4, 110);
            txtVeze = Polje(zbir, "Veze mreže (nove / izmenjene / prevezane)", 644, 4, 270);
            txtRazlike = Polje(zbir, "Razlike prema važećoj verziji", 930, 4, 190);
            zbir.Controls.Add(new Label { Text = "Napomena", AutoSize = true, Location = new Point(20, 58) });
            txtNapomena = new TextBox { Location = new Point(20, 78), Width = 482, MaxLength = 500 };
            lblIstiFajl = new Label { AutoSize = true, Location = new Point(518, 82), Text = "" };
            zbir.Controls.Add(txtNapomena);
            zbir.Controls.Add(lblIstiFajl);

            // Mesta bez stanice: ručni izbor postojeće stanice
            dgvNepovezana = Tabela();
            var rucnoPanel = new Panel { Dock = DockStyle.Top, Height = 66 };
            lblStanica = new Label { Text = "Postojeća stanica", AutoSize = true, Location = new Point(0, 6) };
            cboStanica = new ComboBox
            {
                Location = new Point(0, 26), Width = 380, DropDownStyle = ComboBoxStyle.DropDown,
                AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems
            };
            Saobracaj.Pomocni.ComboPretraga.Ukljuci(cboStanica);
            btnPovezi = new Button { Text = "Poveži sa stanicom", Height = 32, Location = new Point(396, 24) };
            btnUkloni = new Button { Text = "Ukloni ručnu vezu", Height = 32, Location = new Point(560, 24) };
            lblRucno = new Label { AutoSize = true, Location = new Point(720, 32) };
            rucnoPanel.Controls.AddRange(new Control[] { lblStanica, cboStanica, btnPovezi, btnUkloni, lblRucno });

            dgvRazlike = Tabela(); dgvKriticno = Tabela(); dgvProblemi = Tabela();
            tabNepovezana = new TabPage("Mesta bez stanice") { Padding = new Padding(12, 8, 12, 12) };
            tabNepovezana.Controls.Add(dgvNepovezana);
            tabNepovezana.Controls.Add(rucnoPanel);
            tabRazlike = new TabPage("Razlike prema važećoj verziji") { Padding = new Padding(12) };
            tabRazlike.Controls.Add(dgvRazlike);
            tabKriticno = new TabPage("Kritična odstupanja") { Padding = new Padding(12) };
            tabKriticno.Controls.Add(dgvKriticno);
            tabProblemi = new TabPage("Napomene uz čitanje") { Padding = new Padding(12) };
            tabProblemi.Controls.Add(dgvProblemi);
            kartice = new TabControl { Dock = DockStyle.Fill, Font = SavaTheme.FieldFont, Padding = new Point(12, 5) };
            kartice.TabPages.AddRange(new[] { tabNepovezana, tabRazlike, tabKriticno, tabProblemi });
            foreach (TabPage t in kartice.TabPages) t.BackColor = SavaTheme.White;

            var sadrzajPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 4, 20, 16) };
            sadrzajPanel.Controls.Add(kartice);

            Controls.Add(sadrzajPanel);
            Controls.Add(zbir);
            Controls.Add(info);
            Controls.Add(traka);
            traka.Resize += (s, e) => lblNaslov.Location = new Point(btnOdustani.Right + 24, 12);
            Shown += (s, e) => lblNaslov.Location = new Point(btnOdustani.Right + 24, 12);

            btnIzaberi.Click += (s, e) => Izaberi();
            btnProveri.Click += (s, e) => Proveri();
            btnPotvrdi.Click += (s, e) => Potvrdi();
            btnOdustani.Click += (s, e) => { Odbaci(); Poruka("", false); };
            btnPovezi.Click += (s, e) => PoveziRucno();
            btnUkloni.Click += (s, e) => UkloniRucno();
            dgvNepovezana.SelectionChanged += (s, e) => Osvezi();
            cboStanica.SelectedIndexChanged += (s, e) => Osvezi();
            cboStanica.TextChanged += (s, e) => Osvezi();
        }

        // ---------------- Tok ----------------

        private void Izaberi()
        {
            using (var dlg = new OpenFileDialog { Title = "Izaberi Registar (.xlsx)", Filter = "Excel (*.xlsx)|*.xlsx" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                UcitajFajl(dlg.FileName);
            }
        }

        // Fajl se čita u memoriju; provera počinje odmah (kao u Amtegri)
        private void UcitajFajl(string putanja)
        {
            try
            {
                var fi = new FileInfo(putanja);
                if (fi.Length > ZelXlsx.MaxBytes) throw new ArgumentException("Fajl je veći od 10 MB.");
                sadrzaj = File.ReadAllBytes(putanja);
            }
            catch (Exception ex)
            {
                Odbaci();
                Poruka("Fajl nije pročitan: " + ex.Message, true);
                return;
            }
            nazivFajla = Path.GetFileName(putanja);
            rucno.Clear();
            Proveri();
            if (!staniceUcitane) UcitajStanice();
        }

        private void Proveri()
        {
            if (sadrzaj == null) return;
            // Neuspela provera ne ostavlja rezultat prethodne (potvrda je moguća samo posle uspešne provere istog fajla)
            pregled = null;
            Prikazi();
            Radi(() =>
            {
                pregled = ZelRegistarUvoz.Proba(nazivFajla, sadrzaj, rucno);
                Prikazi();
                if (pregled.MozePotvrda) Poruka("Provera je završena bez upisa. Pregledajte rezultat i potvrdite uvoz.", false);
                else Poruka(ZelRegistarUvoz.PorukaKriticno(pregled.Kriticno.Count), true);
            });
        }

        private void Potvrdi()
        {
            if (sadrzaj == null || pregled == null || !pregled.MozePotvrda) return;
            string pitanje = string.Format(CultureInfo.InvariantCulture,
                "Potvrditi Registar „{0}“: {1} pruga, {2} mesta, {3} novih stanica, {4} novih veza? Dosadašnja važeća verzija prelazi u arhivu.",
                nazivFajla, pregled.BrojPruga, pregled.BrojMesta, pregled.NoveStanice, pregled.NoveVeze);
            if (!SERDijalog.Potvrdi(this, pitanje, NaslovPotvrde)) return;
            ZelRegistarPregled rezultat = null;
            Radi(() => rezultat = ZelRegistarUvoz.Potvrdi(nazivFajla, sadrzaj, rucno, txtNapomena.Text));
            if (rezultat == null) return;
            Odbaci();
            string poruka = PorukaPotvrde(rezultat);
            Poruka(poruka, false);
            MessageBox.Show(this, poruka, NaslovPotvrde, MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
        }

        public static string PorukaPotvrde(ZelRegistarPregled r)
        {
            return string.Format(CultureInfo.InvariantCulture, "Registar je potvrđen: {0} pruga, {1} mesta, {2} novih stanica, {3} novih i {4} izmenjenih veza.",
                r.BrojPruga, r.BrojMesta, r.NoveStanice, r.NoveVeze, r.IzmenjeneVeze);
        }

        private void Odbaci()
        {
            sadrzaj = null; pregled = null; nazivFajla = ""; rucno.Clear();
            txtNapomena.Text = "";
            Prikazi();
        }

        // Greška u fajlu ili bazi ostaje u poruci na formi (kao u Amtegri); kursor čekanja dok traje
        private void Radi(Action posao)
        {
            using (new SERCekanje(this))
            {
                try { posao(); }
                catch (Exception ex) { Poruka(ex is System.Data.SqlClient.SqlException ? SERDijalog.Poruka(ex) : ex.Message, true); }
            }
            Osvezi();
        }

        private void Poruka(string tekst, bool greska)
        {
            lblPoruka.Text = tekst;
            lblPoruka.ForeColor = greska ? SavaTheme.Danger : SavaTheme.Text;
        }

        // ---------------- Ručno povezivanje ----------------

        private void UcitajStanice()
        {
            try
            {
                var dt = ZelRegistarUvoz.StaniceZaIzbor();
                naziviStanica.Clear();
                var stavke = new List<ZelIzbor>();
                foreach (DataRow r in dt.Rows)
                {
                    int id = Convert.ToInt32(r["ID"]);
                    string uic = r["UIC"] == DBNull.Value ? "" : Convert.ToString(r["UIC"]).Trim();
                    string tekst = Convert.ToString(r["Naziv"]) + (uic.Length > 0 ? " (" + uic + ")" : "") + " · " + id.ToString(CultureInfo.InvariantCulture);
                    naziviStanica[id] = tekst;
                    stavke.Add(new ZelIzbor(id.ToString(CultureInfo.InvariantCulture), tekst));
                }
                cboStanica.Items.Clear();
                cboStanica.Items.AddRange(stavke.ToArray());
                staniceUcitane = true;
            }
            catch (Exception ex)
            {
                Poruka("Stanice nisu učitane: " + ex.Message, true);
            }
        }

        private ZelRegistarNepovezano IzabranoMesto()
        {
            if (pregled == null || dgvNepovezana.CurrentRow == null || !dgvNepovezana.Columns.Contains("Kljuc")) return null;
            string kljuc = Convert.ToString(dgvNepovezana.CurrentRow.Cells["Kljuc"].Value);
            return SpisakMesta().FirstOrDefault(n => n.Kljuc == kljuc);
        }

        // Mesta bez stanice i mesta koja su u poslednjoj proveri ručno povezana (redosled kao u Registru)
        private List<ZelRegistarNepovezano> SpisakMesta()
        {
            if (pregled == null) return new List<ZelRegistarNepovezano>();
            return pregled.Nepovezana.Concat(pregled.RucnoPovezana).OrderBy(n => n.Pruga.Substring(0, 1) == "M" ? 0 : n.Pruga.Substring(0, 1) == "R" ? 1 : n.Pruga.Substring(0, 1) == "L" ? 2 : 3)
                .ThenBy(n => ZelNazivi.Ceo(n.Pruga.Substring(1)) ?? 0).ThenBy(n => n.RB).ToList();
        }

        private int? IzabranaStanica()
        {
            var i = cboStanica.SelectedItem as ZelIzbor;
            if (i == null || !string.Equals(cboStanica.Text.Trim(), i.Tekst, StringComparison.CurrentCultureIgnoreCase)) return null;
            return int.Parse(i.Vrednost, CultureInfo.InvariantCulture);
        }

        private void PoveziRucno()
        {
            var m = IzabranoMesto();
            int? s = IzabranaStanica();
            if (m == null || !s.HasValue) return;
            rucno[m.Kljuc] = s.Value;
            OsveziRucno();
            Poruka("Ručna veza je zapamćena; pokrenite „Ponovo proveri“.", false);
        }

        private void UkloniRucno()
        {
            var m = IzabranoMesto();
            if (m == null) return;
            rucno.Remove(m.Kljuc);
            OsveziRucno();
        }

        private string OznakaRucno(string kljuc)
        {
            int id; string tekst;
            if (!rucno.TryGetValue(kljuc, out id)) return "(nova stanica)";
            return naziviStanica.TryGetValue(id, out tekst) ? tekst : id.ToString(CultureInfo.InvariantCulture);
        }

        // Kolona „Postojeća stanica“ bez ponovnog punjenja tabele (izabrani red ostaje)
        private void OsveziRucno()
        {
            foreach (DataGridViewRow r in dgvNepovezana.Rows)
                r.Cells["Postojeća stanica"].Value = OznakaRucno(Convert.ToString(r.Cells["Kljuc"].Value));
            Osvezi();
        }

        // ---------------- Prikaz ----------------

        private void Prikazi()
        {
            var p = pregled;
            txtPruge.Text = p == null ? "" : p.BrojPruga.ToString(CultureInfo.InvariantCulture);
            txtMesta.Text = p == null ? "" : p.BrojMesta.ToString(CultureInfo.InvariantCulture);
            txtPovezano.Text = p == null ? "" : p.PoRegistru + " / " + p.PoNazivu + " / " + p.PoUic + " / " + p.Rucno;
            txtNoveStanice.Text = p == null ? "" : p.NoveStanice.ToString(CultureInfo.InvariantCulture);
            txtVeze.Text = p == null ? "" : p.NoveVeze + " / " + p.IzmenjeneVeze + " / " + p.PrevezaneVeze;
            txtRazlike.Text = p == null ? "" : p.Razlike.Count.ToString(CultureInfo.InvariantCulture);
            lblIstiFajl.Text = p != null && p.IstiFajl ? "Isti fajl je već uvezen (isti SHA-256)." : "";
            lblNaslov.Text = p == null ? "Uvoz Registra pruga" : "Provera: " + nazivFajla;

            var dtN = new DataTable();
            dtN.Columns.Add("Kljuc"); dtN.Columns.Add("Pruga"); dtN.Columns.Add("RB", typeof(int)); dtN.Columns.Add("Mesto"); dtN.Columns.Add("UIC");
            dtN.Columns.Add("Vrsta mesta"); dtN.Columns.Add("Postojeća stanica");
            foreach (var n in SpisakMesta()) dtN.Rows.Add(n.Kljuc, n.Pruga, n.RB, n.Naziv, n.UIC, n.VrstaMesta, OznakaRucno(n.Kljuc));
            dgvNepovezana.DataSource = dtN;
            dgvNepovezana.Columns["Kljuc"].Visible = false;
            Sirine(dgvNepovezana, "Pruga", 80, "RB", 60, "UIC", 90, "Vrsta mesta", 150);
            dgvNepovezana.Columns["RB"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            var dtR = new DataTable();
            dtR.Columns.Add("Pruga"); dtR.Columns.Add("Mesto"); dtR.Columns.Add("Promena"); dtR.Columns.Add("Opis");
            if (p != null) foreach (var r in p.Razlike) dtR.Rows.Add(r.Pruga, r.Mesto, ZelRegistarPravila.NazivPromene(r.Vrsta), r.Opis);
            dgvRazlike.DataSource = dtR;
            Sirine(dgvRazlike, "Pruga", 80, "Promena", 110);
            dgvRazlike.Columns["Mesto"].FillWeight = 40;

            dgvKriticno.DataSource = Spisak("Odstupanje", p == null ? null : p.Kriticno);
            dgvProblemi.DataSource = Spisak("Napomena", p == null ? null : p.Problemi);

            tabNepovezana.Text = "Mesta bez stanice (" + (p == null ? 0 : p.Nepovezana.Count) + ")";
            tabRazlike.Text = "Razlike prema važećoj verziji (" + dtR.Rows.Count + ")";
            tabKriticno.Text = "Kritična odstupanja (" + (p == null ? 0 : p.Kriticno.Count) + ")";
            tabProblemi.Text = "Napomene uz čitanje (" + (p == null ? 0 : p.Problemi.Count) + ")";
            if (p != null && p.Kriticno.Count > 0) kartice.SelectedTab = tabKriticno;
            else if (p != null && p.Nepovezana.Count == 0 && p.Razlike.Count > 0) kartice.SelectedTab = tabRazlike;
            Osvezi();
        }

        private static DataTable Spisak(string kolona, IEnumerable<string> stavke)
        {
            var dt = new DataTable();
            dt.Columns.Add(kolona);
            if (stavke != null) foreach (var s in stavke) dt.Rows.Add(s);
            return dt;
        }

        // Kolone fiksne širine; ostale se šire do kraja tabele
        private static void Sirine(DataGridView dgv, params object[] parovi)
        {
            for (int i = 0; i + 1 < parovi.Length; i += 2)
            {
                var c = dgv.Columns[(string)parovi[i]];
                c.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                c.Width = (int)parovi[i + 1];
            }
        }

        private void Osvezi()
        {
            bool ima = sadrzaj != null;
            btnProveri.Enabled = ima;
            btnOdustani.Enabled = ima;
            btnPotvrdi.Enabled = ima && pregled != null && pregled.MozePotvrda;
            // Ravno dugme ne menja boju kad je isključeno: isključeno glavno dugme se crta kao sporedno, sivim slovima
            btnPotvrdi.BackColor = btnPotvrdi.Enabled ? SavaTheme.Primary : SavaTheme.Surface;
            btnPotvrdi.FlatAppearance.BorderColor = btnPotvrdi.Enabled ? SavaTheme.Primary : SavaTheme.FieldBorder;
            txtNapomena.Enabled = ima;
            var m = IzabranoMesto();
            btnPovezi.Enabled = m != null && IzabranaStanica().HasValue;
            btnUkloni.Enabled = m != null && rucno.ContainsKey(m.Kljuc);
            cboStanica.Enabled = dgvNepovezana.Rows.Count > 0;
            lblRucno.Text = "Ručno povezanih: " + rucno.Count + ". Posle izmene pokrenite „Ponovo proveri“.";
        }
    }
}
