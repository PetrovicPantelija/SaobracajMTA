using Saobracaj.MainLeget;
using Saobracaj.Sifarnici;
using Saobracaj.Theme;
using Saobracaj.Theme.Controls;
using Syncfusion.WinForms.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj
{
    // Nov izgled glavnog prozora Leget+ (PLAN-LEGET-PLUS-NOVI-DIZAJN.md, faze 2 i 3; stil Sava, docs/SAVA-DESIGN.md):
    // gornja traka sa navigacijom, jezičcima, pretragom i korisnikom; bočni meni (Dashboard, moduli, dole Odjava i Skupi
    // meni); radna površina bez donje trake. Designer se ne menja: postojeće kontrole se premeštaju i boje.
    // Klik na modul otvara stari meni modula sa pločicama (odluka od 25.12.2026: „vratiti dugmad“); pločica podmenija
    // otvara sledeći meni u jezičku, kao ranije. Pretraga (Ctrl K) traži iz kataloga (NewMain.Katalog.cs).
    public partial class NewMain
    {
        private Panel _domacin;              // splitContainer3.Panel1: meni modula, Dashboard, rezultati pretrage, ugrađene forme
        private GornjaTraka _traka;
        private StranicaModula _stranicaModula;   // rezultati pretrage
        private GlavniEkran _glavniEkran;
        private SfButton _dugmeDashboard;
        private Dictionary<SfButton, string> _dugmadModula;
        private Dictionary<string, Func<Form>> _meniModula;   // ključ modula -> stari meni sa pločicama
        private Dictionary<string, Form> _menijiModula;       // napravljeni meniji (jedan po modulu, ostaju otvoreni)
        private HashSet<string> _vidljiviModuli;
        private MisNavigacija _mis;
        private bool _tihaPretraga;

        private void PrimeniNoviIzgled()
        {
            _katalog = NapraviKatalog();
            NapraviMenijeModula();
            _jezicci = new List<Jezicak>();
            _istorija = new List<Stranica>();
            _pozicija = -1;
            _vidljiviModuli = new HashSet<string>();

            SuspendLayout();
            NapraviGornjuTraku();
            UrediBocniMeni();
            NapraviRadnuPovrsinu();
            ResumeLayout(true);

            _mis = new MisNavigacija(this);
            Application.AddMessageFilter(_mis);
            Disposed += (s, e) => Application.RemoveMessageFilter(_mis);

            // Posle MainLeget_Load: PravaMain sakriva module bez prava (i Dashboard, jer ga nema u MainNovi), a VSD se
            // vidi samo za firmu VSD. Pretraga traži samo po modulima na koje korisnik ima pravo (VSD i samo za firmu VSD).
            Load += (s, e) =>
            {
                _dugmeDashboard.Visible = true;
                foreach (string kljuc in _dugmadModula.Values)
                    if (_mainMap.ContainsKey(kljuc) && (kljuc != "vsd" || frmLogovanje.company == "VSD"))
                        _vidljiviModuli.Add(kljuc);
                RasporediMeni();
            };
            PrikaziDashboard();
        }

        private void NapraviGornjuTraku()
        {
            splitContainer1.FixedPanel = FixedPanel.Panel1;
            splitContainer1.IsSplitterFixed = true;
            splitContainer1.SplitterWidth = 1;
            splitContainer1.SplitterDistance = GornjaTraka.Visina;
            splitContainer1.Panel1.BackColor = SavaTheme.Primary;
            lblNaslov.Visible = false;            // naziv forme nosi jezičak
            btnToggleLeftPanel.Visible = false;   // meni se skuplja dugmetom „Skupi meni“ na dnu menija

            _traka = new GornjaTraka(_meniKorisnik.PunoIme, _meniKorisnik.Inicijali) { Dock = DockStyle.Fill };
            splitContainer1.Panel1.Controls.Add(_traka);
            _traka.BringToFront();

            pictureBox1.SizeMode = PictureBoxSizeMode.Zoom;
            pictureBox1.Size = new Size(110, 36);
            _traka.PostaviLogo(pictureBox1);

            // dugme „!!!“ (prava pristupa, samo korisnik test) se ne prikazuje: prava su u Administracija → Prava i u pretrazi
            button1.Visible = false;
            btnMinimize.Text = "–";
            btnClose.Text = "✕";
            foreach (Button b in new[] { btnMinimize, btnMaximize, btnClose })
                DugmeProzora(b, b == btnClose);
            _traka.DodajDesno(btnMinimize, btnMaximize, btnClose);

            _traka.Nazad.Click += (s, e) => Nazad();
            _traka.Napred.Click += (s, e) => Napred();
            _traka.Meni.Click += (s, e) => NaMeni();
            _traka.JezicakIzabran += (s, forma) =>
            {
                Jezicak j = _jezicci.Find(x => x.Forma == forma);
                if (j != null) IdiNa(new Stranica { Jezicak = j });
            };
            _traka.JezicakZatvori += (s, forma) => forma.Close();
            _traka.Dvoklik += (s, e) => btnMaximize_Click(btnMaximize, EventArgs.Empty);

            TextBox unos = _traka.Pretraga.Unos;
            unos.TextChanged += (s, e) => PretragaPromenjena();
            unos.KeyDown += PretragaTaster;
        }

        private static void DugmeProzora(Button b, bool zatvori)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = zatvori ? SavaTheme.Danger : SavaTheme.PrimaryHover;
            b.FlatAppearance.MouseDownBackColor = zatvori ? SavaTheme.Danger : SavaTheme.PrimaryHover;
            b.BackColor = SavaTheme.Primary;
            b.ForeColor = SavaTheme.White;
            b.UseVisualStyleBackColor = false;
            b.Font = SavaTheme.ButtonFont;
            b.Size = new Size(44, 36);
            b.Cursor = Cursors.Hand;
            b.TabStop = false;
        }

        // Bočni meni (Noćna Sava): Dashboard na vrhu, pa moduli; aktivan u Leget plavoj, modul bez formi u boji „u pripremi“
        private void UrediBocniMeni()
        {
            // meni ima stalnu širinu; bez ovoga se širina deli sa prozorom (na 1366 px meni je ~214 px i nazivi se seku)
            splitContainer2.FixedPanel = FixedPanel.Panel1;
            splitContainer2.SplitterDistance = 256;
            splitContainer2.Panel1.BackColor = SavaTheme.Night;
            flowLayoutPanel1.BackColor = SavaTheme.Night;

            _dugmeDashboard = new SfButton
            {
                Text = "Dashboard",
                AccessibleName = "Dashboard",
                Size = btnLogistikaUvoza.Size,
                Margin = Padding.Empty,
                UseVisualStyleBackColor = false
            };
            _dugmeDashboard.Style.Image = IkonaDashboard();
            _dugmeDashboard.Click += (s, e) => PrikaziDashboard();
            flowLayoutPanel1.Controls.Add(_dugmeDashboard);
            flowLayoutPanel1.Controls.SetChildIndex(_dugmeDashboard, 0);

            // Stari klikovi modula (otvarali su meni sa pločicama, NewMain.cs) se otkače; stari meniji ostaju u projektu
            // dok novi meni ne prođe probu
            var stari = new Dictionary<SfButton, EventHandler>
            {
                { btnLogistikaUvoza, btnLogistikaUvoza_Click },
                { btnLogistikaIzvoza, btnLogistikaIzvoza_Click },
                { btnLogistikaDirektnih, btnLogistikaDirektnih_Click },
                { btnDrumski, btnDrumski_Click },
                { btnZeleznicki, btnZeleznicki_Click },
                { btnSkladista, btnSkladista_Click },
                { btnIntermodalni, btnIntermodalni_Click },
                { btnPrijemIOtpremaVozova, btnPrijemIOtpremaVozova_Click },
                { btnPrijemIOtpremaKamiona, btnPrijemIOtpremaKamiona_Click },
                { btnDepocnt, btnDepocnt_Click },
                { btnPretovari, btnPretovari_Click },
                { btnPTI, btnPTI_Click },
                { btnOdrzavanje, btnOdrzavanje_Click },
                { btnKapija, btnKapija_Click },
                { btnFinansije, btnFinansije_Click },
                { btnHR, btnHR_Click },
                { btnPodesavanja, btnPodesavanja_Click },
                { btnAdministracija, btnAdministracija_Click },
                { btnVSD, sfButton1_Click }
            };
            _dugmadModula = new Dictionary<SfButton, string>();
            foreach (KeyValuePair<SfButton, EventHandler> par in stari)
            {
                SfButton dugme = par.Key;
                dugme.Click -= par.Value;
                dugme.Click += (s, e) => KlikNaModul(dugme);
                _dugmadModula[dugme] = dugme.Text.Trim().ToLower();
            }
            foreach (SfButton b in flowLayoutPanel1.Controls.OfType<SfButton>())
                StilModula(b, false);
        }

        // Prvi meni modula, isti kao pre redizajna (ranije u starim klikovima modula u NewMain.cs).
        // Logistika uvoza, Logistika direktnih klijenata, PTI i Finansije nemaju meni: „u pripremi“.
        private void NapraviMenijeModula()
        {
            _menijiModula = new Dictionary<string, Form>();
            _meniModula = new Dictionary<string, Func<Form>>
            {
                { KljucModula(btnLogistikaIzvoza), () => new global::Saobracaj.MainLeget.LegNew.LogistikaIzvoza1() },
                { KljucModula(btnDrumski), () => new global::Saobracaj.MainLeget.LegNew.Drumski1() },
                { KljucModula(btnZeleznicki), () => new global::Saobracaj.MainLeget.Zeleznicki.Zeleznicki1() },
                { KljucModula(btnSkladista), () => new global::Saobracaj.Skladista_main.SkladistaMain() },
                { KljucModula(btnIntermodalni), () => new global::Saobracaj.MainLeget.Intermodalni.Intermodalni1() },
                { KljucModula(btnPrijemIOtpremaVozova), () => new global::Saobracaj.MainLeget.Prijemiotpremavozova.PrijemIOtpremaVozova1() },
                { KljucModula(btnPrijemIOtpremaKamiona), () => new global::Saobracaj.MainLeget.PrijemIOtpremaKamiona.frmPrijemIOtpremaKamiona1() },
                { KljucModula(btnDepocnt), () => new global::Saobracaj.MainLeget.Depocnt.DepoMain() },
                { KljucModula(btnPretovari), () => new global::Saobracaj.MainLeget.Pretovari.PretovariMain() },
                { KljucModula(btnOdrzavanje), () => new global::Saobracaj.Servis.frmSERMeni() },
                { KljucModula(btnKapija), () => new global::Saobracaj.MainLeget.Kapija.frmKapija1() },
                { KljucModula(btnHR), () => new global::Saobracaj.HR.frmHRMeni() },
                { KljucModula(btnPodesavanja), () => new global::Saobracaj.MainLeget.LegNew.Podesavanjesistema.Podesavanje1() },
                { KljucModula(btnAdministracija), () => new global::Saobracaj.Administracija.Administracija1() },
                { KljucModula(btnVSD), () => new global::Saobracaj.VSD.VSDMain() }
            };
        }

        private static string KljucModula(SfButton dugme)
        {
            return dugme.Text.Trim().ToLower();
        }

        private void KlikNaModul(SfButton dugme)
        {
            string kljuc = _dugmadModula[dugme];
            if (!_meniModula.ContainsKey(kljuc))
            {
                MessageBox.Show("Modul je u pripremi.", dugme.Text.Trim(), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            // VSD se za firmu VSD vidi i bez prava (ostale module bez prava PravaMain sakriva), pa se pravo proverava ovde,
            // kao u starom sfButton1_Click; pločice VSD menija otvaraju forme bez provere prava
            if (kljuc == "vsd" && !_mainMap.ContainsKey(kljuc))
            {
                MessageBox.Show("Nemate pravo pristupa ovom modulu!", "Pristup zabranjen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            IdiNa(new Stranica { Modul = kljuc });
        }

        private SfButton SfButtonModula(string kljuc, out string tekst)
        {
            foreach (KeyValuePair<SfButton, string> par in _dugmadModula)
                if (par.Value == kljuc)
                {
                    tekst = par.Key.Text.Trim();
                    return par.Key;
                }
            tekst = null;
            return null;
        }

        private void StilModula(SfButton b, bool aktivan)
        {
            bool uPripremi = _dugmadModula.TryGetValue(b, out string kljuc) && !_meniModula.ContainsKey(kljuc);
            Color pozadina = aktivan ? SavaTheme.Primary : SavaTheme.Night;
            Color tekst = aktivan ? SavaTheme.White : uPripremi ? SavaTheme.UPripremi : SavaTheme.MenuText;

            b.Height = 40;
            b.Font = aktivan ? SavaTheme.ButtonFontSemibold : SavaTheme.ButtonFont;
            b.BackColor = pozadina;
            b.ForeColor = tekst;
            b.Style.BackColor = pozadina;
            b.Style.ForeColor = tekst;
            b.Style.FocusedBackColor = pozadina;
            b.Style.FocusedForeColor = tekst;
            b.Style.HoverBackColor = aktivan ? SavaTheme.Primary : SavaTheme.MenuHover;
            b.Style.HoverForeColor = SavaTheme.White;
            b.Style.PressedBackColor = SavaTheme.Primary;
            b.Style.PressedForeColor = SavaTheme.White;
            b.Style.ImageForeColor = tekst;
            b.Style.FocusedImage = null;
            b.TextAlign = ContentAlignment.MiddleLeft;
            b.ImageAlign = ContentAlignment.MiddleLeft;
            b.TextImageRelation = TextImageRelation.ImageBeforeText;
            b.ImageSize = new Size(20, 20);
            b.ImageMargin = new Padding(20, 3, 3, 3);
            b.TextMargin = new Padding(10, 3, 3, 3);
            b.FocusRectangleVisible = false;
            b.Cursor = Cursors.Hand;
        }

        // Aktivni modul u bočnom meniju (null = Dashboard); uska traka skupljenog menija prati iste boje
        private void OznaciModul(string kljuc)
        {
            bool dashboard = kljuc == null && (_prikazana == null || _prikazana.Jezicak == null);
            foreach (SfButton b in flowLayoutPanel1.Controls.OfType<SfButton>())
            {
                bool aktivan = b == _dugmeDashboard ? dashboard
                    : kljuc != null && _dugmadModula.TryGetValue(b, out string k) && k == kljuc;
                StilModula(b, aktivan);
            }
            if (_meniIkone != null)
                foreach (Control c in _meniIkone.Controls)
                    if (c.Tag is Control modul) c.BackColor = modul.BackColor;
        }

        // Ikonica Dashboard-a za bočni meni (20 × 20, bela; boju joj daje Style.ImageForeColor)
        private static Image IkonaDashboard()
        {
            var slika = new Bitmap(20, 20);
            using (Graphics g = Graphics.FromImage(slika))
            using (var b = new SolidBrush(Color.White))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.FillRectangle(b, 1, 1, 8, 10);
                g.FillRectangle(b, 11, 1, 8, 6);
                g.FillRectangle(b, 1, 13, 8, 6);
                g.FillRectangle(b, 11, 9, 8, 10);
            }
            return slika;
        }

        // Radna površina: donja traka (Povratak, Početni meni, Dashboard, Logout) se ukida, jer je sve to u gornjoj traci i
        // bočnom meniju; ostaju meniji modula, Dashboard, rezultati pretrage i ugrađene forme
        private void NapraviRadnuPovrsinu()
        {
            splitContainer3.Panel2Collapsed = true;
            splitContainer2.Panel2.BackColor = SavaTheme.Surface;
            _domacin = splitContainer3.Panel1;
            _domacin.BackColor = SavaTheme.Surface;

            _stranicaModula = new StranicaModula { Dock = DockStyle.Fill, Visible = false };
            _domacin.Controls.Add(_stranicaModula);

            _glavniEkran = new GlavniEkran { TopLevel = false, FormBorderStyle = FormBorderStyle.None, Dock = DockStyle.Fill };
            _domacin.Controls.Add(_glavniEkran);
            _glavniEkran.Show();
        }

        // ===== Pretraga (Ctrl K): rezultati se prikazuju preko stranice koja se vidi, istorija se ne menja =====

        private void PretragaPromenjena()
        {
            if (_tihaPretraga) return;
            string upit = _traka.Pretraga.Unos.Text.Trim();
            if (upit.Length == 0)
            {
                // tekst obrisan kucanjem (Backspace): stranica se vraća, a fokus ostaje u pretrazi; Esc vraća i fokus
                if (_prikazana != null) Prikazi(_prikazana, false);
                return;
            }
            _stranicaModula.Visible = true;
            _stranicaModula.BringToFront();
            PrikaziPretragu(upit);
        }

        private void PretragaTaster(object sender, KeyEventArgs e)
        {
            TextBox unos = _traka.Pretraga.Unos;
            if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                OcistiPretragu();
                if (_prikazana != null) Prikazi(_prikazana);   // stranica pre pretrage, fokus nazad u formu
            }
            else if (e.KeyCode == Keys.Enter && unos.Text.Trim().Length > 0)
            {
                e.SuppressKeyPress = true;
                _stranicaModula.PokreniPrvu();
            }
            else if (e.KeyCode == Keys.Down && unos.Text.Trim().Length > 0)
            {
                e.SuppressKeyPress = true;
                _stranicaModula.FokusPrveStavke();
            }
        }

        private void OcistiPretragu()
        {
            if (_traka == null || _traka.Pretraga.Unos.TextLength == 0) return;
            _tihaPretraga = true;
            try { _traka.Pretraga.Unos.Clear(); }
            finally { _tihaPretraga = false; }
        }
    }
}
