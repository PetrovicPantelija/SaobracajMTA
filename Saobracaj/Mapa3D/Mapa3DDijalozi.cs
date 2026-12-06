using Saobracaj.Theme;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.Mapa3D
{
    // Tabela sa opisom (izveštaj uvoza, polja bez elementa); stil Sava, samo čitanje.
    public class Mapa3DTabelaDlg : Form
    {
        public Mapa3DTabelaDlg(string naslov, string opis, DataTable podaci)
        {
            Text = naslov;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(900, 600);
            MinimizeBox = false;
            ShowIcon = false;

            var lblNaslov = new Label { Text = naslov, AutoSize = true, Location = new Point(20, 16) };
            var lblOpis = new Label { Text = opis, Location = new Point(20, 52), Size = new Size(840, 40),
                                      Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var grid = Mapa3DFRM.NovaTabela();
            grid.SetBounds(20, 100, 844, 396);
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            grid.DataSource = podaci;
            var btnZatvori = new Button { Text = "Zatvori", Tag = "primary", DialogResult = DialogResult.OK,
                                          Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            btnZatvori.SetBounds(764, 512, 100, SavaTheme.ButtonHeight);
            Controls.AddRange(new Control[] { lblNaslov, lblOpis, grid, btnZatvori });
            AcceptButton = btnZatvori;
            CancelButton = btnZatvori;

            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblNaslov.ForeColor = SavaTheme.Text;
            lblOpis.ForeColor = SavaTheme.Text;
            lblOpis.Font = SavaTheme.FieldFont;
        }
    }

    // Ručno uparivanje elementa mape sa poljem ili objektom (menja samo Mapa3DElement)
    public class Mapa3DPoveziDlg : Form
    {
        readonly DataTable _podaci;
        readonly DataGridView _grid;
        readonly TextBox _txtFilter;

        public int? SkladistaID { get; private set; }
        public int? ObjekatID { get; private set; }

        public Mapa3DPoveziDlg(int elementId, string oznakaElementa, int? trenutnoPolje, int? trenutniObjekat)
        {
            Text = "Poveži polje";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(820, 620);
            MinimizeBox = false;
            ShowIcon = false;

            var lblNaslov = new Label { Text = "Element " + oznakaElementa, AutoSize = true, Location = new Point(20, 16) };
            var lblFilter = new Label { Text = "Pretraga", AutoSize = true, Location = new Point(20, 58) };
            _txtFilter = new TextBox { Location = new Point(20, 78), Width = 320 };
            var lblOpis = new Label
            {
                Text = "Lista sadrži polja i objekte koji još nemaju element na mapi. Veza ne menja šifarnik polja.",
                Location = new Point(360, 80), Size = new Size(420, 40),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _grid = Mapa3DFRM.NovaTabela();
            _grid.SetBounds(20, 120, 764, 396);
            _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            var btnPovezi = new Button { Text = "Poveži", Tag = "primary", Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            var btnUkloni = new Button { Text = "Ukloni vezu", Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            var btnOtkazi = new Button { Text = "Otkaži", DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            btnUkloni.SetBounds(20, 532, 120, SavaTheme.ButtonHeight);
            btnOtkazi.SetBounds(576, 532, 100, SavaTheme.ButtonHeight);
            btnPovezi.SetBounds(684, 532, 100, SavaTheme.ButtonHeight);
            btnUkloni.Enabled = trenutnoPolje.HasValue || trenutniObjekat.HasValue;

            Controls.AddRange(new Control[] { lblNaslov, lblFilter, _txtFilter, lblOpis, _grid, btnUkloni, btnOtkazi, btnPovezi });
            CancelButton = btnOtkazi;

            _podaci = Mapa3DPodaci.ZaUparivanje(elementId);
            _grid.DataSource = _podaci.DefaultView;
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Povezi(); };
            _txtFilter.TextChanged += (s, e) => Filtriraj();
            btnPovezi.Click += (s, e) => Povezi();
            btnUkloni.Click += (s, e) =>
            {
                SkladistaID = null; ObjekatID = null;
                DialogResult = DialogResult.OK;
            };
            Shown += (s, e) =>
            {
                // trenutna veza je izabrana; inače predlog po oznaci elementa
                string vrsta = trenutnoPolje.HasValue ? "Polje" : trenutniObjekat.HasValue ? "Objekat" : null;
                int id = trenutnoPolje ?? trenutniObjekat ?? 0;
                foreach (DataGridViewRow r in _grid.Rows)
                {
                    var red = ((DataRowView)r.DataBoundItem).Row;
                    bool ovaj = vrsta != null
                        ? (string)red["Vrsta"] == vrsta && Convert.ToInt32(red["ID"]) == id
                        : string.Equals(Convert.ToString(red["Oznaka"]).Replace(" ", ""), oznakaElementa.Replace(" ", ""), StringComparison.OrdinalIgnoreCase);
                    if (ovaj)
                    {
                        r.Selected = true;
                        _grid.CurrentCell = r.Cells[0];
                        break;
                    }
                }
                _txtFilter.Focus();
            };

            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblNaslov.ForeColor = SavaTheme.Text;
            lblOpis.ForeColor = SavaTheme.Text;
            lblOpis.Font = SavaTheme.FieldFont;
            if (_grid.Columns.Contains("ID")) _grid.Columns["ID"].Visible = false;
        }

        void Filtriraj()
        {
            string t = _txtFilter.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            _podaci.DefaultView.RowFilter = t.Length == 0 ? "" :
                string.Format("Oznaka LIKE '%{0}%' OR Naziv LIKE '%{0}%' OR Objekat LIKE '%{0}%' OR Lokacija LIKE '%{0}%'", t);
        }

        void Povezi()
        {
            if (_grid.CurrentRow == null)
            {
                MessageBox.Show(this, "Izaberite polje ili objekat.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var red = ((DataRowView)_grid.CurrentRow.DataBoundItem).Row;
            int id = Convert.ToInt32(red["ID"]);
            if ((string)red["Vrsta"] == "Polje") { SkladistaID = id; ObjekatID = null; }
            else { ObjekatID = id; SkladistaID = null; }
            DialogResult = DialogResult.OK;
        }
    }
}
