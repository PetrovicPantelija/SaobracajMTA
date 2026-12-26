using Saobracaj.MainLeget;
using Saobracaj.Theme.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj
{
    // Navigacija u glavnom prozoru Leget+ (PLAN-LEGET-PLUS-NOVI-DIZAJN.md, faza 2): forme se otvaraju u jezičcima unutar
    // prozora, istorija Nazad / Napred (kao u pregledaču), povratak na meni modula, tasteri i zatvaranje.
    // Javne metode koje koriste forme (ShowChild, OtvoriFormuSaPravom, OtvoriFormuBezPrava, OtvoriIzForme) zadržavaju
    // potpise i otvaraju jezičak. Svaki jezičak pamti svoj modul i putanju kartice, pa prava ne zavise od toga šta je
    // otvoreno pre njega.
    public partial class NewMain
    {
        // Modul (ključ = tekst dugmeta malim slovima), MainID i ID-jevi kartica od prvog nivoa naniže
        private sealed class KontekstPrava
        {
            public string Modul;
            public int MainId;
            public List<int> Kartice = new List<int>();

            public KontekstPrava Kopija()
            {
                return new KontekstPrava { Modul = Modul, MainId = MainId, Kartice = new List<int>(Kartice) };
            }
        }

        private sealed class Jezicak
        {
            public Form Forma;
            public string Naziv;
            public string Opis;
            public string Stavka;           // oznaka stavke kataloga (pretraga); null = forma otvorena iz menija ili forme
            public object Izvor;            // meni iz koga je pločica otvorila formu (ključ modula ili jezičak podmenija)
            public KontekstPrava Kontekst;
        }

        // Pločica starog menija koja je pokrenula otvaranje: meni (izvor) i tekst pločice
        private sealed class Okidac
        {
            public object Izvor;
            public string Naziv;
        }

        // Podmeniji sa pločicama (drugi i treći nivo starih menija): forma otvorena iz njih je stavka menija
        private static readonly HashSet<Type> TipoviPodmenija = new HashSet<Type>
        {
            typeof(global::Saobracaj.MainLeget.Izvoz.LogistikaIzvoza0),
            typeof(global::Saobracaj.MainLeget.LegNew.LogistikaIzvoza2),
            typeof(global::Saobracaj.MainLeget.Drumski.Cerade),
            typeof(global::Saobracaj.MainLeget.Drumski.Platforma),
            typeof(global::Saobracaj.MainLeget.Drumski.VanGabaritni),
            typeof(global::Saobracaj.MainLeget.Drumski.NalogZaDrumski),
            typeof(global::Saobracaj.Skladista_main.CarinskoSkladiste),
            typeof(global::Saobracaj.Skladista_main.KomercijalnoSkladiste),
            typeof(global::Saobracaj.Skladista_main.NalogZaKomercijalni),
            typeof(global::Saobracaj.Skladista_main.TipSkladista),
            typeof(global::Saobracaj.Skladista_main.RadniNaloziSkladista),
            typeof(global::Saobracaj.MainLeget.Intermodalni.IntermodalniKomN),
            typeof(global::Saobracaj.MainLeget.Intermodalni.VozniPlanovi),
            typeof(global::Saobracaj.MainLeget.Prijemiotpremavozova.frmVozPrijem),
            typeof(global::Saobracaj.MainLeget.Prijemiotpremavozova.frmVozOtprema),
            typeof(global::Saobracaj.MainLeget.Prijemiotpremavozova.frmPrijemIOtpremaVozova2),
            typeof(global::Saobracaj.MainLeget.Prijemiotpremavozova.frmPrijemIOtpremaVozova3),
            typeof(global::Saobracaj.MainLeget.Prijemiotpremavozova.frmPrijemIOtpremaVozova4),
            typeof(global::Saobracaj.MainLeget.PrijemIOtpremaKamiona.frmPrijemIOtpremaPlatforma),
            typeof(global::Saobracaj.MainLeget.PrijemIOtpremaKamiona.frmPrijemIOtpremaCerada),
            typeof(global::Saobracaj.MainLeget.Pretovari.PretovariPrijem),
            typeof(global::Saobracaj.MainLeget.Pretovari.frmPretovariSkladista)
        };

        private static bool JePodmeni(Form forma)
        {
            return forma is global::Saobracaj.MainLeget.Zeleznicki.ZeleznickiKartice || TipoviPodmenija.Contains(forma.GetType());
        }

        // Stranica istorije: Dashboard (bez modula i jezička), meni modula ili jezičak
        private sealed class Stranica
        {
            public string Modul;
            public Jezicak Jezicak;

            public bool Isto(Stranica druga)
            {
                return druga != null && Jezicak == druga.Jezicak && (Jezicak != null || Modul == druga.Modul);
            }
        }

        private const int WM_XBUTTONUP = 0x020C;

        private List<Jezicak> _jezicci;
        private List<Stranica> _istorija;
        private int _pozicija;
        private Stranica _prikazana;

        private Form OtvoriJezicak(Form forma, string naziv, string opis, KontekstPrava kontekst, string stavka, object izvor = null)
        {
            var j = new Jezicak
            {
                Forma = forma,
                Naziv = naziv,
                Opis = opis ?? naziv,
                Stavka = stavka,
                Izvor = izvor,
                Kontekst = kontekst ?? new KontekstPrava()
            };
            Ugradi(forma);
            forma.FormClosed += (s, e) => JezicakZatvoren(forma);
            forma.Disposed += (s, e) => JezicakZatvoren(forma);
            if (stavka == null && izvor == null)
                forma.TextChanged += (s, e) =>
                {
                    j.Naziv = NaslovForme(forma);
                    OsveziTraku();
                };
            if (JePodmeni(forma))
            {
                forma.AutoScroll = true;   // pločice starih menija su raspoređene za širi ekran (na 1366 px bi se sekle)
                forma.Load += (s, e) => OznaciPloceBezFunkcije(forma);
            }
            _jezicci.Add(j);
            IdiNa(new Stranica { Jezicak = j });
            return forma;
        }

        // Forma u radnoj površini glavnog prozora, bez okvira; forme koje se same maksimizuju u Load-u ostaju u prostoru prozora
        private void Ugradi(Form forma)
        {
            forma.TopLevel = false;
            forma.FormBorderStyle = FormBorderStyle.None;
            forma.WindowState = FormWindowState.Normal;
            forma.Load += (s, e) => forma.WindowState = FormWindowState.Normal;
            forma.MinimumSize = Size.Empty;
            forma.MaximumSize = Size.Empty;
            forma.Dock = DockStyle.Fill;
            forma.Visible = false;
            _domacin.Controls.Add(forma);
        }

        // Stari meni modula (prvi meni sa pločicama): pravi se pri prvom ulasku u modul i ostaje otvoren
        private Form MeniFormaModula(string kljuc)
        {
            if (_menijiModula.TryGetValue(kljuc, out Form meni) && !meni.IsDisposed) return meni;
            if (!_meniModula.TryGetValue(kljuc, out Func<Form> napravi)) return null;
            meni = napravi();
            Ugradi(meni);
            meni.AutoScroll = true;   // pločice starih menija su raspoređene za širi ekran (na 1366 px bi se sekle)
            meni.Load += (s, e) => OznaciPloceBezFunkcije(meni);
            // meni koji se sam zatvori (npr. LogistikaIzvoza1 pictureBox2) napravi se ponovo pri sledećem ulasku
            meni.FormClosed += (s, e) =>
            {
                _menijiModula.Remove(kljuc);
                if (!IsDisposed && !Disposing && _prikazana != null && _prikazana.Jezicak == null && _prikazana.Modul == kljuc)
                    PrikaziDashboard();
            };
            _menijiModula[kljuc] = meni;
            return meni;
        }

        private static readonly object KljucKlika =
            typeof(Control).GetField("EventClick", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null);
        private static readonly System.Reflection.PropertyInfo DogadjajiKontrole =
            typeof(System.ComponentModel.Component).GetProperty("Events", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        // Pločica bez Click-a („u pripremi“) dobija narandžastu boju, kao ostale pločice bez funkcije u starim menijima
        // (SavaTheme.BezFunkcije). Pločica sa praznim Click-om se ne vidi, ali su takve u Designer-u već narandžaste.
        private static void OznaciPloceBezFunkcije(Form meni)
        {
            foreach (Syncfusion.WinForms.Controls.SfButton b in Saobracaj.Theme.SavaForme.SveKontrole(meni).OfType<Syncfusion.WinForms.Controls.SfButton>())
            {
                var dogadjaji = (System.ComponentModel.EventHandlerList)DogadjajiKontrole.GetValue(b, null);
                if (dogadjaji[KljucKlika] != null) continue;
                Color narandzasta = Saobracaj.Theme.SavaTheme.BezFunkcije;
                b.BackColor = narandzasta;
                b.Style.BackColor = narandzasta;
                b.Style.FocusedBackColor = narandzasta;
                b.Style.PressedBackColor = narandzasta;
                b.Style.HoverBackColor = narandzasta;
                b.Cursor = Cursors.Default;
            }
        }

        // Pločica u fokusu kad meni otvara formu (klik na pločicu joj daje fokus). Važi samo za stari meni modula i podmenije;
        // dugme u radnoj formi nije stavka menija.
        private Okidac OkidacPlocice()
        {
            var dugme = Control.FromChildHandle(GetFocus()) as Syncfusion.WinForms.Controls.SfButton;
            Form meni = dugme?.FindForm();
            if (meni == null) return null;
            object izvor = null;
            foreach (KeyValuePair<string, Form> par in _menijiModula)
                if (par.Value == meni) izvor = "modul:" + par.Key;
            if (izvor == null && JePodmeni(meni))
                izvor = _jezicci.Find(j => j.Forma == meni);
            if (izvor == null) return null;
            // brojač na pločici („Potrebe za nabavkom (3)“) nije deo naziva
            string naziv = System.Text.RegularExpressions.Regex.Replace(JedanRed(dugme.Text), @"\s*\(\d+\)$", "");
            return new Okidac { Izvor = izvor, Naziv = naziv };
        }

        // Ista pločica istog menija se ne otvara dvaput: prikazuje se jezičak koji je ona već otvorila
        private Jezicak JezicakPlocice(Okidac okidac)
        {
            if (okidac == null) return null;
            return _jezicci.Find(j => j.Izvor != null && j.Izvor.Equals(okidac.Izvor) && j.Naziv == okidac.Naziv);
        }

        // Forma otvorena bez provere prava (ShowChild, OtvoriFormuBezPrava, OtvoriIzForme): iz pločice menija dobija naziv
        // pločice i ne otvara se dvaput; iz radne forme uvek dobija nov jezičak. Gotova forma (ShowChild) se oslobađa
        // ako je ista pločica već otvorena.
        private void OtvoriIzMenijaIliForme(KontekstPrava kontekst, Func<Form> napravi, Form gotova)
        {
            Okidac okidac = OkidacPlocice();
            Jezicak otvoren = JezicakPlocice(okidac);
            if (otvoren != null)
            {
                gotova?.Dispose();
                IdiNa(new Stranica { Jezicak = otvoren });
                return;
            }
            Form forma = gotova ?? napravi();
            string naziv = okidac?.Naziv ?? NaslovForme(forma);
            OtvoriJezicak(forma, naziv, OpisUModulu(kontekst, naziv), kontekst, null, okidac?.Izvor);
        }

        // Pločica sa proverom prava (OtvoriFormuSaPravom): kartica se traži pod poslednjom karticom stranice koja se vidi
        private void OtvoriSaPravom(string karticaNaziv, Func<Form> napravi)
        {
            Okidac okidac = OkidacPlocice();
            Jezicak otvoren = JezicakPlocice(okidac);
            if (otvoren != null)
            {
                IdiNa(new Stranica { Jezicak = otvoren });
                return;
            }

            KontekstPrava kontekst = TrenutniKontekst();
            if (kontekst.MainId == 0)
            {
                MessageBox.Show("Nije odabran modul (MainID).", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            int? roditelj = kontekst.Kartice.Count > 0 ? kontekst.Kartice[kontekst.Kartice.Count - 1] : (int?)null;
            int? karticaId = GetKarticaId(kontekst.MainId, karticaNaziv, roditelj);
            if (karticaId == null)
            {
                MessageBox.Show($"Kartica '{karticaNaziv}' nije pronađena u bazi za ovaj modul.",
                    "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (!ProveraPrava(kontekst.MainId, karticaId.Value))
            {
                MessageBox.Show("Nemate pravo pristupa ovoj funkciji!", "Pristup zabranjen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            kontekst.Kartice.Add(karticaId.Value);
            string naziv = okidac?.Naziv ?? JedanRed(karticaNaziv);
            OtvoriJezicak(napravi(), naziv, OpisUModulu(kontekst, naziv), kontekst, null, okidac?.Izvor);
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetFocus();

        // Ugrađena forma nema naslovnu traku, pa naziv nosi jezičak
        private static string NaslovForme(Form forma)
        {
            string naslov = (forma.Text ?? "").Trim();
            return naslov.Length > 0 ? naslov : forma.GetType().Name;
        }

        private static string JedanRed(string tekst)
        {
            return string.Join(" ", (tekst ?? "").Split(new char[0], StringSplitOptions.RemoveEmptyEntries));
        }

        // Kontekst stranice koja se vidi: forme otvorene iz nje nasleđuju modul i putanju kartice
        private KontekstPrava TrenutniKontekst()
        {
            if (_prikazana != null && _prikazana.Jezicak != null)
                return _prikazana.Jezicak.Kontekst.Kopija();
            if (_prikazana != null && _prikazana.Modul != null)
            {
                _mainMap.TryGetValue(_prikazana.Modul, out int mainId);
                return new KontekstPrava { Modul = _prikazana.Modul, MainId = mainId };
            }
            return new KontekstPrava();
        }

        // Kontekst jezička u kome je kontrola (dugme u formi); ako nije u jezičku, kontekst stranice koja se vidi
        private KontekstPrava KontekstKontrole(Control izvor)
        {
            for (Control c = izvor; c != null; c = c.Parent)
            {
                Jezicak j = _jezicci.Find(x => x.Forma == c);
                if (j != null) return j.Kontekst.Kopija();
            }
            return TrenutniKontekst();
        }

        private string OpisUModulu(KontekstPrava kontekst, string naziv)
        {
            return kontekst.Modul == null ? naziv : NazivModula(kontekst.Modul) + " › " + naziv;
        }

        // Nova stranica briše stranice „napred“, ali forme sa njih ostaju otvorene u jezičcima
        private void IdiNa(Stranica s)
        {
            if (_pozicija >= 0 && _pozicija < _istorija.Count && _istorija[_pozicija].Isto(s))
            {
                Prikazi(_istorija[_pozicija]);
                return;
            }
            if (_pozicija < _istorija.Count - 1)
                _istorija.RemoveRange(_pozicija + 1, _istorija.Count - _pozicija - 1);
            _istorija.Add(s);
            _pozicija = _istorija.Count - 1;
            Prikazi(s);
        }

        private void Nazad()
        {
            if (_pozicija <= 0) return;
            _pozicija--;
            Prikazi(_istorija[_pozicija]);
        }

        private void Napred()
        {
            if (_pozicija >= _istorija.Count - 1) return;
            _pozicija++;
            Prikazi(_istorija[_pozicija]);
        }

        // „Meni“: meni modula forme koja se vidi
        private void NaMeni()
        {
            string modul = ModulStranice(_prikazana);
            if (modul != null && _meniModula.ContainsKey(modul))
                IdiNa(new Stranica { Modul = modul });
        }

        private void PrikaziDashboard()
        {
            IdiNa(new Stranica());
        }

        private static string ModulStranice(Stranica s)
        {
            if (s == null) return null;
            return s.Jezicak != null ? s.Jezicak.Kontekst.Modul : s.Modul;
        }

        private void Prikazi(Stranica s)
        {
            OcistiPretragu();
            _prikazana = s;
            // jezičak, stari meni modula ili (bez modula) Dashboard
            Form forma = s.Jezicak?.Forma ?? (s.Modul != null ? MeniFormaModula(s.Modul) : null);
            _domacin.SuspendLayout();
            try
            {
                foreach (Form druga in _jezicci.Select(j => j.Forma).Concat(_menijiModula.Values).ToList())
                    if (druga != forma && !druga.IsDisposed && druga.Visible)
                        druga.Hide();
                _stranicaModula.Visible = false;

                if (forma != null)
                {
                    _glavniEkran.Visible = false;
                    forma.Show();              // prvi Show pokreće Load forme
                    if (forma.IsDisposed)      // forma se zatvorila u Load-u; već je prikazana druga stranica
                        return;
                    forma.BringToFront();
                }
                else
                {
                    _glavniEkran.Visible = true;
                    _glavniEkran.BringToFront();
                }
            }
            finally
            {
                _domacin.ResumeLayout(true);
            }
            OznaciModul(ModulStranice(s));
            OsveziTraku();
            if (forma != null) forma.Select();
        }

        private string NazivStranice(Stranica s)
        {
            if (s.Jezicak != null) return s.Jezicak.Naziv;
            return s.Modul == null ? "Dashboard" : NazivModula(s.Modul);
        }

        private void OsveziTraku()
        {
            if (_traka == null || _prikazana == null) return;
            string modul = ModulStranice(_prikazana);
            _traka.PostaviNavigaciju(
                _pozicija > 0 ? NazivStranice(_istorija[_pozicija - 1]) : null,
                _pozicija < _istorija.Count - 1 ? NazivStranice(_istorija[_pozicija + 1]) : null,
                _prikazana.Jezicak != null && modul != null && _meniModula.ContainsKey(modul));
            _traka.PostaviJezicke(_jezicci.Select(j => Tuple.Create(j.Forma, j.Naziv, j.Opis)), _prikazana.Jezicak?.Forma);
        }

        // Zatvorena forma nestaje iz istorije; ako se ona videla, prikazuje se stranica pre nje
        private void JezicakZatvoren(Form forma)
        {
            Jezicak zatvoren = _jezicci.Find(j => j.Forma == forma);
            if (zatvoren == null) return;
            _jezicci.Remove(zatvoren);

            var nova = new List<Stranica>();
            int novaPozicija = -1;
            for (int i = 0; i < _istorija.Count; i++)
            {
                Stranica s = _istorija[i];
                if (s.Jezicak != zatvoren && (nova.Count == 0 || !nova[nova.Count - 1].Isto(s)))
                    nova.Add(s);
                if (i == _pozicija) novaPozicija = nova.Count - 1;
            }
            if (nova.Count == 0) nova.Add(new Stranica());
            _istorija = nova;
            _pozicija = Math.Max(0, novaPozicija);
            if (IsDisposed || Disposing) return;
            if (_prikazana != null && _prikazana.Jezicak == zatvoren)
            {
                _prikazana = null;
                Prikazi(_istorija[_pozicija]);
            }
            else
                OsveziTraku();
        }

        // Zatvara sve ugrađene forme; svaka može da pita za nesačuvane izmene. Kad korisnik odustane, ta forma se prikazuje.
        private bool ZatvoriSveJezicke()
        {
            foreach (Jezicak j in _jezicci.ToList())
            {
                j.Forma.Close();
                if (_jezicci.Contains(j))
                {
                    IdiNa(new Stranica { Jezicak = j });
                    return false;
                }
            }
            return true;
        }

        // Odjava: zatvaraju se ugrađene forme i ostali prozori programa (svaki može da odustane), pa glavni prozor.
        // Prijava za Leget se tada ponovo pokazuje (frmLogovanjeSecond.NoviIzgled.cs).
        private void Odjava()
        {
            if (!ZatvoriSveJezicke()) return;
            foreach (Form f in Application.OpenForms.Cast<Form>().ToList())
            {
                if (f == this || f.IsDisposed || !f.TopLevel || JeProzorPrijave(f)) continue;
                f.Close();
                if (!f.IsDisposed && Application.OpenForms.Cast<Form>().Contains(f))
                {
                    f.Activate();   // korisnik je odustao od zatvaranja
                    return;
                }
            }
            Close();
        }

        private static bool JeProzorPrijave(Form f)
        {
            return f is Sifarnici.frmLogovanje || f is Sifarnici.frmLogovanjeSecond || f is Sifarnici.frmLogovanjeVSD;
        }

        // Glavni prozor se zatvara tek kad se zatvore sve ugrađene forme (one mogu da pitaju za nesačuvane izmene)
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!e.Cancel && e.CloseReason != CloseReason.ApplicationExitCall && _jezicci != null && !ZatvoriSveJezicke())
                e.Cancel = true;
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (_traka != null)
            {
                switch (keyData)
                {
                    case Keys.Alt | Keys.Left:
                        Nazad();
                        return true;
                    case Keys.Alt | Keys.Right:
                        Napred();
                        return true;
                    case Keys.Alt | Keys.Home:
                        NaMeni();
                        return true;
                    case Keys.Control | Keys.F4:
                        if (_prikazana?.Jezicak == null) break;
                        _prikazana.Jezicak.Forma.Close();
                        return true;
                    case Keys.Control | Keys.K:
                        _traka.Pretraga.Unos.Focus();
                        _traka.Pretraga.Unos.SelectAll();
                        return true;
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Bočni tasteri miša (nazad / napred) dok je glavni prozor aktivan
        private sealed class MisNavigacija : IMessageFilter
        {
            private readonly NewMain _glavni;

            public MisNavigacija(NewMain glavni)
            {
                _glavni = glavni;
            }

            public bool PreFilterMessage(ref Message m)
            {
                if (m.Msg != WM_XBUTTONUP || Form.ActiveForm != _glavni) return false;
                int dugme = (int)(((long)m.WParam >> 16) & 0xFFFF);
                if (dugme == 1) _glavni.Nazad();
                else if (dugme == 2) _glavni.Napred();
                else return false;
                return true;
            }
        }
    }
}
