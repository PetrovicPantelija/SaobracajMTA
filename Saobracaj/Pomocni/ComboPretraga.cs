using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;

namespace Saobracaj.Pomocni
{
    /// <summary>
    /// Pretraga u ComboBox-u dok se kuca. Zamenjuje ugrađeni AutoComplete, koji otvara drugu, odvojenu listu:
    /// ispod polja se otvara jedna lista sa stavkama koje sadrže uneti tekst, poređanim po poklapanju
    /// (tačno, počinje, reč počinje, sadrži; unutar grupe abecedno). Prva stavka je označena; Enter ili Tab je biraju, Esc vraća prethodnu.
    /// Izvor (DataTable, DataView, BindingSource, lista objekata, Items) se ne menja i ne filtrira: izbor postavlja SelectedIndex
    /// izvorne stavke, pa SelectedValue, SelectedItem i Text pripadaju istoj stavci, a SelectedIndexChanged se javlja jednom, posle izbora.
    /// Poziva se posle punjenja liste; ponovni poziv (i posle novog punjenja) ne vezuje događaje drugi put.
    /// </summary>
    public static class ComboPretraga
    {
        /// <summary>Pretraga zanemaruje kvačice: "sabac" nalazi "Šabac", "djur" nalazi "Đurđevo".</summary>
        public static bool BezKvacica = true;

        private static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");
        private static readonly StringComparer Abeceda = StringComparer.Create(Sr, true);
        private static readonly ConditionalWeakTable<ComboBox, Pretraga> ukljuceno = new ConditionalWeakTable<ComboBox, Pretraga>();

        /// <param name="slobodanUnos">Polje prima i tekst kog nema u listi: tekst bez poklapanja ostaje (inače se polje prazni).</param>
        /// <returns>Isti ComboBox, da poziv može da obuhvati i pravljenje polja u kodu.</returns>
        public static ComboBox Ukljuci(ComboBox cbo, bool slobodanUnos = false)
        {
            if (cbo == null)
                return null;

            cbo.AutoCompleteMode = AutoCompleteMode.None;
            cbo.AutoCompleteSource = AutoCompleteSource.None;
            if (cbo.DropDownStyle == ComboBoxStyle.DropDownList)
                cbo.DropDownStyle = ComboBoxStyle.DropDown;

            Pretraga p;
            if (ukljuceno.TryGetValue(cbo, out p))
                p.SlobodanUnos |= slobodanUnos;   // ponovni poziv posle novog punjenja ne gasi slobodan unos
            else
                ukljuceno.Add(cbo, new Pretraga(cbo) { SlobodanUnos = slobodanUnos });
            return cbo;
        }

        /// <summary>
        /// Polja koja primaju i tekst kog nema u listi (adresa, kontakt, novo mesto koje forma upisuje u šifarnik).
        /// Tekst bez tačnog poklapanja ostaje, a izbor je prazan (SelectedIndex = -1), pa forma snima otkucani tekst.
        /// </summary>
        public static void SlobodanUnos(params ComboBox[] polja)
        {
            foreach (var cbo in polja)
                Ukljuci(cbo, true);
        }

        /// <summary>
        /// Uključuje pretragu na svakom ComboBox-u ispod korena kome je AutoCompleteMode Suggest ili SuggestAppend.
        /// Poziva se posle punjenja listi. Polja navedena u <paramref name="osim"/> se preskaču.
        /// </summary>
        public static void UkljuciNaFormi(Control koren, params Control[] osim)
        {
            if (koren == null)
                return;

            foreach (Control c in koren.Controls)
            {
                var cbo = c as ComboBox;
                if (cbo != null && (cbo.AutoCompleteMode == AutoCompleteMode.Suggest || cbo.AutoCompleteMode == AutoCompleteMode.SuggestAppend)
                    && (osim == null || Array.IndexOf(osim, cbo) < 0))
                    Ukljuci(cbo);
                if (c.HasChildren)
                    UkljuciNaFormi(c, osim);
            }
        }

        internal static string Normalizuj(string tekst)
        {
            if (string.IsNullOrEmpty(tekst))
                return "";
            tekst = tekst.Trim().ToLower(Sr);
            if (!BezKvacica)
                return tekst;

            var sb = new StringBuilder(tekst.Length);
            foreach (char c in tekst)
            {
                switch (c)
                {
                    case 'š': sb.Append('s'); break;
                    case 'č':
                    case 'ć': sb.Append('c'); break;
                    case 'ž': sb.Append('z'); break;
                    case 'đ': sb.Append("dj"); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        // 0 tačno, 1 počinje, 2 reč u nazivu počinje, 3 sadrži, -1 nema poklapanja
        private static int Rang(string stavka, string trazeno)
        {
            if (stavka == trazeno)
                return 0;
            int i = stavka.IndexOf(trazeno, StringComparison.Ordinal);
            if (i < 0)
                return -1;
            if (i == 0)
                return 1;
            for (; i > 0; i = stavka.IndexOf(trazeno, i + 1, StringComparison.Ordinal))
                if (!char.IsLetterOrDigit(stavka[i - 1]))
                    return 2;
            return 3;
        }

        private sealed class Stavka
        {
            public int Indeks;      // indeks u cbo.Items
            public object Objekat;  // izvorna stavka, za proveru da se lista nije promenila
            public string Tekst;
            public string Norm;
            public override string ToString() { return Tekst; }
        }

        // Izbor se završava pre nego što obrađivači forme vide napuštanje polja (npr. punjenje adresa na Leave):
        // Tab u PreviewKeyDown, klik mišem van polja preko filtera poruka (i na dugme toolbar-a, koje ne uzima fokus),
        // ostalo na LostFocus; Leave je rezerva.
        private sealed class Pretraga : IMessageFilter
        {
            private const int WM_LBUTTONDOWN = 0x201;
            private const int WM_RBUTTONDOWN = 0x204;
            private const int WM_MBUTTONDOWN = 0x207;
            private const int WM_NCLBUTTONDOWN = 0xA1;
            private const int WM_NCRBUTTONDOWN = 0xA4;

            private readonly ComboBox cbo;
            private Stavka[] stavke;   // kopija stavki za tekuće kucanje
            private bool kuca;         // korisnik je kucao posle poslednjeg izbora
            private bool progutajEnter;
            private int pre = -1;      // izbor pre kucanja, Esc ga vraća
            private Lista lista;
            private Form vlasnik;

            public bool SlobodanUnos;

            public Pretraga(ComboBox cbo)
            {
                this.cbo = cbo;
                cbo.TextUpdate += (s, e) => Kucanje();
                cbo.PreviewKeyDown += PreviewTaster;
                cbo.KeyDown += Taster;
                cbo.MouseWheel += Tocak;
                cbo.LostFocus += (s, e) => Napusteno();
                cbo.Leave += (s, e) => Napusteno();
                cbo.DropDown += (s, e) => ZatvoriListu();
                // izbor pre kucanja se pamti na ulasku u polje: forma koja na fokus otvara ugrađenu listu (Uvoz)
                // menja SelectedIndex već prvim slovom, pre nego što pretraga vidi kucanje
                cbo.Enter += (s, e) => { if (!kuca) pre = cbo.SelectedIndex; };
                cbo.SelectionChangeCommitted += (s, e) => { Zavrsi(); pre = cbo.SelectedIndex; };
                cbo.VisibleChanged += (s, e) => { if (!cbo.Visible) ZatvoriListu(); };
                cbo.HandleDestroyed += (s, e) => ZatvoriListu();
                cbo.Disposed += (s, e) => { Zavrsi(); if (lista != null) lista.Dispose(); };
            }

            private bool ListaVidljiva { get { return lista != null && lista.Visible; } }

            public bool PreFilterMessage(ref Message m)
            {
                if (!kuca || cbo.DroppedDown)
                    return false;
                switch (m.Msg)
                {
                    case WM_LBUTTONDOWN:
                    case WM_RBUTTONDOWN:
                    case WM_MBUTTONDOWN:
                    case WM_NCLBUTTONDOWN:
                    case WM_NCRBUTTONDOWN:
                        var c = Control.FromChildHandle(m.HWnd);
                        if (c == cbo || (lista != null && c != null && (c == lista || c.TopLevelControl == lista)))
                            return false;
                        Napusteno();
                        break;
                }
                return false;   // poruka ide dalje, klik radi kao i inače
            }

            private void Kucanje()
            {
                if (!kuca)
                {
                    kuca = true;
                    stavke = null;
                    Application.AddMessageFilter(this);
                }

                if (cbo.DroppedDown)
                {
                    // ugrađena lista je bila otvorena strelicom: zatvara se, a otkucani tekst ostaje
                    int pozicija = cbo.SelectionStart;
                    string otkucano = cbo.Text;
                    if (cbo.SelectionLength > 0 && pozicija > 0 && pozicija <= otkucano.Length)
                        otkucano = otkucano.Substring(0, pozicija);
                    cbo.DroppedDown = false;
                    if (cbo.Text != otkucano)
                        cbo.Text = otkucano;
                    cbo.SelectionStart = otkucano.Length;
                    cbo.SelectionLength = 0;
                }

                string trazeno = Normalizuj(cbo.Text);
                var nadjene = trazeno == "" ? new List<Stavka>() : Nadji(trazeno);
                if (nadjene.Count == 0)
                    ZatvoriListu();
                else
                    PrikaziListu(nadjene);
            }

            private List<Stavka> Nadji(string trazeno)
            {
                if (stavke == null)
                {
                    var sve = new List<Stavka>(cbo.Items.Count);
                    for (int i = 0; i < cbo.Items.Count; i++)
                    {
                        object o = cbo.Items[i];
                        string t = cbo.GetItemText(o);
                        if (!string.IsNullOrWhiteSpace(t))
                            sve.Add(new Stavka { Indeks = i, Objekat = o, Tekst = t, Norm = Normalizuj(t) });
                    }
                    stavke = sve.ToArray();
                }

                return stavke
                    .Select(s => new { s, r = Rang(s.Norm, trazeno) })
                    .Where(x => x.r >= 0)
                    .OrderBy(x => x.r).ThenBy(x => x.s.Tekst, Abeceda)
                    .Select(x => x.s).ToList();
            }

            private void PrikaziListu(List<Stavka> nadjene)
            {
                var forma = cbo.TopLevelControl as Form;
                if (forma == null)
                    return;

                // lista je posebna forma: neko je mogao da je zatvori (npr. Odjava zatvara prozore programa), pa se pravi nova
                if (lista == null || lista.IsDisposed || vlasnik != forma)
                {
                    ZatvoriListu();
                    if (lista != null && !lista.IsDisposed)
                        lista.Dispose();
                    vlasnik = forma;
                    lista = new Lista(cbo.Font) { Owner = forma };
                    lista.Izabrano += s => Izaberi(s.Indeks, s.Objekat);
                }

                bool bilaSkrivena = !lista.Visible;
                lista.Prikazi(cbo, nadjene);
                if (bilaSkrivena)
                {
                    vlasnik.Deactivate += VlasnikPomeren;
                    vlasnik.Move += VlasnikPomeren;
                    vlasnik.Resize += VlasnikPomeren;
                }
            }

            private void VlasnikPomeren(object sender, EventArgs e)
            {
                ZatvoriListu();
            }

            private void ZatvoriListu()
            {
                if (!ListaVidljiva)
                    return;
                lista.Hide();
                vlasnik.Deactivate -= VlasnikPomeren;
                vlasnik.Move -= VlasnikPomeren;
                vlasnik.Resize -= VlasnikPomeren;
            }

            private void PreviewTaster(object sender, PreviewKeyDownEventArgs e)
            {
                // bez ovoga Enter i Esc idu na AcceptButton/CancelButton forme, a strelice menjaju izbor u samom ComboBox-u
                switch (e.KeyCode)
                {
                    case Keys.Tab:
                        Napusteno();   // pre pomeranja fokusa, da Leave forme vidi izabranu stavku
                        break;
                    case Keys.Enter:
                        // bira se odmah, da i KeyDown forme (KeyPreview) vidi izabranu stavku
                        if (ListaVidljiva && !e.Alt)
                        {
                            IzaberiOznacenu();
                            progutajEnter = true;
                            e.IsInputKey = true;
                        }
                        break;
                    case Keys.Up:
                    case Keys.Down:
                    case Keys.PageUp:
                    case Keys.PageDown:
                        if (ListaVidljiva && !e.Alt)
                            e.IsInputKey = true;
                        break;
                    case Keys.Escape:
                        if (kuca)
                            e.IsInputKey = true;
                        break;
                }
            }

            private void Taster(object sender, KeyEventArgs e)
            {
                if (progutajEnter)
                {
                    progutajEnter = false;
                    if (e.KeyCode == Keys.Enter)
                    {
                        e.Handled = e.SuppressKeyPress = true;
                        return;
                    }
                }
                if (e.KeyCode == Keys.Escape && kuca)
                {
                    Vrati();
                    e.Handled = e.SuppressKeyPress = true;
                    return;
                }
                if (!ListaVidljiva || e.Alt)
                    return;

                switch (e.KeyCode)
                {
                    case Keys.Down: lista.Pomeri(1); break;
                    case Keys.Up: lista.Pomeri(-1); break;
                    case Keys.PageDown: lista.Pomeri(lista.Strana); break;
                    case Keys.PageUp: lista.Pomeri(-lista.Strana); break;
                    default: return;
                }
                e.Handled = e.SuppressKeyPress = true;
            }

            private void Tocak(object sender, MouseEventArgs e)
            {
                if (!ListaVidljiva)
                    return;
                var h = e as HandledMouseEventArgs;
                if (h != null)
                    h.Handled = true;   // točkić ne menja izbor u ComboBox-u dok je lista otvorena
                lista.Skroluj(e.Delta);
            }

            private void IzaberiOznacenu()
            {
                var s = lista.Oznacena;
                if (s != null)
                    Izaberi(s.Indeks, s.Objekat);
            }

            private void Napusteno()
            {
                if (!kuca)
                {
                    ZatvoriListu();
                    return;
                }

                string trazeno = Normalizuj(cbo.Text);
                var nadjene = trazeno == "" ? new List<Stavka>() : Nadji(trazeno);

                if (SlobodanUnos)
                {
                    // tekst ostaje kako je otkucan, osim kad tačno odgovara stavci; bez izabrane stavke (forma tada snima tekst)
                    if (nadjene.Count > 0 && nadjene[0].Norm == trazeno)
                        Izaberi(nadjene[0].Indeks, nadjene[0].Objekat);
                    else if (trazeno == "")
                        Izaberi(-1, null);
                    else
                        ZadrziTekst();
                    return;
                }

                if (ListaVidljiva && lista.Oznacena != null)
                    IzaberiOznacenu();
                else if (nadjene.Count > 0)
                    Izaberi(nadjene[0].Indeks, nadjene[0].Objekat);
                else
                    Izaberi(-1, null);
            }

            private void Vrati()
            {
                if (pre >= 0 && pre < cbo.Items.Count)
                    Izaberi(pre, cbo.Items[pre], false);
                else
                    Izaberi(-1, null, false);
            }

            private void Zavrsi()
            {
                ZatvoriListu();
                if (kuca)
                    Application.RemoveMessageFilter(this);
                kuca = false;
                stavke = null;
            }

            private void ZadrziTekst()
            {
                string tekst = cbo.Text;
                Zavrsi();
                if (cbo.SelectedIndex != -1)
                {
                    cbo.SelectedIndex = -1;
                    if (cbo.SelectedIndex != -1)
                        cbo.SelectedIndex = -1;
                }
                if (cbo.Text != tekst)
                    cbo.Text = tekst;   // bez tačnog poklapanja Text ne menja izbor
                pre = -1;
            }

            /// <param name="korisnik">Izbor korisnika: kad se stavka promeni, javlja se i SelectionChangeCommitted,
            /// kao pri izboru iz ugrađene liste (forme na njemu pune zavisna polja). Esc vraća bez tog događaja.</param>
            private void Izaberi(int indeks, object objekat, bool korisnik = true)
            {
                int bilo = pre;
                Zavrsi();

                // lista je mogla da se napuni ponovo dok je korisnik kucao
                if (indeks >= 0 && (indeks >= cbo.Items.Count || !ReferenceEquals(cbo.Items[indeks], objekat)))
                    indeks = objekat == null ? -1 : cbo.Items.IndexOf(objekat);

                if (indeks < 0)
                {
                    cbo.SelectedIndex = -1;
                    if (cbo.SelectedIndex != -1)
                        cbo.SelectedIndex = -1;   // povezan ComboBox ponekad ne prihvati -1 iz prvog puta
                    if (cbo.Text != "")
                        cbo.Text = "";
                    pre = cbo.SelectedIndex;
                    return;
                }

                string tekst = cbo.GetItemText(cbo.Items[indeks]);
                if (cbo.SelectedIndex != indeks)
                    cbo.SelectedIndex = indeks;
                if (cbo.Text != tekst)
                    cbo.Text = tekst;   // ista stavka je već bila izabrana, samo se vraća njen tekst
                pre = cbo.SelectedIndex;
                if (cbo.Focused)
                {
                    cbo.SelectionStart = tekst.Length;
                    cbo.SelectionLength = 0;
                }
                if (korisnik && cbo.SelectedIndex != bilo && OnSelectionChangeCommitted != null)
                    OnSelectionChangeCommitted.Invoke(cbo, new object[] { EventArgs.Empty });
            }

            private static readonly System.Reflection.MethodInfo OnSelectionChangeCommitted = typeof(ComboBox).GetMethod(
                "OnSelectionChangeCommitted", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        }

        /// <summary>Lista ispod polja. Ne uzima fokus: kucanje ostaje u ComboBox-u, a klik bira stavku.</summary>
        private sealed class Lista : Form
        {
            private const int WS_EX_TOOLWINDOW = 0x80;
            private const int WS_EX_NOACTIVATE = 0x08000000;
            private const int CS_DROPSHADOW = 0x20000;
            private const int WM_MOUSEACTIVATE = 0x21;
            private const int MA_NOACTIVATE = 3;
            private const int NajviseRedova = 12;

            private readonly ListaBezFokusa lb;

            public event Action<Stavka> Izabrano;

            public Lista(Font font)
            {
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                BackColor = SavaTheme.FieldBorder;   // okvir od 1 px oko liste
                Padding = new Padding(1);

                lb = new ListaBezFokusa
                {
                    Dock = DockStyle.Fill,
                    BorderStyle = BorderStyle.None,
                    IntegralHeight = false,
                    DrawMode = DrawMode.OwnerDrawFixed,
                    Font = font,
                    ItemHeight = font.Height + 6,
                    BackColor = SavaTheme.White
                };
                lb.DrawItem += Crtaj;
                lb.Klik += i => { var h = Izabrano; if (h != null) h((Stavka)lb.Items[i]); };
                Controls.Add(lb);
            }

            protected override bool ShowWithoutActivation { get { return true; } }

            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                    cp.ClassStyle |= CS_DROPSHADOW;
                    return cp;
                }
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_MOUSEACTIVATE)
                {
                    m.Result = (IntPtr)MA_NOACTIVATE;
                    return;
                }
                base.WndProc(ref m);
            }

            public Stavka Oznacena { get { return lb.SelectedItem as Stavka; } }

            public int Strana { get { return Math.Max(1, lb.ClientSize.Height / lb.ItemHeight - 1); } }

            public void Prikazi(ComboBox cbo, List<Stavka> nadjene)
            {
                lb.BeginUpdate();
                lb.Items.Clear();
                lb.Items.AddRange(nadjene.ToArray<object>());
                lb.SelectedIndex = 0;
                lb.TopIndex = 0;
                lb.EndUpdate();

                int visina = Math.Min(nadjene.Count, NajviseRedova) * lb.ItemHeight + 2;
                int sirina = Math.Max(cbo.Width, cbo.DropDownWidth);
                var ekran = Screen.FromControl(cbo).WorkingArea;
                var dole = cbo.PointToScreen(new Point(0, cbo.Height));
                int y = dole.Y + visina <= ekran.Bottom ? dole.Y : cbo.PointToScreen(Point.Empty).Y - visina;
                int x = Math.Max(ekran.Left, Math.Min(dole.X, ekran.Right - sirina));
                Bounds = new Rectangle(x, y, sirina, visina);

                if (!Visible)
                    Show();
            }

            public void Pomeri(int za)
            {
                if (lb.Items.Count == 0)
                    return;
                lb.SelectedIndex = Math.Max(0, Math.Min(lb.Items.Count - 1, lb.SelectedIndex + za));
            }

            public void Skroluj(int delta)
            {
                int redova = SystemInformation.MouseWheelScrollLines > 0 ? SystemInformation.MouseWheelScrollLines : 3;
                lb.TopIndex = Math.Max(0, lb.TopIndex - Math.Sign(delta) * redova);
            }

            private void Crtaj(object sender, DrawItemEventArgs e)
            {
                if (e.Index < 0)
                    return;
                bool oznacena = (e.State & DrawItemState.Selected) != 0;
                using (var b = new SolidBrush(oznacena ? SavaTheme.SelectedRow : SavaTheme.White))
                    e.Graphics.FillRectangle(b, e.Bounds);
                if (oznacena)
                    using (var b = new SolidBrush(SavaTheme.Cyan))
                        e.Graphics.FillRectangle(b, e.Bounds.X, e.Bounds.Y, 3, e.Bounds.Height);
                var r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, lb.Items[e.Index].ToString(), e.Font, r, SavaTheme.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            }
        }

        /// <summary>ListBox koji na klik ne uzima fokus (ugrađeni ListBox na klik poziva SetFocus i uzima ga od ComboBox-a).</summary>
        private sealed class ListaBezFokusa : ListBox
        {
            private const int WM_MOUSEACTIVATE = 0x21;
            private const int WM_MOUSEMOVE = 0x200;
            private const int WM_LBUTTONDOWN = 0x201;
            private const int WM_LBUTTONDBLCLK = 0x203;
            private const int MA_NOACTIVATE = 3;

            public event Action<int> Klik;

            protected override void WndProc(ref Message m)
            {
                switch (m.Msg)
                {
                    case WM_MOUSEACTIVATE:
                        m.Result = (IntPtr)MA_NOACTIVATE;
                        return;
                    case WM_LBUTTONDOWN:
                    case WM_LBUTTONDBLCLK:
                    {
                        int i = IndexFromPoint(Tacka(m.LParam));
                        if (i >= 0 && i < Items.Count && Klik != null)
                            Klik(i);
                        return;
                    }
                    case WM_MOUSEMOVE:
                    {
                        int i = IndexFromPoint(Tacka(m.LParam));
                        if (i >= 0 && i < Items.Count && i != SelectedIndex)
                            SelectedIndex = i;
                        break;
                    }
                }
                base.WndProc(ref m);
            }

            private static Point Tacka(IntPtr lParam)
            {
                long v = lParam.ToInt64();
                return new Point((short)(v & 0xFFFF), (short)((v >> 16) & 0xFFFF));
            }
        }
    }
}
