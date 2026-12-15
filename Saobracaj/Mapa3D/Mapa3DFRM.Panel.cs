using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Mapa3D
{
    // Desni panel 3D mape: izbor plana i boja (gore), izabrani element ili roba van mape (dole).
    public partial class Mapa3DFRM
    {
        class Stavka
        {
            public string Tekst, Vrednost;
            public override string ToString() { return Tekst; }
        }

        readonly Panel _pnlDesno = new Panel { Dock = DockStyle.Right, Width = 420 };
        readonly Panel _pnlPrikaz = new Panel { Dock = DockStyle.Top, Height = 246 };
        readonly Panel _pnlDetalj = new Panel { Dock = DockStyle.Fill };

        readonly ComboBox _cbPlan = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly ComboBox _cbBojaPolja = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly ComboBox _cbBojaKontejnera = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly ComboBox _cbBojaPaleta = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly CheckBox _chkCarinsko = new CheckBox { Text = "Samo carinsko", AutoSize = true };
        readonly CheckBox _chkRoba = new CheckBox { Text = "Roba (stanje lagera)", AutoSize = true, Checked = true };
        readonly CheckBox _chkKontejneri = new CheckBox { Text = "Kontejneri", AutoSize = true, Checked = true };

        readonly Label _lblNaslov = new Label { AutoSize = false };
        readonly Label _lblOpis = new Label { AutoSize = false };
        readonly Label _lblZbir = new Label { AutoSize = false };
        readonly DataGridView _grid = NovaTabela();
        readonly Button _btnKontejnerTekuce = new Button { Text = "Kontejner tekuće" };
        readonly Button _btnInterniPrenos = new Button { Text = "Interni prenos" };
        readonly Button _btnPozicija = new Button { Text = "Definiši poziciju" };
        readonly Button _btnPovezi = new Button { Text = "Poveži polje" };
        readonly Button _btnBezElementa = new Button { Text = "Polja bez elementa" };

        int _izabranElement;

        void NapraviPanel()
        {
            _pnlDesno.Controls.Add(_pnlDetalj);
            _pnlDesno.Controls.Add(_pnlPrikaz);

            // izbor prikaza: oznaka iznad polja, dve kolone
            int k1 = 20, k2 = 214, sir = 186;
            Polje(_pnlPrikaz, "Plan", _cbPlan, k1, 14, 380);
            Polje(_pnlPrikaz, "Boja polja", _cbBojaPolja, k1, 72, sir);
            Polje(_pnlPrikaz, "Boja kontejnera", _cbBojaKontejnera, k2, 72, sir);
            Polje(_pnlPrikaz, "Boja paleta", _cbBojaPaleta, k1, 130, sir);
            _chkCarinsko.Location = new Point(k2, 152);
            _pnlPrikaz.Controls.Add(_chkCarinsko);
            // šta se prikazuje na poljima
            _pnlPrikaz.Controls.Add(new Label { Text = "Prikaz na poljima", AutoSize = true, Location = new Point(k1, 188) });
            _chkRoba.Location = new Point(k1, 208);
            _chkKontejneri.Location = new Point(k2, 208);
            _pnlPrikaz.Controls.Add(_chkRoba);
            _pnlPrikaz.Controls.Add(_chkKontejneri);

            Puni(_cbBojaPolja, "Tip elementa", "tip", "Popunjenost", "popunjenost", "Status polja", "status");
            Puni(_cbBojaKontejnera, "Brodar", "brodar", "Status", "status", "Kvalitet", "kvalitet", "Tip", "tip");
            Puni(_cbBojaPaleta, "Magacinski broj", "mb", "Prijemnica", "prijemnica", "Stanje", "stanje");
            foreach (var cb in new[] { _cbBojaPolja, _cbBojaKontejnera, _cbBojaPaleta })
                cb.SelectedIndexChanged += (s, e) => PosaljiOpcije();
            _chkCarinsko.CheckedChanged += (s, e) => PosaljiOpcije();
            foreach (var chk in new[] { _chkRoba, _chkKontejneri })
                chk.CheckedChanged += (s, e) =>
                {
                    PosaljiOpcije();
                    if (_izabranElement > 0) PrikaziElement(_izabranElement, null, null);
                };
            _cbPlan.SelectedIndexChanged += (s, e) =>
            {
                if (_ucitavanjePlanova || _cbPlan.SelectedValue == null || !(_cbPlan.SelectedValue is int)) return;
                _prethodniPlanovi.Clear();
                _izabranElement = 0;
                OtvoriPlan((int)_cbPlan.SelectedValue, false);
            };

            // detalj
            _lblNaslov.SetBounds(20, 14, 380, 30);
            _lblOpis.SetBounds(20, 48, 380, 100);
            _lblZbir.SetBounds(20, 150, 380, 22);
            _grid.SetBounds(20, 178, 380, 300);
            _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            foreach (var b in new[] { _btnKontejnerTekuce, _btnInterniPrenos, _btnPozicija, _btnPovezi, _btnBezElementa })
                b.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _pnlDetalj.Controls.AddRange(new Control[] { _lblNaslov, _lblOpis, _lblZbir, _grid,
                _btnKontejnerTekuce, _btnInterniPrenos, _btnPozicija, _btnPovezi, _btnBezElementa });
            _pnlDetalj.Resize += (s, e) => RasporediDugmad();

            _grid.SelectionChanged += (s, e) => IstakniIzTabele();
            _btnKontejnerTekuce.Click += (s, e) => OtvoriKontejnerTekuce();
            _btnInterniPrenos.Click += (s, e) => OtvoriInterniPrenos();
            _btnPozicija.Click += (s, e) => OtvoriPoziciju();
            _btnPovezi.Click += (s, e) => PoveziPolje();
            _btnBezElementa.Click += (s, e) => PoljaBezElementa();
        }

        static void Polje(Panel p, string oznaka, Control polje, int x, int y, int sirina)
        {
            p.Controls.Add(new Label { Text = oznaka, AutoSize = true, Location = new Point(x, y) });
            polje.SetBounds(x, y + 19, sirina, polje.Height);
            p.Controls.Add(polje);
        }

        static void Puni(ComboBox cb, params string[] parovi)
        {
            for (int i = 0; i + 1 < parovi.Length; i += 2)
                cb.Items.Add(new Stavka { Tekst = parovi[i], Vrednost = parovi[i + 1] });
            cb.SelectedIndex = 0;
        }

        static string Vrednost(ComboBox cb)
        {
            return (cb.SelectedItem as Stavka)?.Vrednost;
        }

        void PrimeniSavaPanel()
        {
            _pnlDesno.BackColor = SavaTheme.White;
            _pnlDesno.Padding = new Padding(1, 0, 0, 0);
            _pnlDesno.Paint += (s, e) =>
            {
                using (var olovka = new Pen(SavaTheme.Line))
                    e.Graphics.DrawLine(olovka, 0, 0, 0, _pnlDesno.Height);
            };
            _pnlPrikaz.BackColor = SavaTheme.Surface;
            _pnlPrikaz.Paint += (s, e) =>
            {
                using (var olovka = new Pen(SavaTheme.Line))
                    e.Graphics.DrawLine(olovka, 0, _pnlPrikaz.Height - 1, _pnlPrikaz.Width, _pnlPrikaz.Height - 1);
            };
            _pnlDetalj.BackColor = SavaTheme.White;
            _lblNaslov.Font = SavaTheme.FormTitleFont;
            _lblNaslov.ForeColor = SavaTheme.Text;
            _lblNaslov.AutoEllipsis = true;
            _lblOpis.Font = SavaTheme.FieldFont;
            _lblOpis.ForeColor = SavaTheme.Text;
            _lblZbir.Font = SavaTheme.SubtitleFont;
            _lblZbir.ForeColor = SavaTheme.Text;
            foreach (var b in new[] { _btnKontejnerTekuce, _btnInterniPrenos, _btnPozicija, _btnPovezi, _btnBezElementa })
            {
                ThemeHelper.SirinaPoTekstu(b);
                b.Height = SavaTheme.ButtonHeight;
            }
            RasporediDugmad();
        }

        // dugmad u dva reda ispod tabele; tabela se širi do njih
        void RasporediDugmad()
        {
            int dno = _pnlDetalj.ClientSize.Height - 16;
            int y2 = dno - SavaTheme.ButtonHeight, y1 = y2 - SavaTheme.ButtonHeight - 8;
            var red1 = new[] { _btnKontejnerTekuce, _btnInterniPrenos }.Where(SavaForme.Postavljena).ToArray();
            var red2 = new[] { _btnPozicija, _btnPovezi, _btnBezElementa }.Where(SavaForme.Postavljena).ToArray();
            bool dvaReda = red1.Length > 0 && red2.Length > 0;
            SavaForme.RedDugmadi(20, dvaReda ? y1 : y2, red1.Length > 0 ? red1 : red2);
            if (dvaReda) SavaForme.RedDugmadi(20, y2, red2);
            int vrh = (dvaReda ? y1 : y2) - 12;
            _grid.Height = Math.Max(80, vrh - _grid.Top);
        }

        void Dugmad(bool polje, bool povezi, bool bezElementa)
        {
            _btnKontejnerTekuce.Visible = _btnInterniPrenos.Visible = _btnPozicija.Visible = polje && _rezim == RezimMape.Pregled;
            _btnPovezi.Visible = povezi && _rezim == RezimMape.Pregled;
            _btnBezElementa.Visible = bezElementa && _rezim == RezimMape.Pregled;
            RasporediDugmad();
        }

        // ------------------------------------------------------------------ prikaz
        DataRow Element(int id)
        {
            if (_ds == null) return null;
            return _ds.Tables[1].Select("id = " + id).FirstOrDefault();
        }

        static string S(DataRow r, string kolona)
        {
            return r == null || !r.Table.Columns.Contains(kolona) || r.IsNull(kolona) ? "" : Convert.ToString(r[kolona]).Trim();
        }

        void PrikaziElement(int id, string vrsta, string kljuc)
        {
            DataRow e = Element(id);
            if (e == null) { PrikaziVanMape(); return; }
            if (_izabranElement != id) Posalji(new { tip = "izaberi", elementId = id });
            _izabranElement = id;

            bool polje = !e.IsNull("skladistaId"), objekat = !e.IsNull("objekatId");
            string tip = S(e, "tip"), oblik = S(e, "oblik");
            _lblNaslov.Text = S(e, "oznaka");
            var opis = new List<string>();
            if (polje)
            {
                string naziv = S(e, "poljeNaziv");
                opis.Add("Polje: " + S(e, "polje") + (naziv.Length > 0 && naziv != S(e, "polje") ? " – " + naziv : ""));
                if (S(e, "objekat").Length > 0) opis.Add("Objekat: " + S(e, "objekat"));
            }
            else if (objekat)
                opis.Add("Objekat: " + S(e, "objekat") + (S(e, "objekatNaziv").Length > 0 ? " – " + S(e, "objekatNaziv") : "") +
                         " · polja: " + S(e, "brojPolja"));
            else if (tip != "DEKOR" && oblik != "ZONA" && oblik != "LINIJA")
                opis.Add("Nije povezano sa poljem. Izaberite „Poveži polje“.");
            if (S(e, "lokacija").Length > 0)
                opis.Add("Lokacija: " + S(e, "lokacija") + (S(e, "carinsko") == "1" ? " · carinsko skladište" : ""));
            opis.Add("Tip: " + S(e, "tipNaziv"));
            if (polje || objekat)
            {
                var stanje = new List<string> { S(e, "aktivan") == "1" ? "aktivno" : "neaktivno" };
                if (S(e, "prazno") == "1") stanje.Add("prazno");
                if (S(e, "puniSe") == "1") stanje.Add("puni se");
                string kap = S(e, "kapacitet");
                opis.Add("Stanje: " + string.Join(", ", stanje) + (kap.Length > 0 && kap != "0" ? " · kapacitet " + kap : ""));
            }
            if (S(e, "napomena").Length > 0) opis.Add("Napomena: " + S(e, "napomena"));
            _lblOpis.Text = string.Join(Environment.NewLine, opis);

            // sadržaj po prekidačima: Roba = stanje lagera (stavke prijemnica), Kontejneri = Kontejner tekuće
            var kontejneri = _chkKontejneri.Checked ? _ds.Tables[2].Select("elementId = " + id) : new DataRow[0];
            var roba = _chkRoba.Checked && Roba() != null ? Roba().Select("elementId = " + id) : new DataRow[0];
            int paleta = _chkRoba.Checked ? _ds.Tables[3].Select("elementId = " + id).Length : 0;
            decimal koleta = roba.Sum(r => r.IsNull("koleta") ? 0 : Convert.ToDecimal(r["koleta"]));
            var zbir = new List<string>();
            if (kontejneri.Length > 0) zbir.Add("Kontejnera " + kontejneri.Length);
            if (roba.Length > 0) zbir.Add(string.Format("roba {0:N0} kol. ({1} {2})", koleta, roba.Length, roba.Length == 1 ? "stavka" : "stavki"));
            if (paleta > 0) zbir.Add("paleta " + paleta);
            _lblZbir.Text = zbir.Count == 0 ? "Prazno" : string.Join(" · ", zbir);

            var t = new DataTable();
            t.Columns.Add("Kljuc");
            t.Columns.Add("Vrsta");
            t.Columns.Add("Oznaka");
            t.Columns.Add("MB ili tip");
            t.Columns.Add("Naziv ili brodar");
            t.Columns.Add("Vlasnik robe");
            t.Columns.Add("Polje");
            t.Columns.Add("Koleta", typeof(decimal));
            t.Columns.Add("JM");
            foreach (var r in roba)
                t.Rows.Add("R:" + KljucRobe(r), "Roba", "Prijemnica " + S(r, "prijemnica") + ", RB " + S(r, "rb"), S(r, "mb"),
                           S(r, "naziv"), S(r, "vlasnik"), S(r, "polje"),
                           r.IsNull("koleta") ? (object)DBNull.Value : Convert.ToDecimal(r["koleta"]), S(r, "jm"));
            foreach (var r in kontejneri)
                t.Rows.Add("K:" + S(r, "kontejner"), "Kontejner", S(r, "kontejner"), S(r, "tip"), S(r, "brodar"), "",
                           S(r, "polje"), DBNull.Value, "");
            _prikazTabele = true;
            _grid.DataSource = t;
            _grid.Columns["Kljuc"].Visible = false;
            if (roba.Length == 0) { _grid.Columns["Koleta"].Visible = false; _grid.Columns["JM"].Visible = false; _grid.Columns["Vlasnik robe"].Visible = false; }
            if (!objekat) _grid.Columns["Polje"].Visible = false;
            _grid.Columns["Koleta"].DefaultCellStyle.Format = "N2";
            _grid.ClearSelection();
            if (vrsta != null && kljuc != null)
                foreach (DataGridViewRow gr in _grid.Rows)
                    if ((string)gr.Cells["Kljuc"].Value == vrsta + ":" + kljuc)
                    {
                        gr.Selected = true;
                        _grid.FirstDisplayedScrollingRowIndex = gr.Index;
                        break;
                    }
            _prikazTabele = false;

            Dugmad(polje && S(e, "polje").Length > 0, tip != "DEKOR" && oblik != "ZONA" && oblik != "LINIJA" || polje || objekat, false);
            _btnPovezi.Text = polje || objekat ? "Promeni vezu" : "Poveži polje";
            ThemeHelper.SirinaPoTekstu(_btnPovezi);
            RasporediDugmad();
        }

        bool _prikazTabele;

        // M3D-06: roba na poljima koja nemaju element (kad ništa nije izabrano)
        void PrikaziVanMape()
        {
            if (_izabranElement != 0) Posalji(new { tip = "izaberi", elementId = (int?)null });
            _izabranElement = 0;
            _lblNaslov.Text = "Roba van mape";
            DataTable van = _ds != null && _ds.Tables.Count > 4 ? _ds.Tables[4] : null;
            _lblOpis.Text = _planId == 0
                ? "Plan još nije uvezen. Na traci izaberite „Početni uvoz“."
                : "Polja sa kontejnerima, paletama ili robom iz stanja lagera koja nemaju element na mapi. Klik na element mape prikazuje njegov sadržaj; dupli klik približava.";
            _lblZbir.Text = van == null || van.Rows.Count == 0 ? "Sva roba je na mapi" : "Polja van mape: " + van.Rows.Count;
            var t = new DataTable();
            t.Columns.Add("Polje");
            t.Columns.Add("Naziv");
            t.Columns.Add("Kontejnera", typeof(int));
            t.Columns.Add("Paleta", typeof(int));
            t.Columns.Add("Roba koleta", typeof(decimal));
            if (van != null)
                foreach (DataRow r in van.Rows)
                    t.Rows.Add(S(r, "polje"), S(r, "naziv"), Convert.ToInt32(r["kontejnera"]), Convert.ToInt32(r["paleta"]),
                               van.Columns.Contains("koleta") && !r.IsNull("koleta") ? Convert.ToDecimal(r["koleta"]) : 0m);
            _prikazTabele = true;
            _grid.DataSource = t;
            _grid.ClearSelection();
            _prikazTabele = false;
            Dugmad(false, false, _planId > 0);
        }

        // red u tabeli → jedinica istaknuta na sceni
        void IstakniIzTabele()
        {
            if (_prikazTabele || _izabranElement == 0 || _grid.CurrentRow == null || !_grid.Columns.Contains("Kljuc")) return;
            string k = Convert.ToString(_grid.CurrentRow.Cells["Kljuc"].Value);
            if (k.Length < 3) return;
            Posalji(new
            {
                tip = "fokus",
                kontejneri = k.StartsWith("K:") ? new[] { k.Substring(2) } : new string[0],
                palete = k.StartsWith("P:") ? new[] { k.Substring(2) } : new string[0]
            });
        }

        // ------------------------------------------------------------------ dugmad (iste forme kao 2D mapa)
        string IzabranoPolje()
        {
            return S(Element(_izabranElement), "polje");
        }

        void OtvoriKontejnerTekuce()
        {
            string polje = IzabranoPolje();
            if (polje.Length == 0) return;
            var otvorena = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Name == "frmKontejnerTekuce");
            if (otvorena != null) { otvorena.WindowState = FormWindowState.Normal; otvorena.Activate(); return; }
            new Uvoz.frmKontejnerTekuce(polje).Show();
        }

        void OtvoriInterniPrenos()
        {
            string polje = IzabranoPolje();
            if (polje.Length > 0) new TerminalMap.frmRN12InterniPrenos(polje).Show();
        }

        void OtvoriPoziciju()
        {
            DataRow e = Element(_izabranElement);
            if (e == null || e.IsNull("skladistaId")) return;
            var otvorena = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Name == "frmDefinisiPoziciju");
            if (otvorena != null) { otvorena.WindowState = FormWindowState.Normal; otvorena.Activate(); return; }
            new Tehnologija.frmDefinisiPoziciju(Convert.ToInt32(e["skladistaId"])).Show();
        }

        void PoveziPolje()
        {
            DataRow e = Element(_izabranElement);
            if (e == null) return;
            int? polje = e.IsNull("skladistaId") ? (int?)null : Convert.ToInt32(e["skladistaId"]);
            int? objekat = e.IsNull("objekatId") ? (int?)null : Convert.ToInt32(e["objekatId"]);
            try
            {
                using (var dlg = new Mapa3DPoveziDlg(_izabranElement, S(e, "oznaka"), polje, objekat))
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    Mapa3DPodaci.Povezi(_izabranElement, dlg.SkladistaID, dlg.ObjekatID);
                }
                UcitajScenu();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, "Poveži polje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        void PoljaBezElementa()
        {
            try
            {
                DataTable t = Mapa3DPodaci.PoljaBezElementa();
                string opis = t.Rows.Count == 0
                    ? "Svako aktivno polje ima element na mapi (direktno ili preko objekta)."
                    : "Aktivnih polja bez elementa: " + t.Rows.Count + ". Uparuju se klikom na element mape i dugmetom „Poveži polje“.";
                using (var dlg = new Mapa3DTabelaDlg("Polja bez elementa", opis, t))
                    dlg.ShowDialog(this);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
