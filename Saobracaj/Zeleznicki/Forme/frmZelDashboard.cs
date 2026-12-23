using Saobracaj.Theme;
using Saobracaj.Zeleznicki.Podaci;
using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.Zeleznicki.Forme
{
    // Dashboard železničkog transporta (Analize). SAMO PREGLED: ne piše u bazu.
    // Period (ovaj i prošli mesec, ova i prošla godina, 12 meseci ili izabrani datumi) se poredi sa prethodnim periodom.
    // Kartice: Vozovi, Neto t, Kola, Kontejneri, Kilometri (nalozi za prevoz) i Sati rada (mašinovođe i terenci).
    // Grafikon po danima, nedeljama ili mesecima (tekući i prethodni period, uz prikaz kao tabela), platioci, relacije,
    // struktura (tip prevoza, smer) i lokomotive (sati sa mašinovođom). „Prikaz po“ menja meru grafikona i rang-lista bez novog čitanja baze.
    // Pravila su u ZelDashboardPravila, čitanje u ZelDashboardServis.
    public class frmZelDashboard : Form
    {
        static readonly Font Polu10 = new Font("Segoe UI Semibold", 10f);
        static readonly Font Broj20 = new Font("Segoe UI Semibold", 20f);
        static readonly Font Mali = new Font("Segoe UI", 8.5f);
        static readonly Color Povoljno = ColorTranslator.FromHtml("#1E7B34");   // promena na bolje (uvek uz strelicu i tekst)
        static readonly Color Prethodni = SavaTheme.FieldBorder;                  // prethodni period: siv, tekući je istaknut
        const int NajmanjaVisinaTela = 620;                                       // kartice, grafikon i rang-liste bez sabijanja

        Button btnOsvezi, btnPrikazi, btnTabela;
        Label lblNaslov, lblUcitavanje, lblPeriod, lblPoruka;
        Button[] cipPeriod, cipMera;
        DateTimePicker dtpOd, dtpDo;
        readonly Kpi[] kpi = new Kpi[6];
        Kartica karTrend, karStruktura, karPlatioci, karRelacije, karLokomotive;
        Stubici stubici;
        DataGridView dgvTrend;
        Trake trStruktura, trPlatioci, trRelacije, trLokomotive;
        readonly ToolTip savet = new ToolTip { InitialDelay = 300, ReshowDelay = 100, AutoPopDelay = 15000 };

        ZelDashPodaci podaci;
        string period = ZelDashboardPravila.Mesec, mera = ZelDashboardPravila.Vozovi;
        bool ucitava;

        public frmZelDashboard()
        {
            Text = "Dashboard železničkog transporta";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1360, 860);
            MinimumSize = new Size(1100, 700);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            PosleTeme();
            Load += (s, e) => Ucitaj();
            FormClosed += (s, e) => savet.Dispose();
        }

        #region Izgled

        static Button Cip(string tekst)
        {
            var b = new Button { Text = tekst, Height = 30, AutoSize = false };
            b.Width = TextRenderer.MeasureText(tekst, SavaTheme.ButtonFontSemibold).Width + 24;
            return b;
        }

        // Grupa filtera: oznaka iznad, kontrole u redu ispod (kao Pregled železničkog saobraćaja)
        static Panel Grupa(string oznaka, params Control[] kontrole)
        {
            var p = new Panel { Height = 60, Margin = new Padding(0, 0, 18, 0) };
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

        void NapraviKontrole()
        {
            // Toolbar: Osveži ponovo čita izabrani period
            var traka = new Panel { Dock = DockStyle.Top };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = "Dashboard železničkog transporta", AutoSize = true };
            lblUcitavanje = new Label { Text = "Učitavanje…", AutoSize = true, Visible = false };
            traka.Controls.Add(btnOsvezi);
            traka.Controls.Add(lblNaslov);
            traka.Controls.Add(lblUcitavanje);
            ThemeHelper.Toolbar(traka);
            ThemeHelper.SirinaPoTekstu(btnOsvezi);
            ThemeHelper.PoredjajLevo(traka, btnOsvezi);

            // Filteri u jednom redu iznad svega što prikazuju
            var filter = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true, Padding = new Padding(20, 8, 20, 0) };
            cipPeriod = ZelDashboardPravila.NaziviPerioda.Select(Cip).ToArray();
            cipMera = ZelDashboardPravila.NaziviMera.Select(Cip).ToArray();
            dtpOd = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy.", Width = 130 };
            dtpDo = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy.", Width = 130 };
            btnPrikazi = new Button { Text = "Prikaži", Height = 32, Tag = "primary" };
            ThemeHelper.SirinaPoTekstu(btnPrikazi);
            filter.Controls.Add(Grupa("Period", cipPeriod));
            filter.Controls.Add(Grupa("Od", dtpOd));
            filter.Controls.Add(Grupa("Do", dtpDo));
            filter.Controls.Add(Grupa("", btnPrikazi));
            filter.Controls.Add(Grupa("Prikaz po", cipMera));

            lblPeriod = new Label { Dock = DockStyle.Top, Height = 30, AutoSize = false, Padding = new Padding(20, 8, 20, 0), AutoEllipsis = true };
            lblPoruka = new Label { Dock = DockStyle.Bottom, Height = 28, AutoSize = false, Padding = new Padding(20, 6, 20, 0), AutoEllipsis = true };

            // Telo: red kartica, grafikon i struktura, pa tri rang-liste
            var telo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 3, Padding = new Padding(20, 4, 20, 4) };
            telo.RowStyles.Add(new RowStyle(SizeType.Absolute, 122));
            telo.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            telo.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            for (int i = 0; i < 3; i++) telo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));

            var redKpi = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = kpi.Length, RowCount = 1, Margin = new Padding(0) };
            for (int i = 0; i < kpi.Length; i++)
            {
                redKpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / kpi.Length));
                kpi[i] = new Kpi { Dock = DockStyle.Fill, Margin = new Padding(i == 0 ? 0 : 5, 0, i == kpi.Length - 1 ? 0 : 5, 10) };
                redKpi.Controls.Add(kpi[i], i, 0);
                if (i < ZelDashboardPravila.Mere.Length)
                {
                    string m = ZelDashboardPravila.Mere[i];
                    kpi[i].Klik = true;
                    kpi[i].Click += (s, e) => IzaberiMeru(m);
                }
            }
            telo.Controls.Add(redKpi, 0, 0);
            telo.SetColumnSpan(redKpi, 3);

            karTrend = new Kartica { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 5, 10) };
            stubici = new Stubici(savet) { Dock = DockStyle.Fill };
            dgvTrend = new DataGridView
            {
                Dock = DockStyle.Fill, Visible = false, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AllowUserToResizeRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            dgvTrend.RowTemplate.MinimumHeight = SavaTheme.GridRowHeight;
            foreach (var k in new[] { "Period", "Vrednost", "PrethodniPeriod", "Prethodno", "Promena" })
            {
                var c = new DataGridViewTextBoxColumn { Name = k, SortMode = DataGridViewColumnSortMode.NotSortable };
                if (k == "Vrednost" || k == "Prethodno" || k == "Promena")
                {
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                dgvTrend.Columns.Add(c);
            }
            dgvTrend.Columns["Period"].HeaderText = "Period";
            dgvTrend.Columns["PrethodniPeriod"].HeaderText = "Prethodni period";
            dgvTrend.Columns["Promena"].HeaderText = "Promena %";
            karTrend.Controls.Add(stubici);
            karTrend.Controls.Add(dgvTrend);
            btnTabela = new Button { Text = "Tabela" };
            karTrend.DugmeDesno(btnTabela);
            telo.Controls.Add(karTrend, 0, 1);
            telo.SetColumnSpan(karTrend, 2);

            karStruktura = NovaKartica("Struktura", out trStruktura, new Padding(5, 0, 0, 10));
            telo.Controls.Add(karStruktura, 2, 1);
            karPlatioci = NovaKartica("Platioci", out trPlatioci, new Padding(0, 0, 5, 0));
            telo.Controls.Add(karPlatioci, 0, 2);
            karRelacije = NovaKartica("Relacije", out trRelacije, new Padding(5, 0, 5, 0));
            telo.Controls.Add(karRelacije, 1, 2);
            karLokomotive = NovaKartica("Lokomotive: sati u radu", out trLokomotive, new Padding(5, 0, 0, 0));
            telo.Controls.Add(karLokomotive, 2, 2);

            // Na malom prozoru telo zadržava najmanju visinu, a okvir dobija traku za klizanje
            var okvir = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            telo.Dock = DockStyle.None;
            telo.Location = Point.Empty;
            okvir.Controls.Add(telo);
            okvir.Resize += (s, e) =>
            {
                bool klizanje = okvir.Height < NajmanjaVisinaTela;
                telo.Size = new Size(Math.Max(0, okvir.Width - (klizanje ? SystemInformation.VerticalScrollBarWidth : 0)),
                    klizanje ? NajmanjaVisinaTela : okvir.Height);
            };

            Controls.Add(okvir);
            Controls.Add(lblPoruka);
            Controls.Add(lblPeriod);
            Controls.Add(filter);
            Controls.Add(traka);

            btnOsvezi.Click += (s, e) => Ucitaj();
            btnPrikazi.Click += (s, e) => { period = ZelDashboardPravila.Izabrano; Ucitaj(); };
            for (int i = 0; i < cipPeriod.Length; i++)
            {
                string k = ZelDashboardPravila.Periodi[i];
                cipPeriod[i].Click += (s, e) => { period = k; Ucitaj(); };
            }
            for (int i = 0; i < cipMera.Length; i++)
            {
                string m = ZelDashboardPravila.Mere[i];
                cipMera[i].Click += (s, e) => IzaberiMeru(m);
            }
            btnTabela.Click += (s, e) =>
            {
                bool tabela = !dgvTrend.Visible;
                dgvTrend.Visible = tabela;
                stubici.Visible = !tabela;
                btnTabela.Text = tabela ? "Grafikon" : "Tabela";
                karTrend.PerformLayout();
            };
        }

        Kartica NovaKartica(string naslov, out Trake trake, Padding margina)
        {
            var k = new Kartica { Naslov = naslov, Dock = DockStyle.Fill, Margin = margina };
            trake = new Trake(savet) { Dock = DockStyle.Fill };
            k.Controls.Add(trake);
            return k;
        }

        void PosleTeme()
        {
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblNaslov.ForeColor = SavaTheme.Text;
            lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12);
            lblUcitavanje.Location = new Point(lblNaslov.Left + TextRenderer.MeasureText(lblNaslov.Text, lblNaslov.Font).Width + 24, 18);
            lblPeriod.Font = Polu10;
            lblPeriod.ForeColor = SavaTheme.Text;
            lblPoruka.ForeColor = SavaTheme.Label;
            ThemeHelper.SirinaPoTekstu(btnTabela);
            Oznaci(cipPeriod, cipPeriod[0]);
            Oznaci(cipMera, cipMera[0]);
        }

        #endregion

        #region Učitavanje i prikaz

        async void Ucitaj()
        {
            if (ucitava) return;
            ucitava = true;
            lblUcitavanje.Visible = true;
            string kljuc = period;
            DateTime od = dtpOd.Value.Date, @do = dtpDo.Value.Date;
            try
            {
                var d = await Task.Run(() => ZelDashboardServis.Ucitaj(kljuc, od, @do));
                if (IsDisposed) return;
                podaci = d;
                Prikazi();
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                lblPoruka.ForeColor = SavaTheme.Danger;
                lblPoruka.Text = "Podaci nisu učitani: " + ex.Message;
            }
            finally
            {
                ucitava = false;
                if (!IsDisposed) lblUcitavanje.Visible = false;
            }
        }

        void IzaberiMeru(string m)
        {
            mera = m;
            if (podaci != null) Prikazi();
            else Oznaci(cipMera, cipMera[Array.IndexOf(ZelDashboardPravila.Mere, m)]);
        }

        void Prikazi()
        {
            var p = podaci.Period;
            var s = ZelDashboardPravila.Stanje(podaci, mera);
            int iPer = Array.IndexOf(ZelDashboardPravila.Periodi, p.Kljuc), iMera = Array.IndexOf(ZelDashboardPravila.Mere, mera);
            Oznaci(cipPeriod, iPer >= 0 ? cipPeriod[iPer] : null);
            Oznaci(cipMera, cipMera[iMera]);
            dtpOd.Value = p.Od;
            dtpDo.Value = p.Do.AddDays(-1);
            lblPeriod.Text = "Period: " + p.Naziv + "  ·  upoređeno sa: " + p.PrethodniNaziv;

            for (int i = 0; i < kpi.Length && i < s.Kpi.Count; i++)
            {
                kpi[i].Postavi(s.Kpi[i]);
                kpi[i].Izabran = s.Kpi[i].Kljuc == mera;
                savet.SetToolTip(kpi[i], string.Join("\n", new[] { s.Kpi[i].Opis, s.Kpi[i].Pod }.Where(x => !string.IsNullOrEmpty(x))));
            }

            string nazivMere = ZelDashboardPravila.NazivMere(mera);
            karTrend.Naslov = s.NaslovTrenda;
            karTrend.Invalidate();
            stubici.Postavi(s.Trend, mera, p.Naziv, p.PrethodniNaziv);
            dgvTrend.Columns["Vrednost"].HeaderText = nazivMere;
            dgvTrend.Columns["Prethodno"].HeaderText = nazivMere + ", prethodno";
            dgvTrend.Rows.Clear();
            Func<double, double, string> promena = (v, pre) => pre > 0 ? (100.0 * (v - pre) / pre).ToString("+#,##0.#;−#,##0.#;0", ZelDashboardPravila.Sr) : "";
            foreach (var k in s.Trend)
                dgvTrend.Rows.Add(k.Naziv, ZelDashboardPravila.Vrednost(mera, k.Vrednost), k.PrethodniNaziv ?? "—",
                    k.PrethodniNaziv == null ? "" : ZelDashboardPravila.Vrednost(mera, k.Prethodno), promena(k.Vrednost, k.Prethodno));
            double ukupno = s.Trend.Sum(k => k.Vrednost), ukupnoPre = s.Trend.Sum(k => k.Prethodno);
            dgvTrend.Rows.Add("Ukupno", ZelDashboardPravila.Vrednost(mera, ukupno), "", ZelDashboardPravila.Vrednost(mera, ukupnoPre), promena(ukupno, ukupnoPre));
            dgvTrend.Rows[dgvTrend.Rows.Count - 1].DefaultCellStyle.Font = SavaTheme.ButtonFontSemibold;
            dgvTrend.ClearSelection();

            string po = mera == ZelDashboardPravila.Vozovi ? "broj vozova" : nazivMere;
            karStruktura.Napomena = po; karStruktura.Invalidate();
            karPlatioci.Napomena = po; karPlatioci.Invalidate();
            karRelacije.Napomena = po; karRelacije.Invalidate();
            karLokomotive.Napomena = s.NapomenaLokomotiva; karLokomotive.Invalidate();
            trStruktura.Postavi(s.Struktura, "Nema vozova u periodu");
            trPlatioci.Postavi(s.Platioci, "Nema vozova u periodu");
            trRelacije.Postavi(s.Relacije, "Nema vozova u periodu");
            trLokomotive.Postavi(s.Lokomotive, "Nema zatvorenih prijava mašinovođa u periodu");

            lblPoruka.ForeColor = SavaTheme.Label;
            lblPoruka.Text = s.Napomena;
        }

        #endregion

        #region Kontrole prikaza (crtane, bez unosa)

        // Traka sa zaobljenim krajem podatka (4 px) i ravnim krajem na osnovi
        static void Traka(Graphics g, Brush b, RectangleF r, bool uspravno)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            float rad = Math.Min(4f, Math.Min(r.Width, r.Height) / 2f);
            if (rad < 1.5f) { g.FillRectangle(b, r); return; }
            float d = rad * 2;
            using (var path = new GraphicsPath())
            {
                if (uspravno)
                {
                    path.AddArc(r.Left, r.Top, d, d, 180, 90);
                    path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                    path.AddLine(r.Right, r.Bottom, r.Left, r.Bottom);
                }
                else
                {
                    path.AddLine(r.Left, r.Top, r.Right - rad, r.Top);
                    path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                    path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                    path.AddLine(r.Right - rad, r.Bottom, r.Left, r.Bottom);
                }
                path.CloseFigure();
                g.FillPath(b, path);
            }
        }

        // Bela kartica sa okvirom, naslovom i napomenom desno (Sava: okvir boje Linija)
        class Kartica : Panel
        {
            public string Naslov, Napomena;
            Button dugme;

            public Kartica()
            {
                BackColor = SavaTheme.White;
                Padding = new Padding(14, 42, 14, 10);
                DoubleBuffered = true;
                ResizeRedraw = true;
            }

            public void DugmeDesno(Button b)
            {
                dugme = b;
                b.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                Controls.Add(b);
                Layout += (s, e) => { b.Height = 28; b.Location = new Point(ClientSize.Width - b.Width - 10, 7); };
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                var g = e.Graphics;
                using (var o = new Pen(SavaTheme.Line)) g.DrawRectangle(o, 0, 0, Width - 1, Height - 1);
                int kraj = dugme != null ? dugme.Left - 8 : Width - 14;
                int sirinaNaslova = TextRenderer.MeasureText(Naslov ?? "", SavaTheme.SubtitleFont).Width;
                TextRenderer.DrawText(g, Naslov ?? "", SavaTheme.SubtitleFont, new Rectangle(14, 12, Math.Max(0, kraj - 14), 22), SavaTheme.Text,
                    TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                if (!string.IsNullOrEmpty(Napomena))
                {
                    int levo = 24 + sirinaNaslova;
                    TextRenderer.DrawText(g, Napomena, SavaTheme.LabelFont, new Rectangle(levo, 13, Math.Max(0, kraj - levo), 20), SavaTheme.Label,
                        TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                }
            }
        }

        // Kartica pokazatelja: oznaka, vrednost, promena prema prethodnom periodu (strelica, boja po oceni) i dodatni red.
        // Kartice mera su i izbor „Prikaz po“: izabrana ima cijan traku na vrhu.
        class Kpi : Control
        {
            ZelDashKpi k = new ZelDashKpi { Naslov = "", Vrednost = "—", Promena = "", Pod = "" };
            bool izabran, iznad;
            public bool Klik;

            public bool Izabran { get { return izabran; } set { if (izabran != value) { izabran = value; Invalidate(); } } }

            public Kpi() { DoubleBuffered = true; ResizeRedraw = true; BackColor = SavaTheme.White; }

            public void Postavi(ZelDashKpi novi) { k = novi; Cursor = Klik ? Cursors.Hand : Cursors.Default; Invalidate(); }

            protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); if (Klik) { iznad = true; Invalidate(); } }
            protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (iznad) { iznad = false; Invalidate(); } }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(iznad && !izabran ? SavaTheme.HoverLight : SavaTheme.White);
                using (var o = new Pen(SavaTheme.Line)) g.DrawRectangle(o, 0, 0, Width - 1, Height - 1);
                if (izabran)
                    using (var b = new SolidBrush(SavaTheme.Cyan)) g.FillRectangle(b, 0, 0, Width, 3);
                var f = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
                int w = Width - 28;
                TextRenderer.DrawText(g, k.Naslov ?? "", SavaTheme.LabelFont, new Rectangle(14, 12, w, 18), SavaTheme.Label, f);
                TextRenderer.DrawText(g, k.Vrednost ?? "—", Broj20, new Rectangle(12, 30, w, 38), SavaTheme.Text, f);
                Color boja = k.Smer == 0 || !k.RastJeDobar.HasValue ? SavaTheme.Label
                    : (k.Smer > 0) == k.RastJeDobar.Value ? Povoljno : SavaTheme.Danger;
                TextRenderer.DrawText(g, k.Promena ?? "", SavaTheme.LabelFont, new Rectangle(14, 72, w, 18), boja, f);
                TextRenderer.DrawText(g, k.Pod ?? "", SavaTheme.LabelFont, new Rectangle(14, 92, w, 18), SavaTheme.Label, f);
            }
        }

        // Stubići po danima, nedeljama ili mesecima: prethodni period (siv) levo, tekući (Leget plava) desno.
        // Lepe podele ose sa tankim linijama, oznaka samo na najvećem stubiću; vrednosti oba perioda u oblačiću nad celim delom ose.
        class Stubici : Control
        {
            List<ZelDashKanta> kante = new List<ZelDashKanta>();
            string mera = ZelDashboardPravila.Vozovi, tekuci = "", prethodni = "";
            int hover = -1;
            readonly ToolTip savet;
            Rectangle oblast;
            float korak;

            public Stubici(ToolTip savet) { this.savet = savet; DoubleBuffered = true; ResizeRedraw = true; BackColor = SavaTheme.White; }

            public void Postavi(List<ZelDashKanta> k, string m, string tekuciNaziv, string prethodniNaziv)
            {
                kante = k ?? new List<ZelDashKanta>(); mera = m; tekuci = tekuciNaziv ?? ""; prethodni = prethodniNaziv ?? "";
                hover = -1; savet.Hide(this);
                Invalidate();
            }

            string Tekst(double v) { return ZelDashboardPravila.Vrednost(mera, v); }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int i = kante.Count == 0 || korak <= 0 || e.X < oblast.Left || e.X >= oblast.Right || e.Y < oblast.Top - 20 || e.Y > Height
                    ? -1 : Math.Min(kante.Count - 1, (int)((e.X - oblast.Left) / korak));
                if (i == hover) return;
                hover = i;
                Invalidate();
                if (i < 0) { savet.Hide(this); return; }
                var k = kante[i];
                string tekst = ZelDashboardPravila.NazivMere(mera) + "\n" + Tekst(k.Vrednost) + "  ·  " + k.Naziv
                    + "\n" + (k.PrethodniNaziv == null ? "prethodni period: —" : Tekst(k.Prethodno) + "  ·  " + k.PrethodniNaziv);
                savet.Show(tekst, this, Math.Min(e.X + 16, Math.Max(0, Width - 220)), e.Y + 18);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                hover = -1;
                savet.Hide(this);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(BackColor);
                // Legenda: dva perioda
                int x = 0;
                foreach (var s in new[] { new KeyValuePair<Color, string>(SavaTheme.Primary, tekuci), new KeyValuePair<Color, string>(Prethodni, prethodni) })
                {
                    using (var b = new SolidBrush(s.Key)) g.FillRectangle(b, x, 5, 12, 12);
                    TextRenderer.DrawText(g, s.Value, SavaTheme.LabelFont, new Point(x + 17, 3), SavaTheme.Label);
                    x += TextRenderer.MeasureText(s.Value, SavaTheme.LabelFont).Width + 36;
                }
                if (kante.Count == 0) return;

                double max = Math.Max(kante.Max(k => k.Vrednost), kante.Max(k => k.Prethodno));
                var podele = ZelDashboardPravila.Podele(max);
                double vrh = podele[podele.Count - 1];
                int levo = podele.Max(v => TextRenderer.MeasureText(Tekst(v), Mali).Width) + 10;
                oblast = new Rectangle(levo, 40, Math.Max(10, Width - levo - 4), Math.Max(10, Height - 40 - 24));
                int dno = oblast.Bottom;
                using (var o = new Pen(SavaTheme.GridLine))
                    foreach (double v in podele)
                    {
                        int y = dno - (int)Math.Round(oblast.Height * v / vrh);
                        if (v > 0) g.DrawLine(o, oblast.Left, y, oblast.Right, y);
                        string t = Tekst(v);
                        int tw = TextRenderer.MeasureText(t, Mali).Width;
                        TextRenderer.DrawText(g, t, Mali, new Point(levo - 6 - tw, y - 8), SavaTheme.Label);
                    }

                int n = kante.Count;
                korak = (float)oblast.Width / n;
                float sirina = Math.Max(2f, Math.Min(24f, (korak - 6f) / 2f));
                int najveci = -1;
                for (int i = 0; i < n; i++)
                    if (kante[i].Vrednost > 0 && (najveci < 0 || kante[i].Vrednost > kante[najveci].Vrednost)) najveci = i;

                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var tekuca = new SolidBrush(SavaTheme.Primary))
                using (var tekucaIznad = new SolidBrush(SavaTheme.PrimaryHover))
                using (var prethodna = new SolidBrush(Prethodni))
                using (var pozadina = new SolidBrush(SavaTheme.HoverLight))
                    for (int i = 0; i < n; i++)
                    {
                        var k = kante[i];
                        float cx = oblast.Left + korak * i + korak / 2f;
                        if (i == hover)
                        {
                            g.SmoothingMode = SmoothingMode.None;
                            g.FillRectangle(pozadina, oblast.Left + korak * i, oblast.Top, korak, oblast.Height);
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                        }
                        float hp = (float)(oblast.Height * k.Prethodno / vrh), ht = (float)(oblast.Height * k.Vrednost / vrh);
                        Traka(g, prethodna, new RectangleF(cx - 1f - sirina, dno - hp, sirina, hp), true);
                        Traka(g, i == hover ? tekucaIznad : tekuca, new RectangleF(cx + 1f, dno - ht, sirina, ht), true);
                        if (i == najveci)
                        {
                            string t = Tekst(k.Vrednost);
                            int tw = TextRenderer.MeasureText(t, Mali).Width;
                            TextRenderer.DrawText(g, t, Mali, new Point((int)(cx + 1f + sirina / 2f - tw / 2f), (int)(dno - ht) - 17), SavaTheme.Text);
                        }
                    }
                g.SmoothingMode = SmoothingMode.None;
                using (var o = new Pen(SavaTheme.Line)) g.DrawLine(o, oblast.Left, dno, oblast.Right, dno);

                // Oznake ose: koliko stane bez preklapanja (svaka k-ta)
                int sirinaOznake = kante.Max(k => TextRenderer.MeasureText(k.Oznaka ?? "", Mali).Width) + 8;
                int svaka = Math.Max(1, (int)Math.Ceiling(sirinaOznake / Math.Max(1f, korak)));
                for (int i = 0; i < n; i += svaka)
                {
                    string t = kante[i].Oznaka ?? "";
                    int tw = TextRenderer.MeasureText(t, Mali).Width;
                    float cx = oblast.Left + korak * i + korak / 2f;
                    TextRenderer.DrawText(g, t, Mali, new Point((int)(cx - tw / 2f), dno + 5), i == hover ? SavaTheme.Text : SavaTheme.Label);
                }
                if (max <= 0)
                    TextRenderer.DrawText(g, "Nema vozova u periodu", SavaTheme.LabelFont, oblast, SavaTheme.Label,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }

        // Rang-lista vodoravnim trakama: naziv levo, traka jedne boje (Ostali sivi), vrednost na kraju trake; opis u oblačiću
        class Trake : Control
        {
            List<ZelDashRed> redovi = new List<ZelDashRed>();
            string prazno = "";
            int hover = -1, visina = 28;
            readonly ToolTip savet;

            public Trake(ToolTip savet) { this.savet = savet; DoubleBuffered = true; ResizeRedraw = true; BackColor = SavaTheme.White; }

            public void Postavi(List<ZelDashRed> r, string tekstPrazno)
            {
                redovi = r ?? new List<ZelDashRed>(); prazno = tekstPrazno ?? "";
                hover = -1; savet.Hide(this);
                Invalidate();
            }

            int Red(int y) { int i = visina <= 0 ? -1 : y / visina; return i >= 0 && i < redovi.Count && !redovi[i].Naslov ? i : -1; }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                base.OnMouseMove(e);
                int i = Red(e.Y);
                if (i == hover) return;
                hover = i;
                Invalidate();
                if (i < 0 || string.IsNullOrEmpty(redovi[i].Opis)) { savet.Hide(this); return; }
                savet.Show(redovi[i].Opis, this, Math.Min(e.X + 16, Math.Max(0, Width - 220)), (i + 1) * visina + 2);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                hover = -1;
                savet.Hide(this);
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(BackColor);
                var podaci = redovi.Where(r => !r.Naslov).ToList();
                if (podaci.Count == 0)
                {
                    TextRenderer.DrawText(g, prazno, SavaTheme.LabelFont, new Point(0, 4), SavaTheme.Label);
                    return;
                }
                visina = Math.Max(20, Math.Min(30, Height / Math.Max(1, redovi.Count)));
                var f = TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
                int naziv = Math.Min(190, Width * 2 / 5);
                int vrednost = podaci.Max(r => TextRenderer.MeasureText(r.Tekst ?? "", Mali).Width) + 8;
                int levo = naziv + 10, duzina = Math.Max(10, Width - levo - vrednost - 2);
                double max = Math.Max(1e-9, podaci.Max(r => r.Vrednost));
                float debljina = Math.Min(14f, visina - 10f);
                using (var traka = new SolidBrush(SavaTheme.Primary))
                using (var trakaIznad = new SolidBrush(SavaTheme.PrimaryHover))
                using (var ostali = new SolidBrush(Prethodni))
                using (var pozadina = new SolidBrush(SavaTheme.HoverLight))
                    for (int i = 0; i < redovi.Count; i++)
                    {
                        var r = redovi[i];
                        int y = i * visina;
                        if (y + visina > Height + 2) break;
                        if (r.Naslov)
                        {
                            TextRenderer.DrawText(g, r.Naziv, SavaTheme.SectionFont, new Rectangle(0, y + visina - 20, Width, 18), SavaTheme.Label, f);
                            continue;
                        }
                        if (i == hover) g.FillRectangle(pozadina, 0, y, Width, visina);
                        TextRenderer.DrawText(g, r.Naziv ?? "", SavaTheme.LabelFont, new Rectangle(0, y + (visina - 18) / 2, naziv, 18), SavaTheme.Text, f);
                        float d = (float)(duzina * r.Vrednost / max);
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        Traka(g, r.Ostali ? ostali : i == hover ? trakaIznad : traka, new RectangleF(levo, y + (visina - debljina) / 2f, Math.Max(2f, d), debljina), false);
                        g.SmoothingMode = SmoothingMode.None;
                        TextRenderer.DrawText(g, r.Tekst ?? "", Mali, new Point(levo + (int)Math.Max(2f, d) + 6, y + (visina - 16) / 2), SavaTheme.Text);
                    }
            }
        }

        #endregion
    }
}
