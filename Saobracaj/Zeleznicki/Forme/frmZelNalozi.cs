using Microsoft.Reporting.WinForms;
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
    // Nalog za prevoz. Pravi se iz Train-a (dugme na formi Train ili izbor Train-a ovde): datum od i stanice se predlažu iz Train-a.
    // Levo spisak, desno zaglavlje i tri podtabele: lokomotive, trase i osoblje. Stavke se unose u dijalogu, a čuvaju zajedno sa nalogom.
    // Otvorena za jedan Train prikazuje samo njegove naloge; ako ih nema, odmah počinje nov. Štampa: Izvestaji\rptZelNalog.rdlc.
    public class frmZelNalozi : Form
    {
        readonly int? samoTrain;

        Button btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnStampa, btnObrisi, btnOsvezi;
        Label lblNaslov, lblPoruka, lblIzabran, lblAudit, lblTrain, lblOd, lblDo, lblNapomena, lblOznaka, lblPretraga;
        TextBox txtPretraga, txtNapomena, txtOznaka;
        ComboBox cboTrain;
        DateTimePicker dtpOd, dtpDo;
        Panel pnlZaglavlje;
        DataGridView dgvSpisak;
        Sekcija lokomotive, trase, osoblje;

        DataTable tabela, trainovi, stanice, radnaMesta, zaposleni;
        List<ZelLokomotivaIzbor> sveLokomotive = new List<ZelLokomotivaIzbor>();
        ZelNalog model = new ZelNalog();
        bool menjam, punim;

        // Podtabela: naslov, dugmad i spisak stavki
        class Sekcija
        {
            public readonly Panel Okvir = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 4, 16, 4) };
            public readonly Label Naslov;
            public readonly Button Dodaj = new Button { Text = "Dodaj", Height = 30 }, Izmeni = new Button { Text = "Izmeni", Height = 30 }, Ukloni = new Button { Text = "Ukloni", Height = 30, Tag = "danger" };
            public readonly DataGridView Dgv = Tabela();
            public Sekcija(string naslov)
            {
                Naslov = new Label { Text = naslov, AutoSize = true };
                var gore = new Panel { Dock = DockStyle.Top, Height = 38 };
                gore.Controls.AddRange(new Control[] { Naslov, Dodaj, Izmeni, Ukloni });
                gore.Layout += (s, e) =>
                {
                    Naslov.Location = new Point(0, 9);
                    int x = gore.Width;
                    foreach (var b in new[] { Ukloni, Izmeni, Dodaj }) { x -= b.Width; b.Location = new Point(x, 3); x -= 8; }
                };
                Okvir.Controls.Add(Dgv);
                Okvir.Controls.Add(gore);
            }
            public int Red { get { return Dgv.SelectedRows.Count == 0 ? -1 : Dgv.SelectedRows[0].Index; } }
        }

        public frmZelNalozi() : this(null) { }

        public frmZelNalozi(int? trainId)
        {
            samoTrain = trainId;
            Text = trainId.HasValue ? "Nalozi za prevoz – Train " + trainId.Value.ToString(CultureInfo.InvariantCulture) : "Nalozi za prevoz";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1360, 820);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblIzabran.Font = SavaTheme.SubtitleFont;
            foreach (var l in new[] { lblIzabran, lblPoruka }) l.ForeColor = SavaTheme.Text;
            foreach (var s in new[] { lokomotive, trase, osoblje })
            {
                s.Naslov.Font = SavaTheme.SubtitleFont; s.Naslov.ForeColor = SavaTheme.Text;
                foreach (var b in new[] { s.Dodaj, s.Izmeni, s.Ukloni }) ThemeHelper.SirinaPoTekstu(b);
            }
            // Tema ne menja izgled onemogućenog glavnog dugmeta: Sačuvaj van izmene je sivo, ne plavo
            btnSacuvaj.EnabledChanged += (s, e) =>
            {
                btnSacuvaj.BackColor = btnSacuvaj.Enabled ? SavaTheme.Primary : SavaTheme.Line;
                btnSacuvaj.ForeColor = btnSacuvaj.Enabled ? Color.White : SavaTheme.Label;
            };
            Load += (s, e) =>
            {
                if (!Radi(() => { UcitajSifarnike(); UcitajSpisak(); })) { Prikazi(null); return; }
                if (samoTrain.HasValue && tabela.Rows.Count == 0) Novi();
            };
        }

        #region Izgled

        static DataGridView Tabela()
        {
            var t = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None, AllowUserToResizeRows = false
            };
            t.RowTemplate.MinimumHeight = SavaTheme.GridRowHeight;
            return t;
        }

        void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnNovi = new Button { Text = "Novi", Height = 32 };
            btnIzmeni = new Button { Text = "Izmeni", Height = 32 };
            btnSacuvaj = new Button { Text = "Sačuvaj", Height = 32, Tag = "primary" };
            btnOtkazi = new Button { Text = "Otkaži", Height = 32 };
            btnStampa = new Button { Text = "Štampaj", Height = 32 };
            btnObrisi = new Button { Text = "Obriši", Height = 32, Tag = "danger" };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = "Nalog za prevoz", AutoSize = true };
            var dugmad = new[] { btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnStampa, btnObrisi, btnOsvezi };
            foreach (var b in dugmad) traka.Controls.Add(b);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            foreach (var b in dugmad) ThemeHelper.SirinaPoTekstu(b);
            ThemeHelper.PoredjajLevo(traka, dugmad);
            lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12);

            lblPoruka = new Label { Dock = DockStyle.Bottom, Height = 28, AutoSize = false, Padding = new Padding(20, 6, 20, 0), AutoEllipsis = true };

            var podela = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 6, FixedPanel = FixedPanel.Panel2 };
            var levo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 8, 8, 8) };
            var gore = new Panel { Dock = DockStyle.Top, Height = 40 };
            lblPretraga = new Label { Text = "Pretraga", AutoSize = true };
            txtPretraga = new TextBox { Width = 220 };
            gore.Controls.AddRange(new Control[] { lblPretraga, txtPretraga });
            gore.Layout += (s, e) => { lblPretraga.Location = new Point(0, 11); txtPretraga.Location = new Point(lblPretraga.Right + 8, 6); };
            dgvSpisak = Tabela();
            levo.Controls.Add(dgvSpisak);
            levo.Controls.Add(gore);
            podela.Panel1.Controls.Add(levo);

            // Desno: zaglavlje, pa tri podtabele iste visine
            pnlZaglavlje = new Panel { Dock = DockStyle.Fill };
            lblIzabran = new Label { AutoSize = false, Height = 24, AutoEllipsis = true };
            lblAudit = new Label { AutoSize = false, Height = 18, ForeColor = SavaTheme.Label, AutoEllipsis = true };
            lblTrain = new Label { Text = "Train *", AutoSize = true };
            lblOd = new Label { Text = "Datum od *", AutoSize = true };
            lblDo = new Label { Text = "Datum do", AutoSize = true };
            lblNapomena = new Label { Text = "Napomena", AutoSize = true };
            lblOznaka = new Label { Text = "Interna oznaka", AutoSize = true };
            txtOznaka = new TextBox { ReadOnly = true };   // iz Train-a, ne menja se na nalogu
            cboTrain = ZelNalogDijalog.Izbor();
            dtpOd = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy. HH:mm" };
            dtpDo = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy. HH:mm", ShowCheckBox = true, Checked = false };
            txtNapomena = new TextBox { MaxLength = 1000, Multiline = true, ScrollBars = ScrollBars.Vertical };
            pnlZaglavlje.Controls.AddRange(new Control[] { lblIzabran, lblAudit, lblTrain, cboTrain, lblOd, dtpOd, lblDo, dtpDo, lblOznaka, txtOznaka, lblNapomena, txtNapomena });
            pnlZaglavlje.Layout += (s, e) => Rasporedi();

            lokomotive = new Sekcija("Lokomotive");
            trase = new Sekcija("Trase");
            osoblje = new Sekcija("Radna mesta i osoblje");
            var desno = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
            desno.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            desno.RowStyles.Add(new RowStyle(SizeType.Absolute, 198));
            for (int i = 0; i < 3; i++) desno.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3f));
            desno.Controls.Add(pnlZaglavlje, 0, 0);
            desno.Controls.Add(lokomotive.Okvir, 0, 1);
            desno.Controls.Add(trase.Okvir, 0, 2);
            desno.Controls.Add(osoblje.Okvir, 0, 3);
            podela.Panel2.Controls.Add(desno);

            Controls.Add(podela);
            Controls.Add(lblPoruka);
            Controls.Add(traka);
            Shown += (s, e) => { try { podela.SplitterDistance = Math.Max(340, podela.Width - 800); } catch { } };

            Shown += (s, e) => BeginInvoke((Action)BezOznake);

            btnNovi.Click += (s, e) => Novi();
            btnIzmeni.Click += (s, e) => { if (model.Id > 0 && !menjam) Rezim(true); };
            btnSacuvaj.Click += (s, e) => Sacuvaj();
            btnOtkazi.Click += (s, e) => { int? id = model.Id > 0 ? model.Id : IzabraniID(); Radi(() => Prikazi(id)); };
            btnStampa.Click += (s, e) => Stampaj();
            btnObrisi.Click += (s, e) => Obrisi();
            btnOsvezi.Click += (s, e) => { if (Radi(() => { UcitajSifarnike(); UcitajSpisak(); })) lblPoruka.Text = "Spisak je osvežen."; };
            txtPretraga.TextChanged += (s, e) => Filtriraj();
            dgvSpisak.SelectionChanged += (s, e) =>
            {
                int? id = IzabraniID();
                if (punim || menjam || !id.HasValue || id == model.Id) return;
                Radi(() => Prikazi(id));
            };
            cboTrain.SelectedIndexChanged += (s, e) =>
            {
                if (punim) return;
                PostaviOznaku();
                if (menjam && model.Id == 0) PredloziIzTraina();
            };

            Povezi(lokomotive, UrediLokomotivu, UkloniLokomotivu);
            Povezi(trase, UrediTrasu, i => { model.Trase.RemoveAt(i); return true; });
            Povezi(osoblje, UrediOsoblje, i => { model.Osoblje.RemoveAt(i); return true; });
        }

        void Povezi(Sekcija s, Func<int, bool> uredi, Func<int, bool> ukloni)
        {
            Action<int> otvori = i =>
            {
                if (!menjam) return;
                bool izmenjeno = false;
                Radi(() => izmenjeno = uredi(i));
                if (izmenjeno) { PrikaziStavke(); IzaberiRed(s.Dgv, i < 0 ? s.Dgv.Rows.Count - 1 : i); }
            };
            s.Dodaj.Click += (o, e) => otvori(-1);
            s.Izmeni.Click += (o, e) => { if (s.Red >= 0) otvori(s.Red); };
            s.Dgv.CellDoubleClick += (o, e) => { if (e.RowIndex >= 0) otvori(e.RowIndex); };
            s.Ukloni.Click += (o, e) => { if (menjam && s.Red >= 0 && ukloni(s.Red)) PrikaziStavke(); };
            s.Dgv.SelectionChanged += (o, e) => { if (!punim) DugmadStavki(); };
        }

        void Rasporedi()
        {
            const int levo = 16, razmak = 14;
            int w = pnlZaglavlje.Width - 2 * levo, wd = 190, wt = w - 2 * (wd + razmak);
            lblIzabran.SetBounds(levo, 8, w, 24);
            lblAudit.SetBounds(levo, 32, w, 18);
            int y = 56, oz = lblTrain.Height + 2;
            lblTrain.Location = new Point(levo, y); cboTrain.SetBounds(levo, y + oz, wt, cboTrain.Height);
            lblOd.Location = new Point(levo + wt + razmak, y); dtpOd.SetBounds(lblOd.Left, y + oz, wd, dtpOd.Height);
            lblDo.Location = new Point(lblOd.Left + wd + razmak, y); dtpDo.SetBounds(lblDo.Left, y + oz, wd, dtpDo.Height);
            y += oz + cboTrain.Height + 8;
            lblOznaka.Location = new Point(levo, y); txtOznaka.SetBounds(levo, y + oz, wd, txtOznaka.Height);
            lblNapomena.Location = new Point(levo + wd + razmak, y); txtNapomena.SetBounds(lblNapomena.Left, y + oz, w - wd - razmak, 46);
        }

        static void Kolone(DataGridView dgv, params object[] opis)
        {
            for (int i = 0; i + 1 < opis.Length; i += 2)
            {
                var c = dgv.Columns[(string)opis[i]];
                int w = (int)opis[i + 1];
                c.SortMode = DataGridViewColumnSortMode.NotSortable;
                if (w > 0) c.Width = w;
                else { c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; c.MinimumWidth = 100; }
            }
        }

        #endregion

        #region Spisak i prikaz

        void UcitajSifarnike()
        {
            trainovi = ZelNalogServis.Trainovi();
            stanice = ZelTrainServis.Izbor(ZelTrainServis.SifStanice);
            radnaMesta = ZelNalogServis.RadnaMesta();
            zaposleni = ZelPrijaveServis.Zaposleni();
            sveLokomotive = ZelPrijaveServis.Lokomotive();
            // Zatvoren Train se ne nudi za nov nalog, osim kad je forma otvorena baš za njega
            cboTrain.Items.Clear();
            cboTrain.Items.AddRange(trainovi.Rows.Cast<DataRow>().Where(r => !(bool)r["Zatvoren"] || (int)r["ID"] == samoTrain).Select(r => (object)ZelNalogDijalog.Stavka(r["ID"], r["Naziv"])).ToArray());
        }

        void UcitajSpisak()
        {
            int? tekuci = model.Id > 0 ? model.Id : (int?)null;
            punim = true;
            try
            {
                tabela = new DataTable();
                tabela.Columns.Add("Broj", typeof(int));
                foreach (var k in new[] { "Train", "Interna oznaka", "Relacija", "Datum od", "Vučna" }) tabela.Columns.Add(k);
                foreach (var n in ZelNalogServis.Nalozi(samoTrain))
                    tabela.Rows.Add(n.Id, n.Train, n.InternaOznaka, n.Relacija, ZelNalogPravila.Datum(n.DatumOd), n.VucnaLokomotiva);
                dgvSpisak.DataSource = tabela.DefaultView;
                Kolone(dgvSpisak, "Broj", 50, "Train", 55, "Interna oznaka", 110, "Relacija", 0, "Datum od", 125, "Vučna", 80);
                Filtriraj();
                if (!tekuci.HasValue || tabela.Rows.Cast<DataRow>().All(r => (int)r["Broj"] != tekuci))
                    tekuci = tabela.Rows.Count > 0 ? (int)tabela.Rows[0]["Broj"] : (int?)null;
            }
            finally { punim = false; }
            Prikazi(tekuci);
        }

        void Filtriraj()
        {
            if (tabela == null) return;
            string t = txtPretraga.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            tabela.DefaultView.RowFilter = t == "" ? "" : string.Join(" OR ", tabela.Columns.Cast<DataColumn>().Select(c => "CONVERT([" + c.ColumnName + "], 'System.String') LIKE '%" + t + "%'"));
        }

        int? IzabraniID()
        {
            return dgvSpisak.SelectedRows.Count == 0 ? (int?)null : Convert.ToInt32(dgvSpisak.SelectedRows[0].Cells["Broj"].Value);
        }

        static void IzaberiRed(DataGridView dgv, int i)
        {
            dgv.ClearSelection();
            if (i >= 0 && i < dgv.Rows.Count) dgv.CurrentCell = dgv.Rows[i].Cells.Cast<DataGridViewCell>().First(c => c.Visible);
        }

        void Prikazi(int? id)
        {
            model = id.HasValue ? ZelNalogServis.Nalog(id.Value) : new ZelNalog();
            punim = true;
            try
            {
                var red = dgvSpisak.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => Convert.ToInt32(r.Cells["Broj"].Value) == id);
                IzaberiRed(dgvSpisak, red == null ? -1 : red.Index);
            }
            finally { punim = false; }
            PostaviPolja();
            Rezim(false);
        }

        void PostaviPolja()
        {
            punim = true;
            try
            {
                lblAudit.Text = model.Id == 0 ? "" : "kreirao " + model.CreatedBy + ", " + ZelNalogPravila.Datum(model.CreatedAt)
                    + (model.ModifiedAt.HasValue ? " · izmenio " + model.ModifiedBy + ", " + ZelNalogPravila.Datum(model.ModifiedAt) : "");
                var t = Train(model.TrainID);
                ZelNalogDijalog.Postavi(cboTrain, model.TrainID, t == null ? model.Train : (string)t["Naziv"]);
                dtpOd.Value = model.DatumOd == default(DateTime) ? DateTime.Now : model.DatumOd;
                dtpDo.Value = model.DatumDo ?? dtpOd.Value;
                dtpDo.Checked = model.DatumDo.HasValue;
                txtNapomena.Text = model.Napomena ?? "";
            }
            finally { punim = false; }
            PostaviOznaku();
            PrikaziStavke();
        }

        void PostaviOznaku()
        {
            var t = IzabraniTrain();
            txtOznaka.Text = t == null ? "" : Convert.ToString(t["InternaOznaka"]);
        }

        void PrikaziStavke()
        {
            punim = true;
            try
            {
                var l = new DataTable();
                l.Columns.Add("Lokomotiva"); l.Columns.Add("Vučna", typeof(bool)); l.Columns.Add("Stanica od"); l.Columns.Add("Stanica do");
                foreach (var x in model.Lokomotive) l.Rows.Add(x.Lokomotiva, x.Vucna, x.StanicaOd, x.StanicaDo);
                lokomotive.Dgv.DataSource = l;
                Kolone(lokomotive.Dgv, "Lokomotiva", 170, "Vučna", 65, "Stanica od", 0, "Stanica do", 0);

                var t = new DataTable();
                t.Columns.Add("Trasa"); t.Columns.Add("Relacija"); t.Columns.Add("Polazak"); t.Columns.Add("Dolazak"); t.Columns.Add("Lokomotive"); t.Columns.Add("REŽI", typeof(bool));
                foreach (var x in model.Trase) t.Rows.Add(x.BrojVoza, x.Relacija, x.Polazak, x.Dolazak, ZelNalogPravila.LokomotiveText(model, x), x.Rezi);
                trase.Dgv.DataSource = t;
                Kolone(trase.Dgv, "Trasa", 80, "Relacija", 0, "Polazak", 70, "Dolazak", 75, "Lokomotive", 200, "REŽI", 55);

                var o = new DataTable();
                foreach (var k in new[] { "Radno mesto", "Zaposleni", "Stanica od", "Stanica do" }) o.Columns.Add(k);
                foreach (var x in model.Osoblje) o.Rows.Add(x.RadnoMesto, x.ZaposleniID.HasValue ? x.Zaposleni : "(nije određen)", x.StanicaOd, x.StanicaDo);
                osoblje.Dgv.DataSource = o;
                Kolone(osoblje.Dgv, "Radno mesto", 130, "Zaposleni", 200, "Stanica od", 0, "Stanica do", 0);
            }
            finally { punim = false; }
            DugmadStavki();
        }

        void DugmadStavki()
        {
            foreach (var s in new[] { lokomotive, trase, osoblje })
            {
                s.Dodaj.Enabled = menjam;
                s.Izmeni.Enabled = s.Ukloni.Enabled = menjam && s.Red >= 0;
            }
        }

        void Rezim(bool izmena)
        {
            menjam = izmena;
            bool ima = model.Id > 0;
            lblIzabran.Text = ima ? (izmena ? "Izmena naloga " : "Nalog za prevoz ") + model.Id.ToString(CultureInfo.InvariantCulture) + " · " + model.Relacija
                : izmena ? "Nov nalog za prevoz" : "Izaberite nalog iz spiska ili napravite nov";
            cboTrain.Enabled = izmena && !samoTrain.HasValue;
            foreach (var c in new Control[] { dtpOd, dtpDo, txtNapomena }) c.Enabled = izmena;
            btnNovi.Enabled = btnOsvezi.Enabled = txtPretraga.Enabled = dgvSpisak.Enabled = !izmena;
            btnIzmeni.Enabled = btnStampa.Enabled = btnObrisi.Enabled = !izmena && ima;
            btnSacuvaj.Enabled = btnOtkazi.Enabled = izmena;
            DugmadStavki();
            BezOznake();
        }

        // Polje sa izborom ne prikazuje označen (plavi) tekst kad nije u fokusu ili je onemogućeno
        void BezOznake() { if (cboTrain.IsHandleCreated && !cboTrain.Focused) cboTrain.Select(0, 0); }

        DataRow Train(int id) { return trainovi == null ? null : trainovi.Rows.Cast<DataRow>().FirstOrDefault(r => (int)r["ID"] == id); }

        #endregion

        #region Stavke

        // Train izabran na formi (nov nalog još nije upisan)
        DataRow IzabraniTrain() { int? id = ZelNalogDijalog.Izabran(cboTrain); return id > 0 ? Train(id.Value) : null; }

        void PredloziIzTraina()
        {
            var t = IzabraniTrain();
            if (t == null || t["ETD"] == DBNull.Value) return;
            dtpOd.Value = (DateTime)t["ETD"];
            if (!dtpDo.Checked) { dtpDo.Value = dtpOd.Value; dtpDo.Checked = false; }
        }

        ComboBox Stanica(int id, string naziv, string kolonaTraina)
        {
            var cb = ZelNalogDijalog.Izbor(stanice.Rows.Cast<DataRow>().Where(r => (bool)r["Aktivan"]).Select(r => ZelNalogDijalog.Stavka(r["ID"], r["Naziv"])));
            var t = IzabraniTrain();
            if (id == 0 && t != null)
            {
                id = (int)t[kolonaTraina];
                naziv = stanice.Rows.Cast<DataRow>().Where(r => (int)r["ID"] == id).Select(r => Convert.ToString(r["Naziv"]).Trim()).FirstOrDefault();
            }
            ZelNalogDijalog.Postavi(cb, id, naziv);
            return cb;
        }

        bool UrediLokomotivu(int i)
        {
            var x = i < 0 ? new ZelNalogLokomotiva { Vucna = model.Lokomotive.All(l => !l.Vucna) } : model.Lokomotive[i].Kopija();
            using (var d = new ZelNalogDijalog(i < 0 ? "Nova lokomotiva na nalogu" : "Lokomotiva na nalogu"))
            {
                var cbo = ZelNalogDijalog.Izbor(sveLokomotive.Where(l => l.Aktivna).Select(l => ZelNalogDijalog.Stavka(l.Id, l.Tekst)));
                var izabrana = sveLokomotive.FirstOrDefault(l => l.Id == x.LokomotivaID);
                ZelNalogDijalog.Postavi(cbo, x.LokomotivaID, izabrana == null ? x.Lokomotiva : izabrana.Tekst);
                var chk = new CheckBox { Text = "Vučna lokomotiva", AutoSize = true, Checked = x.Vucna };
                var od = Stanica(x.StanicaOdID, x.StanicaOd, "Stanica1ID");
                var @do = Stanica(x.StanicaDoID, x.StanicaDo, "Stanica3ID");
                d.Dodaj("Lokomotiva *", cbo); d.Dodaj(null, chk); d.Dodaj("Stanica od *", od); d.Dodaj("Stanica do *", @do);
                d.Provera = () =>
                {
                    int id = ZelNalogDijalog.Izabran(cbo) ?? 0, a = ZelNalogDijalog.Izabran(od) ?? 0, b = ZelNalogDijalog.Izabran(@do) ?? 0;
                    if (id <= 0) return "Izaberite lokomotivu sa liste.";
                    if (a <= 0 || b <= 0) return "Izaberite stanicu od i stanicu do sa liste.";
                    if (model.Lokomotive.Where((l, k) => k != i).Any(l => l.LokomotivaID == id)) return "Ta lokomotiva je već na nalogu.";
                    return null;
                };
                if (d.ShowDialog(this) != DialogResult.OK) return false;
                int stara = x.LokomotivaID;
                x.LokomotivaID = ZelNalogDijalog.Izabran(cbo).Value;
                var nova = sveLokomotive.FirstOrDefault(l => l.Id == x.LokomotivaID);
                if (nova != null) x.Lokomotiva = nova.Broj;
                x.Vucna = chk.Checked;
                x.StanicaOdID = ZelNalogDijalog.Izabran(od).Value; x.StanicaOd = od.Text.Trim();
                x.StanicaDoID = ZelNalogDijalog.Izabran(@do).Value; x.StanicaDo = @do.Text.Trim();
                // Vučna je samo jedna: nova preuzima oznaku
                if (x.Vucna) foreach (var l in model.Lokomotive) l.Vucna = false;
                if (i < 0) model.Lokomotive.Add(x);
                else
                {
                    model.Lokomotive[i] = x;
                    // Zamenjena lokomotiva se menja i na trasama naloga
                    if (stara != x.LokomotivaID)
                        foreach (var t in model.Trase.Where(t => t.Lokomotive.Remove(stara))) t.Lokomotive.Add(x.LokomotivaID);
                }
                return true;
            }
        }

        bool UkloniLokomotivu(int i)
        {
            var x = model.Lokomotive[i];
            var na = model.Trase.Where(t => t.Lokomotive.Contains(x.LokomotivaID)).Select(t => t.BrojVoza).ToList();
            if (na.Count > 0)
            {
                Poruka("Lokomotiva " + x.Lokomotiva + " vozi na trasi " + string.Join(", ", na) + ". Prvo je skinite sa trase.");
                return false;
            }
            model.Lokomotive.RemoveAt(i);
            return true;
        }

        bool UrediTrasu(int i)
        {
            if (model.Lokomotive.Count == 0) { Poruka("Prvo dodajte lokomotivu, pa trasu na kojoj ona vozi."); return false; }
            var x = i < 0 ? new ZelNalogTrasa() : model.Trase[i].Kopija();
            var izbor = ZelNalogServis.Trase(dtpOd.Value, dtpDo.Checked ? dtpDo.Value : (DateTime?)null);
            if (x.TrasaID > 0 && izbor.All(t => t.TrasaID != x.TrasaID)) izbor.Insert(0, x);
            if (izbor.Count == 0) { Poruka("Za period naloga nema važećih ni odobrenih ad hoc trasa. Proverite datume naloga i formu Trase."); return false; }
            using (var d = new ZelNalogDijalog(i < 0 ? "Nova trasa na nalogu" : "Trasa na nalogu"))
            {
                Func<ZelNalogTrasa, string> tekst = t => t.BrojVoza + " · " + t.Relacija + (t.Polazak == "" ? "" : " · " + t.Polazak + "–" + t.Dolazak);
                var cbo = ZelNalogDijalog.Izbor(izbor.Select(t => ZelNalogDijalog.Stavka(t.TrasaID, tekst(t))));
                ZelNalogDijalog.Postavi(cbo, x.TrasaID, tekst(x));
                var lista = new CheckedListBox { CheckOnClick = true, IntegralHeight = false, Height = 110, Font = SavaTheme.FieldFont };
                foreach (var l in model.Lokomotive)
                    lista.Items.Add(l.Lokomotiva + (l.Vucna ? " (vučna)" : ""), i < 0 ? l.Vucna || model.Lokomotive.Count == 1 : x.Lokomotive.Contains(l.LokomotivaID));
                var chk = new CheckBox { Text = "REŽI vožnja", AutoSize = true, Checked = x.Rezi };
                d.Dodaj("Trasa *", cbo); d.Dodaj("Lokomotive koje voze na trasi *", lista); d.Dodaj(null, chk);
                d.Provera = () => (ZelNalogDijalog.Izabran(cbo) ?? 0) <= 0 ? "Izaberite trasu sa liste." : lista.CheckedItems.Count == 0 ? "Označite bar jednu lokomotivu." : null;
                if (d.ShowDialog(this) != DialogResult.OK) return false;
                int id = ZelNalogDijalog.Izabran(cbo).Value;
                var nova = izbor.First(t => t.TrasaID == id).Kopija();
                nova.Rezi = chk.Checked;
                nova.Lokomotive = lista.CheckedIndices.Cast<int>().Select(k => model.Lokomotive[k].LokomotivaID).ToList();
                if (i < 0) model.Trase.Add(nova); else model.Trase[i] = nova;
                return true;
            }
        }

        bool UrediOsoblje(int i)
        {
            var x = i < 0 ? new ZelNalogOsoblje() : model.Osoblje[i].Kopija();
            using (var d = new ZelNalogDijalog(i < 0 ? "Novo radno mesto na nalogu" : "Radno mesto na nalogu"))
            {
                var mesto = ZelNalogDijalog.Izbor(radnaMesta.Rows.Cast<DataRow>().Where(r => (bool)r["Aktivan"]).Select(r => ZelNalogDijalog.Stavka(r["ID"], r["Naziv"])));
                ZelNalogDijalog.Postavi(mesto, x.RadnoMestoID, x.RadnoMesto);
                var covek = ZelNalogDijalog.Izbor(zaposleni.Rows.Cast<DataRow>().Select(r => ZelNalogDijalog.Stavka(r["ID"], r["Naziv"])));
                ZelNalogDijalog.Postavi(covek, x.ZaposleniID ?? 0, x.Zaposleni);
                var od = Stanica(x.StanicaOdID, x.StanicaOd, "Stanica1ID");
                var @do = Stanica(x.StanicaDoID, x.StanicaDo, "Stanica3ID");
                d.Dodaj("Radno mesto *", mesto); d.Dodaj("Zaposleni (može i kasnije)", covek); d.Dodaj("Stanica od *", od); d.Dodaj("Stanica do *", @do);
                d.Provera = () =>
                {
                    if ((ZelNalogDijalog.Izabran(mesto) ?? 0) <= 0) return "Izaberite radno mesto sa liste.";
                    if (ZelNalogDijalog.Izabran(covek) == -1) return "Izaberite zaposlenog sa liste ili ostavite prazno.";
                    if ((ZelNalogDijalog.Izabran(od) ?? 0) <= 0 || (ZelNalogDijalog.Izabran(@do) ?? 0) <= 0) return "Izaberite stanicu od i stanicu do sa liste.";
                    return null;
                };
                if (d.ShowDialog(this) != DialogResult.OK) return false;
                x.RadnoMestoID = ZelNalogDijalog.Izabran(mesto).Value; x.RadnoMesto = mesto.Text.Trim();
                x.ZaposleniID = ZelNalogDijalog.Izabran(covek); x.Zaposleni = covek.Text.Trim();
                x.StanicaOdID = ZelNalogDijalog.Izabran(od).Value; x.StanicaOd = od.Text.Trim();
                x.StanicaDoID = ZelNalogDijalog.Izabran(@do).Value; x.StanicaDo = @do.Text.Trim();
                if (i < 0) model.Osoblje.Add(x); else model.Osoblje[i] = x;
                return true;
            }
        }

        #endregion

        #region Radnje

        void Novi()
        {
            if (menjam) return;
            model = new ZelNalog { TrainID = samoTrain ?? 0 };
            punim = true;
            try { dgvSpisak.ClearSelection(); } finally { punim = false; }
            PostaviPolja();
            Rezim(true);
            PredloziIzTraina();
            if (samoTrain.HasValue) dtpOd.Focus(); else cboTrain.Focus();
        }

        static DateTime BezSekundi(DateTime d) { return new DateTime(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0); }

        void Sacuvaj()
        {
            if (!menjam) return;
            int? train = ZelNalogDijalog.Izabran(cboTrain);
            if ((train ?? 0) <= 0) { Poruka("Izaberite Train sa liste."); cboTrain.Focus(); return; }
            model.TrainID = train.Value;
            model.DatumOd = BezSekundi(dtpOd.Value);
            model.DatumDo = dtpDo.Checked ? BezSekundi(dtpDo.Value) : (DateTime?)null;
            model.Napomena = txtNapomena.Text;
            int id = 0;
            if (!Radi(() => id = ZelNalogServis.Sacuvaj(model))) return;
            model = new ZelNalog { Id = id };
            if (Radi(UcitajSpisak)) lblPoruka.Text = "Nalog " + id.ToString(CultureInfo.InvariantCulture) + " je sačuvan.";
        }

        void Obrisi()
        {
            if (menjam || model.Id <= 0) return;
            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Obrisati nalog za prevoz " + model.Id + " sa lokomotivama, trasama i osobljem?", "Obriši nalog")) return;
            int id = model.Id; byte[] verzija = model.RowVersion;
            if (!Radi(() => ZelNalogServis.Obrisi(id, verzija))) return;
            model = new ZelNalog();
            if (Radi(UcitajSpisak)) lblPoruka.Text = "Nalog je obrisan.";
        }

        void Stampaj()
        {
            if (menjam || model.Id <= 0) return;
            var nedostaje = ZelNalogPravila.Nedostaje(model);
            if (nedostaje.Count > 0 && !Saobracaj.Servis.SERDijalog.Potvrdi(this, "Nalog nije potpun:\n– " + string.Join("\n– ", nedostaje) + "\n\nOtvoriti štampu ipak?", "Štampa naloga")) return;
            int id = model.Id;
            Radi(() => ZelNalogStampa.Otvori(this, id));
        }

        void Poruka(string tekst) { MessageBox.Show(this, tekst, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); }

        // Radnja sa kursorom čekanja; greška se prikazuje. Kad je zapis u međuvremenu izmenjen ili obrisan, spisak se ponovo učitava.
        bool Radi(Action radnja)
        {
            lblPoruka.Text = "";
            Cursor.Current = Cursors.WaitCursor;
            try { radnja(); return true; }
            catch (DBConcurrencyException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                menjam = false;
                try { UcitajSpisak(); } catch { }
                return false;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException) { Poruka(ex.Message); return false; }
            catch (Exception ex)
            {
                MessageBox.Show(this, ZelNalogServis.Poruka(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            finally { Cursor.Current = Cursors.Default; }
        }

        #endregion
    }

    // Mali dijalog za stavku naloga: polja jedno ispod drugog, „U redu“ i „Otkaži“. Provera vraća poruku ili null.
    public class ZelNalogDijalog : Form
    {
        const int Sirina = 460;
        readonly List<KeyValuePair<Label, Control>> redovi = new List<KeyValuePair<Label, Control>>();
        readonly Button btnOk = new Button { Text = "U redu", Height = 32, Tag = "primary" }, btnOtkazi = new Button { Text = "Otkaži", Height = 32 };
        public Func<string> Provera;

        public ZelNalogDijalog(string naslov)
        {
            Text = naslov;
            Font = new Font("Segoe UI", 9f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = ShowIcon = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(Sirina + 40, 300);
            btnOk.Click += (s, e) =>
            {
                string poruka = Provera == null ? null : Provera();
                if (poruka != null) { MessageBox.Show(this, poruka, Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                DialogResult = DialogResult.OK;
            };
            btnOtkazi.Click += (s, e) => DialogResult = DialogResult.Cancel;
        }

        public void Dodaj(string oznaka, Control polje)
        {
            var l = oznaka == null ? null : new Label { Text = oznaka, AutoSize = true };
            if (l != null) Controls.Add(l);
            Controls.Add(polje);
            redovi.Add(new KeyValuePair<Label, Control>(l, polje));
        }

        protected override void OnLoad(EventArgs e)
        {
            Controls.Add(btnOk); Controls.Add(btnOtkazi);
            ThemeHelper.Apply(this);
            // Raspored posle teme, jer visina polja zavisi od njenog fonta
            int y = 16;
            foreach (var r in redovi)
            {
                if (r.Key != null) { r.Key.Location = new Point(20, y); y += r.Key.Height + 2; }
                r.Value.Location = new Point(20, y);
                if (!(r.Value is CheckBox)) r.Value.Width = Sirina;
                y += r.Value.Height + 12;
                var cb = r.Value as ComboBox;
                if (cb != null) cb.SelectionLength = 0;
            }
            y += 6;
            ThemeHelper.SirinaPoTekstu(btnOk); ThemeHelper.SirinaPoTekstu(btnOtkazi);
            btnOtkazi.Location = new Point(20 + Sirina - btnOtkazi.Width, y);
            btnOk.Location = new Point(btnOtkazi.Left - 8 - btnOk.Width, y);
            ClientSize = new Size(Sirina + 40, y + btnOk.Height + 16);
            CenterToParent();
            base.OnLoad(e);
        }

        #region Polje sa izborom

        internal static ZelIzbor Stavka(object id, object naziv) { return new ZelIzbor(Convert.ToString(id, CultureInfo.InvariantCulture), Convert.ToString(naziv).Trim()); }

        internal static ComboBox Izbor(IEnumerable<ZelIzbor> stavke = null)
        {
            var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown };
            if (stavke != null) cb.Items.AddRange(stavke.Cast<object>().ToArray());
            return Saobracaj.Pomocni.ComboPretraga.Ukljuci(cb);
        }

        // Postojeća vrednost ostaje i kad više nije na spisku za izbor (neaktivna)
        internal static void Postavi(ComboBox cb, int id, string naziv)
        {
            if (id <= 0) { cb.SelectedItem = null; cb.Text = ""; return; }
            string vr = id.ToString(CultureInfo.InvariantCulture);
            var stavka = cb.Items.Cast<ZelIzbor>().FirstOrDefault(i => i.Vrednost == vr);
            if (stavka == null) { stavka = new ZelIzbor(vr, naziv ?? "#" + vr); cb.Items.Add(stavka); }
            cb.SelectedItem = stavka;
        }

        // Izabrana vrednost ili null; tekst koji nije na spisku daje -1
        internal static int? Izabran(ComboBox cb)
        {
            string tekst = cb.Text.Trim();
            if (tekst == "") return null;
            var stavka = cb.SelectedItem as ZelIzbor;
            if (stavka == null || !string.Equals(stavka.Tekst, tekst, StringComparison.CurrentCultureIgnoreCase))
                stavka = cb.Items.Cast<ZelIzbor>().FirstOrDefault(i => string.Equals(i.Tekst, tekst, StringComparison.CurrentCultureIgnoreCase));
            return stavka == null ? -1 : int.Parse(stavka.Vrednost, CultureInfo.InvariantCulture);
        }

        #endregion
    }

    // Šifarnik Radna mesta (mašinovođa, pregledač, manevrista, vozovođa…)
    public static class ZelNalogSifarnici
    {
        public static ZelSifarnikOpis RadnaMesta()
        {
            return new ZelSifarnikOpis
            {
                Tabela = "ZelRadnaMesta",
                Naslov = "Radna mesta",
                Polja = {
                    new ZelPolje { Kolona = "Naziv", Oznaka = "Naziv", Obavezno = true, MaxDuzina = 50 },
                    new ZelPolje { Kolona = "Redosled", Oznaka = "Redosled", Tip = ZelTip.Ceo, Min = 1, Max = 999 },
                    new ZelPolje { Kolona = "isActive", Oznaka = "Aktivno", Tip = ZelTip.DaNe, Podrazumevano = true }
                },
                UpitSpiska = "SELECT ID, Naziv, Redosled, isActive AS [Aktivno] FROM dbo.ZelRadnaMesta ORDER BY ISNULL(Redosled,2147483647), Naziv"
            };
        }
    }

    // Štampa naloga: Izvestaji\rptZelNalog.rdlc, ugrađeni resurs, A4 uspravno. Skupovi podataka: Zaglavlje (jedan red), Lokomotive, Trase, Osoblje.
    public static class ZelNalogStampa
    {
        public const string Izvestaj = "Saobracaj.Izvestaji.rptZelNalog.rdlc";

        public static DataTable[] Tabele(ZelNalog n, string firma, byte[] logo)
        {
            var z = new DataTable("Zaglavlje");
            z.Columns.Add("Firma"); z.Columns.Add("Logo", typeof(byte[]));
            foreach (var k in new[] { "Naslov", "Train", "InternaOznaka", "Relacija", "DatumOd", "DatumDo", "Napomena", "Izdao" }) z.Columns.Add(k);
            z.Rows.Add(firma ?? "", logo, "NALOG ZA PREVOZ br. " + n.Id.ToString(CultureInfo.InvariantCulture), n.Train, n.InternaOznaka, n.Relacija,
                ZelNalogPravila.Datum(n.DatumOd), ZelNalogPravila.Datum(n.DatumDo), n.Napomena ?? "", n.CreatedBy);

            var l = Prazna("Lokomotive", "RB", "Lokomotiva", "Vucna", "Od", "Do");
            foreach (var x in n.Lokomotive) l.Rows.Add(l.Rows.Count + 1, x.Lokomotiva, x.Vucna ? "DA" : "", x.StanicaOd, x.StanicaDo);
            var t = Prazna("Trase", "RB", "Trasa", "Relacija", "Polazak", "Dolazak", "Lokomotive", "Rezi");
            foreach (var x in n.Trase) t.Rows.Add(t.Rows.Count + 1, x.BrojVoza, x.Relacija, x.Polazak, x.Dolazak, ZelNalogPravila.LokomotiveText(n, x), x.Rezi ? "REŽI" : "");
            var o = Prazna("Osoblje", "RB", "RadnoMesto", "Zaposleni", "Od", "Do", "Potpis");
            foreach (var x in n.Osoblje) o.Rows.Add(o.Rows.Count + 1, x.RadnoMesto, x.Zaposleni, x.StanicaOd, x.StanicaDo, "");
            return new[] { z, l, t, o };
        }

        static DataTable Prazna(string naziv, params string[] kolone)
        {
            var dt = new DataTable(naziv);
            foreach (var k in kolone) dt.Columns.Add(k);
            return dt;
        }

        public static void Postavi(LocalReport r, int nalogId)
        {
            var t = Tabele(ZelNalogServis.Nalog(nalogId), Saobracaj.MainLeget.PrijemIOtpremaKamiona.PregledacIzvestaji.NazivFirme(), Saobracaj.MainLeget.PrijemIOtpremaKamiona.PregledacIzvestaji.Logo());
            r.ReportEmbeddedResource = Izvestaj;
            r.DisplayName = "Nalog za prevoz " + nalogId.ToString(CultureInfo.InvariantCulture);
            r.DataSources.Clear();
            foreach (var d in t) r.DataSources.Add(new ReportDataSource(d.TableName, d));
        }

        // Prozor sa izveštajem: pregled pa štampa ili PDF iz trake izveštaja
        public static void Otvori(IWin32Window vlasnik, int nalogId)
        {
            var f = new Form { Text = "Nalog za prevoz " + nalogId, Size = new Size(1000, 900), StartPosition = FormStartPosition.CenterParent, ShowIcon = false, BackColor = Color.White };
            var rv = new ReportViewer { Dock = DockStyle.Fill };
            f.Controls.Add(rv);
            f.Load += (s, e) =>
            {
                try
                {
                    rv.Reset();
                    rv.ProcessingMode = ProcessingMode.Local;
                    Postavi(rv.LocalReport, nalogId);
                    rv.SetDisplayMode(DisplayMode.PrintLayout);
                    rv.ZoomMode = ZoomMode.PageWidth;
                    rv.RefreshReport();
                }
                catch (Exception ex) { MessageBox.Show(f, ZelNalogServis.Poruka(ex), f.Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            f.Show(vlasnik);
        }
    }
}
