using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Theme.Controls
{
    // Red na kartici grupe: tekst stavke i radnja na klik. Stavka bez funkcije („u pripremi“) ima samo drugu boju.
    public sealed class RedKartice
    {
        public string Tekst;
        public string Opis;      // savet: putanja i način otvaranja
        public Action Radnja;    // null = u pripremi
    }

    public sealed class GrupaKartica
    {
        public string Naslov;
        public List<RedKartice> Redovi = new List<RedKartice>();
    }

    // Stranica modula u glavnom prozoru Leget+ (PLAN-LEGET-PLUS-NOVI-DIZAJN.md, faza 3) i rezultati pretrage:
    // naslov i kartice grupa raspoređene u kolone (kartica ide u najkraću kolonu).
    public class StranicaModula : Panel
    {
        private const int Margina = 20;
        private const int Razmak = 16;

        private readonly Label _naslov;
        private readonly Label _podnaslov;
        private readonly List<KarticaGrupe> _kartice = new List<KarticaGrupe>();
        private readonly ToolTip _savet = new ToolTip();
        private bool _radi;

        public StranicaModula()
        {
            AutoScroll = true;
            DoubleBuffered = true;
            BackColor = SavaTheme.Surface;
            _naslov = new Label { Parent = this, AutoSize = true, Font = SavaTheme.FormTitleFont, ForeColor = SavaTheme.Text, BackColor = Color.Transparent };
            _podnaslov = new Label { Parent = this, AutoSize = true, Font = SavaTheme.LabelFont, ForeColor = SavaTheme.Label, BackColor = Color.Transparent };
        }

        public void Prikazi(string naslov, string podnaslov, IEnumerable<GrupaKartica> grupe)
        {
            SuspendLayout();
            foreach (KarticaGrupe k in _kartice)
            {
                foreach (StavkaKartice s in k.Stavke)
                    _savet.SetToolTip(s, null);   // ToolTip bi inače zadržao oslobođene stavke (pretraga ide na svako slovo)
                k.Dispose();
            }
            _kartice.Clear();
            AutoScrollPosition = Point.Empty;
            _naslov.Text = naslov;
            _podnaslov.Text = podnaslov ?? "";
            _podnaslov.Visible = _podnaslov.Text.Length > 0;
            foreach (GrupaKartica g in grupe)
                _kartice.Add(new KarticaGrupe(g, _savet) { Parent = this });
            ResumeLayout(false);
            Rasporedi();
        }

        private IEnumerable<StavkaKartice> StavkeKojeRade => _kartice.SelectMany(k => k.Stavke).Where(s => s.Radi);

        public void FokusPrveStavke()
        {
            StavkaKartice prva = StavkeKojeRade.FirstOrDefault();
            if (prva != null) prva.Focus();
        }

        // Enter u polju za pretragu: pokreće prvu stavku koja radi
        public bool PokreniPrvu()
        {
            StavkaKartice prva = StavkeKojeRade.FirstOrDefault();
            if (prva == null) return false;
            prva.Pokreni();
            return true;
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            Rasporedi();
        }

        private void Rasporedi()
        {
            if (_radi || ClientSize.Width <= 0) return;
            _radi = true;
            SuspendLayout();
            int sirinaNaPocetku = ClientSize.Width;
            int pomak = AutoScrollPosition.Y;

            _naslov.Location = new Point(Margina - 2, 16 + pomak);
            int y = _naslov.Bottom + 2;
            if (_podnaslov.Visible)
            {
                _podnaslov.Location = new Point(Margina, y);
                y = _podnaslov.Bottom;
            }
            y += 14;

            int dostupno = sirinaNaPocetku - 2 * Margina;
            int kolona = dostupno >= 1000 ? 3 : dostupno >= 640 ? 2 : 1;
            int sirina = Math.Max(200, (dostupno - (kolona - 1) * Razmak) / kolona);
            var visine = new int[kolona];
            foreach (KarticaGrupe k in _kartice)
            {
                int i = Array.IndexOf(visine, visine.Min());
                int visina = k.Rasporedi(sirina);
                k.SetBounds(Margina + i * (sirina + Razmak), y + visine[i], sirina, visina);
                visine[i] += visina + Razmak;
            }
            AutoScrollMinSize = new Size(0, y - pomak + visine.Max() + Margina);
            ResumeLayout(true);
            _radi = false;
            // pojava klizača sužava površinu, pa kartice moraju ponovo da stanu po širini
            if (ClientSize.Width != sirinaNaPocetku) Rasporedi();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _savet.Dispose();
            base.Dispose(disposing);
        }
    }

    // Kartica grupe: bela, okvir Linija, naslov grupe i broj stavki, ispod redovi
    public class KarticaGrupe : Panel
    {
        private const int VisinaZaglavlja = 44;
        private const int VisinaReda = 34;

        private readonly string _naslov;
        private readonly List<StavkaKartice> _stavke = new List<StavkaKartice>();

        public KarticaGrupe(GrupaKartica grupa, ToolTip savet)
        {
            _naslov = grupa.Naslov;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = SavaTheme.White;
            foreach (RedKartice red in grupa.Redovi)
            {
                var s = new StavkaKartice(red) { Parent = this };
                if (!string.IsNullOrEmpty(red.Opis)) savet.SetToolTip(s, red.Opis);
                _stavke.Add(s);
            }
        }

        public IEnumerable<StavkaKartice> Stavke => _stavke;

        public int Rasporedi(int sirina)
        {
            for (int i = 0; i < _stavke.Count; i++)
                _stavke[i].SetBounds(1, VisinaZaglavlja + i * VisinaReda, sirina - 2, VisinaReda);
            return VisinaZaglavlja + _stavke.Count * VisinaReda + 1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (var olovka = new Pen(SavaTheme.Line))
            {
                g.DrawRectangle(olovka, 0, 0, Width - 1, Height - 1);
                g.DrawLine(olovka, 1, VisinaZaglavlja - 1, Width - 2, VisinaZaglavlja - 1);
            }
            var red = new Rectangle(16, 0, Width - 70, VisinaZaglavlja);
            TextRenderer.DrawText(g, _naslov, SavaTheme.SubtitleFont, red, SavaTheme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            string broj = _stavke.Count.ToString();
            Size t = TextRenderer.MeasureText(g, broj, SavaTheme.GridHeaderFont, Size.Empty, TextFormatFlags.NoPadding);
            int d = 20;
            int sirinaPilule = Math.Max(d, t.Width + 12);
            var pilula = new Rectangle(Width - sirinaPilule - 14, (VisinaZaglavlja - d) / 2, sirinaPilule, d);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(SavaTheme.GridHeader))
            using (GraphicsPath p = Crtez.Zaobljeno(pilula, d / 2))
                g.FillPath(b, p);
            g.SmoothingMode = SmoothingMode.Default;
            TextRenderer.DrawText(g, broj, SavaTheme.GridHeaderFont, pilula, SavaTheme.Label,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    // Red kartice: klik, Enter ili razmak pokreće stavku; strelice gore i dole prelaze na susednu stavku.
    // Stavka u fokusu ima cijan oznaku levo i pozadinu izabranog reda.
    public class StavkaKartice : Control
    {
        private readonly Action _radnja;
        private bool _preko;

        public StavkaKartice(RedKartice red)
        {
            _radnja = red.Radnja;
            Text = red.Tekst;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = SavaTheme.White;
            TabStop = Radi;
            Cursor = Radi ? Cursors.Hand : Cursors.Default;
            AccessibleRole = AccessibleRole.PushButton;
            AccessibleName = Radi ? red.Tekst : red.Tekst + " (u pripremi)";
        }

        public bool Radi => _radnja != null;

        public void Pokreni()
        {
            if (_radnja != null) _radnja();
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Radi) Focus();
            Pokreni();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Up || keyData == Keys.Down || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                Pokreni();
            }
            else if ((e.KeyCode == Keys.Up || e.KeyCode == Keys.Down) && Parent != null && Parent.Parent != null)
            {
                e.Handled = true;
                Parent.Parent.SelectNextControl(this, e.KeyCode == Keys.Down, true, true, false);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _preko = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _preko = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color pozadina = Focused ? SavaTheme.SelectedRow : (_preko && Radi) ? SavaTheme.HoverLight : SavaTheme.White;
            g.Clear(pozadina);
            using (var olovka = new Pen(SavaTheme.GridLine))
                g.DrawLine(olovka, 0, Height - 1, Width, Height - 1);
            if (Focused)
                using (var b = new SolidBrush(SavaTheme.Cyan))
                    g.FillRectangle(b, 0, 0, 3, Height);

            var mesto = new Rectangle(16, 0, Width - 16 - 30, Height);
            TextRenderer.DrawText(g, Text, SavaTheme.FieldFont, mesto, Radi ? SavaTheme.Text : SavaTheme.UPripremiTekst,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            if (Radi && (_preko || Focused))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float cx = Width - 18, cy = Height / 2f;
                using (var olovka = new Pen(SavaTheme.Label, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                    g.DrawLines(olovka, new[] { new PointF(cx - 3, cy - 5), new PointF(cx + 2, cy), new PointF(cx - 3, cy + 5) });
            }
        }
    }
}
