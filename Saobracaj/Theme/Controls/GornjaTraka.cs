using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Saobracaj.Theme.Controls
{
    public enum NavIkona { Nazad, Napred, Meni, Jos }

    // Gornja traka glavnog prozora Leget+ (PLAN-LEGET-PLUS-NOVI-DIZAJN.md, faza 2): logo, Nazad / Napred / Meni,
    // jezičci otvorenih formi, pretraga formi, korisnik sa satom i dugmad prozora. Pozadina je Leget plava.
    // Traka samo prikazuje i javlja klikove; istoriju i otvaranje formi vodi NewMain (NewMain.Navigacija.cs).
    public class GornjaTraka : Panel
    {
        public const int Visina = 52;
        private const int VisinaJezicka = 36;

        private Control _logo;
        private readonly List<Control> _desno = new List<Control>();
        private readonly List<JezicakForme> _jezicci = new List<JezicakForme>();
        private readonly ToolTip _savet = new ToolTip();
        private readonly NavDugme _jos;
        private readonly ContextMenuStrip _skriveni = new ContextMenuStrip();

        public NavDugme Nazad { get; }
        public NavDugme Napred { get; }
        public NavDugme Meni { get; }
        public PoljePretrage Pretraga { get; }
        public KorisnikSat Korisnik { get; }

        public event EventHandler<Form> JezicakIzabran;
        public event EventHandler<Form> JezicakZatvori;
        public event EventHandler Dvoklik;

        public GornjaTraka(string imeKorisnika, string inicijali)
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            BackColor = SavaTheme.Primary;
            Height = Visina;

            Nazad = new NavDugme(NavIkona.Nazad, "Nazad") { Parent = this };
            Napred = new NavDugme(NavIkona.Napred, "Napred") { Parent = this };
            Meni = new NavDugme(NavIkona.Meni, "Meni modula") { Parent = this };
            _jos = new NavDugme(NavIkona.Jos, "Ostale otvorene forme") { Parent = this, Visible = false };
            _jos.Click += (s, e) => _skriveni.Show(_jos, new Point(0, _jos.Height));
            _savet.SetToolTip(Meni, "Meni modula (Alt Home)");

            Pretraga = new PoljePretrage { Parent = this };
            Korisnik = new KorisnikSat(imeKorisnika, inicijali) { Parent = this };
        }

        public void PostaviLogo(Control logo)
        {
            _logo = logo;
            logo.Parent = this;
            PerformLayout();
        }

        // Kontrole uz desnu ivicu (npr. dugmad prozora), redom sleva nadesno
        public void DodajDesno(params Control[] kontrole)
        {
            foreach (Control c in kontrole)
            {
                c.Parent = this;
                _desno.Add(c);
            }
            PerformLayout();
        }

        // Opis je naziv stranice na koju dugme vodi; null znači da dugme nije dostupno
        public void PostaviNavigaciju(string opisNazad, string opisNapred, bool meniDostupan)
        {
            Nazad.Enabled = opisNazad != null;
            Napred.Enabled = opisNapred != null;
            Meni.Enabled = meniDostupan;
            _savet.SetToolTip(Nazad, opisNazad == null ? "Nazad (Alt ←)" : "Nazad: " + opisNazad + " (Alt ←)");
            _savet.SetToolTip(Napred, opisNapred == null ? "Napred (Alt →)" : "Napred: " + opisNapred + " (Alt →)");
        }

        // Jezičci otvorenih formi: naziv jezička i opis (putanja) za savet; aktivna je forma koja se vidi (ili null)
        public void PostaviJezicke(IEnumerable<Tuple<Form, string, string>> forme, Form aktivna)
        {
            SuspendLayout();
            foreach (JezicakForme j in _jezicci)
            {
                _savet.SetToolTip(j, null);
                j.Dispose();
            }
            _jezicci.Clear();
            foreach (Tuple<Form, string, string> f in forme)
            {
                var j = new JezicakForme(f.Item1, f.Item2) { Parent = this, Aktivan = f.Item1 == aktivna };
                j.Izabran += (s, e) => JezicakIzabran?.Invoke(this, ((JezicakForme)s).Forma);
                j.Zatvori += (s, e) => JezicakZatvori?.Invoke(this, ((JezicakForme)s).Forma);
                _savet.SetToolTip(j, f.Item3 + "\n(Ctrl F4 ili srednji taster miša zatvara)");
                _jezicci.Add(j);
            }
            ResumeLayout(false);
            PerformLayout();
            Invalidate();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (Korisnik == null) return;   // poziva se i iz konstruktora, pre nego što postoje svi delovi trake

            int x = 12;
            if (_logo != null && _logo.Visible)
            {
                _logo.SetBounds(x, (Height - _logo.Height) / 2, _logo.Width, _logo.Height);
                x = _logo.Right + 14;
            }
            foreach (NavDugme d in new[] { Nazad, Napred, Meni })
            {
                d.SetBounds(x, (Height - 36) / 2, 36, 36);
                x += 38;
            }
            x += 10;

            int desno = Width - 4;
            for (int i = _desno.Count - 1; i >= 0; i--)
            {
                Control c = _desno[i];
                if (!c.Visible) continue;
                desno -= c.Width;
                c.Location = new Point(desno, (Height - c.Height) / 2);
                desno -= 2;
            }
            desno -= 12;
            Korisnik.SetBounds(desno - 200, 6, 200, Height - 12);
            desno = Korisnik.Left - 16;
            Pretraga.SetBounds(desno - 260, (Height - 32) / 2, 260, 32);
            RasporediJezicke(x, Pretraga.Left - 16);
        }

        // Koliko jezičaka stane: prvo u željenoj širini, pa sabijeno do najmanje; ostali idu u listu iza dugmeta „»“.
        // Aktivni jezičak je uvek među prikazanima.
        private void RasporediJezicke(int levo, int desno)
        {
            // Clear ne oslobađa stavke, a one drže jezičke i forme (raspored ide na svaku navigaciju i promenu veličine)
            foreach (ToolStripItem stavka in _skriveni.Items.Cast<ToolStripItem>().ToList())
                stavka.Dispose();
            _skriveni.Items.Clear();
            int mesto = Math.Max(0, desno - levo);
            const int najmanja = 110, razmak = 2;
            int potrebno = _jezicci.Sum(j => j.ZeljenaSirina() + razmak);

            List<JezicakForme> prikazani = _jezicci.ToList();
            bool sabijeno = potrebno > mesto;
            if (sabijeno && _jezicci.Count * (najmanja + razmak) > mesto)
            {
                int koliko = Math.Max(1, (mesto - 40) / (najmanja + razmak));
                JezicakForme aktivan = _jezicci.FirstOrDefault(j => j.Aktivan);
                prikazani = _jezicci.Take(koliko).ToList();
                if (aktivan != null && !prikazani.Contains(aktivan))
                {
                    prikazani.RemoveAt(prikazani.Count - 1);
                    prikazani.Add(aktivan);
                }
            }

            int x = levo;
            int sirinaSabijenog = prikazani.Count == 0 ? 0
                : Math.Max(najmanja, (mesto - (prikazani.Count < _jezicci.Count ? 40 : 0)) / prikazani.Count - razmak);
            foreach (JezicakForme j in _jezicci)
            {
                if (!prikazani.Contains(j))
                {
                    j.Visible = false;
                    JezicakForme skriveni = j;
                    _skriveni.Items.Add(j.Text, null, (s, e) => JezicakIzabran?.Invoke(this, skriveni.Forma));
                    continue;
                }
                int w = sabijeno ? Math.Min(j.ZeljenaSirina(), sirinaSabijenog) : j.ZeljenaSirina();
                j.SetBounds(x, Height - VisinaJezicka, w, VisinaJezicka);
                j.Visible = true;
                x += w + razmak;
            }
            _jos.Visible = _skriveni.Items.Count > 0;
            if (_jos.Visible)
                _jos.SetBounds(x + 2, (Height - 36) / 2, 36, 36);
        }

        // Prazna površina trake pomera prozor (forma nema naslovnu traku); dvoklik menja veličinu prozora
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (e.Clicks == 2)
            {
                Dvoklik?.Invoke(this, EventArgs.Empty);
                return;
            }
            Form forma = FindForm();
            if (forma == null) return;
            ReleaseCapture();
            SendMessage(forma.Handle, 0xA1, (IntPtr)2, IntPtr.Zero);   // WM_NCLBUTTONDOWN, HTCAPTION
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _savet.Dispose();
                _skriveni.Dispose();
            }
            base.Dispose(disposing);
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
    }

    // Kvadratno dugme sa jednobojnom ikonom (bela) u gornjoj traci
    public class NavDugme : Control
    {
        private readonly NavIkona _ikona;
        private bool _preko;

        public NavDugme(NavIkona ikona, string opis)
        {
            _ikona = ikona;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = opis;
        }

        protected override void OnMouseEnter(EventArgs e) { _preko = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _preko = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            _preko = false;
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_preko && Enabled)
                using (var b = new SolidBrush(SavaTheme.PrimaryHover))
                using (GraphicsPath p = Crtez.Zaobljeno(new Rectangle(0, 0, Width - 1, Height - 1), 4))
                    g.FillPath(b, p);

            Color boja = Enabled ? Color.White : Color.FromArgb(90, Color.White);
            float cx = Width / 2f, cy = Height / 2f;
            using (var olovka = new Pen(boja, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                switch (_ikona)
                {
                    case NavIkona.Nazad:
                        g.DrawLines(olovka, new[] { new PointF(cx + 3, cy - 6), new PointF(cx - 3, cy), new PointF(cx + 3, cy + 6) });
                        break;
                    case NavIkona.Napred:
                        g.DrawLines(olovka, new[] { new PointF(cx - 3, cy - 6), new PointF(cx + 3, cy), new PointF(cx - 3, cy + 6) });
                        break;
                    case NavIkona.Meni:   // četiri kvadrata: meni modula
                        foreach (var t in new[] { new PointF(-7, -7), new PointF(1, -7), new PointF(-7, 1), new PointF(1, 1) })
                            g.DrawRectangle(olovka, cx + t.X, cy + t.Y, 6, 6);
                        break;
                    case NavIkona.Jos:
                        g.DrawLines(olovka, new[] { new PointF(cx - 6, cy - 5), new PointF(cx - 1, cy), new PointF(cx - 6, cy + 5) });
                        g.DrawLines(olovka, new[] { new PointF(cx + 1, cy - 5), new PointF(cx + 6, cy), new PointF(cx + 1, cy + 5) });
                        break;
                }
            }
        }
    }

    // Jezičak otvorene forme: klik je prikazuje, „×“ ili srednji taster miša je zatvara.
    // Aktivni jezičak ima boju radne površine i spaja se sa formom ispod trake.
    public class JezicakForme : Control
    {
        private bool _preko, _prekoX, _aktivan;

        public Form Forma { get; }
        public event EventHandler Izabran;
        public event EventHandler Zatvori;

        public JezicakForme(Form forma, string naziv)
        {
            Forma = forma;
            Text = naziv;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PageTab;
            AccessibleName = naziv;
        }

        public bool Aktivan
        {
            get { return _aktivan; }
            set { _aktivan = value; Invalidate(); }
        }

        private Font Slova => _aktivan ? SavaTheme.ButtonFontSemibold : SavaTheme.ButtonFont;
        private Rectangle ZonaX => new Rectangle(Width - 28, (Height - 20) / 2, 20, 20);

        public int ZeljenaSirina()
        {
            int tekst = TextRenderer.MeasureText(Text ?? "", SavaTheme.ButtonFontSemibold, Size.Empty,
                TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
            return Math.Min(240, tekst + 52);
        }

        protected override void OnMouseEnter(EventArgs e) { _preko = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _preko = false; _prekoX = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool x = ZonaX.Contains(e.Location);
            if (x == _prekoX) return;
            _prekoX = x;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!ClientRectangle.Contains(e.Location)) return;
            if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && ZonaX.Contains(e.Location)))
                Zatvori?.Invoke(this, EventArgs.Empty);
            else if (e.Button == MouseButtons.Left)
                Izabran?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color pozadina = _aktivan ? SavaTheme.Surface
                : Color.FromArgb(_preko ? 56 : 30, Color.White);
            using (var b = new SolidBrush(pozadina))
            using (GraphicsPath p = Crtez.ZaobljenoGore(new Rectangle(0, 0, Width, Height), 6))
                g.FillPath(b, p);

            Color tekst = _aktivan ? SavaTheme.Text : Color.White;
            var red = new Rectangle(14, 0, ZonaX.X - 18, Height);
            TextRenderer.DrawText(g, Text, Slova, red, tekst,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            Rectangle x = ZonaX;
            if (_prekoX)
                using (var b = new SolidBrush(_aktivan ? SavaTheme.HoverLight : Color.FromArgb(60, Color.White)))
                using (GraphicsPath p = Crtez.Zaobljeno(x, 4))
                    g.FillPath(b, p);
            Color bojaX = _aktivan ? SavaTheme.Label : Color.FromArgb(220, Color.White);
            using (var olovka = new Pen(bojaX, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                float cx = x.X + x.Width / 2f, cy = x.Y + x.Height / 2f;
                g.DrawLine(olovka, cx - 4, cy - 4, cx + 4, cy + 4);
                g.DrawLine(olovka, cx + 4, cy - 4, cx - 4, cy + 4);
            }
        }
    }

    // Polje „Pretraži forme (Ctrl K)“: belo polje sa lupom; tekst se kuca u Unos
    public class PoljePretrage : Control
    {
        private const int EM_SETCUEBANNER = 0x1501;

        public TextBox Unos { get; }

        public PoljePretrage()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.IBeam;
            Unos = new TextBox
            {
                Parent = this,
                BorderStyle = BorderStyle.None,
                Font = SavaTheme.FieldFont,
                ForeColor = SavaTheme.Text,
                BackColor = SavaTheme.White
            };
            Unos.HandleCreated += (s, e) => SendMessage(Unos.Handle, EM_SETCUEBANNER, (IntPtr)1, "Pretraži forme (Ctrl K)");
            Unos.GotFocus += (s, e) => Invalidate();
            Unos.LostFocus += (s, e) => Invalidate();
            AccessibleName = "Pretraži forme";
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Unos.Focus();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (Unos == null) return;
            Unos.SetBounds(32, (Height - Unos.Height) / 2, Math.Max(10, Width - 40), Unos.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var okvir = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Crtez.Zaobljeno(okvir, 4))
            {
                using (var b = new SolidBrush(SavaTheme.White))
                    g.FillPath(b, p);
                if (Unos.Focused)
                    using (var olovka = new Pen(SavaTheme.Cyan, 2f))
                        g.DrawPath(olovka, p);
            }
            using (var olovka = new Pen(SavaTheme.Label, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                float cy = Height / 2f;
                g.DrawEllipse(olovka, 11, cy - 7, 10, 10);
                g.DrawLine(olovka, 19.5f, cy + 1.5f, 23.5f, cy + 5.5f);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
    }

    // Gornji desni ugao: prijavljeni korisnik (krug sa inicijalima i ime) i sat sa datumom
    public class KorisnikSat : Control
    {
        private static readonly string[] Dani = { "ned", "pon", "uto", "sre", "čet", "pet", "sub" };
        private readonly string _ime;
        private readonly string _inicijali;
        private readonly Timer _sat = new Timer { Interval = 5000 };
        private string _prikazano = "";

        public KorisnikSat(string ime, string inicijali)
        {
            _ime = (ime ?? "").Trim();
            _inicijali = string.IsNullOrEmpty(inicijali) ? "?" : inicijali;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            AccessibleRole = AccessibleRole.StaticText;
            _sat.Tick += (s, e) => { if (DateTime.Now.ToString("HH:mm") != _prikazano) Invalidate(); };   // precrtava se kad se promeni minut
            _sat.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            DateTime sada = DateTime.Now;
            _prikazano = sada.ToString("HH:mm");
            AccessibleName = _ime + ", " + _prikazano;

            const int kolonaSata = 86;
            var krug = new Rectangle(0, (Height - 32) / 2, 32, 32);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(SavaTheme.Night))
                g.FillEllipse(b, krug);
            g.SmoothingMode = SmoothingMode.Default;
            TextRenderer.DrawText(g, _inicijali, SavaTheme.ButtonFontSemibold, krug, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);

            int x = krug.Right + 10;
            int sredina = Height / 2;
            Color sporedno = Color.FromArgb(215, Color.White);
            const TextFormatFlags levo = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            int sirinaImena = Width - x - kolonaSata - 10;
            TextRenderer.DrawText(g, _ime, SavaTheme.ButtonFontSemibold, new Rectangle(x, 0, sirinaImena, sredina), Color.White, levo | TextFormatFlags.Bottom);
            TextRenderer.DrawText(g, "Prijavljen", SavaTheme.LabelFont, new Rectangle(x, sredina + 1, sirinaImena, sredina), sporedno, levo);

            int linija = Width - kolonaSata - 4;
            using (var olovka = new Pen(Color.FromArgb(70, Color.White)))
                g.DrawLine(olovka, linija, 6, linija, Height - 6);

            const TextFormatFlags desno = TextFormatFlags.Right | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            var kolona = new Rectangle(Width - kolonaSata, 0, kolonaSata, sredina);
            TextRenderer.DrawText(g, _prikazano, SavaTheme.HeaderTitleFont, kolona, Color.White, desno | TextFormatFlags.Bottom);
            string datum = Dani[(int)sada.DayOfWeek] + " " + sada.ToString("dd.MM.yyyy");
            TextRenderer.DrawText(g, datum, SavaTheme.LabelFont, new Rectangle(Width - kolonaSata - 10, sredina + 1, kolonaSata + 10, sredina), sporedno, desno);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _sat.Dispose();
            base.Dispose(disposing);
        }
    }

    internal static class Crtez
    {
        public static GraphicsPath Zaobljeno(Rectangle r, int radijus)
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

        public static GraphicsPath ZaobljenoGore(Rectangle r, int radijus)
        {
            int d = radijus * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d - 1, r.Y, d, d, 270, 90);
            p.AddLine(r.Right - 1, r.Bottom, r.X, r.Bottom);
            p.CloseFigure();
            return p;
        }
    }
}
