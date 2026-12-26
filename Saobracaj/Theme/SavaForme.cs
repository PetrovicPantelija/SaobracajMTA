using Syncfusion.WinForms.Controls;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Theme
{
    // Pomoćne metode za redizajn Sava postojećih formi (docs/SAVA-DESIGN.md), uz ThemeHelper:
    // meniji sa pločicama, trake sa dugmadima, naslovi i kartice. Raspored kontrola ostaje isti.
    public static class SavaForme
    {
        public static readonly Font NaslovMenijaFont = new Font("Segoe UI Semibold", 24f);   // isto kao meniji HR i Održavanje

        // Meni sa pločicama (početni ekran modula u glavnom prozoru): radna površina umesto svetlo plave, naslov kao u
        // menijima HR i Održavanje. Pločice zadržavaju boju i font. Tekst pločice se menja samo kad se ne koristi kao naziv
        // kartice za prava (OtvoriFormuSaPravom(btn.Text, ...)); zato je normalnaSlova izbor forme.
        public static void Plocice(Form forma, bool normalnaSlova)
        {
            forma.BackColor = SavaTheme.Surface;
            foreach (var l in forma.Controls.OfType<Label>().Where(l => l.Font.Size >= 18f))
            {
                l.Font = NaslovMenijaFont;
                l.ForeColor = SavaTheme.Text;
                l.BackColor = Color.Transparent;
            }
            if (normalnaSlova)
                foreach (var b in SveKontrole(forma).OfType<SfButton>())
                    b.Text = ThemeHelper.NormalnaSlova(b.Text);
        }

        // Naslov unutar forme: Segoe UI Semibold 14, boja teksta
        public static void Naslov(Label naslov)
        {
            naslov.Font = SavaTheme.FormTitleFont;
            naslov.ForeColor = SavaTheme.Text;
            naslov.BackColor = Color.Transparent;
        }

        // Traka u jednom redu (SAVA-DESIGN.md, sekcija 3): bela, 52 px, donja linija. Kontrole iz redom stoje u kontejneru
        // (npr. panel2 u panelHeader) sleva nadesno sa razmakom od 8 px, na sredini po visini; dugmad su visoka 32 px i
        // široka po tekstu, liste zadržavaju širinu. Skrivene kontrole se preskaču. Kontrole koje nisu u redom ostaju gde su.
        public static void TrakaURed(Panel traka, Control kontejner, params Control[] redom)
        {
            if (!Postavljena(traka))   // traka sakrivena za ovu firmu (npr. umesto nje meniHeader): ništa se ne pomera
                return;
            int staroDno = traka.Bottom;
            ThemeHelper.Toolbar(traka);
            if (traka.Dock == DockStyle.None && traka.Parent != null)
            {
                traka.SetBounds(0, traka.Top, traka.Parent.ClientSize.Width, traka.Height);
                traka.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            }
            PomeriIspod(traka, staroDno);
            if (kontejner != traka)
            {
                kontejner.BackColor = SavaTheme.White;
                kontejner.Dock = DockStyle.None;
                kontejner.SetBounds(traka.Padding.Left, 0, kontejner.Width, traka.Height - 1);
            }
            int x = kontejner == traka ? traka.Padding.Left : 0;
            foreach (var c in redom)
            {
                if (c == null || !Postavljena(c))
                    continue;
                if (c.Parent != kontejner)
                    kontejner.Controls.Add(c);
                c.Dock = DockStyle.None;
                c.Margin = new Padding(0);
                if (c is Button b)
                {
                    ThemeHelper.SirinaPoTekstu(b);
                    b.Height = SavaTheme.ButtonHeight;
                }
                c.Location = new Point(x, (kontejner.Height - c.Height) / 2);
                x += c.Width + 8;
            }
            if (kontejner != traka)
                kontejner.Width = System.Math.Max(x, 1);
        }

        // Dugme sa ikonicom (Novo, Sačuvaj, Obriši u traci) postaje dugme sa tekstom; uloga je Tag za ThemeHelper
        // ("primary", "danger" ili null). Poziva se pre ThemeHelper.Apply.
        public static void DugmeSaTekstom(Button b, string tekst, string uloga)
        {
            b.BackgroundImage = null;
            b.Image = null;
            b.Text = tekst;
            b.Tag = uloga;
            b.TextImageRelation = TextImageRelation.Overlay;
            b.Padding = new Padding(0);
        }

        // Red dugmadi (npr. ispod polja forme): sleva od x, visina 32 px, širina po tekstu u jednom redu, razmak 8 px.
        // Skrivena dugmad i null se preskaču. Vraća desnu ivicu poslednjeg dugmeta.
        public static int RedDugmadi(int x, int y, params Button[] redom)
        {
            int desno = x;
            foreach (var b in redom)
            {
                if (b == null || !Postavljena(b))
                    continue;
                int sirina = System.Math.Max(TextRenderer.MeasureText(b.Text, b.Font).Width + 28, 72);
                b.SetBounds(x, y, sirina, SavaTheme.ButtonHeight);
                desno = b.Right;
                x = b.Right + 8;
            }
            return desno;
        }

        // Oznake fiksne veličine (AutoSize = false) iz starih formi su visoke 13 px, a Segoe UI 9 traži 15: tekst se seče.
        // Oznaka u jednom redu, bez okvira i bez poravnanja udesno, dobija AutoSize (gornji levi ugao ostaje isti).
        public static void OznakeAutoSize(Control root)
        {
            foreach (var l in SveKontrole(root).OfType<Label>())
            {
                if (l.AutoSize || l.BorderStyle != BorderStyle.None || l.Dock != DockStyle.None || string.IsNullOrEmpty(l.Text)
                    || l.Text.Contains("\n") || l.TextAlign != ContentAlignment.TopLeft)
                    continue;
                var tekst = TextRenderer.MeasureText(l.Text, l.Font);
                if (l.Height < tekst.Height || l.Width < tekst.Width)
                    l.AutoSize = true;
            }
        }

        // Oznake koje su u Designer-u bile u dva reda (prelom po širini, bez \n): pre OznakeAutoSize dobijaju najveću
        // širinu kakva je bila, pa se i dalje prelamaju u dva reda umesto jednog dugog reda preko susednih kontrola
        public static void OznakeUDvaReda(Control root)
        {
            foreach (var l in SveKontrole(root).OfType<Label>())
            {
                if (l.AutoSize || l.BorderStyle != BorderStyle.None || l.Dock != DockStyle.None || string.IsNullOrEmpty(l.Text)
                    || l.Text.Contains("\n"))
                    continue;
                int red = TextRenderer.MeasureText("Ag", l.Font).Height;
                if (l.Height >= 2 * red - 4 && TextRenderer.MeasureText(l.Text, l.Font).Width > l.Width)
                    l.MaximumSize = new Size(l.Width, 0);
            }
        }

        // Dugmad kojima posle Segoe UI tekst ne staje: visina 32 px (ili bar koliko tekst traži) i širina po tekstu,
        // ali samo ako je mesto slobodno (ne preklapa drugu vidljivu kontrolu istog roditelja i ostaje u roditelju).
        // Pozicija (gornji levi ugao) se ne menja. Dugme koje nema mesta ostaje kakvo je.
        public static void DugmadPoTekstu(Control root)
        {
            foreach (var b in SveKontrole(root).OfType<Button>().ToList())
            {
                if (!Postavljena(b) || b.Dock != DockStyle.None || b.Parent == null || (b.Tag as string) == "grupa"
                    || string.IsNullOrEmpty(b.Text) || b.BackgroundImage != null || b.Image != null)
                    continue;
                var tekst = TextRenderer.MeasureText(b.Text, b.Font);
                int sirina = System.Math.Max(b.Width, tekst.Width + 24);
                int najmanje = tekst.Height + 10;
                foreach (int visina in new[] { SavaTheme.ButtonHeight, najmanje })
                {
                    int h = System.Math.Max(b.Height, visina);
                    var r = new Rectangle(b.Left, b.Top, sirina, h);
                    if (r.Size == b.Size)
                        break;
                    bool slobodno = r.Right <= b.Parent.ClientSize.Width && r.Bottom <= b.Parent.ClientSize.Height
                        && !b.Parent.Controls.Cast<Control>().Any(c => c != b && Postavljena(c)
                            && c.Bounds.IntersectsWith(r) && !c.Bounds.IntersectsWith(b.Bounds));
                    if (slobodno)
                    {
                        b.Bounds = r;
                        break;
                    }
                }
            }
        }

        // Traka je promenila visinu: kontrole ispod nje (nedokovane, u istom roditelju) pomeraju se za istu razliku,
        // a one usidrene i za donju ivicu menjaju visinu, pa razmak između trake i sadržaja ostaje kakav je bio.
        public static void PomeriIspod(Control traka, int staroDno)
        {
            int pomak = traka.Bottom - staroDno;
            if (pomak == 0 || traka.Parent == null)
                return;
            // traka na samoj formi: forma raste za istu razliku (prvo forma, pa kontrole usidrene i dole zadržavaju visinu);
            // forma u glavnom prozoru je dokovana (Fill), pa joj visina iz konstruktora ne smeta
            if (traka.Parent is Form forma && pomak > 0)
                forma.ClientSize = new Size(forma.ClientSize.Width, forma.ClientSize.Height + pomak);
            foreach (Control c in traka.Parent.Controls)
            {
                if (c == traka || c.Dock != DockStyle.None || c.Top < staroDno - 4)
                    continue;
                if ((c.Anchor & AnchorStyles.Bottom) != 0 && (c.Anchor & AnchorStyles.Top) != 0)
                    c.SetBounds(c.Left, c.Top + pomak, c.Width, System.Math.Max(20, c.Height - pomak));
                else
                    c.Top += pomak;
            }
        }

        // Širina liste po najdužoj stavci (lista u traci ne treba da bude šira nego što tekst zahteva)
        public static void SirinaListe(ComboBox lista, int najmanje = 120)
        {
            int w = najmanje;
            foreach (var s in lista.Items)
                w = System.Math.Max(w, TextRenderer.MeasureText(lista.GetItemText(s), lista.Font).Width + SystemInformation.VerticalScrollBarWidth + 12);
            lista.Width = w;
        }

        // Sopstvena vidljivost kontrole: Visible vraća false dok forma nije prikazana (npr. u konstruktoru)
        static readonly System.Reflection.MethodInfo getState =
            typeof(Control).GetMethod("GetState", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        public static bool Postavljena(Control c)
        {
            return getState == null ? c.Visible : (bool)getState.Invoke(c, new object[] { 2 });
        }

        // Paneli sa poljima postaju bele kartice sa okvirom boje Linija (umesto šarenih pozadina)
        public static void Kartice(params Panel[] paneli)
        {
            foreach (var p in paneli)
                if (p != null)
                    ThemeHelper.Kartica(p);
        }

        // Tekst dugmadi napisan VELIKIM SLOVIMA dobija obična slova („SNIMI“ -> „Snimi“), kao oznake
        public static void DugmadNormalnimSlovima(Control root, params Control[] izuzeci)
        {
            foreach (var b in SveKontrole(root).OfType<ButtonBase>())
                if (!izuzeci.Contains(b) && !(b is CheckBox) && !(b is RadioButton))
                    b.Text = ThemeHelper.NormalnaSlova(b.Text);
        }

        // Nazivi kartica (TabPage, stranice TabSplitterContainer-a) napisani VELIKIM SLOVIMA dobijaju obična slova
        public static void KarticeNormalnimSlovima(Control root)
        {
            foreach (var c in SveKontrole(root))
                if (c is TabPage || c is Syncfusion.Windows.Forms.Tools.TabSplitterPage)
                    c.Text = ThemeHelper.NormalnaSlova(c.Text);
        }

        // Stavke trake (ToolStrip, MenuStrip) napisane VELIKIM SLOVIMA dobijaju obična slova
        public static void StavkeNormalnimSlovima(ToolStrip traka)
        {
            foreach (ToolStripItem s in traka.Items)
            {
                s.Text = ThemeHelper.NormalnaSlova(s.Text);
                if (s is ToolStripDropDownItem dd)
                    foreach (ToolStripItem d in dd.DropDownItems)
                        d.Text = ThemeHelper.NormalnaSlova(d.Text);
            }
        }

        // Forma za unos sa trakom iz starih formi (panelHeader: ikonice Novo / Sačuvaj / Obriši levo, akcije forme desno) i
        // mnogo polja jedno do drugog. Traka: 52 px, ikonice postaju dugmad sa tekstom (Sačuvaj plavo, Obriši crveno), akcije
        // u istom redu (obična slova, Refresh -> Osveži), prazan deo trake se sakriva; polja 9 pt (ApplyZbijeno); paneli i
        // stranice TabSplitterContainer-a u boji radne površine; oznake bez obojene pozadine, običnim slovima, tik iznad
        // polja; meni sa stavkama (ostale firme) dobija obična slova. Traka postoji samo za Leget (ChangeTextBox je za
        // ostale firme sakriva, pa se tada ništa ne pomera). novo i obrisi mogu biti null (forma nema to dugme).
        public static void ZbijenaFormaSaTrakom(Form forma, Panel traka, Panel ikonice, Panel akcije, ToolStrip meni,
            Button novo, Button sacuvaj, Button obrisi, params Control[] akcijeForme)
        {
            if (novo != null) DugmeSaTekstom(novo, "Novo", null);
            if (sacuvaj != null) DugmeSaTekstom(sacuvaj, "Sačuvaj", "primary");
            if (obrisi != null) DugmeSaTekstom(obrisi, "Obriši", "danger");
            foreach (var b in akcijeForme.OfType<Button>())
                b.Text = Natpis(ThemeHelper.NormalnaSlova(b.Text.Trim()));

            ThemeHelper.ApplyZbijeno(forma);
            foreach (var tsc in SveKontrole(forma).OfType<Syncfusion.Windows.Forms.Tools.TabSplitterContainer>())
                Stranice(tsc);
            foreach (var p in SveKontrole(forma).OfType<Panel>())
                if (p != traka && p.Parent != traka && p.BackColor != SavaTheme.White && p.BackColor != Color.Transparent
                    && !(p is Syncfusion.Windows.Forms.Tools.TabSplitterPage))
                    p.BackColor = SavaTheme.Surface;   // stari paneli sa poljima u boji pozadine (#CFD8DC i sl.)
            OznakeBezPozadine(forma);
            ThemeHelper.OznakeNormalnimSlovima(forma);
            KarticeNormalnimSlovima(forma);
            OznakeUDvaReda(forma);
            OznakeAutoSize(forma);
            ThemeHelper.OznakeIznadPolja(forma);
            if (meni != null)
                Meni(meni);

            if (traka == null)
                return;   // forma bez trake (samo meni sa stavkama)
            TrakaURed(traka, ikonice, new Control[] { novo, sacuvaj, obrisi }.Concat(akcijeForme).Where(c => c != null).ToArray());
            if (akcije != null && akcije.Controls.Count == 0)
                akcije.Visible = false;   // akcije su prešle u isti red sa Novo / Sačuvaj / Obriši
        }

        // Polja za prikaz (NumericUpDown) koja kod nikad ne uključuje: samo za čitanje umesto isključenih, strelice ne rade.
        // ReadOnly kod NumericUpDown ne zaustavlja točkić miša (menjao bi vrednost, a forma je snima), pa se točkić gasi.
        public static void SamoZaCitanje(params NumericUpDown[] polja)
        {
            foreach (var n in polja)
            {
                var polje = n;
                polje.ReadOnly = true;
                polje.TabStop = false;
                polje.InterceptArrowKeys = false;
                polje.Enabled = true;
                polje.BackColor = SavaTheme.Surface;
                if (polje.Controls.Count > 0)
                    polje.Controls[0].Enabled = false;
                polje.MouseWheel += (s, e) => { if (e is HandledMouseEventArgs h) h.Handled = true; };
                polje.EnabledChanged += (s, e) => VratiUkljuceno(polje);
            }
        }

        // Polje koje je kod isključio vraća se na uključeno. Kad je isključen roditelj (panel, forma), polje ostaje
        // isključeno: upis Enabled = true tada ne menja stanje i opet okida EnabledChanged, što bi išlo u krug.
        private static void VratiUkljuceno(Control polje)
        {
            if (!polje.Enabled && (polje.Parent == null || polje.Parent.Enabled))
                polje.Enabled = true;
        }

        // Meni sa stavkama (ToolStrip, ostale firme umesto trake): obična slova, a stavke sa obojenom pozadinom (tamno
        // crvene, zelene) dobijaju belu, jer ThemeHelper tekst stavki boji u tamnu boju teksta
        public static void Meni(ToolStrip meni)
        {
            meni.BackgroundImage = null;   // neke trake imaju tamnu sliku pozadine, a tekst stavki je sada taman
            StavkeNormalnimSlovima(meni);
            foreach (ToolStripItem s in meni.Items)
            {
                if (s.BackColor != meni.BackColor && s.BackColor != SavaTheme.BezFunkcije)   // stavka bez funkcije ostaje narandžasta
                    s.BackColor = SavaTheme.White;
                // tekst umesto šarenih ikonica (kao frmValute, frmTipPalete); Novo / Sačuvaj / Obriši po imenu stavke
                string tekst = s.Name == "tsNew" ? "Novo" : s.Name == "tsSave" ? "Sačuvaj" : s.Name == "tsDelete" ? "Obriši" : s.Text;
                if (s is ToolStripSeparator || string.IsNullOrWhiteSpace(tekst) || tekst.StartsWith("toolStrip"))
                    continue;
                s.Text = Natpis(tekst.Trim());
                s.DisplayStyle = ToolStripItemDisplayStyle.Text;
                s.Font = SavaTheme.ButtonFont;
                s.ForeColor = SavaTheme.Text;
            }
        }

        // Natpis dugmeta ili stavke trake: ista akcija ima isti naziv u celoj aplikaciji („Refresh“ -> „Osveži“).
        // Menja se samo kad kod ne poredi taj tekst (proverava se pre poziva, u formi).
        public static string Natpis(string tekst)
        {
            switch ((tekst ?? "").Trim().ToLowerInvariant())
            {
                case "refresh":
                case "osvezi":
                    return "Osveži";
                case "sacuvaj":
                    return "Sačuvaj";
                default:
                    return tekst;
            }
        }

        // Oznake iz starih formi sa obojenom pozadinom (žute, narandžaste) ili isključene (izbledele): bez pozadine i
        // uključene. Oznake sa okvirom (polja za prikaz) se ne diraju.
        public static void OznakeBezPozadine(Control root)
        {
            foreach (var l in SveKontrole(root).OfType<Label>())
                if (l.BorderStyle == BorderStyle.None)
                {
                    l.BackColor = Color.Transparent;
                    l.Enabled = true;
                }
        }

        // Syncfusion TabSplitterContainer (polja gore, tabela dole): stranice u boji radne površine umesto tamno sive
        public static void Stranice(Syncfusion.Windows.Forms.Tools.TabSplitterContainer tsc)
        {
            tsc.BackColor = SavaTheme.Surface;
            tsc.SplitterBackColor = SavaTheme.Line;   // traka sa nazivima stranica (bila tamno siva)
            foreach (var p in SveKontrole(tsc).OfType<Syncfusion.Windows.Forms.Tools.TabSplitterPage>())
                p.BackColor = SavaTheme.Surface;
        }

        // Polje koje samo prikazuje podatak (kod ga nikad ne uključuje za unos): samo za čitanje umesto isključenog, da
        // tekst bude taman i čitljiv. Ako ga kod isključi (npr. Novo), odmah se vraća na uključeno, a ostaje samo za čitanje.
        public static void SamoZaCitanje(params TextBox[] polja)
        {
            foreach (var t in polja)
            {
                var polje = t;
                polje.ReadOnly = true;
                polje.TabStop = false;
                polje.Enabled = true;
                polje.BackColor = SavaTheme.Surface;
                polje.EnabledChanged += (s, e) => VratiUkljuceno(polje);
            }
        }

        // Pločice menija u pravilnoj mreži: redovi pločica od (x, y), isti razmak vodoravno i uspravno, veličina pločice
        // ostaje kakva je u Designer-u
        public static void MrezaPlocica(int x, int y, int razmak, params Control[][] redovi)
        {
            foreach (var red in redovi)
            {
                int levo = x, visina = 0;
                foreach (var p in red)
                {
                    p.Location = new Point(levo, y);
                    levo = p.Right + razmak;
                    visina = System.Math.Max(visina, p.Height);
                }
                y += visina + razmak;
            }
        }

        // Sve kontrole ispod korena; u izveštaj (ReportViewer) i u brojčano polje se ne ulazi, jer su njihove unutrašnje
        // kontrole (traka izveštaja, paneli, polje za unos broja) deo same kontrole i ne boje se
        public static IEnumerable<Control> SveKontrole(Control root)
        {
            foreach (Control c in root.Controls)
            {
                yield return c;
                if (c is Microsoft.Reporting.WinForms.ReportViewer || c is UpDownBase)
                    continue;
                foreach (var d in SveKontrole(c))
                    yield return d;
            }
        }
    }
}
