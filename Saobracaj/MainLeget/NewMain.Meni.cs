using Saobracaj.Theme;
using Syncfusion.WinForms.Controls;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj
{
    // Donji deo levog menija: „Odjava“ i „Skupi meni“, ispod linije razdelnika. Prijavljeni korisnik se vidi gore desno, u
    // gornjoj traci (ime i inicijali se čitaju ovde, u _meniKorisnik, ali se korisnik u meniju ne prikazuje: odluka od 25.12.2026).
    // Skupljen meni je uska traka sa ikonicama modula; klik na ikonicu radi isto što i dugme modula,
    // a naziv modula se vidi kad se miš zadrži na ikonici. Boje su Sava (Noćna Sava, aktivno Leget plava).
    public partial class NewMain
    {
        private const int UskiMeniSirina = 64;
        private const int IkonaVisina = 40;
        private const int DonjiDeoVisina = 92;   // linija 6 + Odjava 40 + Skupi meni 46
        private const int CentarIkone = 30;      // dugme modula: ImageMargin 20 + pola ikonice 10
        private const int TekstOdIvice = 58;

        private static readonly Color MeniPozadina = SavaTheme.Night;
        private static readonly Color MeniPreko = SavaTheme.MenuHover;
        private static readonly Color MeniLinija = Color.FromArgb(40, 70, 100);
        private static readonly Color MeniAktivno = SavaTheme.Primary;

        // polja se pune u PostaviDonjiDeoMenija (bez inicijalizatora, kao i ostala polja koja pravi kod)
        private MeniKorisnik _meniKorisnik;
        private MeniOdjava _meniOdjava;
        private MeniSkupi _meniSkupi;
        private FlowLayoutPanel _meniIkone;
        private ToolTip _meniSavet;
        private Dictionary<SfButton, Image> _beleIkone;
        private bool _meniSkupljen;
        private int _meniSirina;
        private FixedPanel _meniFiksiraniPanel;
        private bool _meniFiksiranSplitter;

        private void PostaviDonjiDeoMenija(string korisnik)
        {
            _meniSavet = new ToolTip();
            _beleIkone = new Dictionary<SfButton, Image>();

            string ime, prezime;
            ImeKorisnika(korisnik, out ime, out prezime);
            _meniKorisnik = new MeniKorisnik
            {
                Dock = DockStyle.Fill,
                Ime = ime,
                PunoIme = (ime + " " + prezime).Trim(),
                Inicijali = Inicijali(ime + " " + prezime)
            };
            _meniSkupi = new MeniSkupi { Dock = DockStyle.Bottom, Height = 46 };
            _meniSkupi.Click += (s, e) => PrebaciMeni();
            _meniOdjava = new MeniOdjava { Dock = DockStyle.Bottom, Height = 40 };
            _meniOdjava.Click += (s, e) => Odjava();   // NewMain.Navigacija.cs

            // dokovanje ide obrnutim redom dodavanja: „Skupi meni“ na samom dnu, iznad njega „Odjava“, iznad linija
            var donjiDeo = new Panel { Dock = DockStyle.Bottom, Height = DonjiDeoVisina, BackColor = MeniPozadina };
            donjiDeo.Controls.Add(_meniOdjava);
            donjiDeo.Controls.Add(_meniSkupi);
            donjiDeo.Paint += (s, e) =>
            {
                int rub = _meniSkupljen ? 12 : 16;
                using (var linija = new Pen(MeniLinija))
                    e.Graphics.DrawLine(linija, rub, 2, donjiDeo.Width - rub, 2);
            };

            _meniIkone = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = MeniPozadina,
                Visible = false
            };

            flowLayoutPanel1.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            flowLayoutPanel1.AutoScroll = true;
            // Dugmad modula stoje jedno do drugog, celom širinom menija; usku traku sa ikonicama prati ista margina
            foreach (Control c in flowLayoutPanel1.Controls)
                c.Margin = Padding.Empty;

            var levi = splitContainer2.Panel1;
            levi.BackColor = MeniPozadina;
            levi.Controls.Add(_meniIkone);
            levi.Controls.Add(donjiDeo);
            // flowLayoutPanel1 ostaje prvi FlowLayoutPanel u Panel1 (traže ga PravaMain i SetLeftButtonWidthToFlow)
            flowLayoutPanel1.BringToFront();

            Disposed += (s, e) => _meniKorisnik.Dispose();   // nije u meniju, pa ga ne oslobađa roditelj
            levi.Resize += (s, e) => RasporediMeni();
            // posle MainLeget_Load: SetLeftButtonWidthToFlow računa širinu dugmadi sa delom ispod skrol trake
            Load += (s, e) => RasporediMeni();
            RasporediMeni();
        }

        // Meni zauzima prostor iznad donjeg dela. Kad modula ima više nego što staje, meni se pomera točkićem miša;
        // skrol traka je desno od vidljivog dela levog panela, pa se ne vidi.
        private void RasporediMeni()
        {
            var levi = splitContainer2.Panel1;
            int sirina = levi.ClientSize.Width;
            var mesto = new Rectangle(0, 0, sirina + SystemInformation.VerticalScrollBarWidth,
                Math.Max(0, levi.ClientSize.Height - DonjiDeoVisina));
            flowLayoutPanel1.Bounds = mesto;
            _meniIkone.Bounds = mesto;

            foreach (Control c in flowLayoutPanel1.Controls)
                if (sirina - c.Margin.Horizontal > 0)
                    c.Width = sirina - c.Margin.Horizontal;
        }

        private void PrebaciMeni()
        {
            if (!_meniSkupljen)
            {
                // moduli se čitaju pre skrivanja menija, dok Visible dugmeta još pokazuje prava korisnika
                List<SfButton> moduli = flowLayoutPanel1.Controls.OfType<SfButton>().Where(b => b.Visible).ToList();
                _meniSirina = splitContainer2.SplitterDistance;
                _meniFiksiraniPanel = splitContainer2.FixedPanel;
                _meniFiksiranSplitter = splitContainer2.IsSplitterFixed;

                flowLayoutPanel1.Visible = false;
                _meniIkone.Visible = true;
                splitContainer2.FixedPanel = FixedPanel.Panel1;
                splitContainer2.IsSplitterFixed = true;
                splitContainer2.SplitterDistance = UskiMeniSirina;
                NapraviIkoneMenija(moduli);
            }
            else
            {
                int max = splitContainer2.Width - splitContainer2.Panel2MinSize - splitContainer2.SplitterWidth;
                splitContainer2.SplitterDistance = Math.Max(splitContainer2.Panel1MinSize, Math.Min(_meniSirina, max));
                splitContainer2.FixedPanel = _meniFiksiraniPanel;
                splitContainer2.IsSplitterFixed = _meniFiksiranSplitter;

                _meniIkone.Visible = false;
                flowLayoutPanel1.Visible = true;
            }

            _meniSkupljen = !_meniSkupljen;
            _meniOdjava.Skupljen = _meniSkupljen;
            _meniSkupi.Skupljen = _meniSkupljen;
            _meniOdjava.Parent.Invalidate();   // linija razdelnika je uža u uskoj traci
            _meniSavet.SetToolTip(_meniOdjava, _meniSkupljen ? "Odjava" : null);
            _meniSavet.SetToolTip(_meniSkupi, _meniSkupljen ? "Proširi meni" : null);
        }

        private void NapraviIkoneMenija(List<SfButton> moduli)
        {
            _meniIkone.SuspendLayout();
            while (_meniIkone.Controls.Count > 0)
                _meniIkone.Controls[0].Dispose();

            foreach (SfButton modul in moduli)
            {
                var ikona = new Button
                {
                    FlatStyle = FlatStyle.Flat,
                    BackColor = modul.BackColor,
                    ForeColor = Color.White,
                    Font = SavaTheme.ButtonFontSemibold,
                    ImageAlign = ContentAlignment.MiddleCenter,
                    Size = new Size(UskiMeniSirina - modul.Margin.Horizontal, IkonaVisina),
                    Margin = modul.Margin,
                    TabStop = false,
                    Cursor = Cursors.Hand,
                    Tag = modul
                };
                ikona.FlatAppearance.BorderSize = 0;
                ikona.FlatAppearance.MouseOverBackColor = MeniPreko;
                ikona.FlatAppearance.MouseDownBackColor = MeniAktivno;

                Image slika = BelaIkona(modul);
                if (slika != null)
                    ikona.Image = slika;
                else
                    ikona.Text = modul.Text.Trim().Substring(0, 1);

                ikona.Click += IkonaMenija_Click;
                _meniSavet.SetToolTip(ikona, modul.Text.Trim());
                _meniIkone.Controls.Add(ikona);
            }

            _meniIkone.ResumeLayout(true);
        }

        private void IkonaMenija_Click(object sender, EventArgs e)
        {
            var modul = (SfButton)((Control)sender).Tag;
            InvokeOnClick(modul, EventArgs.Empty);

            // BackColorKliknut boji izabrani modul; uska traka prati iste boje
            foreach (Control c in _meniIkone.Controls)
                c.BackColor = ((Control)c.Tag).BackColor;
        }

        // Ikonica modula 20×20, bela, providnost ostaje (dugme modula je boji u belo preko Style.ImageForeColor)
        private Image BelaIkona(SfButton modul)
        {
            Image izvor = modul.Style.Image;
            if (izvor == null) return null;

            Image bela;
            if (_beleIkone.TryGetValue(modul, out bela)) return bela;

            bela = new Bitmap(20, 20);
            using (var g = Graphics.FromImage(bela))
            using (var atributi = new ImageAttributes())
            {
                atributi.SetColorMatrix(new ColorMatrix(new[]
                {
                    new float[] { 0, 0, 0, 0, 0 },
                    new float[] { 0, 0, 0, 0, 0 },
                    new float[] { 0, 0, 0, 0, 0 },
                    new float[] { 0, 0, 0, 1, 0 },
                    new float[] { 1, 1, 1, 0, 1 }
                }));
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(izvor, new Rectangle(0, 0, 20, 20), 0, 0, izvor.Width, izvor.Height, GraphicsUnit.Pixel, atributi);
            }
            _beleIkone[modul] = bela;
            return bela;
        }

        // Ime i prezime zaposlenog vezanog za korisnika (Korisnici.DeSifra -> Delavci); bez veze ili bez baze
        // ostaje korisničko ime sa prijave
        private void ImeKorisnika(string korisnik, out string ime, out string prezime)
        {
            ime = korisnik;
            prezime = "";
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand(@"
                    SELECT TOP (1) d.DeIme, d.DePriimek
                    FROM Korisnici k
                    INNER JOIN Delavci d ON k.DeSifra = d.DeSifra
                    WHERE RTRIM(LTRIM(k.Korisnik)) = @Korisnik", conn))
                {
                    cmd.Parameters.AddWithValue("@Korisnik", korisnik);
                    conn.Open();
                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read() && Convert.ToString(dr[0]).Trim() != "")
                        {
                            ime = Convert.ToString(dr[0]).Trim();
                            prezime = Convert.ToString(dr[1]).Trim();
                        }
                    }
                }
            }
            catch
            {
                // meni radi i bez imena iz baze
            }
        }

        private static string Inicijali(string ime)
        {
            string[] delovi = (ime ?? "").Split(new[] { ' ', '.', '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (delovi.Length == 0) return "?";
            string inicijali = delovi[0].Substring(0, 1) + (delovi.Length > 1 ? delovi[1].Substring(0, 1) : "");
            return inicijali.ToUpper(CultureInfo.CurrentCulture);
        }

        // Linija razdelnika, krug sa inicijalima (ime i prezime) i ime prijavljenog korisnika
        private sealed class MeniKorisnik : Control
        {
            private string _ime = "";
            private string _inicijali = "";
            private bool _skupljen;

            public MeniKorisnik()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                BackColor = MeniPozadina;
            }

            public string Ime
            {
                get { return _ime; }
                set { _ime = value ?? ""; Invalidate(); }
            }

            public string Inicijali
            {
                get { return _inicijali; }
                set { _inicijali = value ?? ""; Invalidate(); }
            }

            // ime i prezime, za savet kad je meni skupljen
            public string PunoIme { get; set; }

            public bool Skupljen
            {
                get { return _skupljen; }
                set { _skupljen = value; Invalidate(); }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                int rub = _skupljen ? 12 : 16;
                using (var linija = new Pen(MeniLinija))
                    g.DrawLine(linija, rub, 0, Width - rub, 0);

                int x = _skupljen ? (Width - 32) / 2 : CentarIkone - 16;
                var krug = new Rectangle(x, (Height - 32) / 2 + 1, 32, 32);
                using (var b = new SolidBrush(MeniAktivno))
                    g.FillEllipse(b, krug);
                TextRenderer.DrawText(g, _inicijali, SavaTheme.ButtonFontSemibold, krug, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);

                if (!_skupljen)
                {
                    var tekst = new Rectangle(TekstOdIvice, krug.Top, Width - TekstOdIvice - 12, krug.Height);
                    TextRenderer.DrawText(g, _ime, SavaTheme.ButtonFontSemibold, tekst, Color.White,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine
                        | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }

        // „Odjava“: vrata sa strelicom; u uskoj traci samo ikonica
        private sealed class MeniOdjava : Control
        {
            private bool _skupljen;
            private bool _preko;

            public MeniOdjava()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                BackColor = MeniPozadina;
                Cursor = Cursors.Hand;
                AccessibleRole = AccessibleRole.PushButton;
                AccessibleName = "Odjava";
            }

            public bool Skupljen
            {
                get { return _skupljen; }
                set { _skupljen = value; Invalidate(); }
            }

            protected override void OnMouseEnter(EventArgs e) { _preko = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _preko = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                var red = new Rectangle(8, 0, Width - 16, Height);
                if (_preko)
                    using (var b = new SolidBrush(MeniPreko))
                    using (GraphicsPath p = MeniSkupi.Zaobljeno(red, 6))
                        g.FillPath(b, p);

                Color boja = _preko ? Color.White : SavaTheme.MenuText;
                float c = _skupljen ? Width / 2f : CentarIkone;
                float sredina = Height / 2f;
                using (var olovka = new Pen(boja, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    // vrata (otvoren pravougaonik) i strelica napolje
                    g.DrawLines(olovka, new[]
                    {
                        new PointF(c + 1, sredina - 7), new PointF(c - 6, sredina - 7),
                        new PointF(c - 6, sredina + 7), new PointF(c + 1, sredina + 7)
                    });
                    g.DrawLine(olovka, c - 2, sredina, c + 7, sredina);
                    g.DrawLines(olovka, new[] { new PointF(c + 4, sredina - 3), new PointF(c + 7, sredina), new PointF(c + 4, sredina + 3) });
                }

                if (!_skupljen)
                {
                    var tekst = new Rectangle(TekstOdIvice, 0, Width - TekstOdIvice - 12, Height);
                    TextRenderer.DrawText(g, "Odjava", SavaTheme.ButtonFont, tekst, boja,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                }
            }
        }

        // „‹ Skupi meni“; u uskoj traci samo „›“ (proširi)
        private sealed class MeniSkupi : Control
        {
            private bool _skupljen;
            private bool _preko;

            public MeniSkupi()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
                    | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                BackColor = MeniPozadina;
                Cursor = Cursors.Hand;
            }

            public bool Skupljen
            {
                get { return _skupljen; }
                set { _skupljen = value; Invalidate(); }
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                _preko = true;
                Invalidate();
                base.OnMouseEnter(e);
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                _preko = false;
                Invalidate();
                base.OnMouseLeave(e);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;

                var red = new Rectangle(8, 0, Width - 16, 40);
                if (_preko)
                    using (var b = new SolidBrush(MeniPreko))
                    using (GraphicsPath p = Zaobljeno(red, 6))
                        g.FillPath(b, p);

                Color boja = _preko ? Color.White : SavaTheme.MenuText;
                float c = _skupljen ? Width / 2f : CentarIkone;
                float smer = _skupljen ? 1f : -1f;     // > proširi, < skupi
                float sredina = red.Top + red.Height / 2f;
                using (var olovka = new Pen(boja, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    g.DrawLines(olovka, new[]
                    {
                        new PointF(c - 2.5f * smer, sredina - 5),
                        new PointF(c + 2.5f * smer, sredina),
                        new PointF(c - 2.5f * smer, sredina + 5)
                    });
                }

                if (!_skupljen)
                {
                    var tekst = new Rectangle(TekstOdIvice, red.Top, Width - TekstOdIvice - 12, red.Height);
                    TextRenderer.DrawText(g, "Skupi meni", SavaTheme.ButtonFont, tekst, boja,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                }
            }

            internal static GraphicsPath Zaobljeno(Rectangle r, int radijus)
            {
                int d = radijus * 2;
                var p = new GraphicsPath();
                p.AddArc(r.X, r.Y, d, d, 180, 90);
                p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                p.CloseFigure();
                return p;
            }
        }
    }
}
