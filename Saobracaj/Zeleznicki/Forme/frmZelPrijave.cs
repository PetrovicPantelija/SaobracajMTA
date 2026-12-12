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
    // Prijava mašinovođe (Amtegra ZelPrijaveHome, 104; staro frmPrijavaMasinovodje, unos sa tableta). Ručni unos u programu, Izvor WEB.
    // Prijava: zaposleni bez otvorene prijave, lokomotiva, vreme, stanica, Train. Odjava zatvara otvorenu prijavu zaposlenog (lokomotiva iz prijave).
    // Izabrana otvorena prijava -> „Odjavi“ priprema odjavu. Bez brojila i goriva (O-11). Levo spisak (poslednjih 500 ili samo otvorene), desno unos.
    public class frmZelPrijave : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");
        const int Kolona = 230, Razmak = 16, Levo = 16;

        Button btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnOdjavi, btnObrisi, btnOsvezi;
        Label lblNaslov, lblPoruka;

        CheckBox chkOtvorene;
        TextBox txtPretraga;
        DataGridView dgvSpisak;
        DataTable tabela;

        Panel pnlDetalji;
        Label lblIzabran, lblAudit, lblVrsta, lblVreme, lblZaposleni, lblLokomotiva, lblLokomotivaHint, lblStanica, lblTrain, lblIzvor, lblPar, lblNapomena;
        ComboBox cboVrsta, cboZaposleni, cboLokomotiva, cboStanica;
        DateTimePicker dtpVreme;
        TextBox txtTrain, txtIzvor, txtPar, txtNapomena;

        List<ZelPrijava> spisak = new List<ZelPrijava>();
        ZelPrijava model = new ZelPrijava();
        List<ZelLokomotivaIzbor> lokomotive = new List<ZelLokomotivaIzbor>();
        DataTable zaposleni, stanice;
        bool menjam, punim;

        public frmZelPrijave()
        {
            Text = "Prijava mašinovođe";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1360, 720);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblIzabran.Font = SavaTheme.SubtitleFont;
            foreach (var l in new[] { lblIzabran, lblPoruka }) l.ForeColor = SavaTheme.Text;
            txtTrain.TextAlign = HorizontalAlignment.Right;
            // Tema ne menja izgled onemogućenog glavnog dugmeta: Sačuvaj van izmene je sivo, ne plavo
            btnSacuvaj.EnabledChanged += (s, e) =>
            {
                btnSacuvaj.BackColor = btnSacuvaj.Enabled ? SavaTheme.Primary : SavaTheme.Line;
                btnSacuvaj.ForeColor = btnSacuvaj.Enabled ? Color.White : SavaTheme.Label;
            };
            Load += (s, e) => { if (!Radi(() => { UcitajSifarnike(); UcitajSpisak(); })) Prikazi(null); };
        }

        #region Izgled

        static Label Oznaka(string tekst) { return new Label { Text = tekst, AutoSize = true }; }

        static ComboBox Izbor()
        {
            return new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
        }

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
            lblNaslov = new Label { Text = "Prijava mašinovođe", AutoSize = true };
            var dugmad = new[] { btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnOdjavi, btnObrisi, btnOsvezi };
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
            chkOtvorene = new CheckBox { Text = "Samo otvorene prijave", AutoSize = true, Location = new Point(0, 8) };
            var lblPretraga = Oznaka("Pretraga");
            txtPretraga = new TextBox { Width = 200 };
            gore.Controls.AddRange(new Control[] { chkOtvorene, lblPretraga, txtPretraga });
            gore.Layout += (s, e) =>
            {
                lblPretraga.Location = new Point(chkOtvorene.Right + 24, 11);
                txtPretraga.Location = new Point(lblPretraga.Right + 8, 6);
            };
            dgvSpisak = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None, AllowUserToResizeRows = false
            };
            dgvSpisak.RowTemplate.MinimumHeight = SavaTheme.GridRowHeight;
            levo.Controls.Add(dgvSpisak);
            levo.Controls.Add(gore);
            podela.Panel1.Controls.Add(levo);

            // Desno: unos
            pnlDetalji = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 0, 12, 12) };
            lblIzabran = new Label { AutoSize = false, Height = 24, AutoEllipsis = true };
            lblAudit = new Label { AutoSize = false, Height = 18, ForeColor = SavaTheme.Label, AutoEllipsis = true };
            lblVrsta = Oznaka("Vrsta"); lblVreme = Oznaka("Vreme *"); lblZaposleni = Oznaka("Zaposleni *"); lblLokomotiva = Oznaka("Lokomotiva *");
            lblStanica = Oznaka("Stanica *"); lblTrain = Oznaka("Train"); lblIzvor = Oznaka("Izvor"); lblPar = Oznaka("Uparena prijava / odjava"); lblNapomena = Oznaka("Napomena");
            lblLokomotivaHint = new Label { AutoSize = false, ForeColor = SavaTheme.Label, Font = new Font("Segoe UI", 8f), Text = "Lokomotiva se uzima iz otvorene prijave zaposlenog." };
            cboVrsta = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            cboVrsta.Items.AddRange(new object[] { new ZelIzbor(ZelPrijavePravila.Prijava, "Prijava"), new ZelIzbor(ZelPrijavePravila.Odjava, "Odjava") });
            dtpVreme = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy. HH:mm" };
            cboZaposleni = Izbor(); cboLokomotiva = Izbor(); cboStanica = Izbor();
            txtTrain = new TextBox { MaxLength = 10 };
            txtIzvor = new TextBox { ReadOnly = true };
            txtPar = new TextBox { ReadOnly = true };
            txtNapomena = new TextBox { MaxLength = 200, Multiline = true, Height = 52, ScrollBars = ScrollBars.Vertical };
            pnlDetalji.Controls.AddRange(new Control[] { lblIzabran, lblAudit, lblVrsta, cboVrsta, lblVreme, dtpVreme, lblZaposleni, cboZaposleni, lblLokomotiva, cboLokomotiva,
                lblLokomotivaHint, lblStanica, cboStanica, lblTrain, txtTrain, lblIzvor, txtIzvor, lblPar, txtPar, lblNapomena, txtNapomena });
            pnlDetalji.Resize += (s, e) => Rasporedi();
            podela.Panel2.Controls.Add(pnlDetalji);

            Controls.Add(podela);
            Controls.Add(lblPoruka);
            Controls.Add(traka);
            // Desni deo ima stalnu širinu (dve kolone polja), levi dobija ostatak
            Shown += (s, e) => { try { podela.SplitterDistance = Math.Max(360, podela.Width - (2 * Kolona + Razmak + 2 * Levo + 30)); } catch { } };
            Shown += (s, e) => BeginInvoke((Action)BezOznake);

            btnNovi.Click += (s, e) => Novi();
            btnIzmeni.Click += (s, e) => { if (model.Id > 0 && !menjam) Rezim(true); };
            btnSacuvaj.Click += (s, e) => Sacuvaj();
            btnOtkazi.Click += (s, e) => Otkazi();
            btnOdjavi.Click += (s, e) => Odjavi();
            btnObrisi.Click += (s, e) => Obrisi();
            btnOsvezi.Click += (s, e) => { if (Radi(() => { UcitajSifarnike(); UcitajSpisak(); })) lblPoruka.Text = "Spisak je osvežen."; };
            chkOtvorene.CheckedChanged += (s, e) => { if (!menjam) Radi(UcitajSpisak); };
            txtPretraga.TextChanged += (s, e) => Filtriraj();
            dgvSpisak.SelectionChanged += (s, e) =>
            {
                int? id = IzabraniID();
                if (punim || menjam || !id.HasValue || id == model.Id) return;
                Prikazi(spisak.FirstOrDefault(p => p.Id == id.Value));
            };
            cboVrsta.SelectedIndexChanged += (s, e) =>
            {
                if (punim) return;
                var v = cboVrsta.SelectedItem as ZelIzbor;
                model.Vrsta = v != null && v.Vrednost == ZelPrijavePravila.Odjava ? ZelPrijavePravila.Odjava : ZelPrijavePravila.Prijava;
                Rezim(menjam);
            };
        }

        // Raspored polja u dve kolone; oznaka iznad polja
        void Rasporedi()
        {
            if (pnlDetalji == null) return;
            pnlDetalji.SuspendLayout();
            int sirina = 2 * Kolona + Razmak, x2 = Levo + Kolona + Razmak;
            int y = 8 + pnlDetalji.AutoScrollPosition.Y;
            lblIzabran.SetBounds(Levo, y, sirina, 24); y += 26;
            lblAudit.SetBounds(Levo, y, sirina, 18); y += 28;
            // Polje počinje ispod oznake (visina oznake zavisi od fonta teme)
            int oz = lblVrsta.Height + 2;
            Action<Label, Control, int, int, int> polje = (l, c, x, yy, w) => { l.Location = new Point(x, yy); c.Location = new Point(x, yy + oz); c.Width = w; };

            polje(lblVrsta, cboVrsta, Levo, y, Kolona); polje(lblVreme, dtpVreme, x2, y, Kolona); y += oz + cboVrsta.Height + 12;
            polje(lblZaposleni, cboZaposleni, Levo, y, Kolona); polje(lblLokomotiva, cboLokomotiva, x2, y, Kolona);
            int dole = y + oz + cboZaposleni.Height;
            bool odjava = model.Vrsta == ZelPrijavePravila.Odjava;
            lblLokomotivaHint.Visible = odjava;
            if (odjava)
            {
                int h = TextRenderer.MeasureText(lblLokomotivaHint.Text, lblLokomotivaHint.Font, new Size(Kolona, int.MaxValue), TextFormatFlags.WordBreak).Height + 2;
                lblLokomotivaHint.SetBounds(x2, dole + 2, Kolona, h);
                dole += h + 2;
            }
            y = dole + 12;
            polje(lblStanica, cboStanica, Levo, y, Kolona); polje(lblTrain, txtTrain, x2, y, Kolona); y += oz + cboStanica.Height + 12;
            polje(lblIzvor, txtIzvor, Levo, y, Kolona); polje(lblPar, txtPar, x2, y, Kolona); y += oz + txtIzvor.Height + 12;
            polje(lblNapomena, txtNapomena, Levo, y, sirina);
            lblLokomotiva.Text = odjava ? "Lokomotiva" : "Lokomotiva *";
            pnlDetalji.ResumeLayout();
        }

        // Kolone tabele: zaglavlje, širina (0 = popunjava ostatak), format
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
                    c.DefaultCellStyle.Alignment = f.StartsWith("dd") ? DataGridViewContentAlignment.MiddleLeft : DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        // Polje sa izborom ne prikazuje izabran (plavi) tekst kad nije u fokusu ili je onemogućeno
        void BezOznake()
        {
            foreach (var cb in pnlDetalji.Controls.OfType<ComboBox>())
                if (cb.IsHandleCreated && !cb.Focused && cb.DropDownStyle != ComboBoxStyle.DropDownList) cb.SelectionLength = 0;
        }

        #endregion

        #region Spisak i prikaz

        void UcitajSifarnike()
        {
            zaposleni = ZelPrijaveServis.Zaposleni();
            stanice = ZelTrainServis.Izbor(ZelTrainServis.SifStanice);
            lokomotive = ZelPrijaveServis.Lokomotive();
            Popuni(cboZaposleni, zaposleni.Rows.Cast<DataRow>().Select(r => new ZelIzbor(Convert.ToString(r["ID"], CultureInfo.InvariantCulture), Convert.ToString(r["Naziv"]).Trim())));
            Popuni(cboStanica, stanice.Rows.Cast<DataRow>().Where(r => Convert.ToBoolean(r["Aktivan"]))
                .Select(r => new ZelIzbor(Convert.ToString(r["ID"], CultureInfo.InvariantCulture), Convert.ToString(r["Naziv"]).Trim())));
            Popuni(cboLokomotiva, lokomotive.Where(l => l.Aktivna).Select(l => new ZelIzbor(l.Id.ToString(CultureInfo.InvariantCulture), l.Tekst)));
        }

        static void Popuni(ComboBox cb, IEnumerable<ZelIzbor> stavke)
        {
            cb.Items.Clear();
            cb.Items.AddRange(stavke.Cast<object>().ToArray());
        }

        void UcitajSpisak()
        {
            spisak = ZelPrijaveServis.Prijave(chkOtvorene.Checked, null, null);
            punim = true;
            try
            {
                tabela = new DataTable();
                tabela.Columns.Add("ID", typeof(int)); tabela.Columns.Add("Vrsta"); tabela.Columns.Add("Vreme", typeof(DateTime)); tabela.Columns.Add("Zaposleni");
                tabela.Columns.Add("Lokomotiva"); tabela.Columns.Add("Stanica"); tabela.Columns.Add("Otvorena", typeof(bool)); tabela.Columns.Add("Izvor");
                foreach (var p in spisak)
                    tabela.Rows.Add(p.Id, p.VrstaText, p.Vreme, p.Zaposleni, p.Lokomotiva, p.Stanica, p.Otvorena, p.IzvorText);
                dgvSpisak.DataSource = tabela.DefaultView;
                Kolone(dgvSpisak, "ID", 60, null, "Vrsta", 70, null, "Vreme", 125, "dd.MM.yyyy. HH:mm", "Zaposleni", 0, null, "Lokomotiva", 95, null, "Stanica", 120, null,
                    "Otvorena", 75, null, "Izvor", 60, null);
                Filtriraj();
            }
            finally { punim = false; }
            // Ostaje izabran isti zapis; inače prvi u spisku
            var tekuci = (model.Id > 0 ? spisak.FirstOrDefault(p => p.Id == model.Id) : null) ?? spisak.FirstOrDefault();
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

        void Prikazi(ZelPrijava red)
        {
            model = red == null ? new ZelPrijava() : red.Kopija();
            menjam = false;
            PostaviPolja();
            Rezim(false);
        }

        // Uparena prijava / odjava: kod odjave ID prijave; kod prijave ID i vreme odjave ili „Otvorena“
        string ParText()
        {
            if (model.Vrsta == ZelPrijavePravila.Odjava) return model.PrijavaID.HasValue ? model.PrijavaID.Value.ToString(CultureInfo.InvariantCulture) : "";
            if (model.OdjavaID.HasValue)
                return model.OdjavaID.Value.ToString(CultureInfo.InvariantCulture) + " · " + (model.VremeOdjave.HasValue ? ZelPrijavePravila.Datum(model.VremeOdjave.Value) : "");
            return model.Id > 0 ? "Otvorena" : "";
        }

        void PostaviPolja()
        {
            punim = true;
            try
            {
                bool ima = model.Id > 0;
                lblIzabran.Text = ima ? model.VrstaText + " " + model.Id + " · " + model.Zaposleni + " · " + model.Lokomotiva
                    : menjam ? (model.Vrsta == ZelPrijavePravila.Odjava ? "Nova odjava" : "Nova prijava") : "Izaberite red iz spiska ili napravite novu prijavu";
                lblAudit.Text = !ima ? "" : "kreirao " + model.CreatedBy + ", " + model.CreatedAt.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture)
                    + (model.ModifiedAt.HasValue ? " · izmenio " + model.ModifiedBy + ", " + model.ModifiedAt.Value.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture) : "");
                cboVrsta.SelectedIndex = model.Vrsta == ZelPrijavePravila.Odjava ? 1 : 0;
                dtpVreme.Value = model.Vreme == default(DateTime) ? DateTime.Now : model.Vreme;
                PostaviIzbor(cboZaposleni, model.ZaposleniID > 0 ? model.ZaposleniID : (int?)null, model.Zaposleni);
                PostaviIzbor(cboLokomotiva, model.LokomotivaID > 0 ? model.LokomotivaID : (int?)null,
                    lokomotive.Where(l => l.Id == model.LokomotivaID).Select(l => l.Tekst).FirstOrDefault() ?? model.Lokomotiva);
                PostaviIzbor(cboStanica, model.StanicaID, stanice == null ? model.Stanica : stanice.Rows.Cast<DataRow>()
                    .Where(r => Convert.ToInt32(r["ID"]) == model.StanicaID).Select(r => Convert.ToString(r["Naziv"]).Trim()).FirstOrDefault() ?? model.Stanica);
                txtTrain.Text = model.TrainID.HasValue ? model.TrainID.Value.ToString(CultureInfo.InvariantCulture) : "";
                txtIzvor.Text = model.IzvorText;
                txtPar.Text = ParText();
                txtNapomena.Text = model.Napomena ?? "";
            }
            finally { punim = false; }
        }

        // Neaktivna stavka nije na spisku za izbor, ali postojeća vrednost ostaje
        static void PostaviIzbor(ComboBox cb, int? id, string naziv)
        {
            if (!id.HasValue) { cb.SelectedItem = null; cb.Text = ""; return; }
            string vr = id.Value.ToString(CultureInfo.InvariantCulture);
            var stavka = cb.Items.Cast<ZelIzbor>().FirstOrDefault(i => i.Vrednost == vr);
            if (stavka == null)
            {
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

        // Zaposleni i lokomotiva: kod nove prijave ili odjave i kod prijave bez odjave; odjava nasleđuje od prijave.
        bool OsobaSeMenja { get { return model.Id == 0 || (model.Vrsta == ZelPrijavePravila.Prijava && !model.OdjavaID.HasValue); } }

        void Rezim(bool izmena)
        {
            menjam = izmena;
            cboVrsta.Enabled = izmena && model.Id == 0;
            foreach (var c in new Control[] { dtpVreme, cboStanica, txtTrain, txtNapomena }) c.Enabled = izmena;
            cboZaposleni.Enabled = izmena && OsobaSeMenja;
            cboLokomotiva.Enabled = izmena && OsobaSeMenja && model.Vrsta == ZelPrijavePravila.Prijava;
            btnNovi.Enabled = !izmena;
            btnIzmeni.Enabled = !izmena && model.Id > 0;
            btnSacuvaj.Enabled = izmena;
            btnOtkazi.Enabled = izmena;
            btnOdjavi.Enabled = !izmena && model.Id > 0 && model.Otvorena;
            btnObrisi.Enabled = !izmena && model.Id > 0 && !model.OdjavaID.HasValue;
            btnOsvezi.Enabled = !izmena;
            chkOtvorene.Enabled = txtPretraga.Enabled = dgvSpisak.Enabled = !izmena;
            if (izmena && model.Id > 0) lblIzabran.Text = "Izmena: " + model.VrstaText.ToLowerInvariant() + " " + model.Id;
            else if (izmena) lblIzabran.Text = model.Vrsta == ZelPrijavePravila.Odjava ? "Nova odjava" : "Nova prijava";
            Rasporedi();
            BezOznake();
        }

        #endregion

        #region Radnje

        void Novi()
        {
            if (menjam) return;
            model = new ZelPrijava { Vreme = DateTime.Now };
            punim = true;
            try { dgvSpisak.ClearSelection(); } finally { punim = false; }
            menjam = true;
            PostaviPolja();
            Rezim(true);
            cboZaposleni.Focus();
        }

        // Odjava izabrane otvorene prijave: isti zaposleni, lokomotiva i stanica kao predlog; servis je vezuje za otvorenu prijavu zaposlenog.
        void Odjavi()
        {
            if (menjam || !model.Otvorena || model.Id <= 0) return;
            var izvor = model;
            model = new ZelPrijava
            {
                Vrsta = ZelPrijavePravila.Odjava, ZaposleniID = izvor.ZaposleniID, Zaposleni = izvor.Zaposleni, LokomotivaID = izvor.LokomotivaID, Lokomotiva = izvor.Lokomotiva,
                StanicaID = izvor.StanicaID, Stanica = izvor.Stanica, TrainID = izvor.TrainID, PrijavaID = izvor.Id, Vreme = DateTime.Now
            };
            punim = true;
            try { dgvSpisak.ClearSelection(); } finally { punim = false; }
            menjam = true;
            PostaviPolja();
            Rezim(true);
            dtpVreme.Focus();
        }

        void Otkazi()
        {
            int id = model.Id;
            var red = id > 0 ? spisak.FirstOrDefault(p => p.Id == id) : null;
            if (red == null) { int? izabran = IzabraniID(); red = izabran.HasValue ? spisak.FirstOrDefault(p => p.Id == izabran.Value) : spisak.FirstOrDefault(); }
            Prikazi(red);
            IzaberiRed(model.Id > 0 ? model.Id : (int?)null);
        }

        // Vrednosti iz polja u kopiju modela; null i poruka kad unos nije ispravan
        ZelPrijava Procitaj()
        {
            var m = model.Kopija();
            var vrsta = cboVrsta.SelectedItem as ZelIzbor;
            if (m.Id == 0) m.Vrsta = vrsta != null && vrsta.Vrednost == ZelPrijavePravila.Odjava ? ZelPrijavePravila.Odjava : ZelPrijavePravila.Prijava;
            m.Vreme = new DateTime(dtpVreme.Value.Year, dtpVreme.Value.Month, dtpVreme.Value.Day, dtpVreme.Value.Hour, dtpVreme.Value.Minute, 0);
            int? v;
            if (!Uzmi(cboZaposleni, ZelPrijavePravila.OznakaZaposleni, out v)) return null; m.ZaposleniID = v ?? 0;
            if (!Uzmi(cboLokomotiva, ZelPrijavePravila.OznakaLokomotiva, out v)) return null; m.LokomotivaID = v ?? 0;
            if (!Uzmi(cboStanica, ZelPrijavePravila.OznakaStanica, out v)) return null; m.StanicaID = v;
            string t = txtTrain.Text.Trim();
            int train;
            if (t == "") m.TrainID = null;
            else if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out train) && train > 0) m.TrainID = train;
            else { Poruka("Train: unesite broj Train-a (ceo broj veći od nule)."); txtTrain.Focus(); return null; }
            m.Napomena = txtNapomena.Text;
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

        void Sacuvaj()
        {
            if (!menjam) return;
            var m = Procitaj();
            if (m == null) return;
            ZelPrijava sacuvan = null;
            if (!Radi(() => sacuvan = ZelPrijaveServis.Sacuvaj(m))) return;
            menjam = false;
            model = new ZelPrijava { Id = sacuvan.Id };
            if (!Radi(UcitajSpisak)) return;
            // Sačuvan red nije u spisku (npr. „Samo otvorene“ i sačuvana odjava): prikazuje se posebno
            if (model.Id != sacuvan.Id) Prikazi(sacuvan);
            lblPoruka.Text = "Podaci su sačuvani.";
        }

        void Obrisi()
        {
            if (menjam || model.Id <= 0 || model.OdjavaID.HasValue) return;
            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Obrisati izabrani red?", "Obriši")) return;
            int id = model.Id; byte[] verzija = model.RowVersion;
            if (!Radi(() => ZelPrijaveServis.Obrisi(id, verzija))) return;
            model = new ZelPrijava();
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
                MessageBox.Show(this, ZelPrijaveServis.Poruka(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
