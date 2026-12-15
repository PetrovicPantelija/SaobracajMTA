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
    // Prijave terenaca (Amtegra ZelSmeneHome, 105; staro Mobile\frmPrijavaSmene). Smena je jedan red: prijava i odjava (prazno = otvorena).
    // Ručni unos i ispravka (izvor WEB); jedna otvorena smena po zaposlenom, smene istog zaposlenog se ne preklapaju (F-03), vreme najviše 15 min unapred.
    // „Odjavi“ zatvara izabranu otvorenu smenu sadašnjim vremenom; brisanje uz potvrdu. Cena rada je samo prikaz važeće cene iz šifarnika Cene rada.
    public class frmZelSmene : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");
        const string Naslov = "Prijave terenaca";
        const int Kolona = 210, Razmak = 16, Levo = 20, VisinaOznake = 22;

        Button btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnOdjavi, btnObrisi, btnOsvezi;
        Label lblNaslov, lblPoruka, lblIzabran, lblAudit, lblOtvorenaHint;
        CheckBox chkOtvorene;
        TextBox txtPretraga, txtTrain, txtSati, txtIzvor, txtCena, txtNapomena;
        ComboBox cboZaposleni;
        DateTimePicker dtpPrijava, dtpOdjava;
        DataGridView dgvSpisak;
        DataTable tabela;
        Panel pnlUnos;

        List<ZelSmena> spisak = new List<ZelSmena>();
        List<ZelCenaRada> cene = new List<ZelCenaRada>();
        ZelSmena model = new ZelSmena();
        bool menjam, punim;

        public frmZelSmene()
        {
            Text = Naslov;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1200, 680);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblOtvorenaHint.Font = new Font("Segoe UI", 8f);
            RasporediUnos();
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblIzabran.Font = SavaTheme.SubtitleFont;
            lblIzabran.ForeColor = lblPoruka.ForeColor = SavaTheme.Text;
            foreach (var t in new[] { txtTrain, txtSati, txtCena }) t.TextAlign = HorizontalAlignment.Right;
            foreach (var t in new[] { txtSati, txtIzvor, txtCena }) { t.ReadOnly = true; t.BackColor = SavaTheme.Surface; t.ForeColor = SavaTheme.Text; t.TabStop = false; }
            // Tema ne menja izgled onemogućenog glavnog dugmeta: Sačuvaj van izmene je sivo, ne plavo
            btnSacuvaj.EnabledChanged += (s, e) =>
            {
                btnSacuvaj.BackColor = btnSacuvaj.Enabled ? SavaTheme.Primary : SavaTheme.Line;
                btnSacuvaj.ForeColor = btnSacuvaj.Enabled ? Color.White : SavaTheme.Label;
            };
            Load += (s, e) => { if (!Radi(() => { UcitajIzbore(); UcitajSpisak(); })) Prikazi(null); };
        }

        #region Izgled

        static Label Oznaka(string tekst) { return new Label { Text = tekst, AutoSize = true }; }

        void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnNovi = new Button { Text = "Novi", Height = 32 };
            btnIzmeni = new Button { Text = "Izmeni", Height = 32 };
            btnSacuvaj = new Button { Text = "Sačuvaj", Height = 32, Tag = "primary" };
            btnOtkazi = new Button { Text = "Otkaži", Height = 32 };
            btnOdjavi = new Button { Text = "Odjavi", Height = 32 };
            btnObrisi = new Button { Text = "Obriši", Height = 32, Tag = "danger" };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = Naslov, AutoSize = true };
            var dugmad = new[] { btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnOdjavi, btnObrisi, btnOsvezi };
            foreach (var b in dugmad) traka.Controls.Add(b);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            foreach (var b in dugmad) ThemeHelper.SirinaPoTekstu(b);
            ThemeHelper.PoredjajLevo(traka, dugmad);
            lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12);

            lblPoruka = new Label { Dock = DockStyle.Bottom, Height = 28, AutoSize = false, Padding = new Padding(20, 6, 20, 0), AutoEllipsis = true };

            var podela = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1, SplitterWidth = 6 };

            // Levo: unos smene
            pnlUnos = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            lblIzabran = new Label { AutoSize = false, AutoEllipsis = true, Height = 24, Width = 2 * Kolona + Razmak, Location = new Point(Levo, 12) };
            lblAudit = new Label { AutoSize = false, AutoEllipsis = true, Height = 18, Width = 2 * Kolona + Razmak, Location = new Point(Levo, 38) };
            pnlUnos.Controls.AddRange(new Control[] { lblIzabran, lblAudit });

            cboZaposleni = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
            dtpPrijava = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy. HH:mm" };
            dtpOdjava = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy. HH:mm", ShowCheckBox = true, Checked = false };
            txtTrain = new TextBox { MaxLength = 10 };
            txtSati = new TextBox(); txtIzvor = new TextBox(); txtCena = new TextBox();
            txtNapomena = new TextBox { MaxLength = 200, Multiline = true, Height = 52, ScrollBars = ScrollBars.Vertical };
            lblOtvorenaHint = new Label { Text = ZelEvidencijaPravila.NapomenaOtvorena, AutoSize = false, Height = 16, Width = Kolona, ForeColor = SavaTheme.Label, Font = new Font("Segoe UI", 8f) };

            redovi.Add(new[] { Polje("Zaposleni *", cboZaposleni, 0, 2) });
            redovi.Add(new[] { Polje("Prijava *", dtpPrijava, 0, 1), Polje("Odjava", dtpOdjava, 1, 1, lblOtvorenaHint) });
            redovi.Add(new[] { Polje("Train", txtTrain, 0, 1), Polje("Sati", txtSati, 1, 1) });
            redovi.Add(new[] { Polje("Izvor", txtIzvor, 0, 1), Polje("Važeća cena rada", txtCena, 1, 1) });
            redovi.Add(new[] { Polje("Napomena", txtNapomena, 0, 2) });
            podela.Panel1.Controls.Add(pnlUnos);

            // Desno: samo otvorene, pretraga i spisak
            var desno = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 20, 8) };
            var gore = new Panel { Dock = DockStyle.Top, Height = 40 };
            chkOtvorene = new CheckBox { Text = "Samo otvorene smene", AutoSize = true, Location = new Point(0, 8) };
            var lblPretraga = Oznaka("Pretraga");
            txtPretraga = new TextBox { Width = 220 };
            gore.Controls.AddRange(new Control[] { chkOtvorene, lblPretraga, txtPretraga });
            gore.Layout += (s, e) =>
            {
                lblPretraga.Location = new Point(chkOtvorene.Right + 24, 11);
                txtPretraga.Location = new Point(lblPretraga.Right + 8, 6);
            };
            dgvSpisak = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None
            };
            dgvSpisak.RowTemplate.MinimumHeight = SavaTheme.GridRowHeight;
            desno.Controls.Add(dgvSpisak);
            desno.Controls.Add(gore);
            podela.Panel2.Controls.Add(desno);

            Controls.Add(podela);
            Controls.Add(lblPoruka);
            Controls.Add(traka);
            Shown += (s, e) => { try { podela.SplitterDistance = 2 * Kolona + Razmak + 2 * Levo + 20; } catch { } };

            btnNovi.Click += (s, e) => Novi();
            btnIzmeni.Click += (s, e) => { if (model.Id > 0 && !menjam) { Rezim(true); lblPoruka.Text = ""; } };
            btnSacuvaj.Click += (s, e) => Sacuvaj();
            btnOtkazi.Click += (s, e) => Otkazi();
            btnOdjavi.Click += (s, e) => Odjavi();
            btnObrisi.Click += (s, e) => Obrisi();
            btnOsvezi.Click += (s, e) => { if (!menjam && Radi(() => { UcitajIzbore(); UcitajSpisak(); })) lblPoruka.Text = "Spisak je osvežen."; };
            chkOtvorene.CheckedChanged += (s, e) => { if (!menjam) Radi(UcitajSpisak); };
            txtPretraga.TextChanged += (s, e) => Filtriraj();
            dgvSpisak.SelectionChanged += (s, e) =>
            {
                int? id = IzabraniID();
                if (punim || menjam || !id.HasValue || id == model.Id) return;
                Prikazi(spisak.FirstOrDefault(x => x.Id == id.Value));
            };
            // Sati i važeća cena se računaju dok se menja unos
            dtpPrijava.ValueChanged += (s, e) => { if (!punim) Izracunato(); };
            dtpOdjava.ValueChanged += (s, e) => { if (!punim) Izracunato(); };
            cboZaposleni.SelectedIndexChanged += (s, e) => { if (!punim) Izracunato(); };
            cboZaposleni.TextChanged += (s, e) => { if (!punim) Izracunato(); };
        }

        // Polje: oznaka iznad, kontrola, napomena ispod (opciono); kolona 0 ili 1, širina 1 ili 2 kolone
        class Celija { public Label Oznaka, Napomena; public Control Polje; public int Kol, Sirina; }

        readonly List<Celija[]> redovi = new List<Celija[]>();

        // Raspored polja posle teme (visina polja zavisi od fonta teme)
        void RasporediUnos()
        {
            int y = 70;
            foreach (var red in redovi) y = Red(y, red);
        }

        Celija Polje(string oznaka, Control polje, int kol, int sirina, Label napomena = null)
        {
            var c = new Celija { Oznaka = Oznaka(oznaka), Polje = polje, Kol = kol, Sirina = sirina, Napomena = napomena };
            pnlUnos.Controls.Add(c.Oznaka); pnlUnos.Controls.Add(c.Polje); if (napomena != null) pnlUnos.Controls.Add(napomena);
            return c;
        }

        int Red(int y, params Celija[] red)
        {
            int visina = 0;
            foreach (var c in red)
            {
                int x = Levo + c.Kol * (Kolona + Razmak);
                int w = c.Sirina * Kolona + (c.Sirina - 1) * Razmak;
                c.Oznaka.Location = new Point(x, y);
                c.Polje.Location = new Point(x, y + VisinaOznake); c.Polje.Width = w;
                int h = VisinaOznake + c.Polje.Height;
                if (c.Napomena != null) { c.Napomena.SetBounds(x, y + VisinaOznake + c.Polje.Height + 2, w, 16); h += 18; }
                visina = Math.Max(visina, h);
            }
            return y + visina + 12;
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
                else { c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; c.MinimumWidth = 150; }
                if (opis[i + 2] is string f)
                {
                    c.DefaultCellStyle.Format = f;
                    c.DefaultCellStyle.FormatProvider = Sr;
                    c.DefaultCellStyle.Alignment = f.StartsWith("dd") ? DataGridViewContentAlignment.MiddleLeft : DataGridViewContentAlignment.MiddleRight;
                    c.HeaderCell.Style.Alignment = c.DefaultCellStyle.Alignment;
                }
            }
        }

        #endregion

        #region Spisak i prikaz

        void UcitajIzbore()
        {
            string tekst = cboZaposleni.Text;
            cboZaposleni.Items.Clear();
            cboZaposleni.Items.AddRange(ZelEvidencijaServis.Zaposleni().Rows.Cast<DataRow>()
                .Select(r => (object)new ZelIzbor(Convert.ToString(r["ID"], CultureInfo.InvariantCulture), Convert.ToString(r["Naziv"]).Trim())).ToArray());
            cboZaposleni.Text = tekst;
            cene = ZelEvidencijaServis.Cene();
        }

        void UcitajSpisak()
        {
            spisak = ZelEvidencijaServis.Smene(chkOtvorene.Checked, null, null);
            punim = true;
            try
            {
                tabela = new DataTable();
                tabela.Columns.Add("ID", typeof(int)); tabela.Columns.Add("Zaposleni"); tabela.Columns.Add("Prijava", typeof(DateTime)); tabela.Columns.Add("Odjava", typeof(DateTime));
                tabela.Columns.Add("Sati", typeof(decimal)); tabela.Columns.Add("Otvorena", typeof(bool)); tabela.Columns.Add("Izvor");
                foreach (var s in spisak)
                    tabela.Rows.Add(s.Id, s.Zaposleni, s.Prijava, (object)s.Odjava ?? DBNull.Value, (object)s.Sati ?? DBNull.Value, s.Otvorena, s.IzvorText);
                dgvSpisak.DataSource = tabela.DefaultView;
                Kolone(dgvSpisak, "ID", 50, "0", "Zaposleni", 0, null, "Prijava", 125, "dd.MM.yyyy. HH:mm", "Odjava", 125, "dd.MM.yyyy. HH:mm", "Sati", 60, "N2",
                    "Otvorena", 70, null, "Izvor", 70, null);
                Filtriraj();
            }
            finally { punim = false; }
            var tekuci = (model.Id > 0 ? spisak.FirstOrDefault(x => x.Id == model.Id) : null) ?? spisak.FirstOrDefault();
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

        int? IzabraniID()
        {
            if (dgvSpisak.SelectedRows.Count == 0 || !dgvSpisak.Columns.Contains("ID")) return null;
            return Convert.ToInt32(dgvSpisak.SelectedRows[0].Cells["ID"].Value);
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

        void Prikazi(ZelSmena red)
        {
            model = red == null ? new ZelSmena() : red.Kopija();
            menjam = false;
            PostaviPolja();
            Rezim(false);
        }

        void PostaviPolja()
        {
            punim = true;
            try
            {
                bool ima = model.Id > 0;
                lblIzabran.Text = ima ? "Smena " + model.Id + " · " + (model.Zaposleni ?? "") : menjam ? "Nova smena" : "Izaberite smenu iz spiska ili unesite novu";
                lblAudit.Text = !ima ? "" : "kreirao " + model.CreatedBy + ", " + model.CreatedAt.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture)
                    + (model.ModifiedAt.HasValue ? " · izmenio " + model.ModifiedBy + ", " + model.ModifiedAt.Value.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture) : "");
                PostaviZaposlenog(model.ZaposleniID > 0 ? model.ZaposleniID : (int?)null);
                dtpPrijava.Value = model.Prijava == default(DateTime) ? DateTime.Now : model.Prijava;
                dtpOdjava.Value = model.Odjava ?? (model.Prijava == default(DateTime) ? DateTime.Now : model.Prijava);
                dtpOdjava.Checked = model.Odjava.HasValue;
                txtTrain.Text = model.TrainID.HasValue ? model.TrainID.Value.ToString(CultureInfo.InvariantCulture) : "";
                txtIzvor.Text = model.IzvorText;
                txtNapomena.Text = model.Napomena ?? "";
            }
            finally { punim = false; }
            Izracunato();
        }

        void PostaviZaposlenog(int? id)
        {
            if (!id.HasValue) { cboZaposleni.SelectedItem = null; cboZaposleni.Text = ""; return; }
            string vr = id.Value.ToString(CultureInfo.InvariantCulture);
            var stavka = cboZaposleni.Items.Cast<ZelIzbor>().FirstOrDefault(i => i.Vrednost == vr);
            if (stavka == null) { stavka = new ZelIzbor(vr, model.Zaposleni ?? "#" + vr); cboZaposleni.Items.Add(stavka); }
            cboZaposleni.SelectedItem = stavka;
            cboZaposleni.SelectionLength = 0;
        }

        // Izabran zaposleni (ili null); tekst koji nije na spisku daje -1
        int? IzabranZaposleni()
        {
            string tekst = cboZaposleni.Text.Trim();
            if (tekst == "") return null;
            var stavka = cboZaposleni.SelectedItem as ZelIzbor;
            if (stavka == null || !string.Equals(stavka.Tekst.Trim(), tekst, StringComparison.CurrentCultureIgnoreCase))
                stavka = cboZaposleni.Items.Cast<ZelIzbor>().FirstOrDefault(i => string.Equals(i.Tekst.Trim(), tekst, StringComparison.CurrentCultureIgnoreCase));
            return stavka == null ? -1 : int.Parse(stavka.Vrednost, CultureInfo.InvariantCulture);
        }

        static DateTime BezSekundi(DateTime v) { return new DateTime(v.Year, v.Month, v.Day, v.Hour, v.Minute, 0); }

        // Sati (zatvorena smena) i važeća cena rada zaposlenog na dan prijave
        void Izracunato()
        {
            DateTime prijava = BezSekundi(dtpPrijava.Value);
            txtSati.Text = dtpOdjava.Checked ? ZelEvidencijaPravila.Sati(prijava, BezSekundi(dtpOdjava.Value)).ToString("N2", Sr) : "";
            int? z = IzabranZaposleni();
            if (!z.HasValue || z.Value <= 0) { txtCena.Text = ""; return; }
            var poSatu = ZelEvidencijaPravila.CenaZa(cene, z.Value, true, prijava);
            var poVagonu = ZelEvidencijaPravila.CenaZa(cene, z.Value, false, prijava);
            var delovi = new List<string>();
            if (poSatu != null) delovi.Add(poSatu.Cena.ToString("#,##0.00##", Sr) + " po satu");
            if (poVagonu != null) delovi.Add(poVagonu.Cena.ToString("#,##0.00##", Sr) + " po vagonu");
            txtCena.Text = delovi.Count == 0 ? "nema važeće cene" : string.Join(" · ", delovi);
        }

        void Rezim(bool izmena)
        {
            menjam = izmena;
            foreach (var c in new Control[] { cboZaposleni, dtpPrijava, dtpOdjava, txtTrain, txtNapomena }) c.Enabled = izmena;
            btnNovi.Enabled = !izmena;
            btnIzmeni.Enabled = !izmena && model.Id > 0;
            btnSacuvaj.Enabled = izmena;
            btnOtkazi.Enabled = izmena;
            btnOdjavi.Enabled = !izmena && model.Id > 0 && model.Otvorena;
            btnObrisi.Enabled = !izmena && model.Id > 0;
            btnOsvezi.Enabled = !izmena;
            chkOtvorene.Enabled = txtPretraga.Enabled = dgvSpisak.Enabled = !izmena;
            if (izmena) lblIzabran.Text = model.Id > 0 ? "Izmena smene " + model.Id : "Nova smena";
        }

        #endregion

        #region Radnje

        void Novi()
        {
            if (menjam) return;
            model = new ZelSmena { Prijava = BezSekundi(DateTime.Now) };
            punim = true;
            try { dgvSpisak.ClearSelection(); } finally { punim = false; }
            menjam = true;
            PostaviPolja();
            Rezim(true);
            lblPoruka.Text = "";
            cboZaposleni.Focus();
        }

        void Otkazi()
        {
            int id = model.Id;
            Prikazi(id > 0 ? spisak.FirstOrDefault(x => x.Id == id) : spisak.FirstOrDefault(x => x.Id == IzabraniID()));
            if (id == 0) IzaberiRed(model.Id > 0 ? model.Id : (int?)null);
        }

        // Vrednosti iz polja u kopiju modela; null i poruka kad unos nije ispravan
        ZelSmena Procitaj()
        {
            var m = model.Kopija();
            int? z = IzabranZaposleni();
            if (z == -1) { Poruka("Zaposleni: izaberite vrednost sa liste."); cboZaposleni.Focus(); return null; }
            m.ZaposleniID = z ?? 0;
            m.Prijava = BezSekundi(dtpPrijava.Value);
            m.Odjava = dtpOdjava.Checked ? BezSekundi(dtpOdjava.Value) : (DateTime?)null;
            string t = txtTrain.Text.Trim();
            int train;
            if (t == "") m.TrainID = null;
            else if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out train) && train > 0) m.TrainID = train;
            else { Poruka("Train: unesite broj Train-a (ceo broj veći od nule)."); txtTrain.Focus(); return null; }
            m.Napomena = txtNapomena.Text;
            return m;
        }

        void Sacuvaj()
        {
            if (!menjam) return;
            var m = Procitaj();
            if (m == null) return;
            ZelSmena sacuvana = null;
            if (!Radi(() => sacuvana = ZelEvidencijaServis.Sacuvaj(m))) return;
            PosleUpisa(sacuvana, "Podaci su sačuvani.");
        }

        // Odjava izabrane otvorene smene sadašnjim vremenom (sat servera ograničava 15 min unapred)
        void Odjavi()
        {
            if (menjam || model.Id <= 0 || !model.Otvorena) return;
            var m = model.Kopija();
            m.Odjava = BezSekundi(DateTime.Now);
            ZelSmena sacuvana = null;
            if (!Radi(() => sacuvana = ZelEvidencijaServis.Sacuvaj(m))) return;
            PosleUpisa(sacuvana, "Podaci su sačuvani.");
        }

        void PosleUpisa(ZelSmena sacuvana, string poruka)
        {
            menjam = false;
            model = sacuvana;
            if (!Radi(UcitajSpisak)) return;
            // Smena van spiska (npr. zatvorena uz „Samo otvorene“) ostaje prikazana
            if (spisak.All(x => x.Id != sacuvana.Id)) Prikazi(sacuvana);
            lblPoruka.Text = poruka;
        }

        void Obrisi()
        {
            if (menjam || model.Id <= 0) return;
            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Obrisati izabrani red?", "Obriši smenu")) return;
            int id = model.Id; byte[] verzija = model.RowVersion;
            if (!Radi(() => ZelEvidencijaServis.Obrisi(id, verzija))) return;
            model = new ZelSmena();
            Radi(UcitajSpisak);
            lblPoruka.Text = "Red je obrisan.";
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
                // Nova smena sa Train-om koji više ne postoji: unos ostaje, ispravlja se Train
                if (menjam && model.Id == 0) return false;
                if (menjam) Rezim(false);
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
                MessageBox.Show(this, ZelEvidencijaServis.Poruka(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
