using Saobracaj.Theme;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Mapa3D
{
    // Šifarnik Polja (frmSkladista): dugme „3D mapa“ povezuje izabrano polje sa elementom 3D mape
    // ili otvara mapu na tom polju. Menja samo Mapa3DElement (sp_Mapa3D_ElementPovezi); polje se ne dira.
    public static class Mapa3DPoljeVeza
    {
        // dugme na kraj grupe sa „Osveži“ (kao „Pregled“) i stavka u meniju zaglavlja
        public static void DodajDugme(Form forma, Panel panelHeader, ToolStrip meniHeader, Func<int> izabranoPolje)
        {
            var dugme = new Button { Text = "3D mapa" };
            dugme.Click += (s, e) => Otvori(forma, izabranoPolje());
            Control grupa = Grupa(panelHeader, "Osveži") ?? Grupa(panelHeader, "Refresh") ?? panelHeader;
            TrackModal.Sifarnici.SifarnikTema.DodajNaKraj(grupa, dugme);

            var stavka = new ToolStripButton("3D mapa") { DisplayStyle = ToolStripItemDisplayStyle.Text };
            stavka.Click += (s, e) => Otvori(forma, izabranoPolje());
            meniHeader.Items.Add(stavka);
        }

        static Control Grupa(Control koren, string tekst)
        {
            foreach (Control c in koren.Controls)
            {
                if (c is Button && c.Text == tekst) return koren;
                Control n = Grupa(c, tekst);
                if (n != null) return n;
            }
            return null;
        }

        static void Otvori(Form forma, int skladistaId)
        {
            if (skladistaId <= 0)
            {
                MessageBox.Show(forma, "Izaberite polje u tabeli.", "3D mapa", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                if (!Mapa3DPodaci.Postoji())
                {
                    MessageBox.Show(forma, "U bazi nema tabela 3D mape. Pokrenite skriptu Mapa3D_2026_12.sql.", "3D mapa",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                using (var dlg = new Mapa3DPoljeDlg(skladistaId))
                {
                    if (dlg.ShowDialog(forma) == DialogResult.Yes)
                        OtvoriMapu(forma, dlg.PlanID, skladistaId);
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(forma, ex.Message, "3D mapa", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // 3D mapa otvorena na polju (u glavnom prozoru kao ostale forme, inače kao poseban prozor)
        public static void OtvoriMapu(Form forma, int planId, int skladistaId)
        {
            Func<Form> nova = () => new Mapa3DFRM(planId) { FokusSkladistaID = skladistaId };
            var main = forma.TopLevelControl as NewMain;
            if (main != null) main.OtvoriFormuBezPrava(nova);
            else nova().Show();
        }
    }

    // Izbor elementa 3D mape za polje: slobodni elementi svih planova i trenutni element polja
    public class Mapa3DPoljeDlg : Form
    {
        readonly int _skladistaId;
        readonly DataTable _podaci;
        readonly DataGridView _grid = Mapa3DFRM.NovaTabela();
        readonly TextBox _txtFilter = new TextBox();
        readonly int? _trenutni;
        readonly int _trenutniPlan;

        public int PlanID { get; private set; }

        public Mapa3DPoljeDlg(int skladistaId)
        {
            _skladistaId = skladistaId;
            DataRow polje = Mapa3DPodaci.Tabela("SELECT RTRIM(SkNaziv) AS SkNaziv, RTRIM(Naziv) AS Naziv FROM dbo.Skladista WHERE ID = @s",
                new SqlParameter("@s", skladistaId)).AsEnumerable().FirstOrDefault();
            string skNaziv = polje == null ? "" : Convert.ToString(polje["SkNaziv"]);
            DataRow el = Mapa3DPodaci.ElementPolja(skladistaId);
            if (el != null) { _trenutni = Convert.ToInt32(el["ID"]); _trenutniPlan = Convert.ToInt32(el["PlanID"]); }

            Text = "3D mapa: polje " + skNaziv;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(820, 620);
            MinimizeBox = false;
            ShowIcon = false;

            var lblNaslov = new Label { Text = "Polje " + skNaziv + (polje != null && Convert.ToString(polje["Naziv"]) != skNaziv ? " – " + polje["Naziv"] : ""),
                                        AutoSize = true, Location = new Point(20, 16) };
            var lblStanje = new Label
            {
                Text = el == null ? "Polje nema element na 3D mapi. Izaberite element i kliknite „Poveži“."
                                  : "Polje je na 3D mapi: element " + el["Oznaka"] + " (" + el["PlanNaziv"] + ").",
                Location = new Point(20, 50), Size = new Size(764, 22),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            var lblFilter = new Label { Text = "Pretraga elementa", AutoSize = true, Location = new Point(20, 80) };
            _txtFilter.SetBounds(20, 99, 320, _txtFilter.Height);
            var lblOpis = new Label
            {
                Text = "Lista sadrži elemente bez veze i element ovog polja. Element se crta na „Početnom uvozu“ 3D mape.",
                Location = new Point(360, 96), Size = new Size(424, 40), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _grid.SetBounds(20, 140, 764, 376);
            _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            var btnPovezi = new Button { Text = "Poveži", Tag = "primary", Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            var btnUkloni = new Button { Text = "Ukloni vezu", Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Enabled = el != null };
            var btnMapa = new Button { Text = "Prikaži na mapi", Anchor = AnchorStyles.Bottom | AnchorStyles.Left, Enabled = el != null };
            var btnOtkazi = new Button { Text = "Otkaži", DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            Controls.AddRange(new Control[] { lblNaslov, lblStanje, lblFilter, _txtFilter, lblOpis, _grid, btnUkloni, btnMapa, btnOtkazi, btnPovezi });
            CancelButton = btnOtkazi;

            _podaci = Mapa3DPodaci.ElementiZaPolje(skladistaId);
            _grid.DataSource = _podaci.DefaultView;
            _txtFilter.TextChanged += (s, e) => Filtriraj();
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Povezi(); };
            btnPovezi.Click += (s, e) => Povezi();
            btnUkloni.Click += (s, e) =>
            {
                Mapa3DPodaci.Povezi(_trenutni.Value, null, null);
                DialogResult = DialogResult.OK;
            };
            btnMapa.Click += (s, e) => { PlanID = _trenutniPlan; DialogResult = DialogResult.Yes; };
            Shown += (s, e) =>
            {
                // izabran trenutni element polja, inače predlog po oznaci (SkNaziv bez razmaka)
                string kljuc = skNaziv.Replace(" ", "");
                foreach (DataGridViewRow r in _grid.Rows)
                {
                    var red = ((DataRowView)r.DataBoundItem).Row;
                    bool ovaj = _trenutni.HasValue ? Convert.ToInt32(red["ID"]) == _trenutni.Value
                        : string.Equals(Convert.ToString(red["Oznaka"]).Replace(" ", ""), kljuc, StringComparison.OrdinalIgnoreCase);
                    if (ovaj) { _grid.CurrentCell = r.Cells["Oznaka"]; r.Selected = true; break; }
                }
                _txtFilter.Focus();
            };

            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblNaslov.ForeColor = SavaTheme.Text;
            foreach (var l in new[] { lblStanje, lblOpis }) { l.Font = SavaTheme.FieldFont; l.ForeColor = SavaTheme.Text; }
            int y = 532;
            SavaForme.RedDugmadi(20, y, btnUkloni, btnMapa);
            btnPovezi.SetBounds(784 - 100, y, 100, SavaTheme.ButtonHeight);
            btnOtkazi.SetBounds(btnPovezi.Left - 108, y, 100, SavaTheme.ButtonHeight);
            if (_grid.Columns.Contains("ID")) _grid.Columns["ID"].Visible = false;
        }

        void Filtriraj()
        {
            string t = _txtFilter.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            _podaci.DefaultView.RowFilter = t.Length == 0 ? "" :
                string.Format("Oznaka LIKE '%{0}%' OR [Plan] LIKE '%{0}%' OR Tip LIKE '%{0}%' OR Napomena LIKE '%{0}%'", t);
        }

        void Povezi()
        {
            if (_grid.CurrentRow == null)
            {
                MessageBox.Show(this, "Izaberite element mape.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            int elementId = Convert.ToInt32(((DataRowView)_grid.CurrentRow.DataBoundItem).Row["ID"]);
            try
            {
                if (_trenutni.HasValue && _trenutni.Value != elementId)
                    Mapa3DPodaci.Povezi(_trenutni.Value, null, null);   // polje ima najviše jedan element (M3D-01)
                Mapa3DPodaci.Povezi(elementId, _skladistaId, null);
                DialogResult = DialogResult.OK;
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
