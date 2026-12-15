using GMap.NET;
using GMap.NET.MapProviders;
using GMap.NET.WindowsForms;
using Saobracaj.Theme;
using Saobracaj.Zeleznicki.Podaci;
using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Zeleznicki.Forme
{
    // Pregled železničkog saobraćaja (Amtegra PregledZeleznickogHome -> FleetDashboardView Kind=Rail, 055/062). SAMO PREGLED: ne piše u bazu.
    // Tabovi kao u Amtegri: Pregled (sažetak, karta, U prevozu, KPI, Sledeći polasci, Stanje vozova, Aktivnost službe), Polasci (lista, osa, karta),
    // Tok vozova (kolona po statusu) i Izveštaji (Vozovi, Kontejneri; 4 ili 12 nedelja). Klik na Train otvara panel sa koracima, podacima i istorijom.
    // Izvor su tabele modula (Train, TrainList, teretnice, istorija, lokomotive), ne radni nalozi Terminala; pravila su u ZelPregledPravila.
    // Učitavanje po tabu (pri prvom otvaranju), „Osveži“ ponovo učitava izabrani tab, a podaci se osvežavaju i sami na 5 minuta.
    public class frmZelPregled : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");
        static readonly Font Polu9 = new Font("Segoe UI Semibold", 9f);
        static readonly Font Polu10 = new Font("Segoe UI Semibold", 10f);
        static readonly Font Broj20 = new Font("Segoe UI Semibold", 20f);
        static readonly Font Mali = new Font("Segoe UI", 8.5f);
        static readonly Color Zavrseno = ColorTranslator.FromHtml("#8A99A8");

        // Zaglavlje
        Button btnOsvezi;
        Label lblNaslov, lblUcitavanje, lblPozdrav, lblDatum, lblPoruka;
        TabControl tabovi;
        TabPage tabPregled, tabPolasci, tabTok, tabIzvestaji;

        // Pregled
        Label lblSazetak;
        readonly Kpi[] kpi = new Kpi[5];
        GMapControl mapa;
        Legenda legMapa;
        Lista lstTransit, lstSledeci, lstSpremnost, lstAktivnost;
        Kartica karTransit;
        Brojaci brSpremnost;

        // Polasci
        Button[] cipPrikaz, cipPeriod, cipStanje, cipOsaDana, cipOsaPrikaz, cipKarta;
        Panel pnlLista, pnlOsa, pnlKarta;
        Control[] grupeLista, grupeOsa, grupeKarta;
        TextBox txtPretragaPolasci;
        DataGridView dgvPolasci, dgvOsa;
        Label lblPolasciBroj;
        Label lblOsaRaspon, lblBezVremena;
        Osa osa;
        Legenda legOsa;
        GMapControl mapa2;
        Legenda legMapa2;
        Lista lstTransit2;
        Kartica karTransit2;

        // Tok vozova
        Label lblTokNaslov;
        TextBox txtPretragaTok;
        Panel pnlTabla;

        // Izveštaji
        Button[] cipIzvestaj, cipNedelja;
        readonly Kpi[] stat = new Kpi[4];
        Grafikon grafikon;
        Kartica karGrafikon;
        DataGridView dgvIzvestaj;

        // Panel Train-a
        Panel pnlDetalj;
        Label lblDetaljNaslov, lblDetaljPod, lblDetaljGreska;
        Koraci koraci;
        PodaciTraina podaci;
        Lista lstIstorija;

        // Stanje
        ZelPregledPodaci pregled, polasci, osaPodaci, tok, izvestaj;
        string prikaz = "lista", period = "danas", filterStanja = "svi", filterKarte = "svi", izvestajKljuc = "vozovi", osaPrikaz = "osa";
        int osaDana = 1, nedelja = 12, tik;
        DateTime osaOd;
        int? izabran;
        readonly Timer sat = new Timer { Interval = 60000 };

        public frmZelPregled()
        {
            Text = "Pregled železničkog saobraćaja";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1360, 860);
            MinimumSize = new Size(1100, 700);
            // Podloga karte (OpenStreetMap) traži TLS 1.2 (isto kao Mreža)
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
            GMapProvider.UserAgent = "SaobracajMTA";
            GMaps.Instance.Mode = AccessMode.ServerAndCache;
            NapraviKontrole();
            ThemeHelper.Apply(this);
            PosleTeme();
            Load += (s, e) => UcitajTab();
            sat.Tick += (s, e) =>
            {
                // Linija „sada“ se pomera svakog minuta; podaci izabranog taba se osvežavaju na 5 minuta
                if (++tik % 5 == 0) UcitajTab(true);
                else if (osa != null) osa.Invalidate();
            };
            Shown += (s, e) => { Uklopi(mapa); Uklopi(mapa2); sat.Start(); };
            FormClosed += (s, e) => { sat.Stop(); sat.Dispose(); };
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

        static void Kolona(DataGridView t, string ime, string zaglavlje, int sirina, bool desno = false, string format = null)
        {
            var k = new DataGridViewTextBoxColumn { Name = ime, HeaderText = zaglavlje, Width = sirina, SortMode = DataGridViewColumnSortMode.Automatic };
            if (desno) { k.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight; k.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight; }
            if (format != null) k.DefaultCellStyle.Format = format;
            t.Columns.Add(k);
        }

        static Button Cip(string tekst)
        {
            var b = new Button { Text = tekst, Height = 30, AutoSize = false };
            b.Width = TextRenderer.MeasureText(tekst, SavaTheme.ButtonFontSemibold).Width + 24;
            return b;
        }

        // Grupa filtera: oznaka iznad, kontrole (čipovi, polje) u redu ispod; grupe idu u traku filtera koja se prelama kad nema mesta
        static Panel Grupa(string oznaka, params Control[] kontrole)
        {
            var p = new Panel { Height = 58, Margin = new Padding(0, 0, 18, 0) };
            p.Controls.Add(new Label { Text = oznaka ?? "", AutoSize = true, Location = new Point(0, 2) });
            int x = 0;
            foreach (var c in kontrole)
            {
                c.Location = new Point(x, 25);
                p.Controls.Add(c);
                x += c.Width + 4;
            }
            p.Width = Math.Max(x - 4, TextRenderer.MeasureText(oznaka ?? "", SavaTheme.LabelFont).Width + 4);
            return p;
        }

        static FlowLayoutPanel TrakaFiltera()
        {
            return new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Padding = new Padding(8, 2, 8, 2) };
        }

        // Izabrani čip: svetla pozadina zaglavlja, tamni okvir, polu-masna slova; ostali beli sa sivim okvirom
        static void Oznaci(Button[] grupa, Button izabrano)
        {
            foreach (var b in grupa)
            {
                bool da = b == izabrano;
                b.BackColor = da ? SavaTheme.GridHeader : SavaTheme.White;
                b.ForeColor = SavaTheme.Text;
                b.Font = da ? SavaTheme.ButtonFontSemibold : SavaTheme.ButtonFont;
                b.FlatAppearance.BorderColor = da ? SavaTheme.Night : SavaTheme.FieldBorder;
            }
        }

        static void Uklopi(GMapControl m)
        {
            if (m.Tag is RectLatLng && m.Visible && m.Width > 0 && m.Height > 0) m.SetZoomToFitRect((RectLatLng)m.Tag);
        }

        static GMapControl Karta()
        {
            var m = new GMapControl
            {
                Dock = DockStyle.Fill, MapProvider = OpenStreetMapProvider.Instance, MinZoom = 4, MaxZoom = 17, Zoom = 7, Position = new PointLatLng(44.0, 20.9),
                DragButton = MouseButtons.Left, ShowCenter = false, CanDragMap = true, MarkersEnabled = true
            };
            m.Overlays.Add(new GMapOverlay("vozovi"));
            // Okvir Train-ova se ponovo primenjuje kad karta dobije pravu veličinu (prvo crtanje je pre rasporeda forme)
            m.SizeChanged += (s, e) => Uklopi(m);
            m.VisibleChanged += (s, e) => Uklopi(m);
            return m;
        }

        void NapraviKontrole()
        {
            // Toolbar: samo Osveži (pregled ne menja podatke)
            var traka = new Panel { Dock = DockStyle.Top };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = "Pregled železničkog saobraćaja", AutoSize = true };
            lblUcitavanje = new Label { Text = "Učitavanje pregleda…", AutoSize = true, Visible = false };
            traka.Controls.Add(btnOsvezi);
            traka.Controls.Add(lblNaslov);
            traka.Controls.Add(lblUcitavanje);
            ThemeHelper.Toolbar(traka);
            ThemeHelper.SirinaPoTekstu(btnOsvezi);
            ThemeHelper.PoredjajLevo(traka, btnOsvezi);

            var zaglavlje = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(20, 4, 20, 0) };
            lblPozdrav = new Label { AutoSize = true, Location = new Point(20, 4) };
            lblDatum = new Label { AutoSize = true, Location = new Point(20, 30) };
            zaglavlje.Controls.Add(lblPozdrav);
            zaglavlje.Controls.Add(lblDatum);

            lblPoruka = new Label { Dock = DockStyle.Bottom, Height = 28, AutoSize = false, Padding = new Padding(20, 6, 20, 0), AutoEllipsis = true };

            NapraviDetalj();

            tabovi = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 5) };
            tabPregled = new TabPage("Pregled") { BackColor = SavaTheme.Surface };
            tabPolasci = new TabPage("Polasci") { BackColor = SavaTheme.Surface };
            tabTok = new TabPage("Tok vozova") { BackColor = SavaTheme.Surface };
            tabIzvestaji = new TabPage("Izveštaji") { BackColor = SavaTheme.Surface };
            tabovi.TabPages.AddRange(new[] { tabPregled, tabPolasci, tabTok, tabIzvestaji });
            NapraviPregled();
            NapraviPolaske();
            NapraviTok();
            NapraviIzvestaje();

            var sadrzaj = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 0) };
            sadrzaj.Controls.Add(tabovi);

            Controls.Add(sadrzaj);
            Controls.Add(pnlDetalj);
            Controls.Add(lblPoruka);
            Controls.Add(zaglavlje);
            Controls.Add(traka);

            btnOsvezi.Click += (s, e) => UcitajTab();
            Resize += (s, e) => pnlDetalj.Width = Math.Max(320, Math.Min(390, ClientSize.Width / 3));
            tabovi.SelectedIndexChanged += (s, e) => { lblPoruka.Text = ""; UcitajTab(false, true); };
        }

        void NapraviPregled()
        {
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8, 8, 8, 8) };
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 104));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 46));

            lblSazetak = new Label { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            t.Controls.Add(lblSazetak, 0, 0);

            var redKpi = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Margin = new Padding(0) };
            for (int i = 0; i < 5; i++)
            {
                redKpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
                kpi[i] = new Kpi { Dock = DockStyle.Fill, Margin = new Padding(i == 0 ? 0 : 6, 4, i == 4 ? 0 : 6, 6) };
                redKpi.Controls.Add(kpi[i], i, 0);
            }
            t.Controls.Add(redKpi, 0, 1);

            var gore = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
            gore.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            gore.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            var karMapa = new Kartica { Naslov = "Stanje na karti", Napomena = "prema planu i statusima, ne uživo", Dock = DockStyle.Fill, Margin = new Padding(0, 6, 6, 6) };
            mapa = Karta();
            legMapa = new Legenda { Dock = DockStyle.Bottom, Height = 26 };
            karMapa.Controls.Add(mapa);
            karMapa.Controls.Add(legMapa);
            gore.Controls.Add(karMapa, 0, 0);
            karTransit = new Kartica { Naslov = "U prevozu", Dock = DockStyle.Fill, Margin = new Padding(6, 6, 0, 6) };
            lstTransit = new Lista { Dock = DockStyle.Fill, Visina = 50, Prazno = "Nema vozova u prevozu." };
            var btnKarta = new Button { Text = "Otvori kartu", Height = 28 };
            karTransit.Controls.Add(lstTransit);
            karTransit.DugmeDesno(btnKarta);
            gore.Controls.Add(karTransit, 1, 0);
            t.Controls.Add(gore, 0, 2);

            var dole = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
            for (int i = 0; i < 3; i++) dole.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            var karSledeci = new Kartica { Naslov = "Sledeći polasci", Dock = DockStyle.Fill, Margin = new Padding(0, 6, 6, 0) };
            lstSledeci = new Lista { Dock = DockStyle.Fill, LevoSirina = 92 };
            var btnSvi = new Button { Text = "Svi polasci", Height = 28 };
            karSledeci.Controls.Add(lstSledeci);
            karSledeci.DugmeDesno(btnSvi);
            var karStanje = new Kartica { Naslov = "Stanje vozova", Dock = DockStyle.Fill, Margin = new Padding(6, 6, 6, 0) };
            brSpremnost = new Brojaci { Dock = DockStyle.Top, Height = 40 };
            lstSpremnost = new Lista { Dock = DockStyle.Fill, LevoSirina = 120, Prazno = "Nema vozova za prikaz." };
            karStanje.Controls.Add(lstSpremnost);
            karStanje.Controls.Add(brSpremnost);
            var karAktivnost = new Kartica { Naslov = "Aktivnost službe", Napomena = "istorija Train-a danas", Dock = DockStyle.Fill, Margin = new Padding(6, 6, 0, 0) };
            lstAktivnost = new Lista { Dock = DockStyle.Fill, LevoSirina = 44 };
            karAktivnost.Controls.Add(lstAktivnost);
            dole.Controls.Add(karSledeci, 0, 0);
            dole.Controls.Add(karStanje, 1, 0);
            dole.Controls.Add(karAktivnost, 2, 0);
            t.Controls.Add(dole, 0, 3);
            tabPregled.Controls.Add(t);

            foreach (var l in new[] { lstTransit, lstSledeci, lstSpremnost, lstAktivnost }) l.Izabrano += Izaberi;
            btnKarta.Click += (s, e) => { filterKarte = "svi"; prikaz = "karta"; tabovi.SelectedTab = tabPolasci; PrikaziPolaske(); };
            btnSvi.Click += (s, e) => { prikaz = "lista"; tabovi.SelectedTab = tabPolasci; PrikaziPolaske(); };
        }

        void NapraviPolaske()
        {
            var filter = TrakaFiltera();
            cipPrikaz = new[] { Cip("Polasci"), Cip("Osa"), Cip("Karta") };
            filter.Controls.Add(Grupa("Prikaz", cipPrikaz));

            cipPeriod = new[] { Cip("Danas"), Cip("Sutra"), Cip("Nedelja") };
            cipStanje = new[] { Cip("Svi"), Cip("Na putu"), Cip("Uskoro"), Cip("Završeno") };
            txtPretragaPolasci = new TextBox { Width = 220 };
            grupeLista = new Control[] { Grupa("Period", cipPeriod), Grupa("Stanje", cipStanje), Grupa("Pretraga polaska", txtPretragaPolasci) };

            var btnNazad = Cip("‹"); var btnNapred = Cip("›"); var btnDanas = Cip("Danas");
            btnNazad.Width = btnNapred.Width = 34;
            lblOsaRaspon = new Label { AutoSize = false, Size = new Size(176, 30), TextAlign = ContentAlignment.MiddleCenter };
            cipOsaDana = new[] { Cip("Dan"), Cip("3 dana"), Cip("Nedelja") };
            cipOsaPrikaz = new[] { Cip("Osa"), Cip("Spisak") };
            grupeOsa = new Control[] { Grupa("Raspon", btnNazad, lblOsaRaspon, btnNapred, btnDanas), Grupa("Osa", cipOsaDana), Grupa("Prikaz ose", cipOsaPrikaz) };

            cipKarta = new[] { Cip("Svi"), Cip("Danas"), Cip("Na putu") };
            grupeKarta = new Control[] { Grupa("Karta", cipKarta) };
            foreach (var g in grupeLista.Concat(grupeOsa).Concat(grupeKarta)) filter.Controls.Add(g);

            // Lista polazaka
            pnlLista = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 8) };
            dgvPolasci = Tabela();
            Kolona(dgvPolasci, "Train", "Train", 76);
            Kolona(dgvPolasci, "Tip", "Tip prevoza", 140);
            Kolona(dgvPolasci, "ETD", "Vreme polaska", 128, false, "dd.MM.yyyy HH:mm");
            Kolona(dgvPolasci, "Relacija", "Relacija", 220);
            Kolona(dgvPolasci, "Kola", "Kola", 56, true);
            Kolona(dgvPolasci, "Kontejneri", "Kontejneri", 84, true);
            Kolona(dgvPolasci, "TrainList", "TrainList", 146);
            Kolona(dgvPolasci, "Teretnice", "Teretnice", 120);
            Kolona(dgvPolasci, "Status", "Status", 130);
            Kolona(dgvPolasci, "Stanje", "Stanje", 84);
            Kolona(dgvPolasci, "Za", "Do polaska", 130);
            dgvPolasci.Columns["Relacija"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            dgvPolasci.Columns["Relacija"].MinimumWidth = 200;
            lblPolasciBroj = new Label { Dock = DockStyle.Bottom, Height = 24, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
            pnlLista.Controls.Add(dgvPolasci);
            pnlLista.Controls.Add(lblPolasciBroj);

            // Osa
            pnlOsa = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 8), Visible = false };
            osa = new Osa { Dock = DockStyle.Fill };
            dgvOsa = Tabela();
            dgvOsa.Visible = false;
            Kolona(dgvOsa, "Vreme", "Vreme", 130, false, "dd.MM.yyyy HH:mm");
            Kolona(dgvOsa, "Train", "Train", 90);
            Kolona(dgvOsa, "Vrsta", "Vrsta", 140);
            Kolona(dgvOsa, "Opis", "Opis", 560);
            Kolona(dgvOsa, "Stanje", "Stanje", 130);
            lblBezVremena = new Label { Dock = DockStyle.Bottom, Height = 24, AutoSize = false, AutoEllipsis = true };
            legOsa = new Legenda { Dock = DockStyle.Bottom, Height = 26 };
            legOsa.Stavke.Add(new KeyValuePair<Color, string>(SavaTheme.Night, "Planirano"));
            legOsa.Stavke.Add(new KeyValuePair<Color, string>(SavaTheme.Primary, "U toku"));
            legOsa.Stavke.Add(new KeyValuePair<Color, string>(SavaTheme.FieldBorder, "Čeka TrainList"));
            legOsa.Stavke.Add(new KeyValuePair<Color, string>(Zavrseno, "Završeno"));
            legOsa.Stavke.Add(new KeyValuePair<Color, string>(SavaTheme.Label, "◆ TrainList uvezen"));
            legOsa.Stavke.Add(new KeyValuePair<Color, string>(SavaTheme.GridHeader, "Teretnice (od – do)"));
            pnlOsa.Controls.Add(osa);
            pnlOsa.Controls.Add(dgvOsa);
            pnlOsa.Controls.Add(lblBezVremena);
            pnlOsa.Controls.Add(legOsa);

            // Karta
            pnlKarta = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 8), Visible = false };
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            var karMapa2 = new Kartica { Naslov = "Stanje na karti", Napomena = "prema planu i statusima, ne uživo", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
            mapa2 = Karta();
            legMapa2 = new Legenda { Dock = DockStyle.Bottom, Height = 26 };
            karMapa2.Controls.Add(mapa2);
            karMapa2.Controls.Add(legMapa2);
            karTransit2 = new Kartica { Naslov = "U prevozu", Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };
            lstTransit2 = new Lista { Dock = DockStyle.Fill, Visina = 50, Prazno = "Nema vozova u prevozu." };
            karTransit2.Controls.Add(lstTransit2);
            t.Controls.Add(karMapa2, 0, 0);
            t.Controls.Add(karTransit2, 1, 0);
            pnlKarta.Controls.Add(t);

            tabPolasci.Controls.Add(pnlLista);
            tabPolasci.Controls.Add(pnlOsa);
            tabPolasci.Controls.Add(pnlKarta);
            tabPolasci.Controls.Add(filter);

            for (int i = 0; i < cipPrikaz.Length; i++)
            {
                string k = new[] { "lista", "osa", "karta" }[i];
                cipPrikaz[i].Click += (s, e) => { prikaz = k; PrikaziPolaske(); };
            }
            for (int i = 0; i < cipPeriod.Length; i++)
            {
                string k = new[] { "danas", "sutra", "nedelja" }[i];
                cipPeriod[i].Click += (s, e) => { period = k; polasci = null; PrikaziPolaske(); };
            }
            for (int i = 0; i < cipStanje.Length; i++)
            {
                string k = new[] { "svi", "na-putu", "uskoro", "zavrseno" }[i];
                cipStanje[i].Click += (s, e) => { filterStanja = k; PopuniPolaske(); };
            }
            for (int i = 0; i < cipOsaDana.Length; i++)
            {
                int d = new[] { 1, 3, 7 }[i];
                cipOsaDana[i].Click += (s, e) => { osaDana = d; osaPodaci = null; PrikaziPolaske(); };
            }
            for (int i = 0; i < cipOsaPrikaz.Length; i++)
            {
                string k = new[] { "osa", "spisak" }[i];
                cipOsaPrikaz[i].Click += (s, e) => { osaPrikaz = k; PopuniOsu(); };
            }
            for (int i = 0; i < cipKarta.Length; i++)
            {
                string k = new[] { "svi", "danas", "na-putu" }[i];
                cipKarta[i].Click += (s, e) => { filterKarte = k; PopuniKartu2(); };
            }
            btnNazad.Click += (s, e) => { osaOd = PocetakOse().AddDays(-osaDana); osaPodaci = null; PrikaziPolaske(); };
            btnNapred.Click += (s, e) => { osaOd = PocetakOse().AddDays(osaDana); osaPodaci = null; PrikaziPolaske(); };
            btnDanas.Click += (s, e) => { osaOd = Danas(); osaPodaci = null; PrikaziPolaske(); };
            txtPretragaPolasci.TextChanged += (s, e) => PopuniPolaske();
            dgvPolasci.CellClick += (s, e) => KlikURedu(dgvPolasci, e.RowIndex);
            dgvOsa.CellClick += (s, e) => KlikURedu(dgvOsa, e.RowIndex);
            osa.Izabrano += Izaberi;
            lstTransit2.Izabrano += Izaberi;
        }

        void NapraviTok()
        {
            var filter = new Panel { Dock = DockStyle.Top, Height = 92, Padding = new Padding(8, 0, 8, 0) };
            lblTokNaslov = new Label { AutoSize = true, Location = new Point(8, 6) };
            filter.Controls.Add(lblTokNaslov);
            filter.Controls.Add(new Label { Text = "Pretraga voza", AutoSize = true, Location = new Point(8, 36) });
            txtPretragaTok = new TextBox { Location = new Point(8, 57), Width = 260 };
            filter.Controls.Add(txtPretragaTok);
            pnlTabla = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8, 4, 8, 8) };
            tabTok.Controls.Add(pnlTabla);
            tabTok.Controls.Add(filter);
            txtPretragaTok.TextChanged += (s, e) => PopuniTok();
            pnlTabla.Resize += (s, e) => RasporediTablu();
        }

        void NapraviIzvestaje()
        {
            var filter = TrakaFiltera();
            cipIzvestaj = new[] { Cip("Vozovi"), Cip("Kontejneri") };
            cipNedelja = new[] { Cip("4 nedelje"), Cip("12 nedelja") };
            filter.Controls.Add(Grupa("Izveštaj", cipIzvestaj));
            filter.Controls.Add(Grupa("Period", cipNedelja));

            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(8, 4, 8, 8) };
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var redStat = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0) };
            for (int i = 0; i < 4; i++)
            {
                redStat.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
                stat[i] = new Kpi { Dock = DockStyle.Fill, Margin = new Padding(i == 0 ? 0 : 6, 0, i == 3 ? 0 : 6, 8) };
                redStat.Controls.Add(stat[i], i, 0);
            }
            t.Controls.Add(redStat, 0, 0);
            t.SetColumnSpan(redStat, 2);
            karGrafikon = new Kartica { Naslov = "Train-ova po nedeljama", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
            grafikon = new Grafikon { Dock = DockStyle.Fill };
            karGrafikon.Controls.Add(grafikon);
            t.Controls.Add(karGrafikon, 0, 1);
            var karTabela = new Kartica { Naslov = "Train-ovi u periodu", Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };
            dgvIzvestaj = Tabela();
            Kolona(dgvIzvestaj, "Train", "Train", 80);
            Kolona(dgvIzvestaj, "Tip", "Tip prevoza", 130);
            Kolona(dgvIzvestaj, "ETD", "Vreme polaska", 120, false, "dd.MM.yyyy HH:mm");
            Kolona(dgvIzvestaj, "Kola", "Kola", 60, true);
            Kolona(dgvIzvestaj, "Kontejneri", "Kontejneri", 85, true);
            Kolona(dgvIzvestaj, "Teretnice", "Teretnice", 120);
            Kolona(dgvIzvestaj, "Status", "Status", 130);
            karTabela.Controls.Add(dgvIzvestaj);
            t.Controls.Add(karTabela, 1, 1);
            tabIzvestaji.Controls.Add(t);
            tabIzvestaji.Controls.Add(filter);

            for (int i = 0; i < cipIzvestaj.Length; i++)
            {
                string k = new[] { "vozovi", "kontejneri" }[i];
                cipIzvestaj[i].Click += (s, e) => { izvestajKljuc = k; PopuniIzvestaj(); };
            }
            for (int i = 0; i < cipNedelja.Length; i++)
            {
                int n = new[] { 4, 12 }[i];
                cipNedelja[i].Click += (s, e) => { nedelja = n; izvestaj = null; UcitajTab(); };
            }
            dgvIzvestaj.CellClick += (s, e) => KlikURedu(dgvIzvestaj, e.RowIndex);
        }

        void NapraviDetalj()
        {
            pnlDetalj = new Panel { Dock = DockStyle.Right, Width = 390, Visible = false, BackColor = SavaTheme.White, Padding = new Padding(16, 8, 12, 8) };
            pnlDetalj.Paint += (s, e) =>
            {
                using (var o = new Pen(SavaTheme.Line)) e.Graphics.DrawLine(o, 0, 0, 0, pnlDetalj.Height);
            };
            var glava = new Panel { Dock = DockStyle.Top, Height = 40 };
            lblDetaljNaslov = new Label { Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            var btnZatvori = new Button { Text = "Zatvori", Height = 32, Dock = DockStyle.Right };
            glava.Controls.Add(lblDetaljNaslov);
            glava.Controls.Add(btnZatvori);
            lblDetaljPod = new Label { Dock = DockStyle.Top, Height = 40, AutoSize = false, AutoEllipsis = true };
            lblDetaljGreska = new Label { Dock = DockStyle.Top, Height = 0, AutoSize = false };
            koraci = new Koraci { Dock = DockStyle.Top, Height = 76 };
            podaci = new PodaciTraina { Dock = DockStyle.Top, Height = 9 * 24 + 12 };
            var lblIst = new Label { Text = "Istorija Train-a", Dock = DockStyle.Top, Height = 28, AutoSize = false, TextAlign = ContentAlignment.BottomLeft };
            lstIstorija = new Lista { Dock = DockStyle.Fill, LevoSirina = 82, Visina = 64, Prazno = "Nema događaja", BezIzbora = true, ViseRedova = true };
            // Redosled dodavanja: popuna prva, pa gornje od najniže ka najvišoj
            pnlDetalj.Controls.Add(lstIstorija);
            pnlDetalj.Controls.Add(lblIst);
            pnlDetalj.Controls.Add(podaci);
            pnlDetalj.Controls.Add(koraci);
            pnlDetalj.Controls.Add(lblDetaljGreska);
            pnlDetalj.Controls.Add(lblDetaljPod);
            pnlDetalj.Controls.Add(glava);
            btnZatvori.Click += (s, e) => { pnlDetalj.Visible = false; izabran = null; OznaciIzabran(); };
            ThemeHelper.SirinaPoTekstu(btnZatvori);
        }

        void PosleTeme()
        {
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblNaslov.ForeColor = SavaTheme.Text;
            lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12);
            lblUcitavanje.Location = new Point(lblNaslov.Location.X + TextRenderer.MeasureText(lblNaslov.Text, lblNaslov.Font).Width + 24, 18);
            lblPozdrav.Font = Polu10; lblPozdrav.ForeColor = SavaTheme.Text;
            lblSazetak.Font = Polu10; lblSazetak.ForeColor = SavaTheme.Text;
            lblTokNaslov.Font = Polu10; lblTokNaslov.ForeColor = SavaTheme.Text;
            lblDetaljNaslov.Font = SavaTheme.SubtitleFont; lblDetaljNaslov.ForeColor = SavaTheme.Text;
            lblDetaljPod.ForeColor = SavaTheme.Text; lblDetaljPod.Font = SavaTheme.FieldFont;
            lblDetaljGreska.ForeColor = SavaTheme.Danger;
            lblOsaRaspon.Font = Polu10; lblOsaRaspon.ForeColor = SavaTheme.Text;
            lblBezVremena.ForeColor = SavaTheme.Text;
            lblPolasciBroj.ForeColor = SavaTheme.Text;
            lblPoruka.ForeColor = SavaTheme.Text;
            tabovi.Font = SavaTheme.FieldFont;
            Oznaci(cipPrikaz, cipPrikaz[0]); Oznaci(cipPeriod, cipPeriod[0]); Oznaci(cipStanje, cipStanje[0]); Oznaci(cipOsaDana, cipOsaDana[0]);
            Oznaci(cipOsaPrikaz, cipOsaPrikaz[0]); Oznaci(cipKarta, cipKarta[0]); Oznaci(cipIzvestaj, cipIzvestaj[0]); Oznaci(cipNedelja, cipNedelja[1]);
        }

        #endregion

        #region Učitavanje

        DateTime Danas()
        {
            var p = pregled ?? polasci ?? osaPodaci ?? tok ?? izvestaj;
            return (p != null ? p.Sada : DateTime.Now).Date;
        }

        DateTime PocetakOse() { return osaOd == default(DateTime) ? Danas() : osaOd; }

        // Učitava izabrani tab; tiho = automatsko osvežavanje (bez poruke o grešci preko postojećih podataka), samoPrazno = samo ako tab još nema podatke
        void UcitajTab(bool tiho = false, bool samoPrazno = false)
        {
            var tab = tabovi.SelectedTab;
            Radi(() =>
            {
                if (tab == tabPregled)
                {
                    if (!samoPrazno || pregled == null) pregled = ZelPregledServis.Ucitaj(ZelPregledPravila.Ponedeljak(DateTime.Now).AddDays(-7), DateTime.Now.Date.AddDays(-1));
                    PopuniPregled();
                }
                else if (tab == tabPolasci)
                {
                    if (!samoPrazno) { polasci = null; osaPodaci = null; if (prikaz == "karta") pregled = null; }
                    PrikaziPolaske();
                }
                else if (tab == tabTok)
                {
                    if (!samoPrazno || tok == null) tok = ZelPregledServis.Ucitaj(DateTime.Now.Date.AddDays(-30), null);
                    PopuniTok();
                }
                else
                {
                    if (!samoPrazno || izvestaj == null) izvestaj = ZelPregledServis.Ucitaj(ZelPregledPravila.Ponedeljci(DateTime.Now, nedelja)[0], null);
                    PopuniIzvestaj();
                }
                Zaglavlje();
            }, tiho);
        }

        bool Radi(Action posao, bool tiho = false)
        {
            Cursor = Cursors.WaitCursor;
            lblUcitavanje.Visible = true;
            lblUcitavanje.Refresh();
            try
            {
                posao();
                if (!tiho) lblPoruka.Text = "";
                return true;
            }
            catch (Exception ex)
            {
                lblPoruka.ForeColor = SavaTheme.Danger;
                lblPoruka.Text = "Pregled trenutno nije dostupan. Pokušajte ponovo. " + ZelTrainServis.Poruka(ex).Replace("\n", " ");
                return false;
            }
            finally
            {
                lblUcitavanje.Visible = false;
                Cursor = Cursors.Default;
            }
        }

        void Zaglavlje()
        {
            var p = pregled ?? polasci ?? osaPodaci ?? tok ?? izvestaj;
            DateTime sada = p != null ? p.Sada : DateTime.Now;
            lblPozdrav.Text = tabovi.SelectedTab == tabPregled
                ? ZelPregledPravila.Pozdrav(sada.Hour) + (string.IsNullOrEmpty(ZelDb.Korisnik) ? "" : ", " + ZelDb.Korisnik)
                : tabovi.SelectedTab.Text;
            lblDatum.Text = sada.ToString("dddd dd.MM.yyyy", Sr) + " · osveženo " + sada.ToString("HH:mm", CultureInfo.InvariantCulture)
                + " · Izvor: Train-ovi, TrainList-e, teretnice i istorija Train-a (bez radnih naloga Terminala).";
        }

        #endregion

        #region Pregled

        void PopuniPregled()
        {
            var s = ZelPregledPravila.Pregled(pregled);
            lblSazetak.Text = s.Naslov;
            for (int i = 0; i < kpi.Length && i < s.Kpi.Count; i++) kpi[i].Postavi(s.Kpi[i].Naslov, ZelPregledPravila.Broj(s.Kpi[i].Vrednost), s.Kpi[i].Pod);
            karTransit.Napomena = ZelPregledPravila.Broj(s.Transit.Count);
            karTransit.Invalidate();
            lstTransit.Postavi(s.Transit);
            lstSledeci.Postavi(s.Sledeci);
            brSpremnost.Postavi(s.Spremnost);
            lstSpremnost.Postavi(s.SpremnostStavke);
            lstAktivnost.Postavi(s.Aktivnost);
            CrtajKartu(mapa, legMapa, ZelPregledPravila.ZaKartu(pregled.Vozovi, "svi", pregled.Sada), pregled);
            OznaciIzabran();
        }

        // Karta: linija od stanice do stanice Train-a (1 → 2 → 3) po koordinatama stanica; boja po stanju. Train bez koordinata ide u „Bez položaja na karti“.
        void CrtajKartu(GMapControl m, Legenda leg, List<ZelPregledVoz> vozovi, ZelPregledPodaci p)
        {
            var sloj = m.Overlays[0];
            sloj.Routes.Clear();
            sloj.Markers.Clear();
            var uPrevozu = new HashSet<int>(ZelPregledPravila.UPrevozu(p.Vozovi, p.Sada).Select(v => v.Id));
            var bez = new List<string>();
            var sve = new List<PointLatLng>();
            var stanice = new HashSet<int>();
            foreach (var v in vozovi.OrderBy(v => v.Id == izabran ? 1 : 0))
            {
                var tacke = new List<PointLatLng>();
                foreach (int id in v.Stanice)
                {
                    ZelPregledStanica st;
                    if (p.Stanice.TryGetValue(id, out st) && st.Lat.HasValue && st.Lon.HasValue)
                    {
                        tacke.Add(new PointLatLng(st.Lat.Value, st.Lon.Value));
                        if (stanice.Add(id))
                            sloj.Markers.Add(new ZelTackaStanice(tacke[tacke.Count - 1], SavaTheme.Night, 8) { ToolTipText = st.Naziv, ToolTipMode = MarkerTooltipMode.OnMouseOver });
                    }
                }
                if (tacke.Count < 2) { bez.Add(v.Broj); continue; }
                Color boja = v.Id == izabran ? SavaTheme.Cyan : ZelPregledPravila.Zavrsen(v) ? Zavrseno : uPrevozu.Contains(v.Id) ? SavaTheme.Primary : SavaTheme.Night;
                float debljina = v.Id == izabran ? 6f : uPrevozu.Contains(v.Id) ? 4f : 3f;
                var olovka = new Pen(Color.FromArgb(220, boja), debljina);
                if (!uPrevozu.Contains(v.Id) && !ZelPregledPravila.Zavrsen(v)) olovka.DashStyle = DashStyle.Dash;
                sloj.Routes.Add(new GMapRoute(tacke, "t" + v.Id.ToString(CultureInfo.InvariantCulture)) { Stroke = olovka });
                sve.AddRange(tacke);
            }
            if (sve.Count > 0)
            {
                double sever = sve.Max(t => t.Lat), jug = sve.Min(t => t.Lat), zapad = sve.Min(t => t.Lng), istok = sve.Max(t => t.Lng);
                double dLat = Math.Max(0.3, (sever - jug) * 0.15), dLng = Math.Max(0.3, (istok - zapad) * 0.15);
                var okvir = RectLatLng.FromLTRB(zapad - dLng, sever + dLat, istok + dLng, jug - dLat);
                m.Tag = okvir;
                m.SetZoomToFitRect(okvir);
            }
            leg.Stavke.Clear();
            leg.Stavke.Add(new KeyValuePair<Color, string>(SavaTheme.Primary, "U prevozu"));
            leg.Stavke.Add(new KeyValuePair<Color, string>(SavaTheme.Night, "Predstoji"));
            leg.Stavke.Add(new KeyValuePair<Color, string>(Zavrseno, "Završeno"));
            leg.Dodatak = bez.Count == 0 ? "Train-ova na karti: " + ZelPregledPravila.Broj(vozovi.Count)
                : "Bez položaja na karti (" + ZelPregledPravila.Broj(bez.Count) + "): " + string.Join(", ", bez.Take(8)) + (bez.Count > 8 ? "…" : "");
            leg.Invalidate();
        }

        #endregion

        #region Polasci

        void PrikaziPolaske()
        {
            Oznaci(cipPrikaz, cipPrikaz[prikaz == "osa" ? 1 : prikaz == "karta" ? 2 : 0]);
            pnlLista.Visible = prikaz == "lista";
            pnlOsa.Visible = prikaz == "osa";
            pnlKarta.Visible = prikaz == "karta";
            foreach (var g in grupeLista) g.Visible = prikaz == "lista";
            foreach (var g in grupeOsa) g.Visible = prikaz == "osa";
            foreach (var g in grupeKarta) g.Visible = prikaz == "karta";
            Radi(() =>
            {
                if (prikaz == "lista")
                {
                    Oznaci(cipPeriod, cipPeriod[period == "sutra" ? 1 : period == "nedelja" ? 2 : 0]);
                    if (polasci == null) polasci = ZelPregledServis.Ucitaj(OdPerioda().AddDays(-1), null);
                    PopuniPolaske();
                }
                else if (prikaz == "osa")
                {
                    Oznaci(cipOsaDana, cipOsaDana[osaDana == 3 ? 1 : osaDana == 7 ? 2 : 0]);
                    if (osaPodaci == null) osaPodaci = ZelPregledServis.Ucitaj(PocetakOse().AddDays(-7), null);
                    PopuniOsu();
                }
                else
                {
                    if (pregled == null) pregled = ZelPregledServis.Ucitaj(ZelPregledPravila.Ponedeljak(DateTime.Now).AddDays(-7), DateTime.Now.Date.AddDays(-1));
                    PopuniKartu2();
                }
                Zaglavlje();
            });
        }

        DateTime OdPerioda()
        {
            DateTime d = Danas();
            return period == "sutra" ? d.AddDays(1) : period == "nedelja" ? ZelPregledPravila.Ponedeljak(d) : d;
        }

        void PopuniPolaske()
        {
            Oznaci(cipStanje, cipStanje[filterStanja == "na-putu" ? 1 : filterStanja == "uskoro" ? 2 : filterStanja == "zavrseno" ? 3 : 0]);
            if (polasci == null) return;
            var redovi = ZelPregledPravila.Polasci(polasci.Vozovi, OdPerioda(), period == "nedelja" ? 7 : 1, polasci.Sada)
                .Where(r => ZelPregledPravila.FilterPolaska(r, filterStanja)).ToList();
            string upit = txtPretragaPolasci.Text.Trim();
            var poId = polasci.Vozovi.ToDictionary(v => v.Id);
            if (upit.Length > 0) redovi = redovi.Where(r => ZelPregledPravila.Pretraga(poId[r.TrainID], upit)).ToList();
            dgvPolasci.Rows.Clear();
            foreach (var r in redovi)
            {
                int i = dgvPolasci.Rows.Add(r.Train, r.Tip, r.ETD, r.Relacija, r.Kola, r.Kontejneri, r.TrainList, r.Teretnice, r.Status, r.StanjeText, r.Za);
                dgvPolasci.Rows[i].Tag = r.TrainID;
            }
            lblPolasciBroj.Text = redovi.Count == 0 ? "Nema vozova za prikaz." : "Polazaka: " + ZelPregledPravila.Broj(redovi.Count);
        }

        void PopuniOsu()
        {
            Oznaci(cipOsaPrikaz, cipOsaPrikaz[osaPrikaz == "spisak" ? 1 : 0]);
            if (osaPodaci == null) return;
            var o = ZelPregledPravila.Osa(osaPodaci.Vozovi, PocetakOse(), osaDana, osaPodaci.Sada);
            lblOsaRaspon.Text = o.Dana == 1 ? o.Od.ToString("ddd dd.MM.yyyy", Sr) : o.Od.ToString("dd.MM.", Sr) + " – " + o.Do.AddDays(-1).ToString("dd.MM.yyyy", Sr);
            osa.Postavi(o);
            osa.Izabran = izabran;
            osa.Visible = osaPrikaz == "osa";
            dgvOsa.Visible = osaPrikaz == "spisak";
            dgvOsa.Rows.Clear();
            foreach (var st in o.Spisak)
            {
                int i = dgvOsa.Rows.Add(st.Od, st.TrainID.ToString(CultureInfo.InvariantCulture), ZelPregledPravila.VrstaText(st.Vrsta), st.Opis, ZelPregledPravila.StanjeText(st.Stanje));
                dgvOsa.Rows[i].Tag = st.TrainID;
            }
            lblBezVremena.Text = o.BezVremena.Count == 0 ? "" : "Bez tačnog vremena (" + ZelPregledPravila.Broj(o.BezVremena.Count) + "): "
                + string.Join(", ", o.BezVremena.Select(b => "Train " + b.Oznaka + " " + b.Od.ToString("dd.MM.", CultureInfo.InvariantCulture)));
        }

        void PopuniKartu2()
        {
            Oznaci(cipKarta, cipKarta[filterKarte == "danas" ? 1 : filterKarte == "na-putu" ? 2 : 0]);
            if (pregled == null) return;
            var s = ZelPregledPravila.Pregled(pregled);
            karTransit2.Napomena = ZelPregledPravila.Broj(s.Transit.Count);
            karTransit2.Invalidate();
            lstTransit2.Postavi(s.Transit);
            CrtajKartu(mapa2, legMapa2, ZelPregledPravila.ZaKartu(pregled.Vozovi, filterKarte, pregled.Sada), pregled);
            OznaciIzabran();
        }

        #endregion

        #region Tok i izveštaji

        void PopuniTok()
        {
            if (tok == null) return;
            var t = ZelPregledPravila.Tok(tok, txtPretragaTok.Text);
            lblTokNaslov.Text = t.Naslov;
            pnlTabla.SuspendLayout();
            foreach (Control c in pnlTabla.Controls.Cast<Control>().ToList()) c.Dispose();
            pnlTabla.Controls.Clear();
            foreach (var k in t.Kolone)
            {
                var kol = new Panel { Width = 250, BackColor = SavaTheme.White, Tag = "kolona" };
                ThemeHelper.Kartica(kol);
                var glava = new Label
                {
                    Text = k.Naziv + "  ·  " + ZelPregledPravila.Broj(k.Ukupno) + (k.Zatvoren ? "  (7 dana)" : ""), Dock = DockStyle.Top, Height = 34, AutoSize = false,
                    Padding = new Padding(10, 0, 4, 0), TextAlign = ContentAlignment.MiddleLeft, Font = Polu9, ForeColor = SavaTheme.Text, BackColor = SavaTheme.GridHeader, AutoEllipsis = true
                };
                var lista = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(6, 6, 0, 6), BackColor = SavaTheme.White };
                foreach (var v in k.Kartice)
                {
                    var kar = new KarticaVoza(v, tok.Sada) { Margin = new Padding(0, 0, 0, 6), Izabrana = v.Id == izabran };
                    kar.Click += (s, e) => Izaberi(((KarticaVoza)s).Voz.Id);
                    lista.Controls.Add(kar);
                }
                if (k.Ukupno > k.Kartice.Count)
                    lista.Controls.Add(new Label { Text = "još " + ZelPregledPravila.Broj(k.Ukupno - k.Kartice.Count), AutoSize = true, ForeColor = SavaTheme.Label, Font = SavaTheme.LabelFont });
                if (k.Kartice.Count == 0)
                    lista.Controls.Add(new Label { Text = "Nema događaja", AutoSize = true, ForeColor = SavaTheme.Label, Font = SavaTheme.LabelFont, Margin = new Padding(4, 6, 0, 0) });
                kol.Controls.Add(lista);
                kol.Controls.Add(glava);
                pnlTabla.Controls.Add(kol);
            }
            RasporediTablu();
            pnlTabla.ResumeLayout();
        }

        void RasporediTablu()
        {
            // Visina kolone ostavlja mesto za vodoravnu traku za pomeranje, da se ne pojavi i uspravna
            int x = pnlTabla.Padding.Left + pnlTabla.AutoScrollPosition.X;
            int visina = Math.Max(200, pnlTabla.Height - pnlTabla.Padding.Vertical - SystemInformation.HorizontalScrollBarHeight - 4);
            foreach (Control c in pnlTabla.Controls)
            {
                c.SetBounds(x, pnlTabla.Padding.Top, 250, visina);
                x += 262;
            }
        }

        void PopuniIzvestaj()
        {
            Oznaci(cipIzvestaj, cipIzvestaj[izvestajKljuc == "kontejneri" ? 1 : 0]);
            Oznaci(cipNedelja, cipNedelja[nedelja == 4 ? 0 : 1]);
            if (izvestaj == null) return;
            var iz = ZelPregledPravila.Izvestaj(izvestaj.Vozovi, izvestaj.Sada.Date, nedelja, izvestajKljuc);
            for (int i = 0; i < stat.Length && i < iz.Statistika.Count; i++) stat[i].Postavi(iz.Statistika[i].Key, iz.Statistika[i].Value, i == 0 ? iz.Naslov.ToLower(Sr) + ", " + ZelPregledPravila.Broj(iz.Nedelja) + " nedelja" : null);
            karGrafikon.Naslov = iz.Naslov + " po nedeljama";
            karGrafikon.Invalidate();
            grafikon.Postavi(iz.Nedelje, iz.Naslov, iz.Sekundarno);
            dgvIzvestaj.Rows.Clear();
            foreach (var v in iz.Vozovi)
            {
                int i = dgvIzvestaj.Rows.Add(v.Broj, v.TipPrevoza, v.ETD, v.Kola, v.Kontejneri, ZelPregledPravila.TeretniceText(v), v.Status);
                dgvIzvestaj.Rows[i].Tag = v.Id;
            }
        }

        #endregion

        #region Panel Train-a

        void KlikURedu(DataGridView t, int red)
        {
            if (red < 0 || red >= t.Rows.Count || !(t.Rows[red].Tag is int)) return;
            Izaberi((int)t.Rows[red].Tag);
        }

        // Klik na Train (lista, tabela, kartica toka, osa): panel sa koracima, podacima i istorijom; Train se ističe na karti i osi
        void Izaberi(int trainId)
        {
            izabran = trainId;
            ZelPregledDetalj d = null;
            string greska = null;
            try { d = ZelPregledServis.Detalj(trainId); if (d == null) greska = "Zapis više ne postoji. Osvežite spisak."; }
            catch (Exception ex) { greska = "Detalji trenutno nisu dostupni. " + ZelTrainServis.Poruka(ex); }
            lblDetaljGreska.Text = greska ?? "";
            lblDetaljGreska.Height = greska == null ? 0 : 40;
            lblDetaljNaslov.Text = d != null ? d.Naslov : "Train " + trainId.ToString(CultureInfo.InvariantCulture);
            lblDetaljPod.Text = d != null ? d.Podnaslov : "";
            koraci.Postavi(d != null ? d.Koraci : new List<ZelPregledKorak>());
            podaci.Postavi(d != null ? d.Podaci : new List<KeyValuePair<string, string>>());
            lstIstorija.Postavi(d == null ? new List<ZelPregledStavka>() : d.Istorija.Select(e => new ZelPregledStavka
            {
                TrainID = e.TrainID, Levo = e.Vreme.ToString("dd.MM. HH:mm", CultureInfo.InvariantCulture), Naslov = ZelPregledPravila.AkcijaText(e.Akcija) + " · " + e.Korisnik,
                Pod = ZelPregledPravila.Skrati(e.Opis, 160)
            }).ToList());
            pnlDetalj.Visible = true;
            OznaciIzabran();
        }

        void OznaciIzabran()
        {
            foreach (var l in new[] { lstTransit, lstSledeci, lstSpremnost, lstAktivnost, lstTransit2 }) { l.Izabran = izabran; l.Invalidate(); }
            if (osa != null) { osa.Izabran = izabran; osa.Invalidate(); }
            foreach (Control kol in pnlTabla.Controls)
                foreach (Control c in kol.Controls)
                    foreach (var k in c.Controls.OfType<KarticaVoza>()) { k.Izabrana = k.Voz.Id == izabran; k.Invalidate(); }
            if (pregled != null)
            {
                if (tabovi.SelectedTab == tabPregled) CrtajKartu(mapa, legMapa, ZelPregledPravila.ZaKartu(pregled.Vozovi, "svi", pregled.Sada), pregled);
                else if (tabovi.SelectedTab == tabPolasci && prikaz == "karta") CrtajKartu(mapa2, legMapa2, ZelPregledPravila.ZaKartu(pregled.Vozovi, filterKarte, pregled.Sada), pregled);
            }
        }

        #endregion

        #region Kontrole prikaza (crtane, bez unosa)

        // Bela kartica sa okvirom, naslovom i napomenom desno (Sava: okvir boje Linija)
        class Kartica : Panel
        {
            public string Naslov, Napomena;
            Button dugme;

            public Kartica()
            {
                BackColor = SavaTheme.White;
                Padding = new Padding(12, 42, 12, 10);
                DoubleBuffered = true;
                ResizeRedraw = true;
            }

            public void DugmeDesno(Button b)
            {
                dugme = b;
                b.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                Controls.Add(b);
                Layout += (s, e) => { ThemeHelper.SirinaPoTekstu(b); b.Height = 28; b.Location = new Point(ClientSize.Width - b.Width - 10, 7); };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                var g = e.Graphics;
                using (var o = new Pen(SavaTheme.Line)) g.DrawRectangle(o, 0, 0, Width - 1, Height - 1);
                int kraj = dugme != null ? dugme.Left - 8 : Width - 12;
                TextRenderer.DrawText(g, Naslov ?? "", SavaTheme.SubtitleFont, new Rectangle(12, 12, Math.Max(0, kraj - 12), 22), SavaTheme.Text,
                    TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                if (!string.IsNullOrEmpty(Napomena))
                {
                    int desno = dugme != null ? dugme.Left - 10 : Width - 12;
                    int levo = 20 + TextRenderer.MeasureText(Naslov ?? "", SavaTheme.SubtitleFont).Width;
                    TextRenderer.DrawText(g, Napomena, SavaTheme.LabelFont, new Rectangle(levo, 13, Math.Max(0, desno - levo), 20), SavaTheme.Label,
                        TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                }
            }
        }

        // KPI kartica: naslov, veliki broj, podnaslov
        class Kpi : Control
        {
            string naslov = "", vrednost = "—", pod = "";
            public Kpi() { DoubleBuffered = true; ResizeRedraw = true; BackColor = SavaTheme.White; }
            public void Postavi(string n, string v, string p) { naslov = n ?? ""; vrednost = v ?? "—"; pod = p ?? ""; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(SavaTheme.White);
                using (var o = new Pen(SavaTheme.Line)) g.DrawRectangle(o, 0, 0, Width - 1, Height - 1);
                var f = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
                TextRenderer.DrawText(g, naslov, SavaTheme.LabelFont, new Rectangle(14, 10, Width - 24, 18), SavaTheme.Label, f);
                TextRenderer.DrawText(g, vrednost, Broj20, new Rectangle(12, 28, Width - 24, 38), SavaTheme.Text, f);
                TextRenderer.DrawText(g, pod, SavaTheme.LabelFont, new Rectangle(14, Height - 26, Width - 24, 18), SavaTheme.Label, f);
            }
        }

        // Lista na kartici: vreme ili oznaka levo, naslov i podnaslov; napredak (procenat koraka) kad postoji. Klik bira Train.
        class Lista : Panel
        {
            List<ZelPregledStavka> stavke = new List<ZelPregledStavka>();
            public int Visina = 44, LevoSirina = 64;
            public string Prazno = "Nema događaja";
            public int? Izabran;
            public bool BezIzbora, ViseRedova;
            int hover = -1;
            public event Action<int> Izabrano;

            public Lista()
            {
                DoubleBuffered = true; ResizeRedraw = true; AutoScroll = true; BackColor = SavaTheme.White;
            }

            public void Postavi(List<ZelPregledStavka> s)
            {
                stavke = s ?? new List<ZelPregledStavka>();
                AutoScrollPosition = Point.Empty;
                AutoScrollMinSize = new Size(0, stavke.Count * Visina);
                Invalidate();
            }

            int Red(int y) { int i = (y - AutoScrollPosition.Y) / Visina; return i >= 0 && i < stavke.Count ? i : -1; }

            protected override void OnScroll(ScrollEventArgs se) { base.OnScroll(se); Invalidate(); }
            protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Invalidate(); }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int r = BezIzbora ? -1 : Red(e.Y);
                Cursor = r >= 0 ? Cursors.Hand : Cursors.Default;
                if (r != hover) { hover = r; Invalidate(); }
            }

            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = -1; Invalidate(); }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                int r = Red(e.Y);
                if (!BezIzbora && r >= 0 && Izabrano != null) Izabrano(stavke[r].TrainID);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(SavaTheme.White);
                if (stavke.Count == 0)
                {
                    TextRenderer.DrawText(g, Prazno, SavaTheme.LabelFont, new Point(2, 6), SavaTheme.Label);
                    return;
                }
                int w = ClientSize.Width;
                var f = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
                for (int i = 0; i < stavke.Count; i++)
                {
                    int y = i * Visina + AutoScrollPosition.Y;
                    if (y + Visina < 0 || y > ClientSize.Height) continue;
                    var s = stavke[i];
                    if (!BezIzbora && (s.TrainID == Izabran || i == hover))
                        using (var b = new SolidBrush(s.TrainID == Izabran ? SavaTheme.SelectedRow : SavaTheme.HoverLight)) g.FillRectangle(b, 0, y, w, Visina - 1);
                    int x = 4;
                    if (s.Procenat.HasValue)
                    {
                        TextRenderer.DrawText(g, ZelPregledPravila.Broj(s.Procenat.Value) + " %", Polu9, new Rectangle(x, y + 8, 56, 18), SavaTheme.Text, f);
                        using (var b = new SolidBrush(SavaTheme.Line)) g.FillRectangle(b, x, y + 30, 52, 6);
                        using (var b = new SolidBrush(s.Stanje == ZelPregledPravila.UToku ? SavaTheme.Primary : SavaTheme.Night))
                            g.FillRectangle(b, x, y + 30, (int)Math.Round(52 * s.Procenat.Value / 100.0), 6);
                        x += 64;
                    }
                    else if (s.Levo != null)
                    {
                        TextRenderer.DrawText(g, s.Levo, Polu9, new Rectangle(x, y + 6, LevoSirina, 18), SavaTheme.Text, f);
                        x += LevoSirina + 8;
                    }
                    int desno = 0;
                    if (!string.IsNullOrEmpty(s.StanjeText))
                    {
                        desno = Math.Min(w / 2, TextRenderer.MeasureText(s.StanjeText, SavaTheme.LabelFont).Width + 8);
                        TextRenderer.DrawText(g, s.StanjeText, SavaTheme.LabelFont, new Rectangle(w - desno - 4, y + 7, desno, 18), SavaTheme.Label, f | TextFormatFlags.Right);
                    }
                    TextRenderer.DrawText(g, s.Naslov ?? "", Polu9, new Rectangle(x, y + 6, Math.Max(0, w - x - desno - 8), 18), SavaTheme.Text, f);
                    TextRenderer.DrawText(g, s.Pod ?? "", SavaTheme.LabelFont, new Rectangle(x, y + 25, Math.Max(0, w - x - 6), Visina - 28), SavaTheme.Label,
                        ViseRedova ? TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding : f);
                    using (var o = new Pen(SavaTheme.GridLine)) g.DrawLine(o, 0, y + Visina - 1, w, y + Visina - 1);
                }
            }
        }

        // Broj Train-ova po statusu (Stanje vozova)
        class Brojaci : Control
        {
            List<ZelPregledBroj> brojevi = new List<ZelPregledBroj>();
            public Brojaci() { DoubleBuffered = true; ResizeRedraw = true; BackColor = SavaTheme.White; }
            public void Postavi(List<ZelPregledBroj> b) { brojevi = b ?? new List<ZelPregledBroj>(); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(SavaTheme.White);
                int x = 0, y = 2;
                foreach (var b in brojevi)
                {
                    string broj = ZelPregledPravila.Broj(b.Broj), tekst = b.Naziv;
                    int w = TextRenderer.MeasureText(broj, Polu9).Width + TextRenderer.MeasureText(tekst, Mali).Width + 10;
                    if (x > 0 && x + w > Width) { x = 0; y += 20; }
                    if (y + 18 > Height) break;
                    TextRenderer.DrawText(g, broj, Polu9, new Point(x, y), b.Broj > 0 ? SavaTheme.Text : SavaTheme.Label);
                    TextRenderer.DrawText(g, tekst, Mali, new Point(x + TextRenderer.MeasureText(broj, Polu9).Width - 2, y + 1), SavaTheme.Label);
                    x += w + 6;
                }
            }
        }

        // Legenda: uzorak boje i tekst, pa dodatni tekst (npr. Bez položaja na karti)
        class Legenda : Control
        {
            public readonly List<KeyValuePair<Color, string>> Stavke = new List<KeyValuePair<Color, string>>();
            public string Dodatak;
            public Legenda() { DoubleBuffered = true; ResizeRedraw = true; BackColor = SavaTheme.White; }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(BackColor);
                int x = 2;
                foreach (var s in Stavke)
                {
                    using (var b = new SolidBrush(s.Key)) g.FillRectangle(b, x, 9, 18, 8);
                    using (var o = new Pen(SavaTheme.FieldBorder)) g.DrawRectangle(o, x, 9, 18, 8);
                    x += 24;
                    TextRenderer.DrawText(g, s.Value, SavaTheme.LabelFont, new Point(x, 5), SavaTheme.Label);
                    x += TextRenderer.MeasureText(s.Value, SavaTheme.LabelFont).Width + 12;
                }
                if (!string.IsNullOrEmpty(Dodatak))
                    TextRenderer.DrawText(g, Dodatak, SavaTheme.LabelFont, new Rectangle(x + 8, 5, Math.Max(0, Width - x - 10), 18), SavaTheme.Text,
                        TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            }
        }

        // Kartica Train-a u toku vozova
        class KarticaVoza : Control
        {
            public readonly ZelPregledVoz Voz;
            readonly DateTime sada;
            public bool Izabrana;

            public KarticaVoza(ZelPregledVoz v, DateTime sada)
            {
                Voz = v; this.sada = sada;
                Size = new Size(226, 92);
                DoubleBuffered = true; Cursor = Cursors.Hand; BackColor = SavaTheme.White;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(Izabrana ? SavaTheme.SelectedRow : SavaTheme.White);
                using (var o = new Pen(Izabrana ? SavaTheme.Cyan : SavaTheme.Line)) g.DrawRectangle(o, 0, 0, Width - 1, Height - 1);
                var f = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
                int w = Width - 20;
                TextRenderer.DrawText(g, "Train " + Voz.Broj, Polu9, new Rectangle(10, 7, w, 18), SavaTheme.Text, f);
                string kad = Voz.ETD.HasValue ? Voz.ETD.Value.ToString(ZelPregledPravila.TacnoVreme(Voz.ETD.Value) ? "ddd dd.MM. HH:mm" : "ddd dd.MM.", Sr) : "bez ETD";
                TextRenderer.DrawText(g, (string.IsNullOrEmpty(Voz.TipPrevoza) ? "" : Voz.TipPrevoza + " · ") + kad, SavaTheme.LabelFont, new Rectangle(10, 26, w, 16), SavaTheme.Label, f);
                TextRenderer.DrawText(g, Voz.Relacija ?? "", SavaTheme.LabelFont, new Rectangle(10, 44, w, 16), SavaTheme.Text, f);
                double p = ZelPregledPravila.Procenat(Voz);
                TextRenderer.DrawText(g, "kola " + ZelPregledPravila.Broj(Voz.Kola) + " · kont. " + ZelPregledPravila.Broj(Voz.Kontejneri) + " · " + ZelPregledPravila.Broj(p) + " %",
                    SavaTheme.LabelFont, new Rectangle(10, 62, w, 16), SavaTheme.Label, f);
                using (var b = new SolidBrush(SavaTheme.Line)) g.FillRectangle(b, 10, 81, w, 4);
                using (var b = new SolidBrush(ZelPregledPravila.Zavrsen(Voz) ? Zavrseno : ZelPregledPravila.UTokuJe(Voz, sada) ? SavaTheme.Primary : SavaTheme.Night))
                    g.FillRectangle(b, 10, 81, (int)Math.Round(w * p / 100.0), 4);
            }
        }

        // Koraci Train-a (traka koraka u panelu)
        class Koraci : Control
        {
            List<ZelPregledKorak> koraci = new List<ZelPregledKorak>();
            public Koraci() { DoubleBuffered = true; ResizeRedraw = true; BackColor = SavaTheme.White; }
            public void Postavi(List<ZelPregledKorak> k) { koraci = k ?? new List<ZelPregledKorak>(); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(BackColor);
                if (koraci.Count == 0) return;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int n = koraci.Count, sirina = Math.Max(1, (Width - 8) / n), r = 9, y = 16;
                using (var o = new Pen(SavaTheme.Line, 2f)) g.DrawLine(o, 4 + sirina / 2, y, 4 + sirina * (n - 1) + sirina / 2, y);
                for (int i = 0; i < n; i++)
                {
                    int cx = 4 + sirina * i + sirina / 2;
                    var k = koraci[i];
                    var krug = new Rectangle(cx - r, y - r, 2 * r, 2 * r);
                    if (k.Stanje == 0) { using (var b = new SolidBrush(SavaTheme.Night)) g.FillEllipse(b, krug); }
                    else
                    {
                        using (var b = new SolidBrush(SavaTheme.White)) g.FillEllipse(b, krug);
                        using (var o = new Pen(k.Stanje == 1 ? SavaTheme.Primary : SavaTheme.FieldBorder, k.Stanje == 1 ? 3f : 1.5f)) g.DrawEllipse(o, krug);
                    }
                    TextRenderer.DrawText(g, k.Naziv, k.Stanje == 1 ? Polu9 : Mali, new Rectangle(cx - sirina / 2, y + r + 6, sirina, 34),
                        k.Stanje == 2 ? SavaTheme.Label : SavaTheme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
                }
            }
        }

        // Podaci Train-a u panelu: oznaka levo, vrednost desno
        class PodaciTraina : Control
        {
            List<KeyValuePair<string, string>> redovi = new List<KeyValuePair<string, string>>();
            public PodaciTraina() { DoubleBuffered = true; ResizeRedraw = true; BackColor = SavaTheme.White; }
            public void Postavi(List<KeyValuePair<string, string>> r) { redovi = r ?? new List<KeyValuePair<string, string>>(); Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(BackColor);
                var f = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
                for (int i = 0; i < redovi.Count; i++)
                {
                    int y = 6 + i * 24;
                    TextRenderer.DrawText(g, redovi[i].Key, SavaTheme.LabelFont, new Rectangle(0, y + 3, 110, 18), SavaTheme.Label, f);
                    TextRenderer.DrawText(g, redovi[i].Value, SavaTheme.FieldFont, new Rectangle(116, y + 1, Width - 120, 20), SavaTheme.Text, f);
                    using (var o = new Pen(SavaTheme.GridLine)) g.DrawLine(o, 0, y + 23, Width, y + 23);
                }
            }
        }

        // Nedeljni grafikon: dve trake po nedelji (vrednost, sekundarno), vrednosti iznad trake
        class Grafikon : Control
        {
            List<ZelNedelja> nedelje = new List<ZelNedelja>();
            string prvo = "", drugo = "";
            public Grafikon() { DoubleBuffered = true; ResizeRedraw = true; BackColor = SavaTheme.White; }
            public void Postavi(List<ZelNedelja> n, string a, string b) { nedelje = n ?? new List<ZelNedelja>(); prvo = a; drugo = b; Invalidate(); }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(BackColor);
                int x = 0;
                foreach (var s in new[] { new KeyValuePair<Color, string>(SavaTheme.Night, prvo), new KeyValuePair<Color, string>(SavaTheme.FieldBorder, drugo) })
                {
                    using (var b = new SolidBrush(s.Key)) g.FillRectangle(b, x, 6, 12, 12);
                    TextRenderer.DrawText(g, s.Value, SavaTheme.LabelFont, new Point(x + 16, 4), SavaTheme.Label);
                    x += TextRenderer.MeasureText(s.Value, SavaTheme.LabelFont).Width + 34;
                }
                if (nedelje.Count == 0) return;
                int vrh = 44, dno = Height - 26, visina = Math.Max(10, dno - vrh);
                double max = Math.Max(1, nedelje.Max(n => Math.Max(n.Vrednost, n.Sekundarno ?? 0)));
                using (var o = new Pen(SavaTheme.Line)) g.DrawLine(o, 0, dno, Width, dno);
                float korak = (float)Width / nedelje.Count, traka = Math.Max(4f, Math.Min(28f, korak / 3f));
                for (int i = 0; i < nedelje.Count; i++)
                {
                    var n = nedelje[i];
                    float cx = korak * i + korak / 2f;
                    Action<double, Color, float> crtaj = (v, boja, levo) =>
                    {
                        float h = (float)(visina * v / max);
                        using (var b = new SolidBrush(boja)) g.FillRectangle(b, levo, dno - h, traka, h);
                        if (v <= 0) return;
                        string t = ZelPregledPravila.Broj(v);
                        int tw = TextRenderer.MeasureText(t, Mali).Width;
                        TextRenderer.DrawText(g, t, Mali, new Point((int)(levo + traka / 2 - tw / 2f), (int)(dno - h - 16)), SavaTheme.Text);
                    };
                    crtaj(n.Vrednost, SavaTheme.Night, cx - traka - 1);
                    if (n.Sekundarno.HasValue) crtaj(n.Sekundarno.Value, SavaTheme.FieldBorder, cx + 1);
                    string oznaka = n.Ponedeljak.ToString("dd.MM.", CultureInfo.InvariantCulture);
                    int ow = TextRenderer.MeasureText(oznaka, Mali).Width;
                    TextRenderer.DrawText(g, oznaka, Mali, new Point((int)(cx - ow / 2f), dno + 5), i == nedelje.Count - 1 ? SavaTheme.Text : SavaTheme.Label);
                }
            }
        }

        // Osa vremena: red = Train; pilula u ETD, romb za uvoz TrainList-a, traka teretnica; linija „sada“
        class Osa : Panel
        {
            ZelPregledOsa osa;
            public int? Izabran;
            public event Action<int> Izabrano;
            const int Levo = 230, Glava = 38, Red = 38;
            readonly ToolTip savet = new ToolTip();
            string poslednjiSavet;

            public Osa() { DoubleBuffered = true; ResizeRedraw = true; AutoScroll = true; BackColor = SavaTheme.White; }

            public void Postavi(ZelPregledOsa o)
            {
                osa = o;
                AutoScrollPosition = Point.Empty;
                AutoScrollMinSize = new Size(0, Glava + (o == null ? 0 : o.Redovi.Count) * Red + 8);
                Invalidate();
            }

            float X(DateTime t)
            {
                double ukupno = (osa.Do - osa.Od).TotalMinutes;
                return Levo + (float)((ClientSize.Width - Levo - 12) * (t - osa.Od).TotalMinutes / ukupno);
            }

            protected override void OnScroll(ScrollEventArgs se) { base.OnScroll(se); Invalidate(); }
            protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Invalidate(); }

            int RedNa(int y)
            {
                if (osa == null) return -1;
                int i = (y - AutoScrollPosition.Y - Glava) / Red;
                return y - AutoScrollPosition.Y >= Glava && i >= 0 && i < osa.Redovi.Count ? i : -1;
            }

            protected override void OnMouseClick(MouseEventArgs e)
            {
                base.OnMouseClick(e);
                int i = RedNa(e.Y);
                if (i >= 0 && Izabrano != null) Izabrano(osa.Redovi[i].TrainID);
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int i = RedNa(e.Y);
                string tekst = null;
                if (i >= 0)
                {
                    foreach (var s in osa.Redovi[i].Stavke)
                    {
                        float a = X(s.Od), b = s.Do.HasValue ? X(s.Do.Value) : a + (s.Vrsta == "voz" ? 80 : 8);
                        if (e.X >= a - 6 && e.X <= b + 6) { tekst = s.Opis; break; }
                    }
                    if (tekst == null && e.X < Levo) tekst = osa.Redovi[i].Naslov + " · " + osa.Redovi[i].Pod;
                }
                Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
                if (tekst != poslednjiSavet) { poslednjiSavet = tekst; savet.SetToolTip(this, tekst); }
            }

            static Color Boja(string stanje)
            {
                return stanje == ZelPregledPravila.Zavrseno ? Zavrseno : stanje == ZelPregledPravila.UToku ? SavaTheme.Primary : stanje == ZelPregledPravila.Ceka ? SavaTheme.White : SavaTheme.Night;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(BackColor);
                if (osa == null) return;
                int w = ClientSize.Width, dy = AutoScrollPosition.Y;
                var f = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
                int satiKorak = osa.Dana == 1 ? 2 : osa.Dana == 3 ? 6 : 12;

                // redovi
                for (int i = 0; i < osa.Redovi.Count; i++)
                {
                    int y = Glava + i * Red + dy;
                    if (y + Red < Glava || y > ClientSize.Height) continue;
                    var r = osa.Redovi[i];
                    if (r.TrainID == Izabran) using (var b = new SolidBrush(SavaTheme.SelectedRow)) g.FillRectangle(b, 0, y, w, Red);
                    TextRenderer.DrawText(g, r.Naslov, Polu9, new Rectangle(8, y + 4, Levo - 16, 16), SavaTheme.Text, f);
                    TextRenderer.DrawText(g, r.Pod, Mali, new Rectangle(8, y + 20, Levo - 16, 16), SavaTheme.Label, f);
                    using (var o = new Pen(SavaTheme.GridLine)) g.DrawLine(o, 0, y + Red - 1, w, y + Red - 1);
                }

                // mreža sati (ispod stavki)
                g.SetClip(new Rectangle(Levo, 0, w - Levo, ClientSize.Height));
                for (DateTime t = osa.Od; t <= osa.Do; t = t.AddHours(satiKorak))
                {
                    float x = X(t);
                    using (var o = new Pen(t.TimeOfDay == TimeSpan.Zero ? SavaTheme.FieldBorder : SavaTheme.GridLine)) g.DrawLine(o, x, Glava, x, ClientSize.Height);
                }
                // linija „sada“ ispod stavki (oznaka je u zaglavlju)
                if (osa.Sada >= osa.Od && osa.Sada < osa.Do)
                    using (var o = new Pen(SavaTheme.Text, 2f)) g.DrawLine(o, X(osa.Sada), Glava, X(osa.Sada), ClientSize.Height);
                for (int i = 0; i < osa.Redovi.Count; i++)
                {
                    int y = Glava + i * Red + dy;
                    if (y + Red < Glava || y > ClientSize.Height) continue;
                    foreach (var s in osa.Redovi[i].Stavke)
                    {
                        float x = X(s.Od);
                        if (s.Vrsta == "teretnica")
                        {
                            float x2 = s.Do.HasValue ? Math.Max(X(s.Do.Value), x + 6) : x + 6;
                            using (var b = new SolidBrush(s.Stanje == ZelPregledPravila.Zavrseno ? SavaTheme.Line : SavaTheme.GridHeader)) g.FillRectangle(b, x, y + 29, x2 - x, 6);
                            using (var o = new Pen(SavaTheme.Label)) g.DrawRectangle(o, x, y + 29, x2 - x, 6);
                        }
                        else if (s.Vrsta == "voz")
                        {
                            int tw = TextRenderer.MeasureText(s.Oznaka, Mali).Width + 14;
                            var rect = new Rectangle((int)x, y + 6, tw, 20);
                            using (var b = new SolidBrush(Boja(s.Stanje))) g.FillRectangle(b, rect);
                            using (var o = new Pen(s.Stanje == ZelPregledPravila.Ceka ? SavaTheme.Night : Boja(s.Stanje)) { DashStyle = s.Stanje == ZelPregledPravila.Ceka ? DashStyle.Dash : DashStyle.Solid })
                                g.DrawRectangle(o, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
                            TextRenderer.DrawText(g, s.Oznaka, Mali, rect, s.Stanje == ZelPregledPravila.Ceka ? SavaTheme.Text : SavaTheme.White,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                        }
                    }
                    foreach (var s in osa.Redovi[i].Stavke.Where(s => s.Vrsta == "lista"))
                    {
                        float x = X(s.Od);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using (var b = new SolidBrush(SavaTheme.Label))
                            g.FillPolygon(b, new[] { new PointF(x, y + 11), new PointF(x + 5, y + 16), new PointF(x, y + 21), new PointF(x - 5, y + 16) });
                        g.SmoothingMode = SmoothingMode.Default;
                    }
                }
                g.ResetClip();

                // zaglavlje sati
                using (var b = new SolidBrush(SavaTheme.GridHeader)) g.FillRectangle(b, 0, 0, w, Glava);
                TextRenderer.DrawText(g, "Train", SavaTheme.GridHeaderFont, new Point(8, 11), SavaTheme.Text);
                // oznake: dan po 2 h; 3 dana dan i 12 h; nedelja samo dani (mreža je gušća od oznaka)
                int oznakaKorak = osa.Dana == 1 ? 2 : osa.Dana == 3 ? 12 : 24;
                for (DateTime t = osa.Od; t < osa.Do; t = t.AddHours(oznakaKorak))
                {
                    float x = X(t);
                    string oznaka = osa.Dana == 1 ? t.ToString("HH:mm", CultureInfo.InvariantCulture)
                        : t.TimeOfDay == TimeSpan.Zero ? t.ToString("ddd dd.MM.", Sr) : t.ToString("HH", CultureInfo.InvariantCulture) + " h";
                    TextRenderer.DrawText(g, oznaka, t.TimeOfDay == TimeSpan.Zero && osa.Dana > 1 ? SavaTheme.GridHeaderFont : Mali, new Point((int)x + 3, 4), SavaTheme.Text);
                }
                if (osa.Sada >= osa.Od && osa.Sada < osa.Do)
                {
                    float x = X(osa.Sada);
                    using (var o = new Pen(SavaTheme.Text, 2f)) g.DrawLine(o, x, Glava - 14, x, Glava);
                    TextRenderer.DrawText(g, "sada", Mali, new Point((int)x + 4, Glava - 17), SavaTheme.Text);
                }
                using (var o = new Pen(SavaTheme.Line)) g.DrawLine(o, 0, Glava - 1, w, Glava - 1);
                if (osa.Redovi.Count == 0)
                    TextRenderer.DrawText(g, "Nema vozova za prikaz.", SavaTheme.LabelFont, new Point(8, Glava + 10), SavaTheme.Label);
            }
        }

        #endregion
    }
}
