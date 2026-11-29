using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Saobracaj.Theme;

namespace Saobracaj.Dashboard
{
    // Početna strana: pregled kontejnera u TerminalPriv (brodari, statusi, vrste, starost, stanje, gate).
    // Samo pregled, ništa se ne upisuje u bazu. Crta se GDI+-om (bez novih paketa), boje iz SavaTheme.
    // Klik na brodara filtrira ostale kartice; ponovni klik (ili "x" na čipu) poništava filter.
    public class TerminalPrivDashboard : UserControl
    {
        // ---------- podaci ----------
        private sealed class Red
        {
            public string Brodar, Status, Vrsta, Stanje, Gate;
            public DateTime? GateIn;
        }

        private const string NemaBrodara = "(bez brodara)";
        private const int OsvezavanjeMs = 60000;
        private const int MinSirina = 1000, MinVisina = 750;   // KPI red + dva reda kartica po 250 px

        private List<Red> _redovi = new List<Red>();
        private DateTime _serverSada = DateTime.Now;
        private DateTime _osvezeno = DateTime.MinValue;
        private string _greska;
        private bool _ucitava;
        private string _izabraniBrodar;                       // filter

        // izvedeno (Recompute)
        private List<KeyValuePair<string, int>> _brodari = new List<KeyValuePair<string, int>>();
        private List<KeyValuePair<string, int>> _statusi = new List<KeyValuePair<string, int>>();
        private List<KeyValuePair<string, int>> _vrste = new List<KeyValuePair<string, int>>();
        private List<KeyValuePair<string, int>> _stanja = new List<KeyValuePair<string, int>>();
        private List<KeyValuePair<string, int>> _gate = new List<KeyValuePair<string, int>>();
        private int[] _starost = new int[5];
        private int _bezDatuma, _ukupno, _puni, _prazni, _uRadu, _brojBrodara;

        private static readonly string[] StarostNazivi = { "do 7 dana", "8–14 dana", "15–30 dana", "31–60 dana", "preko 60" };

        // ---------- izgled ----------
        private static readonly Font FBig = new Font("Segoe UI Light", 30f);
        private static readonly Font FDonut = new Font("Segoe UI Light", 20f);
        private static readonly Font FHello = new Font("Segoe UI Semibold", 20f);
        private static readonly Font FCardTitle = new Font("Segoe UI Semibold", 9.5f);
        private static readonly Font FText = new Font("Segoe UI", 9.5f);
        private static readonly Font FSmall = new Font("Segoe UI", 8.5f);
        private static readonly Font FNum = new Font("Segoe UI Semibold", 9.5f);

        // ---------- animacija i miš ----------
        private readonly Timer _tajmer = new Timer { Interval = 16 };
        private readonly Timer _osvezavanje = new Timer { Interval = OsvezavanjeMs };
        private readonly ToolTip _tip = new ToolTip();
        private DateTime _animStart = DateTime.MinValue;
        private float _anim = 1f;                             // 0..1 pojavljivanje i punjenje
        private float _hoverT;                                // 0..1 hover izabrane stavke
        private string _hoverKey;
        private readonly List<KeyValuePair<RectangleF, string>> _hits = new List<KeyValuePair<RectangleF, string>>();
        private string _tipTekst;

        private static bool Animacije { get { return SystemInformation.UIEffectsEnabled; } }

        public TerminalPrivDashboard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = SavaTheme.Surface;
            AutoScroll = true;
            AutoScrollMinSize = new Size(MinSirina, MinVisina);
            Name = "TerminalPrivDashboard";

            _tajmer.Tick += (s, e) => Korak();
            _osvezavanje.Tick += (s, e) =>
            {
                if (IsDisposed || !Prikazan()) { _osvezavanje.Stop(); return; }
                UcitajAsync();
            };
        }

        // Glavni prozor početnu stranu sakrije i izvadi iz panela, ali je ne zatvara (NewMain.ShowHome pravi novu),
        // pa se osvežava samo dok je kontrola stvarno na ekranu.
        private bool Prikazan()
        {
            if (!Visible) return false;
            Control c = this;
            while (c.Parent != null) c = c.Parent;
            var f = c as Form;
            return f != null && f.TopLevel;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tajmer.Dispose();
                _osvezavanje.Dispose();
                _tip.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (DesignMode) return;
            UcitajAsync();
            _osvezavanje.Start();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (DesignMode || !IsHandleCreated) return;
            if (!Prikazan()) { _osvezavanje.Stop(); return; }
            _osvezavanje.Start();
            if ((DateTime.Now - _osvezeno).TotalSeconds > 30) UcitajAsync();
        }

        // fokus na klik, da točkić miša pomera skrol na manjem ekranu
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (CanFocus && !Focused) Focus();
        }

        // ================= UČITAVANJE =================
        private async void UcitajAsync()
        {
            if (_ucitava) return;
            _ucitava = true;
            PokreniTajmer();
            Invalidate();

            const string sql =
                "SELECT ISNULL(NULLIF(LTRIM(RTRIM(BRODAR)), N''), N'" + NemaBrodara + "'), " +
                "       ISNULL(NULLIF(LTRIM(RTRIM(STATUS)), N''), N'?'), " +
                "       ISNULL(NULLIF(LTRIM(RTRIM(VRSTA)), N''), N'(bez vrste)'), " +
                "       ISNULL(NULLIF(LTRIM(RTRIM(STANJE)), N''), N'(nije upisano)'), " +
                "       [GATE_IN_E/F], " +
                "       ISNULL(NULLIF(LTRIM(RTRIM([GATE_IN/_GATE_OUT])), N''), N'(nije upisano)') " +
                "FROM dbo.TerminalPriv; " +
                "SELECT GETDATE();";
            string cs = Saobracaj.Sifarnici.frmLogovanje.connectionString;

            try
            {
                var rez = await Task.Run(() =>
                {
                    var lista = new List<Red>();
                    DateTime sada = DateTime.Now;
                    using (var con = new SqlConnection(cs))
                    using (var cmd = new SqlCommand(sql, con))
                    {
                        con.Open();
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                lista.Add(new Red
                                {
                                    Brodar = rd.GetString(0),
                                    Status = rd.GetString(1),
                                    Vrsta = rd.GetString(2),
                                    Stanje = rd.GetString(3),
                                    GateIn = rd.IsDBNull(4) ? (DateTime?)null : rd.GetDateTime(4),
                                    Gate = rd.GetString(5)
                                });
                            }
                            if (rd.NextResult() && rd.Read()) sada = rd.GetDateTime(0);
                        }
                    }
                    return new Tuple<List<Red>, DateTime>(lista, sada);
                });

                if (IsDisposed) return;
                _redovi = rez.Item1;
                _serverSada = rez.Item2;
                _osvezeno = DateTime.Now;
                _greska = null;
                if (_izabraniBrodar != null && !_redovi.Any(r => r.Brodar == _izabraniBrodar))
                    _izabraniBrodar = null;
                Recompute();
                PocniAnimaciju();
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                _greska = "Podaci nisu učitani: " + ex.Message;
            }
            finally
            {
                _ucitava = false;
                if (!IsDisposed) Invalidate();
            }
        }

        // ================= RAČUNANJE =================
        private static List<KeyValuePair<string, int>> Grupisi(IEnumerable<Red> redovi, Func<Red, string> kljuc)
        {
            return redovi.GroupBy(kljuc)
                         .Select(g => new KeyValuePair<string, int>(g.Key, g.Count()))
                         .OrderByDescending(p => p.Value)
                         .ThenBy(p => p.Key, StringComparer.CurrentCultureIgnoreCase)
                         .ToList();
        }

        private void Recompute()
        {
            // brodari uvek na svim redovima (kartica je ujedno i filter)
            _brodari = Grupisi(_redovi, r => r.Brodar);

            var f = _izabraniBrodar == null ? _redovi : _redovi.Where(r => r.Brodar == _izabraniBrodar).ToList();
            _ukupno = f.Count;
            _statusi = Grupisi(f, r => r.Status);
            _vrste = Grupisi(f, r => r.Vrsta);
            _stanja = Grupisi(f, r => r.Stanje);
            _gate = Grupisi(f, r => r.Gate);
            _brojBrodara = _redovi.Select(r => r.Brodar).Where(b => b != NemaBrodara).Distinct().Count();

            _puni = f.Count(r => r.Status == "PUN");
            _prazni = f.Count(r => r.Status == "PRAZAN" || r.Status == "Blanks");
            _uRadu = f.Count(r => r.Status == "RAZVOZ" || r.Status == "U RAZVOZU" || r.Status == "PRETOVAR" || r.Status == "UTOVAR");

            _starost = new int[5];
            _bezDatuma = 0;
            foreach (var r in f)
            {
                if (!r.GateIn.HasValue) { _bezDatuma++; continue; }
                double dani = (_serverSada - r.GateIn.Value).TotalDays;
                int k = dani < 7 ? 0 : dani < 14 ? 1 : dani < 30 ? 2 : dani < 60 ? 3 : 4;
                _starost[k]++;
            }
        }

        // ================= ANIMACIJA =================
        private void PocniAnimaciju()
        {
            if (!Animacije) { _anim = 1f; return; }
            _anim = 0f;
            _animStart = DateTime.Now;
            PokreniTajmer();
        }

        private void PokreniTajmer() { if (!_tajmer.Enabled) _tajmer.Start(); }

        private void Korak()
        {
            bool radi = false;
            if (_anim < 1f)
            {
                _anim = Math.Min(1f, (float)((DateTime.Now - _animStart).TotalMilliseconds / 1100.0));
                radi = true;
            }
            float cilj = _hoverKey != null ? 1f : 0f;
            if (Math.Abs(_hoverT - cilj) > 0.01f) { _hoverT += (cilj - _hoverT) * 0.3f; radi = true; }
            else _hoverT = cilj;
            if (_ucitava) radi = true;
            if (!radi) _tajmer.Stop();
            Invalidate();
        }

        private static float Ease(float t) { t = Math.Max(0, Math.Min(1, t)); return 1f - (float)Math.Pow(1 - t, 3); }

        // lokalni napredak kartice i (stagger 70 ms)
        private float Lok(int i) { return Ease((_anim * 1.5f - i * 0.1f) / 0.6f); }

        // napredak stavke k u kartici: kreće sa kašnjenjem (najviše pola trajanja), a za t = 1 je uvek 1,
        // pa su i dugačke liste (mnogo brodara ili vrsta) na kraju animacije pune i potpuno vidljive
        private static float Kasni(float t, int k, float korak)
        {
            float d = Math.Min(k * korak, 0.5f);
            return Math.Max(0f, Math.Min(1f, (t - d) / (1f - d)));
        }

        // ================= CRTANJE =================
        private static Color A(Color c, float a) { return Color.FromArgb((int)(255 * Math.Max(0, Math.Min(1, a))), c); }

        private static GraphicsPath Zaobljen(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        private static readonly StringFormat SfLevo = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center };
        private static readonly StringFormat SfDesno = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center };
        private static readonly StringFormat SfSredina = new StringFormat(StringFormatFlags.NoWrap) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        private static void Tekst(Graphics g, string s, Font f, Color c, RectangleF r, StringFormat sf)
        {
            using (var b = new SolidBrush(c)) g.DrawString(s, f, b, r, sf);
        }

        private void Kartica(Graphics g, RectangleF r, int i, Color? pozadina = null)
        {
            float a = Lok(i);
            var rr = new RectangleF(r.X, r.Y + (1 - a) * 14, r.Width, r.Height);
            using (var sen = Zaobljen(new RectangleF(rr.X, rr.Y + 2, rr.Width, rr.Height), 18))
            using (var bs = new SolidBrush(A(Color.FromArgb(18, 48, 77), 0.07f * a)))
                g.FillPath(bs, sen);
            using (var p = Zaobljen(rr, 18))
            {
                using (var b = new SolidBrush(A(pozadina ?? SavaTheme.White, a))) g.FillPath(b, p);
                if (pozadina == null)
                    using (var pen = new Pen(A(SavaTheme.Line, a))) g.DrawPath(pen, p);
            }
        }

        // pomoćno: pozicija kartice kao pomeren pravougaonik (za sadržaj)
        private RectangleF Unutra(RectangleF r, int i)
        {
            float a = Lok(i);
            return new RectangleF(r.X + 18, r.Y + (1 - a) * 14 + 14, r.Width - 36, r.Height - 28);
        }

        private bool Hover(string key) { return _hoverKey == key; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);
            _hits.Clear();

            const float M = 24, G = 16;
            float W = Math.Max(ClientSize.Width, MinSirina), H = Math.Max(ClientSize.Height, MinVisina);
            float x0 = M, wUnutra = W - 2 * M;

            Zaglavlje(g, new RectangleF(x0, 14, wUnutra, 64));

            // KPI red
            float y = 90, hK = 104;
            float wk = (wUnutra - 3 * G) / 4f;
            var kpi = new[]
            {
                new { N = "Kontejnera na terminalu", V = _ukupno, S = _izabraniBrodar == null ? "od toga bez brodara: " + _redovi.Count(r => r.Brodar == NemaBrodara) : "brodar " + _izabraniBrodar, I = "box" },
                new { N = "Puni", V = _puni, S = Procenat(_puni, _ukupno) + " od ukupno", I = "full" },
                new { N = "Prazni", V = _prazni, S = Procenat(_prazni, _ukupno) + " od ukupno", I = "empty" },
                new { N = "U razvozu, pretovaru ili utovaru", V = _uRadu, S = Procenat(_uRadu, _ukupno) + " od ukupno", I = "gear" }
            };
            for (int i = 0; i < 4; i++)
                KpiKartica(g, new RectangleF(x0 + i * (wk + G), y, wk, hK), i, kpi[i].N, kpi[i].V, kpi[i].S, kpi[i].I, i == 0);

            // preostala visina na dva reda
            float yr = y + hK + G;
            float hRed = (H - yr - M - G) / 2f;
            hRed = Math.Max(hRed, 250);

            float w1 = (wUnutra - 2 * G) * 0.42f, w2 = (wUnutra - 2 * G) * 0.29f, w3 = wUnutra - 2 * G - w1 - w2;

            // red 2
            var rBrodari = new RectangleF(x0, yr, w1, hRed);
            var rStatus = new RectangleF(x0 + w1 + G, yr, w2, hRed);
            var rVrste = new RectangleF(x0 + w1 + w2 + 2 * G, yr, w3, hRed);
            // red 3
            float yr3 = yr + hRed + G;
            var rStarost = new RectangleF(x0, yr3, w1, hRed);
            var rStanje = new RectangleF(x0 + w1 + G, yr3, w2, hRed);
            var rGate = new RectangleF(x0 + w1 + w2 + 2 * G, yr3, w3, hRed);

            KarticaBrodari(g, rBrodari, 4);
            KarticaStatus(g, rStatus, 5);
            KarticaVrste(g, rVrste, 6);
            KarticaStarost(g, rStarost, 7);
            KarticaLista(g, rStanje, 8, "Stanje kontejnera", "po oznaci stanja", _stanja, "s:");
            KarticaLista(g, rGate, 9, "Gate in / gate out", "po vrsti pokreta", _gate, "g:");
        }

        private static string Procenat(int deo, int ukupno)
        {
            return ukupno == 0 ? "0%" : Math.Round(100.0 * deo / ukupno).ToString("0") + "%";
        }

        // ---------- zaglavlje ----------
        private void Zaglavlje(Graphics g, RectangleF r)
        {
            DateTime d = _serverSada;
            string[] dani = { "nedelja", "ponedeljak", "utorak", "sreda", "četvrtak", "petak", "subota" };
            string pozdrav = d.Hour < 11 ? "Dobro jutro" : d.Hour < 18 ? "Dobar dan" : "Dobro veče";
            float a = Lok(0);
            Tekst(g, pozdrav, FHello, A(SavaTheme.Text, a), new RectangleF(r.X, r.Y, 420, 34), SfLevo);
            string pod = dani[(int)d.DayOfWeek] + ", " + d.ToString("dd.MM.yyyy") + " · terminal privremeni";
            Tekst(g, pod, FText, A(SavaTheme.Label, a), new RectangleF(r.X, r.Y + 34, 520, 22), SfLevo);

            // dugme Osveži (desno)
            var btn = new RectangleF(r.Right - 112, r.Y + 8, 112, 36);
            bool hov = Hover("refresh");
            using (var p = Zaobljen(btn, 18))
            {
                using (var b = new SolidBrush(hov ? SavaTheme.HoverLight : SavaTheme.White)) g.FillPath(b, p);
                using (var pen = new Pen(SavaTheme.FieldBorder)) g.DrawPath(pen, p);
            }
            float ugao = _ucitava ? (float)(DateTime.Now.TimeOfDay.TotalMilliseconds * 0.36) % 360f : (hov ? _hoverT * 180f : 0f);
            Ikona(g, "refresh", new RectangleF(btn.X + 12, btn.Y + 8, 20, 20), SavaTheme.Primary, ugao);
            Tekst(g, _ucitava ? "Učitavam…" : "Osveži", FNum, SavaTheme.Text, new RectangleF(btn.X + 38, btn.Y, 70, btn.Height), SfLevo);
            _hits.Add(new KeyValuePair<RectangleF, string>(btn, "refresh"));

            string osv = _greska != null ? _greska : (_osvezeno == DateTime.MinValue ? "" : "Osveženo " + _osvezeno.ToString("HH:mm:ss"));
            var rr = new RectangleF(r.X + 420, r.Y + 44, r.Width - 420 - 120, 20);
            Tekst(g, osv, FSmall, _greska != null ? SavaTheme.Danger : SavaTheme.Label, rr, SfDesno);

            // čip filtera
            if (_izabraniBrodar != null)
            {
                string t = "Brodar: " + _izabraniBrodar + "   ✕";
                float w = g.MeasureString(t, FNum).Width + 28;
                var chip = new RectangleF(btn.X - w - 12, btn.Y, w, 36);
                bool hc = Hover("clear");
                using (var p = Zaobljen(chip, 18))
                {
                    using (var b = new SolidBrush(hc ? SavaTheme.PrimaryHover : SavaTheme.Primary)) g.FillPath(b, p);
                }
                Tekst(g, t, FNum, Color.White, chip, SfSredina);
                _hits.Add(new KeyValuePair<RectangleF, string>(chip, "clear"));
            }
        }

        // ---------- KPI ----------
        private void KpiKartica(Graphics g, RectangleF r, int i, string naziv, int vrednost, string sub, string ikona, bool istaknuta)
        {
            Color bg = istaknuta ? SavaTheme.Primary : SavaTheme.White;
            Color tekst = istaknuta ? Color.White : SavaTheme.Text;
            Color slab = istaknuta ? Color.FromArgb(205, 228, 246) : SavaTheme.Label;
            Kartica(g, r, i, istaknuta ? bg : (Color?)null);
            float a = Lok(i);
            var u = Unutra(r, i);
            Tekst(g, naziv, FCardTitle, A(slab, a), new RectangleF(u.X, u.Y, u.Width - 36, 20), SfLevo);
            // krug sa ikonicom
            var ic = new RectangleF(u.Right - 30, u.Y - 2, 30, 30);
            using (var b = new SolidBrush(A(istaknuta ? Color.FromArgb(40, 255, 255, 255) : SavaTheme.SelectedRow, a))) g.FillEllipse(b, ic);
            float ug = (ikona == "gear" && a > 0.99f && _anim < 1f) ? _anim * 120 : 0;
            Ikona(g, ikona, new RectangleF(ic.X + 6, ic.Y + 6, 18, 18), istaknuta ? Color.White : SavaTheme.Primary, ug);

            int prikaz = (int)Math.Round(vrednost * Lok(i));
            Tekst(g, prikaz.ToString("N0"), FBig, A(tekst, a), new RectangleF(u.X, u.Y + 20, u.Width, 44), SfLevo);
            Tekst(g, sub, FSmall, A(slab, a), new RectangleF(u.X, u.Bottom - 20, u.Width, 20), SfLevo);
        }

        // ---------- naslov kartice ----------
        private void NaslovKartice(Graphics g, RectangleF u, float a, string naslov, string pod, Color boja, Color slab)
        {
            Tekst(g, naslov, FCardTitle, A(boja, a), new RectangleF(u.X, u.Y, u.Width, 20), SfLevo);
            Tekst(g, pod, FSmall, A(slab, a), new RectangleF(u.X, u.Y + 18, u.Width, 18), SfLevo);
        }

        // ---------- brodari (trake, ujedno filter) ----------
        private void KarticaBrodari(Graphics g, RectangleF r, int i)
        {
            Kartica(g, r, i);
            float a = Lok(i);
            var u = Unutra(r, i);
            NaslovKartice(g, u, a, "Kontejneri po brodaru", _brojBrodara + " brodara · klik na traku filtrira ostale kartice", SavaTheme.Text, SavaTheme.Label);

            if (_brodari.Count == 0) { Prazno(g, u, a); return; }

            const float rowH = 30;
            int fit = Math.Max(1, (int)((u.Height - 52) / rowH));
            var prikaz = new List<KeyValuePair<string, int>>();
            if (_brodari.Count <= fit) prikaz.AddRange(_brodari);
            else
            {
                prikaz.AddRange(_brodari.Take(fit - 1));
                prikaz.Add(new KeyValuePair<string, int>("Ostalo (" + (_brodari.Count - (fit - 1)) + ")", _brodari.Skip(fit - 1).Sum(p => p.Value)));
            }
            int max = prikaz.Max(p => p.Value);
            int sum = _redovi.Count;
            float lab = Math.Min(130, u.Width * 0.28f), num = 90;
            float track = u.Width - lab - num;
            float y = u.Y + 48;
            for (int k = 0; k < prikaz.Count; k++)
            {
                var p = prikaz[k];
                bool ostalo = k == prikaz.Count - 1 && _brodari.Count > fit;
                string kljuc = "b:" + p.Key;
                bool izabran = !ostalo && _izabraniBrodar == p.Key;
                bool hov = !ostalo && Hover(kljuc);
                var red = new RectangleF(u.X - 8, y - 2, u.Width + 16, rowH - 2);
                if (hov)
                    using (var pr = Zaobljen(red, 10)) using (var b = new SolidBrush(SavaTheme.HoverLight)) g.FillPath(b, pr);

                float la = Kasni(Lok(i), k, 0.04f);
                Color tc = izabran ? SavaTheme.Primary : SavaTheme.Text;
                Tekst(g, p.Key, izabran ? FNum : FText, A(tc, la), new RectangleF(u.X, y, lab - 8, rowH - 6), SfLevo);

                var tr = new RectangleF(u.X + lab, y + 5, track, 14);
                using (var pr = Zaobljen(tr, 7)) using (var b = new SolidBrush(A(SavaTheme.GridHeader, la))) g.FillPath(b, pr);
                float w = Math.Max(14, track * p.Value / max) * Ease(Kasni(_anim, k, 0.05f));
                if (w > 1)
                {
                    var fr = new RectangleF(tr.X, tr.Y, Math.Max(w, 6), tr.Height);
                    using (var pr = Zaobljen(fr, 7))
                    {
                        if (ostalo)
                        {
                            using (var hb = new HatchBrush(HatchStyle.WideUpwardDiagonal, SavaTheme.Primary, Color.White)) g.FillPath(hb, pr);
                            using (var pen = new Pen(SavaTheme.Primary)) g.DrawPath(pen, pr);
                        }
                        else
                        {
                            Color bc = izabran || hov ? SavaTheme.Primary : (_izabraniBrodar != null ? SavaTheme.FieldBorder : SavaTheme.Cyan);
                            using (var b = new SolidBrush(A(bc, la))) g.FillPath(b, pr);
                        }
                    }
                }
                string brojTxt = p.Value.ToString("N0") + "  " + Procenat(p.Value, sum);
                Tekst(g, brojTxt, FNum, A(SavaTheme.Text, la), new RectangleF(u.Right - num, y, num, rowH - 6), SfDesno);
                if (!ostalo) _hits.Add(new KeyValuePair<RectangleF, string>(red, kljuc));
                y += rowH;
            }
        }

        // ---------- status (prsten) ----------
        private static Color Nijansa(int i, int n)
        {
            // od Noćne Save preko Leget plave do cijana; razlikuju se i legendom i brojem
            Color[] paleta = { SavaTheme.Night, SavaTheme.Primary, SavaTheme.Cyan, Color.FromArgb(120, 170, 205), Color.FromArgb(160, 205, 230), Color.FromArgb(205, 222, 236), SavaTheme.FieldBorder, SavaTheme.Line };
            return paleta[Math.Min(i, paleta.Length - 1)];
        }

        private void KarticaStatus(Graphics g, RectangleF r, int i)
        {
            Kartica(g, r, i);
            float a = Lok(i);
            var u = Unutra(r, i);
            NaslovKartice(g, u, a, "Po statusu", _izabraniBrodar == null ? "svi brodari" : "brodar " + _izabraniBrodar, SavaTheme.Text, SavaTheme.Label);
            if (_ukupno == 0) { Prazno(g, u, a); return; }

            float legendH = Math.Min(_statusi.Count, 6) * 22 + 4;
            float dia = Math.Min(u.Width, u.Height - 44 - legendH);
            dia = Math.Max(70, dia);
            var kr = new RectangleF(u.X + (u.Width - dia) / 2, u.Y + 42, dia, dia);
            float deb = Math.Max(12, dia * 0.12f);
            var arc = new RectangleF(kr.X + deb / 2, kr.Y + deb / 2, kr.Width - deb, kr.Height - deb);
            using (var pen = new Pen(A(SavaTheme.GridHeader, a), deb)) g.DrawEllipse(pen, arc);

            float start = -90, napredak = Ease(_anim * 1.1f);
            for (int k = 0; k < _statusi.Count; k++)
            {
                float sweep = 360f * _statusi[k].Value / _ukupno * napredak;
                bool hov = Hover("st:" + _statusi[k].Key);
                float gap = _statusi.Count > 1 ? 2f : 0f;
                if (sweep > gap + 0.5f)
                    using (var pen = new Pen(Nijansa(k, _statusi.Count), hov ? deb + 4 : deb) { LineJoin = LineJoin.Round })
                        g.DrawArc(pen, arc, start + gap / 2, sweep - gap);
                start += sweep;
            }
            Tekst(g, ((int)Math.Round(_ukupno * napredak)).ToString("N0"), FDonut, SavaTheme.Text, new RectangleF(kr.X, kr.Y + dia * 0.30f, kr.Width, dia * 0.26f), SfSredina);
            Tekst(g, "kontejnera", FSmall, SavaTheme.Label, new RectangleF(kr.X, kr.Y + dia * 0.52f, kr.Width, 18), SfSredina);

            // legenda
            float ly = kr.Bottom + 10;
            int maxL = Math.Min(_statusi.Count, 6);
            for (int k = 0; k < maxL; k++)
            {
                var p = _statusi[k];
                var red = new RectangleF(u.X, ly, u.Width, 20);
                string key = "st:" + p.Key;
                if (Hover(key)) using (var pr = Zaobljen(red, 8)) using (var b = new SolidBrush(SavaTheme.HoverLight)) g.FillPath(b, pr);
                using (var b = new SolidBrush(A(Nijansa(k, _statusi.Count), a))) g.FillEllipse(b, red.X + 6, red.Y + 5, 10, 10);
                Tekst(g, p.Key, FText, A(SavaTheme.Text, a), new RectangleF(red.X + 24, red.Y, red.Width - 100, 20), SfLevo);
                Tekst(g, p.Value.ToString("N0") + "  " + Procenat(p.Value, _ukupno), FNum, A(SavaTheme.Text, a), new RectangleF(red.Right - 96, red.Y, 92, 20), SfDesno);
                _hits.Add(new KeyValuePair<RectangleF, string>(red, key));
                ly += 22;
            }
            if (_statusi.Count > 6)
                Tekst(g, "+ još " + (_statusi.Count - 6) + " statusa (" + _statusi.Skip(6).Sum(p => p.Value) + ")", FSmall, SavaTheme.Label, new RectangleF(u.X + 24, ly, u.Width - 24, 18), SfLevo);
        }

        // ---------- vrste (tamna kartica, vertikalni stubići) ----------
        private void KarticaVrste(Graphics g, RectangleF r, int i)
        {
            Kartica(g, r, i, SavaTheme.Night);
            float a = Lok(i);
            var u = Unutra(r, i);
            Color svetlo = Color.FromArgb(235, 242, 248), slab = SavaTheme.MenuText;
            NaslovKartice(g, u, a, "Vrste kontejnera", "po oznaci vrste (20, 40, 45…)", svetlo, slab);
            if (_ukupno == 0) { Prazno(g, u, a, slab); return; }

            int maxStub = Math.Max(3, (int)(u.Width / 54));
            var stubovi = new List<KeyValuePair<string, int>>();
            bool ostalo = _vrste.Count > maxStub;
            if (!ostalo) stubovi.AddRange(_vrste);
            else
            {
                stubovi.AddRange(_vrste.Take(maxStub - 1));
                stubovi.Add(new KeyValuePair<string, int>("Ostalo", _vrste.Skip(maxStub - 1).Sum(p => p.Value)));
            }
            int max = stubovi.Max(p => p.Value);
            float top = u.Y + 62, bottom = u.Bottom - 24;
            float sirina = u.Width / stubovi.Count;
            float stubW = Math.Min(34, sirina * 0.6f);
            for (int k = 0; k < stubovi.Count; k++)
            {
                var p = stubovi[k];
                bool zadnjiOstalo = ostalo && k == stubovi.Count - 1;
                float cx = u.X + sirina * k + sirina / 2;
                float h = Math.Max(6, (bottom - top) * p.Value / max) * Ease(Kasni(_anim, k, 0.05f));
                var st = new RectangleF(cx - stubW / 2, bottom - h, stubW, h);
                string key = "v:" + p.Key;
                bool hov = Hover(key);
                using (var pr = Zaobljen(st, 8))
                {
                    if (zadnjiOstalo)
                    {
                        using (var hb = new HatchBrush(HatchStyle.WideUpwardDiagonal, svetlo, SavaTheme.Night)) g.FillPath(hb, pr);
                        using (var pen = new Pen(svetlo)) g.DrawPath(pen, pr);
                    }
                    else
                    {
                        Color c = k == 0 || hov ? SavaTheme.Cyan : Color.FromArgb(90, 255, 255, 255);
                        using (var b = new SolidBrush(c)) g.FillPath(b, pr);
                    }
                }
                Tekst(g, p.Value.ToString("N0"), FNum, A(svetlo, a), new RectangleF(cx - 30, st.Y - 20, 60, 18), SfSredina);
                Tekst(g, p.Key, FSmall, A(slab, a), new RectangleF(cx - sirina / 2, bottom + 4, sirina, 18), SfSredina);
                _hits.Add(new KeyValuePair<RectangleF, string>(new RectangleF(cx - sirina / 2, top, sirina, bottom - top + 24), key));
            }
        }

        // ---------- starost na terminalu (stubići) ----------
        private void KarticaStarost(Graphics g, RectangleF r, int i)
        {
            Kartica(g, r, i);
            float a = Lok(i);
            var u = Unutra(r, i);
            string pod = "od ulaska (GATE IN) do danas" + (_bezDatuma > 0 ? " · bez datuma: " + _bezDatuma : "");
            NaslovKartice(g, u, a, "Koliko dugo su na terminalu", pod, SavaTheme.Text, SavaTheme.Label);
            if (_ukupno == 0) { Prazno(g, u, a); return; }

            int max = Math.Max(1, _starost.Max());
            float top = u.Y + 62, bottom = u.Bottom - 24;
            float sirina = u.Width / 5f, stubW = Math.Min(46, sirina * 0.55f);
            int najveci = Array.IndexOf(_starost, _starost.Max());
            for (int k = 0; k < 5; k++)
            {
                float cx = u.X + sirina * k + sirina / 2;
                float h = Math.Max(6, (bottom - top) * _starost[k] / max) * Ease(Kasni(_anim, k, 0.06f));
                var st = new RectangleF(cx - stubW / 2, bottom - h, stubW, h);
                string key = "a:" + k;
                bool hov = Hover(key);
                using (var pr = Zaobljen(st, 9))
                {
                    if (k == 4)   // preko 60 dana: šrafirano, razlikuje se oblikom a ne samo bojom
                    {
                        using (var hb = new HatchBrush(HatchStyle.WideUpwardDiagonal, SavaTheme.Primary, Color.White)) g.FillPath(hb, pr);
                        using (var pen = new Pen(SavaTheme.Primary)) g.DrawPath(pen, pr);
                    }
                    else
                    {
                        using (var b = new SolidBrush(k == najveci || hov ? SavaTheme.Primary : SavaTheme.Cyan)) g.FillPath(b, pr);
                    }
                }
                Tekst(g, _starost[k].ToString("N0"), FNum, A(SavaTheme.Text, a), new RectangleF(cx - 30, st.Y - 20, 60, 18), SfSredina);
                Tekst(g, StarostNazivi[k], FSmall, A(SavaTheme.Label, a), new RectangleF(cx - sirina / 2, bottom + 4, sirina, 18), SfSredina);
                _hits.Add(new KeyValuePair<RectangleF, string>(new RectangleF(cx - sirina / 2, top, sirina, bottom - top + 24), key));
            }
        }

        // ---------- lista traka (stanje, gate) ----------
        private void KarticaLista(Graphics g, RectangleF r, int i, string naslov, string pod, List<KeyValuePair<string, int>> stavke, string prefiks)
        {
            Kartica(g, r, i);
            float a = Lok(i);
            var u = Unutra(r, i);
            NaslovKartice(g, u, a, naslov, pod, SavaTheme.Text, SavaTheme.Label);
            if (stavke.Count == 0) { Prazno(g, u, a); return; }

            const float rowH = 36;
            int fit = Math.Max(1, (int)((u.Height - 50) / rowH));
            int n = Math.Min(fit, stavke.Count);
            int max = stavke.Max(p => p.Value);
            float y = u.Y + 48;
            for (int k = 0; k < n; k++)
            {
                var p = stavke[k];
                float la = Kasni(Lok(i), k, 0.04f);
                string key = prefiks + p.Key;
                bool hov = Hover(key);
                Tekst(g, p.Key, FText, A(SavaTheme.Text, la), new RectangleF(u.X, y, u.Width - 90, 16), SfLevo);
                Tekst(g, p.Value.ToString("N0") + "  " + Procenat(p.Value, _ukupno), FNum, A(SavaTheme.Text, la), new RectangleF(u.Right - 96, y, 96, 16), SfDesno);
                var tr = new RectangleF(u.X, y + 19, u.Width, 8);
                using (var pr = Zaobljen(tr, 4)) using (var b = new SolidBrush(A(SavaTheme.GridHeader, la))) g.FillPath(b, pr);
                float w = Math.Max(8, u.Width * p.Value / max) * Ease(Kasni(_anim, k, 0.05f));
                if (w > 1)
                    using (var pr = Zaobljen(new RectangleF(tr.X, tr.Y, w, tr.Height), 4))
                    {
                        if (k == 0) using (var b = new SolidBrush(A(SavaTheme.Primary, la))) g.FillPath(b, pr);
                        else
                        {
                            using (var hb = new HatchBrush(HatchStyle.WideUpwardDiagonal, hov ? SavaTheme.Primary : SavaTheme.Cyan, Color.White)) g.FillPath(hb, pr);
                            using (var pen = new Pen(hov ? SavaTheme.Primary : SavaTheme.Cyan)) g.DrawPath(pen, pr);
                        }
                    }
                _hits.Add(new KeyValuePair<RectangleF, string>(new RectangleF(u.X, y - 2, u.Width, rowH - 4), key));
                y += rowH;
            }
            if (stavke.Count > n)
                Tekst(g, "+ još " + (stavke.Count - n) + " (" + stavke.Skip(n).Sum(p => p.Value) + ")", FSmall, SavaTheme.Label, new RectangleF(u.X, u.Bottom - 16, u.Width, 16), SfLevo);
        }

        private void Prazno(Graphics g, RectangleF u, float a, Color? boja = null)
        {
            string t = _greska != null ? "Podaci nisu dostupni." : (_ucitava && _redovi.Count == 0 ? "Učitavanje…" : "Nema podataka za prikaz.");
            Tekst(g, t, FText, A(boja ?? SavaTheme.Label, a), new RectangleF(u.X, u.Y + 50, u.Width, 24), SfLevo);
        }

        // ---------- ikonice (jednobojne, linijske) ----------
        private static void Ikona(Graphics g, string naziv, RectangleF r, Color boja, float ugao)
        {
            var st = g.Save();
            g.TranslateTransform(r.X + r.Width / 2, r.Y + r.Height / 2);
            if (ugao != 0) g.RotateTransform(ugao);
            float s = r.Width / 24f;
            g.ScaleTransform(s, s);
            g.TranslateTransform(-12, -12);
            using (var pen = new Pen(boja, 1.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            using (var br = new SolidBrush(boja))
            {
                switch (naziv)
                {
                    case "refresh":
                        g.DrawArc(pen, 4, 4, 16, 16, -50, 280);
                        g.DrawLines(pen, new[] { new PointF(19.5f, 3f), new PointF(19.5f, 8.5f), new PointF(14f, 8.5f) });
                        break;
                    case "box":
                    case "full":
                    case "empty":
                        using (var p = Zaobljen(new RectangleF(2.5f, 6f, 19f, 12f), 2f)) g.DrawPath(pen, p);
                        if (naziv == "full")            // pun: ispunjen
                        {
                            g.FillRectangle(br, 6f, 9.5f, 12f, 5f);
                        }
                        else if (naziv == "box")        // kontejner: rebra
                        {
                            g.DrawLine(pen, 8f, 8.5f, 8f, 15.5f);
                            g.DrawLine(pen, 12f, 8.5f, 12f, 15.5f);
                            g.DrawLine(pen, 16f, 8.5f, 16f, 15.5f);
                        }
                        else                            // prazan: samo kratka linija pri dnu
                        {
                            g.DrawLine(pen, 7f, 15f, 17f, 15f);
                        }
                        break;
                    case "gear":
                        g.DrawEllipse(pen, 7.5f, 7.5f, 9f, 9f);
                        for (int k = 0; k < 8; k++)
                        {
                            double an = k * Math.PI / 4;
                            g.DrawLine(pen, 12 + (float)Math.Cos(an) * 7.5f, 12 + (float)Math.Sin(an) * 7.5f,
                                            12 + (float)Math.Cos(an) * 10f, 12 + (float)Math.Sin(an) * 10f);
                        }
                        break;
                }
            }
            g.Restore(st);
        }

        // ================= MIŠ =================
        private PointF Logicka(Point p) { return new PointF(p.X - AutoScrollPosition.X, p.Y - AutoScrollPosition.Y); }

        private string Pogodi(Point p)
        {
            var l = Logicka(p);
            for (int i = _hits.Count - 1; i >= 0; i--)
                if (_hits[i].Key.Contains(l)) return _hits[i].Value;
            return null;
        }

        private string OpisZa(string key)
        {
            if (key == null) return null;
            if (key.StartsWith("b:"))
            {
                string b = key.Substring(2);
                var p = _brodari.FirstOrDefault(x => x.Key == b);
                return b + ": " + p.Value + " kontejnera (" + Procenat(p.Value, _redovi.Count) + ")" + (_izabraniBrodar == b ? " · klik poništava filter" : " · klik filtrira");
            }
            if (key.StartsWith("st:")) { var p = _statusi.FirstOrDefault(x => x.Key == key.Substring(3)); return p.Key + ": " + p.Value; }
            if (key.StartsWith("v:")) { var p = _vrste.FirstOrDefault(x => x.Key == key.Substring(2)); return p.Key == null ? "Ostalo (preostale vrste)" : "Vrsta " + p.Key + ": " + p.Value; }
            if (key.StartsWith("a:")) { int k = int.Parse(key.Substring(2)); return StarostNazivi[k] + ": " + _starost[k]; }
            if (key.StartsWith("s:")) { var p = _stanja.FirstOrDefault(x => x.Key == key.Substring(2)); return p.Key + ": " + p.Value; }
            if (key.StartsWith("g:")) { var p = _gate.FirstOrDefault(x => x.Key == key.Substring(2)); return p.Key + ": " + p.Value; }
            if (key == "refresh") return "Ponovo učitaj podatke iz baze";
            if (key == "clear") return "Poništi filter brodara";
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            string k = Pogodi(e.Location);
            if (k != _hoverKey)
            {
                _hoverKey = k;
                Cursor = (k != null && (k.StartsWith("b:") || k == "refresh" || k == "clear")) ? Cursors.Hand : Cursors.Default;
                string tt = OpisZa(k);
                if (tt != _tipTekst) { _tipTekst = tt; _tip.SetToolTip(this, tt ?? ""); }
                if (Animacije) { _hoverT = 0f; PokreniTajmer(); } else _hoverT = 1f;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverKey != null) { _hoverKey = null; PokreniTajmer(); Invalidate(); }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            string k = Pogodi(e.Location);
            if (k == null) return;
            if (k == "refresh") UcitajAsync();
            else if (k == "clear") Filtriraj(null);
            else if (k.StartsWith("b:")) Filtriraj(_izabraniBrodar == k.Substring(2) ? null : k.Substring(2));
        }

        private void Filtriraj(string brodar)
        {
            _izabraniBrodar = brodar;
            Recompute();
            PocniAnimaciju();
            Invalidate();
        }
    }
}
