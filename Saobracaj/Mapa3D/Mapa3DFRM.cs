using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Saobracaj.Mapa3D
{
    public enum RezimMape { Pregled, IzborPolja }

    // 3D mapa polja (specifikacija „Skladište – 3D mapa polja“, faze 0–2): scena three.js u WebView2 levo,
    // panel izabranog elementa desno. Mapa samo čita stanje (M3D-07); u bazu piše samo početni uvoz i uparivanje.
    // Bez WebView2 Runtime-a otvara se postojeća 2D mapa (TerminalMapFRM).
    public partial class Mapa3DFRM : Form
    {
        readonly WebView2 _web = new WebView2 { Dock = DockStyle.Fill };
        readonly RezimMape _rezim;
        int _planId;
        readonly Stack<int> _prethodniPlanovi = new Stack<int>();
        DataSet _ds;
        int _pozadinaPlanId = -1;
        bool _spremno, _ucitavanjePlanova;

        public int? IzabranoSkladisteID { get; private set; }

        // polje (Skladista.ID) koje se ističe posle prvog učitavanja scene (otvaranje sa šifarnika Polja)
        public int? FokusSkladistaID { get; set; }

        // traka
        readonly Panel _traka = new Panel { Dock = DockStyle.Top };
        readonly TextBox _txtTrazi = new TextBox { Width = 280 };
        readonly Button _btnTrazi = new Button { Text = "Traži" };
        readonly Button _btnNazad = new Button { Text = "Nazad", Visible = false };
        readonly Button _btnUvoz = new Button { Text = "Početni uvoz" };
        readonly Button _btnOsvezi = new Button { Text = "Osveži", Tag = "primary" };
        readonly Label _lblStanje = new Label { AutoSize = true };

        public Mapa3DFRM() : this(0, RezimMape.Pregled) { }

        public Mapa3DFRM(int planId, RezimMape rezim = RezimMape.Pregled)
        {
            _planId = planId;
            _rezim = rezim;
            Text = rezim == RezimMape.IzborPolja ? "Izbor polja na mapi: kliknite polje" : "Mapa polja 3D";
            Name = "Mapa3DFRM";
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(1400, 860);
            MinimumSize = new Size(1000, 640);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;

            var pnlMapa = new Panel { Dock = DockStyle.Fill };
            pnlMapa.Controls.Add(_web);
            NapraviPanel();
            Controls.Add(pnlMapa);
            Controls.Add(_pnlDesno);
            Controls.Add(_traka);

            _btnUvoz.Visible = rezim == RezimMape.Pregled;
            _traka.Controls.AddRange(new Control[] { _txtTrazi, _btnTrazi, _btnNazad, _lblStanje, _btnUvoz, _btnOsvezi });

            _btnTrazi.Click += (s, e) => Trazi();
            _txtTrazi.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Trazi(); } };
            _btnOsvezi.Click += (s, e) => UcitajScenu();
            _btnNazad.Click += (s, e) => { if (_prethodniPlanovi.Count > 0) OtvoriPlan(_prethodniPlanovi.Pop(), false); };
            _btnUvoz.Click += (s, e) => PocetniUvoz();
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape && _rezim == RezimMape.Pregled) PrikaziVanMape(); };
            Load += Mapa3DFRM_Load;

            ThemeHelper.Apply(this);
            PrimeniSava();
        }

        // Sava: traka 52 px u jednom redu (pretraga levo, Osveži i Početni uvoz desno), panel desno je bela kartica
        void PrimeniSava()
        {
            ThemeHelper.Toolbar(_traka);
            foreach (var b in new[] { _btnNazad, _btnTrazi, _btnUvoz, _btnOsvezi })
            {
                ThemeHelper.SirinaPoTekstu(b);
                b.Height = SavaTheme.ButtonHeight;
            }
            _lblStanje.ForeColor = SavaTheme.Label;
            _traka.Resize += (s, e) => RasporediTraku();
            _btnNazad.VisibleChanged += (s, e) => RasporediTraku();
            _txtTrazi.HandleCreated += (s, e) => SendMessage(_txtTrazi.Handle, 0x1501, (IntPtr)1, "Kontejner, paleta, MB ili polje");
            RasporediTraku();
            PrimeniSavaPanel();
        }

        // levo: Nazad (samo u planu hale), pretraga, stanje; desno: Početni uvoz, Osveži
        void RasporediTraku()
        {
            int sredina = SavaTheme.ToolbarHeight / 2;
            int x = 20;
            foreach (Control c in new Control[] { _btnNazad, _txtTrazi, _btnTrazi })
            {
                if (!SavaForme.Postavljena(c)) continue;
                c.Location = new Point(x, sredina - c.Height / 2);
                x += c.Width + 8;
            }
            _lblStanje.Location = new Point(x + 8, sredina - _lblStanje.Height / 2);
            int desno = _traka.ClientSize.Width - 20;
            foreach (var b in new[] { _btnOsvezi, _btnUvoz })
            {
                if (!SavaForme.Postavljena(b)) continue;
                b.Location = new Point(desno - b.Width, sredina - b.Height / 2);
                desno -= b.Width + 8;
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        // DataGridView za panel i dijaloge: samo čitanje, ceo red, stil Sava
        public static DataGridView NovaTabela()
        {
            var g = new DataGridView
            {
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
            ThemeHelper.StyleGrid(g);
            g.DataBindingComplete += (s, e) =>
            {
                foreach (DataGridViewColumn c in g.Columns)
                    if (c.ValueType == typeof(int) || c.ValueType == typeof(decimal) || c.ValueType == typeof(long))
                        c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            };
            return g;
        }

        // ------------------------------------------------------------------ WebView2
        async void Mapa3DFRM_Load(object sender, EventArgs e)
        {
            try
            {
                if (!Mapa3DPodaci.Postoji())
                {
                    MessageBox.Show(this, "U bazi nema tabela 3D mape. Pokrenite skriptu Mapa3D_2026_12.sql pa otvorite mapu ponovo.",
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    BeginInvoke((Action)Close);
                    return;
                }
                UcitajPlanove();

                string podaci = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Saobracaj", "WebView2");
                var env = await CoreWebView2Environment.CreateAsync(null, podaci);
                await _web.EnsureCoreWebView2Async(env);
                var w = _web.CoreWebView2;
                w.Settings.AreDefaultContextMenusEnabled = Debugger.IsAttached;
                w.Settings.AreDevToolsEnabled = Debugger.IsAttached;
                w.Settings.IsStatusBarEnabled = false;
                w.Settings.IsZoomControlEnabled = false;
                w.Settings.AreBrowserAcceleratorKeysEnabled = Debugger.IsAttached;
                w.SetVirtualHostNameToFolderMapping("mapa3d.local", Path.Combine(Application.StartupPath, "Mapa3D", "web"),
                    CoreWebView2HostResourceAccessKind.DenyCors);
                w.WebMessageReceived += Poruka;
                w.Navigate("https://mapa3d.local/index.html");
            }
            catch (WebView2RuntimeNotFoundException)
            {
                MessageBox.Show(this, "3D prikaz traži Microsoft WebView2 Runtime, koji nije instaliran na ovom računaru. Otvara se 2D mapa.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                if (!Application.OpenForms.OfType<TerminalMap.TerminalMapFRM>().Any())
                    new TerminalMap.TerminalMapFRM().Show();
                BeginInvoke((Action)Close);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Mapa nije učitana:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        void Posalji(object o)
        {
            if (_web.CoreWebView2 == null || !_spremno) return;
            _web.CoreWebView2.PostWebMessageAsJson(JsonConvert.SerializeObject(o));
        }

        void Poruka(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            JObject m;
            try { m = JObject.Parse(e.WebMessageAsJson); }
            catch { return; }
            switch ((string)m["tip"])
            {
                case "spremno":
                    _spremno = true;
                    _pozadinaPlanId = -1;
                    UcitajScenu();
                    break;
                case "klikElement":
                    var j = m["jedinica"] as JObject;
                    PrikaziElement((int)m["id"], j == null ? null : (string)j["vrsta"], j == null ? null : (string)j["kljuc"]);
                    break;
                case "prazanKlik":
                    PrikaziVanMape();
                    break;
                case "otvoriDetalj":
                    OtvoriPlan((int)m["planId"], true);
                    break;
                case "poljeIzabrano":
                    if (_rezim != RezimMape.IzborPolja) break;
                    int izabrano = (int)m["skladistaId"];
                    BeginInvoke((Action)(() => PotvrdiIzbor(izabrano)));
                    break;
                case "izborObjekta":
                    // hala sa više polja bez plana unutrašnjosti: lista polja objekta (Mapa3DFRM.Izbor.cs)
                    if (_rezim != RezimMape.IzborPolja) break;
                    int objekat = (int)m["objekatId"];
                    BeginInvoke((Action)(() => IzaberiPoljeObjekta(objekat)));
                    break;
                case "greska":
                    _lblStanje.Text = "Greška u prikazu: " + (string)m["poruka"];
                    Debug.WriteLine("Mapa3D: " + (string)m["poruka"]);
                    break;
            }
        }

        // ------------------------------------------------------------------ planovi i scena
        void UcitajPlanove()
        {
            _ucitavanjePlanova = true;
            try
            {
                DataTable planovi = Mapa3DPodaci.Planovi();
                _cbPlan.DisplayMember = "Naziv";
                _cbPlan.ValueMember = "ID";
                _cbPlan.DataSource = planovi;
                if (_planId == 0 && planovi.Rows.Count > 0)
                    _planId = Convert.ToInt32(planovi.Rows[0]["ID"]);
                if (_planId > 0) _cbPlan.SelectedValue = _planId;
            }
            finally { _ucitavanjePlanova = false; }
        }

        void OtvoriPlan(int planId, bool zapamtiTrenutni)
        {
            if (planId == _planId) return;
            if (zapamtiTrenutni && _planId > 0) _prethodniPlanovi.Push(_planId);
            _planId = planId;
            _ucitavanjePlanova = true;
            try { _cbPlan.SelectedValue = planId; }
            finally { _ucitavanjePlanova = false; }
            UcitajScenu();
        }

        void UcitajScenu()
        {
            if (!_spremno) return;
            Cursor = Cursors.WaitCursor;
            try
            {
                _ds = _planId > 0 ? Mapa3DPodaci.Scena(_planId) : null;
                DataTable plan = _ds?.Tables[0], el = _ds?.Tables[1];
                Posalji(new
                {
                    tip = "scena",
                    rezim = _rezim.ToString(),
                    plan = plan ?? new DataTable(),
                    elementi = el ?? new DataTable(),
                    kontejneri = _ds?.Tables[2] ?? new DataTable(),
                    palete = _ds?.Tables[3] ?? new DataTable(),
                    roba = _ds != null && _ds.Tables.Count > 5 ? _ds.Tables[5] : new DataTable(),
                    // faza 5: raspored pozicija polja; faza 4: polja koja se smeju izabrati (null = sva aktivna)
                    pozicije = _ds != null && _ds.Tables.Count > 6 ? _ds.Tables[6] : new DataTable(),
                    dozvoljena = DozvoljenaPolja?.ToArray()
                });
                PosaljiOpcije();

                bool imaPozadinu = plan != null && plan.Rows.Count > 0 && Convert.ToBoolean(plan.Rows[0]["imaPozadinu"]);
                if (_pozadinaPlanId != _planId)
                {
                    _pozadinaPlanId = _planId;
                    byte[] slika = imaPozadinu ? Mapa3DPodaci.Pozadina(_planId) : null;
                    // plan terminala bez slike u bazi dobija sliku ugrađenu u program
                    if (slika == null && plan != null && plan.Rows.Count > 0 && Convert.ToString(plan.Rows[0]["oznaka"]) == Mapa3DUvoz.OznakaPlana)
                        slika = SlikaTerminala.Ugradjena();
                    Posalji(new { tip = "pozadina", slika = slika == null ? null : DataUrl(slika) });
                }

                _btnNazad.Visible = _prethodniPlanovi.Count > 0;
                int brEl = el?.Rows.Count ?? 0;
                int brK = _ds?.Tables[2].Rows.Count ?? 0;
                decimal koleta = Roba() == null ? 0 : Roba().AsEnumerable().Sum(r => r.IsNull("koleta") ? 0 : Convert.ToDecimal(r["koleta"]));
                int bezVeze = el == null ? 0 : el.AsEnumerable().Count(r => r.IsNull("skladistaId") && r.IsNull("objekatId")
                                                && (string)r["tip"] != "DEKOR" && (string)r["oblik"] != "ZONA" && (string)r["oblik"] != "LINIJA");
                _lblStanje.Text = _planId == 0 ? "Nema plana: Početni uvoz"
                    : string.Format("Elemenata {0} · kontejnera {1} · roba {2:N0} kol.{3}", brEl, brK, koleta,
                                    bezVeze > 0 ? " · nepovezano " + bezVeze : "");

                DataRow fokus = FokusSkladistaID.HasValue && el != null
                    ? el.Select("skladistaId = " + FokusSkladistaID.Value).FirstOrDefault() : null;
                FokusSkladistaID = null;
                if (FokusPaleta != null)
                    PrikaziFokusPaleta();
                else if (fokus != null)
                {
                    int id = Convert.ToInt32(fokus["id"]);
                    Posalji(new { tip = "fokus", elementId = id });
                    PrikaziElement(id, null, null);
                }
                else if (_izabranElement > 0 && el != null && el.Select("id = " + _izabranElement).Length > 0)
                    PrikaziElement(_izabranElement, null, null);
                else
                    PrikaziVanMape();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, "Greška pri čitanju mape:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { Cursor = Cursors.Default; }
        }

        void PosaljiOpcije()
        {
            Posalji(new
            {
                tip = "opcije",
                opcije = new
                {
                    samoCarinsko = _chkCarinsko.Checked,
                    prikazRobe = _chkRoba.Checked,
                    prikazKontejnera = _chkKontejneri.Checked,
                    bojaElementa = Vrednost(_cbBojaPolja),
                    bojaKontejnera = Vrednost(_cbBojaKontejnera),
                    bojaPaleta = Vrednost(_cbBojaPaleta)
                }
            });
        }

        static string DataUrl(byte[] slika)
        {
            bool jpg = slika.Length > 2 && slika[0] == 0xFF && slika[1] == 0xD8;
            return "data:image/" + (jpg ? "jpeg" : "png") + ";base64," + Convert.ToBase64String(slika);
        }

        void PocetniUvoz()
        {
            try
            {
                int planId = Mapa3DUvoz.Pokreni(this);
                if (planId == 0) return;
                _planId = planId;
                _pozadinaPlanId = -1;
                _prethodniPlanovi.Clear();
                UcitajPlanove();
                UcitajScenu();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Početni uvoz nije uspeo; ništa nije upisano.\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ------------------------------------------------------------------ pretraga
        // Kontejner, broj palete, magacinski broj ili oznaka polja na ovom planu → kamera ide na element, jedinice su istaknute
        void Trazi()
        {
            string q = Normalizuj(_txtTrazi.Text);
            if (q.Length == 0 || _ds == null) return;

            var kontejneri = _ds.Tables[2].AsEnumerable().Where(r => Normalizuj(r["kontejner"]).Contains(q)).ToList();
            var palete = _ds.Tables[3].AsEnumerable().Where(r => Normalizuj(r["brojPalete"]) == q
                || Normalizuj(r["mb"]) == q || Normalizuj(r["mbId"]) == q || Normalizuj(r["kontejner"]).Contains(q)).ToList();
            // roba iz stanja lagera: magacinski broj ili deo naziva robe
            var roba = Roba() == null ? new List<DataRow>() : Roba().AsEnumerable().Where(r => Normalizuj(r["mb"]) == q
                || Normalizuj(r["mbId"]) == q || (q.Length >= 3 && Normalizuj(r["naziv"]).Contains(q))).ToList();
            int elementId = 0;
            if (kontejneri.Count > 0) elementId = Convert.ToInt32(kontejneri[0]["elementId"]);
            else if (palete.Count > 0) elementId = Convert.ToInt32(palete[0]["elementId"]);
            else if (roba.Count > 0) elementId = Convert.ToInt32(roba[0]["elementId"]);
            else
            {
                var el = _ds.Tables[1].AsEnumerable().FirstOrDefault(r => Normalizuj(r["oznaka"]) == q || Normalizuj(r["polje"]) == q)
                      ?? _ds.Tables[1].AsEnumerable().FirstOrDefault(r => Normalizuj(r["oznaka"]).Contains(q) || Normalizuj(r["poljeNaziv"]).Contains(q));
                if (el != null) elementId = Convert.ToInt32(el["id"]);
            }

            if (elementId == 0)
            {
                _lblStanje.Text = "Nije nađeno na ovom planu: " + _txtTrazi.Text.Trim();
                Posalji(new { tip = "fokus" });
                return;
            }
            Posalji(new
            {
                tip = "fokus",
                elementId,
                kontejneri = kontejneri.Select(r => Convert.ToString(r["kontejner"])).ToArray(),
                palete = palete.Select(r => Convert.ToString(r["paletaId"])).ToArray()
            });
            int elemenata = kontejneri.Concat(palete).Concat(roba).Select(r => r["elementId"]).Distinct().Count();
            _lblStanje.Text = kontejneri.Count + palete.Count + roba.Count > 0
                ? string.Format("Nađeno: kontejnera {0}, paleta {1}, stavki robe {2} na {3} {4}", kontejneri.Count, palete.Count, roba.Count,
                                elemenata, elemenata == 1 ? "elementu" : "elemenata")
                : "Nađen element";
            string vrsta = null, kljuc = null;
            if (kontejneri.Count > 0) { vrsta = "K"; kljuc = Convert.ToString(kontejneri[0]["kontejner"]); }
            else if (roba.Count > 0 && Convert.ToInt32(roba[0]["elementId"]) == elementId) { vrsta = "R"; kljuc = KljucRobe(roba[0]); }
            PrikaziElement(elementId, vrsta, kljuc);
        }

        DataTable Roba()
        {
            return _ds != null && _ds.Tables.Count > 5 ? _ds.Tables[5] : null;
        }

        static string KljucRobe(DataRow r)
        {
            return Convert.ToString(r["stavkaId"]) + "/" + Convert.ToString(r["skladistaId"]);
        }

        static string Normalizuj(object o)
        {
            return o == null || o == DBNull.Value ? "" : Convert.ToString(o).Replace(" ", "").Trim().ToUpperInvariant();
        }
    }
}
