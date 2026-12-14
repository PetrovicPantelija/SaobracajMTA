using Saobracaj.Mapa3D;
using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.TerminalMap
{
    // Uređivač 3D mape polja (faza 3 specifikacije „Skladište – 3D mapa polja“, poglavlje 8).
    // Kad postoje tabele i procedure iz Mapa3D_Faze3do5_2026_12.sql, 2D mapa čita i snima Mapa3DElement po ID-u
    // umesto Skladista.X…H (stare kolone ostaju, ne koriste se). Bez skripte mapa radi kao ranije.
    //   Edit: ON → klik bira element, prevlačenje pomera, ugao dole desno menja veličinu, strelice pomeraju,
    //   crtanje na praznom mestu pravi nov element (izbor polja ili objekta, tip, mreža), Alt+klik crta kolosek,
    //   dupli klik ili desni klik → Svojstva, Delete briše element (polje u šifarniku ostaje, M3D-03).
    //   „Sačuvaj polja“ snima pomeranja. Meni Element: Niz polja, Pozicije polja, Plan hale, Prenesi linije u bazu.
    public partial class TerminalMapFRM
    {
        bool _m3d;
        int _m3dPlanId;
        bool _m3dIzmene;
        bool _m3dPlanovi;
        DataTable _m3dPlan;   // red izabranog plana (Mapa3DPlan), čita se pri promeni plana
        readonly Dictionary<int, DataRow> _m3dElementi = new Dictionary<int, DataRow>();
        ToolStripComboBox _cbM3DPlan;
        ToolStripMenuItem _mnuM3DElement;

        // poziva Load: true = mapa radi nad Mapa3DElement
        private bool M3DUkljuci()
        {
            try
            {
                _m3d = Mapa3DPodaci.Postoji() && Mapa3DPodaci.UredjivacPostoji();
            }
            catch (SqlException)
            {
                _m3d = false;
            }
            if (!_m3d) return false;

            DataTable planovi = Mapa3DPodaci.Planovi();
            if (planovi.Rows.Count == 0)
            {
                // plan još nije uvezen: 2D mapa radi po starom dok se ne pokrene „Početni uvoz“ na 3D mapi
                _m3d = false;
                return false;
            }

            map1.UredjivanjeElemenata = true;
            map1.PravougaonikNacrtan += (s, r) => M3DNovElement(r);
            map1.LinijaNacrtana += (s, t) => M3DNovaLinija(t);
            map1.ElementPomeren += (s, r) => M3DOznaciIzmene(true);
            map1.RegionOpenRequested += (s, r) => M3DSvojstva(r);
            map1.IzborPromenjen += (s, e) => M3DOsveziMeni();
            FormClosing += M3DFormClosing;

            _cbM3DPlan = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, AutoSize = false, Width = 260 };
            _cbM3DPlan.ComboBox.DisplayMember = "Naziv";
            _cbM3DPlan.ComboBox.ValueMember = "ID";
            _cbM3DPlan.ComboBox.BindingContext = BindingContext;
            _m3dPlanovi = true;
            _cbM3DPlan.ComboBox.DataSource = planovi;
            _m3dPlanovi = false;
            _m3dPlanId = Convert.ToInt32(planovi.Rows[0]["ID"]);
            _cbM3DPlan.ComboBox.SelectedValue = _m3dPlanId;
            _cbM3DPlan.SelectedIndexChanged += (s, e) =>
            {
                if (_m3dPlanovi || !(_cbM3DPlan.ComboBox.SelectedValue is int id) || id == _m3dPlanId) return;
                M3DOtvoriPlan(id);
            };

            _mnuM3DElement = new ToolStripMenuItem("Element") { ForeColor = SavaTheme.MenuText };
            var miNovi = new ToolStripMenuItem("Nov element: nacrtajte pravougaonik u Edit modu") { Enabled = false };
            var miSvojstva = new ToolStripMenuItem("Svojstva...", null, (s, e) => M3DSvojstva(map1.Izabran)) { Name = "svojstva" };
            var miNiz = new ToolStripMenuItem("Niz polja...", null, (s, e) => M3DNizPolja()) { Name = "niz" };
            var miPozicije = new ToolStripMenuItem("Pozicije polja...", null, (s, e) => M3DPozicije()) { Name = "pozicije" };
            var miHala = new ToolStripMenuItem("Plan hale", null, (s, e) => M3DPlanHale()) { Name = "hala" };
            var miNazad = new ToolStripMenuItem("Nazad na plan iznad", null, (s, e) => M3DPlanIznad()) { Name = "iznad" };
            var miLinije = new ToolStripMenuItem("Prenesi linije u bazu", null, (s, e) => M3DPrenesiLinije()) { Name = "linije" };
            var miObrisi = new ToolStripMenuItem("Obriši element", null, (s, e) => M3DObrisi(map1.Izabran)) { Name = "obrisi" };
            _mnuM3DElement.DropDownItems.AddRange(new ToolStripItem[] { miNovi, miSvojstva, miNiz, miPozicije, new ToolStripSeparator(),
                miHala, miNazad, new ToolStripSeparator(), miLinije, new ToolStripSeparator(), miObrisi });
            _mnuM3DElement.DropDownOpening += (s, e) => M3DOsveziMeni();
            int poz = menuStrip1.Items.IndexOf(btnResetViews) + 1;
            menuStrip1.Items.Insert(poz, _mnuM3DElement);
            menuStrip1.Items.Insert(poz, _cbM3DPlan);
            return true;
        }

        // ------------------------------------------------------------------ učitavanje
        private List<HangarRegion> M3DRegioni()
        {
            var lista = new List<HangarRegion>();
            _m3dElementi.Clear();
            foreach (DataRow r in Mapa3DPodaci.ElementiPlana(_m3dPlanId).Rows)
            {
                int id = Convert.ToInt32(r["ID"]);
                _m3dElementi[id] = r;
                Color boja = M3DBoja(Convert.ToString(r["BojaHex"]));
                string oblik = Convert.ToString(r["Oblik"]);
                var reg = new HangarRegion
                {
                    ElementID = id,
                    // ID je SkNaziv polja, jer panel sa stanjem polja (FillGV, Aktivan, Interni prenos…) radi po njemu
                    ID = r.IsNull("SkladistaID") ? "#" + id : Convert.ToString(r["Polje"]).Trim(),
                    Natpis = Convert.ToString(r["Oznaka"]),
                    RectImg = new RectangleF(Convert.ToSingle(r["X"]), Convert.ToSingle(r["Y"]), Convert.ToSingle(r["W"]), Convert.ToSingle(r["H"])),
                    ColorArgb = Color.FromArgb(oblik == "ZONA" ? 60 : 110, boja).ToArgb()
                };
                if (oblik == "LINIJA")
                {
                    reg.Shape = ShapeType.Polyline;
                    reg.PointsImg = Mapa3DPodaci.TackeIzJsona(r.IsNull("Tacke") ? null : Convert.ToString(r["Tacke"]));
                    reg.ColorArgb = Color.FromArgb(255, boja).ToArgb();
                    if (reg.PointsImg.Count < 2) continue;
                }
                lista.Add(reg);
            }
            // zone (sloj 0) se crtaju prve, da polja preko njih ostanu vidljiva
            return lista.OrderBy(x => x.ElementID > 0 && _m3dElementi.ContainsKey(x.ElementID) ? Convert.ToInt32(_m3dElementi[x.ElementID]["Sloj"]) : 1).ToList();
        }

        static Color M3DBoja(string hex)
        {
            try { return ColorTranslator.FromHtml(hex); }
            catch { return Color.LightGray; }
        }

        // slika plana: glavni plan terminala kao do sada (fajl, baza, ugrađena), ostali iz baze ili prazna podloga
        private Bitmap M3DSlikaPlana()
        {
            DataTable p = Mapa3DPodaci.Plan(_m3dPlanId);
            _m3dPlan = p;
            if (p.Rows.Count == 0) return _full;
            DataRow r = p.Rows[0];
            if (Convert.ToString(r["Oznaka"]) == Mapa3DUvoz.OznakaPlana && r.IsNull("RoditeljElementID"))
                return Mapa3D.SlikaTerminala.Ucitaj() ?? _full;
            if (Convert.ToBoolean(r["ImaPozadinu"]))
            {
                byte[] b = Mapa3DPodaci.Pozadina(_m3dPlanId);
                if (b != null)
                    using (var ms = new MemoryStream(b))
                    using (var img = Image.FromStream(ms))
                        return new Bitmap(img);
            }
            int w = Math.Max(50, Convert.ToInt32(r["SirinaPx"])), h = Math.Max(50, Convert.ToInt32(r["VisinaPx"]));
            var prazna = new Bitmap(w, h);
            using (var g = Graphics.FromImage(prazna))
            {
                g.Clear(SavaTheme.Surface);
                using (var olovka = new Pen(SavaTheme.Line, 2))
                    g.DrawRectangle(olovka, 1, 1, w - 3, h - 3);
            }
            prazna.Tag = "prazna";
            return prazna;
        }

        private void M3DOtvoriPlan(int planId)
        {
            if (!M3DSnimiAkoTreba()) { M3DVratiIzborPlana(); return; }
            _m3dPlanId = planId;
            M3DVratiIzborPlana();
            map1.Izaberi(null);
            Bitmap slika = M3DSlikaPlana();
            if (slika != null) _full = slika;
            map1.MapImage = _full;
            M3DUcitajRegione();
            panel1.Visible = false;
            lblHangar.Text = "Polje: -";
            map1.FitToView();
        }

        private void M3DVratiIzborPlana()
        {
            _m3dPlanovi = true;
            try { _cbM3DPlan.ComboBox.SelectedValue = _m3dPlanId; }
            finally { _m3dPlanovi = false; }
        }

        private void M3DUcitajRegione(int izaberi = 0)
        {
            _regions.Clear();
            _regions.AddRange(M3DRegioni());
            map1.Regions.Clear();
            map1.Regions.AddRange(_regions);
            map1.Izaberi(izaberi > 0 ? _regions.FirstOrDefault(r => r.ElementID == izaberi) : null);
            M3DOznaciIzmene(false);
            map1.Invalidate();
        }

        private void M3DOsveziPlanove()
        {
            _m3dPlanovi = true;
            try
            {
                _cbM3DPlan.ComboBox.DataSource = Mapa3DPodaci.Planovi();
                _cbM3DPlan.ComboBox.SelectedValue = _m3dPlanId;
            }
            finally { _m3dPlanovi = false; }
        }

        // ------------------------------------------------------------------ izmene
        private void M3DOznaciIzmene(bool ima)
        {
            _m3dIzmene = ima;
            btnSaveRegions.Text = ima ? "Sačuvaj polja *" : "Sačuvaj polja";
        }

        private bool M3DSmeUredjivati()
        {
            if (Mapa3DPodaci.ImaPravoUredjivanja()) return true;
            MessageBox.Show(this, "Za uređivanje mape je potrebno pravo „" + Mapa3DPodaci.KarticaUredjivanje + "“.",
                "Pristup zabranjen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        // pomeranja se snimaju pre svake radnje koja ponovo čita plan
        private bool M3DSnimiAkoTreba()
        {
            return !_m3dIzmene || M3DSnimi(false);
        }

        private bool M3DSnimi(bool poruka)
        {
            var izmene = _regions.Where(r => r.Izmenjen && r.ElementID > 0 && _m3dElementi.ContainsKey(r.ElementID)).ToList();
            if (izmene.Count == 0)
            {
                M3DOznaciIzmene(false);
                if (poruka) MessageBox.Show(this, "Nema izmena rasporeda.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }
            try
            {
                Mapa3DPodaci.ElementiPomeri(izmene.Select(M3DPodaciIzRegiona));
                foreach (var r in izmene) r.Izmenjen = false;
                M3DOznaciIzmene(false);
                if (poruka) MessageBox.Show(this, "Sačuvano elemenata: " + izmene.Count + ".", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, "Raspored nije sačuvan; ništa nije upisano.\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // položaj iz regiona (linija: tačke i okvir oko njih)
        private Mapa3DElementPodaci M3DPodaciIzRegiona(HangarRegion r)
        {
            var e = Mapa3DElementPodaci.IzReda(_m3dElementi[r.ElementID]);
            if (r.Shape == ShapeType.Polyline && r.PointsImg != null && r.PointsImg.Count >= 2)
            {
                e.Tacke = Mapa3DPodaci.TackeUJson(r.PointsImg);
                M3DOkvir(r.PointsImg, e);
            }
            else
            {
                e.X = (decimal)r.RectImg.X; e.Y = (decimal)r.RectImg.Y;
                e.W = (decimal)Math.Max(1f, r.RectImg.Width); e.H = (decimal)Math.Max(1f, r.RectImg.Height);
            }
            return e;
        }

        static void M3DOkvir(List<PointF> t, Mapa3DElementPodaci e)
        {
            float x1 = t.Min(p => p.X), y1 = t.Min(p => p.Y), x2 = t.Max(p => p.X), y2 = t.Max(p => p.Y);
            e.X = (decimal)x1; e.Y = (decimal)y1;
            e.W = (decimal)Math.Max(1f, x2 - x1); e.H = (decimal)Math.Max(1f, y2 - y1);
        }

        private void M3DFormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_m3dIzmene) return;
            var odgovor = MessageBox.Show(this, "Raspored elemenata je menjan. Sačuvati izmene?", Text,
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (odgovor == DialogResult.Cancel || (odgovor == DialogResult.Yes && !M3DSnimi(false)))
                e.Cancel = true;
        }

        // ------------------------------------------------------------------ radnje
        private void M3DNovElement(RectangleF r)
        {
            if (!M3DSnimiAkoTreba()) return;
            var e = new Mapa3DElementPodaci
            {
                PlanID = _m3dPlanId,
                X = (decimal)r.X, Y = (decimal)r.Y, W = (decimal)r.Width, H = (decimal)r.Height
            };
            M3DUrediISnimi(e);
        }

        private void M3DNovaLinija(List<PointF> tacke)
        {
            if (tacke == null || tacke.Count < 2 || !M3DSnimiAkoTreba()) return;
            string oznaka = (Prompt.Show("Oznaka linije (npr. Kolosek 1):", "Nova linija") ?? "").Trim();
            if (oznaka.Length == 0) return;
            DataRow tip = Mapa3DPodaci.Tipovi().Select("Oblik = 'LINIJA'").FirstOrDefault();
            if (tip == null)
            {
                MessageBox.Show(this, "U šifarniku tipova nema tipa sa oblikom LINIJA (KOLOSEK).", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var e = new Mapa3DElementPodaci { PlanID = _m3dPlanId, TipID = Convert.ToInt32(tip["ID"]), Oznaka = oznaka, Sloj = 0,
                                              Tacke = Mapa3DPodaci.TackeUJson(tacke) };
            M3DOkvir(tacke, e);
            try
            {
                int id = Mapa3DPodaci.ElementSnimi(e);
                M3DUcitajRegione(id);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, "Nova linija", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void M3DSvojstva(HangarRegion r)
        {
            if (r == null || r.ElementID == 0 || !_m3dElementi.ContainsKey(r.ElementID)) return;
            map1.Izaberi(r);
            if (!M3DSnimiAkoTreba()) return;
            if (!map1.EditMode && !Mapa3DPodaci.ImaPravoUredjivanja())
            {
                MessageBox.Show(this, "Svojstva se menjaju u Edit modu, uz pravo „" + Mapa3DPodaci.KarticaUredjivanje + "“.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            M3DUrediISnimi(Mapa3DElementPodaci.IzReda(_m3dElementi[r.ElementID]));
        }

        private void M3DUrediISnimi(Mapa3DElementPodaci e)
        {
            try
            {
                using (var dlg = new Mapa3DElementDlg(e))
                {
                    while (dlg.ShowDialog(this) == DialogResult.OK)
                        try
                        {
                            int id = Mapa3DPodaci.ElementSnimi(dlg.Element);
                            M3DUcitajRegione(id);
                            return;
                        }
                        catch (SqlException ex)
                        {
                            // npr. polje već ima element: dijalog ostaje otvoren sa unetim podacima
                            MessageBox.Show(this, ex.Message, dlg.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, "Greška pri čitanju šifarnika:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void M3DObrisi(HangarRegion r)
        {
            if (r == null || r.ElementID == 0 || !_m3dElementi.ContainsKey(r.ElementID)) return;
            if (!map1.EditMode)
            {
                MessageBox.Show(this, "Element se briše u Edit modu.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DataRow el = _m3dElementi[r.ElementID];
            string veza = !el.IsNull("Polje") ? " Polje " + el["Polje"] + " u šifarniku ostaje, samo nestaje sa mape."
                        : !el.IsNull("Objekat") ? " Objekat " + el["Objekat"] + " u šifarniku ostaje, samo nestaje sa mape." : "";
            if (!Saobracaj.PotvrdaBrisanja.Pitaj("element mape", Convert.ToString(el["Oznaka"]), "oznaka", "Brisanje elementa"))
                return;
            if (veza.Length > 0 && MessageBox.Show(this, veza.Trim() + " Nastaviti?", "Brisanje elementa",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            if (!M3DSnimiAkoTreba()) return;
            try
            {
                Mapa3DPodaci.ElementObrisi(r.ElementID);
                M3DUcitajRegione();
                M3DOsveziPlanove();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, "Brisanje elementa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // V1–V36 i slični nizovi od izabranog elementa
        private void M3DNizPolja()
        {
            var baza = map1.Izabran;
            if (baza == null || baza.Shape != ShapeType.Rect || !_m3dElementi.ContainsKey(baza.ElementID))
            {
                MessageBox.Show(this, "U Edit modu izaberite polazni element niza (npr. V1).", "Niz polja", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!map1.EditMode || !M3DSnimiAkoTreba()) return;
            var polazni = Mapa3DElementPodaci.IzReda(_m3dElementi[baza.ElementID]);
            using (var dlg = new Mapa3DNizDlg(polazni.Oznaka, polazni.W, polazni.H))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                Dictionary<string, int> slobodna;
                try { slobodna = Mapa3DPodaci.SlobodnaPoljaPoOznaci(); }
                catch (SqlException ex) { MessageBox.Show(this, ex.Message, "Niz polja", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

                var postojece = new HashSet<string>(_m3dElementi.Values.Select(x => Convert.ToString(x["Oznaka"]).Replace(" ", "")),
                                                    StringComparer.OrdinalIgnoreCase);
                int napravljeno = 0, povezano = 0;
                var preskoceno = new List<string>();
                var greske = new List<string>();
                for (int i = dlg.Od; i <= dlg.Do; i++)
                {
                    string oznaka = dlg.Prefiks + i + dlg.Sufiks;
                    string kljuc = oznaka.Replace(" ", "");
                    if (postojece.Contains(kljuc)) { preskoceno.Add(oznaka); continue; }
                    int k = i - dlg.Od;
                    var e = new Mapa3DElementPodaci
                    {
                        PlanID = _m3dPlanId, TipID = polazni.TipID, Oznaka = oznaka, Sloj = polazni.Sloj,
                        X = polazni.X + dlg.KorakX * k,
                        Y = polazni.Y + dlg.KorakY * k,
                        W = polazni.W, H = polazni.H,
                        Redova = polazni.Redova, Mesta = polazni.Mesta, MaxNivo = polazni.MaxNivo
                    };
                    if (slobodna.TryGetValue(kljuc, out int poljeId)) e.SkladistaID = poljeId;
                    try
                    {
                        Mapa3DPodaci.ElementSnimi(e);
                        napravljeno++;
                        if (e.SkladistaID.HasValue) { povezano++; slobodna.Remove(kljuc); }
                        postojece.Add(kljuc);
                    }
                    catch (SqlException ex) { greske.Add(oznaka + ": " + ex.Message); }
                }
                M3DUcitajRegione(baza.ElementID);
                string poruka = "Napravljeno elemenata: " + napravljeno + ", povezano sa poljem: " + povezano + "."
                    + (napravljeno > povezano ? "\nElementi bez polja se uparuju dvoklikom (Svojstva)." : "")
                    + (preskoceno.Count > 0 ? "\nVeć postoje na planu: " + string.Join(", ", preskoceno.Take(20)) + (preskoceno.Count > 20 ? "…" : "") : "")
                    + (greske.Count > 0 ? "\n\nNije upisano:\n" + string.Join("\n", greske.Take(10)) : "");
                MessageBox.Show(this, poruka, "Niz polja", MessageBoxButtons.OK, greske.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
        }

        private void M3DPozicije()
        {
            var r = map1.Izabran;
            DataRow el = r != null && _m3dElementi.ContainsKey(r.ElementID) ? _m3dElementi[r.ElementID] : null;
            if (el == null || el.IsNull("SkladistaID"))
            {
                MessageBox.Show(this, "Izaberite element vezan za polje. Hala sa više polja ima plan unutrašnjosti (Element → Plan hale).",
                    "Pozicije polja", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                using (var dlg = new Mapa3DPozicijeDlg(Convert.ToInt32(el["SkladistaID"]), Convert.ToString(el["Polje"]).Trim(),
                                                       el.IsNull("Redova") ? (int?)null : Convert.ToInt32(el["Redova"]),
                                                       el.IsNull("Mesta") ? (int?)null : Convert.ToInt32(el["Mesta"])))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && !map1.EditMode)
                        MessageBox.Show(this, "Raspored pozicija je sačuvan. Vidi se na 3D mapi.", "Pozicije polja", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, "Pozicije polja", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // plan unutrašnjosti izabrane hale (pravi se ako ne postoji; polja objekta dobijaju elemente u mreži)
        private void M3DPlanHale()
        {
            var r = map1.Izabran;
            DataRow el = r != null && _m3dElementi.ContainsKey(r.ElementID) ? _m3dElementi[r.ElementID] : null;
            if (el == null)
            {
                MessageBox.Show(this, "Izaberite halu (element vezan za objekat).", "Plan hale", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (el.IsNull("DetaljniPlanID") && (!map1.EditMode || !M3DSmeUredjivati()))
            {
                MessageBox.Show(this, "Plan hale još ne postoji. Pravi se u Edit modu.", "Plan hale", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!M3DSnimiAkoTreba()) return;
            try
            {
                int planId = el.IsNull("DetaljniPlanID") ? Mapa3DPodaci.PlanHale(r.ElementID, out int dodato) : Convert.ToInt32(el["DetaljniPlanID"]);
                M3DOsveziPlanove();
                M3DOtvoriPlan(planId);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, "Plan hale", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void M3DPlanIznad()
        {
            DataTable p = _m3dPlan ?? Mapa3DPodaci.Plan(_m3dPlanId);
            if (p.Rows.Count == 0 || p.Rows[0].IsNull("RoditeljElementID")) return;
            object roditelj = Mapa3DPodaci.Skalar("SELECT PlanID FROM dbo.Mapa3DElement WHERE ID = @e",
                new SqlParameter("@e", Convert.ToInt32(p.Rows[0]["RoditeljElementID"])));
            if (roditelj == null) return;
            int hala = Convert.ToInt32(p.Rows[0]["RoditeljElementID"]);
            M3DOtvoriPlan(Convert.ToInt32(roditelj));
            map1.Izaberi(_regions.FirstOrDefault(x => x.ElementID == hala));
        }

        // jednokratni prenos linija iz lokalnog terminal_overlay.json u bazu (tip KOLOSEK), samo za glavni plan
        private void M3DPrenesiLinije()
        {
            if (!map1.EditMode || !M3DSnimiAkoTreba()) return;
            var linije = (_overlay?.Lines ?? new List<PolylineDto>()).Where(l => l.Points != null && l.Points.Count >= 2).ToList();
            if (linije.Count == 0)
            {
                MessageBox.Show(this, "U lokalnom fajlu terminal_overlay.json nema linija.", "Prenesi linije", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DataRow tip = Mapa3DPodaci.Tipovi().Select("Oblik = 'LINIJA'").FirstOrDefault();
            if (tip == null) return;
            var postojece = new HashSet<string>(_m3dElementi.Values.Where(x => Convert.ToString(x["Oblik"]) == "LINIJA")
                                                .Select(x => Convert.ToString(x["Oznaka"]).Trim()), StringComparer.OrdinalIgnoreCase);
            int preneto = 0;
            try
            {
                foreach (var l in linije)
                {
                    string oznaka = string.IsNullOrWhiteSpace(l.ID) ? "Linija" : l.ID.Trim();
                    if (postojece.Contains(oznaka)) continue;
                    var tacke = l.Points.Select(t => new PointF(t.X, t.Y)).ToList();
                    var e = new Mapa3DElementPodaci { PlanID = _m3dPlanId, TipID = Convert.ToInt32(tip["ID"]), Oznaka = oznaka, Sloj = 0,
                                                      Tacke = Mapa3DPodaci.TackeUJson(tacke) };
                    M3DOkvir(tacke, e);
                    Mapa3DPodaci.ElementSnimi(e);
                    postojece.Add(oznaka);
                    preneto++;
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, "Prenesi linije", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            M3DUcitajRegione();
            MessageBox.Show(this, "Preneto linija: " + preneto + " od " + linije.Count + ". Linije koje već postoje na planu (ista oznaka) su preskočene.",
                "Prenesi linije", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void M3DOsveziMeni()
        {
            if (_mnuM3DElement == null) return;
            var r = map1.Izabran;
            DataRow el = r != null && _m3dElementi.ContainsKey(r.ElementID) ? _m3dElementi[r.ElementID] : null;
            bool edit = map1.EditMode;
            var stavke = _mnuM3DElement.DropDownItems;
            stavke["svojstva"].Enabled = el != null;
            stavke["niz"].Enabled = edit && el != null && r.Shape == ShapeType.Rect;
            stavke["pozicije"].Enabled = el != null && !el.IsNull("SkladistaID");
            stavke["hala"].Enabled = el != null && (!el.IsNull("DetaljniPlanID") || (edit && !el.IsNull("SkladisteObjekatID")));
            stavke["hala"].Text = el != null && !el.IsNull("DetaljniPlanID") ? "Otvori plan hale" : "Napravi plan hale";
            DataTable p = _m3dPlan ?? Mapa3DPodaci.Plan(_m3dPlanId);
            stavke["iznad"].Enabled = p.Rows.Count > 0 && !p.Rows[0].IsNull("RoditeljElementID");
            stavke["linije"].Enabled = edit && p.Rows.Count > 0 && p.Rows[0].IsNull("RoditeljElementID");
            stavke["obrisi"].Enabled = edit && el != null;
            if (r != null)
                lblHangar.Text = "Element: " + (r.Natpis ?? r.ID) + (el != null && !el.IsNull("Polje") ? " · polje " + el["Polje"] : "");
        }

        // ------------------------------------------------------------------ panel polja po ID-u (nalazi 1.1, M3D-03)
        // Panel ispod mape (sadržaj, Aktivan/Prazno/Puni se, Definiši poziciju) u uređivaču radi po Skladista.ID
        // izabranog elementa, sa parametrima: dva polja sa istim SkNaziv se više ne mešaju.
        int? _m3dPoljeId;

        private int? M3DPoljeIzabranog()
        {
            var r = map1.Izabran;
            DataRow el = r != null && _m3dElementi.ContainsKey(r.ElementID) ? _m3dElementi[r.ElementID] : null;
            return el == null || el.IsNull("SkladistaID") ? (int?)null : Convert.ToInt32(el["SkladistaID"]);
        }

        // kontejneri i carinske palete na polju (pogledi 3D mape, LEFT JOIN: ništa ne nestaje zbog praznog podatka)
        private void M3DPopuniSadrzaj(bool detaljno)
        {
            try
            {
                string upit = detaljno
                    ? @"SELECT z.Oznaka AS Zona, g.Oznaka AS Lokacija, s.SkNaziv AS Polje, k.Kontejner, ks.Naziv AS [Status kontejnera],
                               tk.SkNaziv AS Vrsta, poz.Opis AS Pozicija, b.PaNaziv AS Brodar, u.PaNaziv AS Uvoznik, k.Pokret,
                               q.Naziv AS Kvalitet
                        FROM dbo.KontejnerTekuce k
                        JOIN dbo.Skladista s                 ON s.ID = k.Skladiste
                        LEFT JOIN dbo.Pozicija poz           ON poz.ID = k.Pozicija
                        LEFT JOIN dbo.TipKontenjera tk       ON tk.ID = k.TipKontejnera
                        LEFT JOIN dbo.KontejnerStatus ks     ON ks.ID = k.StatusKontejnera
                        LEFT JOIN dbo.Partnerji b            ON b.PaSifra = k.Brodar
                        LEFT JOIN dbo.Partnerji u            ON u.PaSifra = k.Uvoznik
                        LEFT JOIN dbo.uvKvalitetKontejnera q ON q.ID = k.Kvalitet
                        LEFT JOIN dbo.SkladistaGrupa g       ON g.ID = s.GrupaPoljaID
                        LEFT JOIN dbo.Zone z                 ON z.ID = g.ZonaID
                        WHERE k.Skladiste = @id
                        ORDER BY k.Kontejner"
                    : @"SELECT N'Kontejner' AS Jedinica, k.kontejner AS Oznaka, k.status AS Status, k.tip AS Vrsta, k.pozicija AS Pozicija,
                               k.brodar AS [Brodar ili MB], k.kvalitet AS Kvalitet, k.pokret AS Pokret, CAST(NULL AS decimal(18,3)) AS Koleta
                        FROM dbo.vw_Mapa3D_Kontejneri k WHERE k.skladistaId = @id
                        UNION ALL
                        SELECT N'Paleta', p.brojPalete,
                               CASE WHEN p.uPrijemu = 1 THEN N'U prijemu' WHEN p.rezervisano > 0 THEN N'Rezervisano' ELSE N'Na stanju' END,
                               NULL, p.kontejner, N'MB ' + CONVERT(nvarchar(20), p.mb), NULL, NULL, CAST(p.koleta AS decimal(18,3))
                        FROM dbo.vw_Mapa3D_Palete p WHERE p.skladistaId = @id
                        ORDER BY Jedinica, Oznaka";
                dgvStock.ReadOnly = true;
                dgvStock.DataSource = Mapa3DPodaci.Tabela(upit, new SqlParameter("@id", _m3dPoljeId.Value));
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, "Greška pri čitanju sadržaja polja:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void M3DUcitajStatus()
        {
            _isLoadingStatus = true;
            try
            {
                DataTable t = Mapa3DPodaci.Tabela("SELECT Aktivan, Prazno, PuniSe FROM dbo.Skladista WHERE ID = @id",
                                                  new SqlParameter("@id", _m3dPoljeId.Value));
                DataRow r = t.Rows.Count > 0 ? t.Rows[0] : null;
                Func<string, bool> da = k => r != null && !r.IsNull(k) && Convert.ToInt32(r[k]) == 1;
                cbAktivan.Checked = da("Aktivan");
                cbPrazno.Checked = da("Prazno");
                cbPrazniSe.Checked = da("PuniSe");
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, "Greška pri učitavanju statusa:\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { _isLoadingStatus = false; }
        }

        // M3D-03: polje sa kontejnerima ili paletama se ne deaktivira bez potvrde
        private void M3DPostaviStatus(string kolona, bool vrednost)
        {
            if (kolona != "Aktivan" && kolona != "Prazno" && kolona != "PuniSe") return;
            try
            {
                if (kolona == "Aktivan" && !vrednost)
                {
                    object n = Mapa3DPodaci.Skalar(@"SELECT (SELECT COUNT(*) FROM dbo.vw_Mapa3D_Kontejneri WHERE skladistaId = @id)
                                                          + (SELECT COUNT(*) FROM dbo.vw_Mapa3D_Palete WHERE skladistaId = @id)",
                                                   new SqlParameter("@id", _m3dPoljeId.Value));
                    int jedinica = n == null ? 0 : Convert.ToInt32(n);
                    if (jedinica > 0 && MessageBox.Show(this,
                            "Na polju " + ID + " ima " + jedinica + " kontejnera ili paleta. Neaktivno polje se ne može birati za nove palete, " +
                            "a roba ostaje na njemu. Deaktivirati polje?", "Deaktiviranje polja",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    {
                        M3DUcitajStatus();
                        return;
                    }
                }
                using (var con = new SqlConnection(connection))
                using (var cmd = new SqlCommand("UPDATE dbo.Skladista SET " + kolona + " = @v WHERE ID = @id", con))
                {
                    cmd.Parameters.AddWithValue("@v", vrednost ? 1 : 0);
                    cmd.Parameters.AddWithValue("@id", _m3dPoljeId.Value);
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, "Greška pri izmeni (" + kolona + "):\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                M3DUcitajStatus();
            }
        }

        // ------------------------------------------------------------------ 3D prikaz istog plana
        private Mapa3DFRM M3DNova3DForma()
        {
            if (!_m3d) return new Mapa3DFRM();
            var f = new Mapa3DFRM(_m3dPlanId, RezimMape.Pregled);
            DataRow el = map1.Izabran != null && _m3dElementi.ContainsKey(map1.Izabran.ElementID) ? _m3dElementi[map1.Izabran.ElementID] : null;
            if (el != null && !el.IsNull("SkladistaID")) f.FokusSkladistaID = Convert.ToInt32(el["SkladistaID"]);
            return f;
        }
    }
}
