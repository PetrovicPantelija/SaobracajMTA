using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Mapa3D
{
    // Svojstva elementa mape (faza 3): oznaka, tip, veza sa poljem ili objektom, mreža (redova × mesta × nivoa), sloj.
    // Novi element dobija položaj iz nacrtanog pravougaonika; dijalog ne piše u bazu, to radi uređivač.
    public class Mapa3DElementDlg : Form
    {
        readonly TextBox _txtOznaka = new TextBox();
        readonly ComboBox _cbTip = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        readonly TextBox _txtFilter = new TextBox();
        readonly CheckBox _chkBezVeze = new CheckBox { Text = "Bez veze (dekor, zona, kolosek)", AutoSize = true };
        readonly DataGridView _grid = Mapa3DFRM.NovaTabela();
        readonly NumericUpDown _numRedova = Broj(0, 99), _numMesta = Broj(0, 99), _numNivo = Broj(0, 9), _numSloj = Broj(0, 9);
        readonly TextBox _txtNapomena = new TextBox();
        readonly DataTable _veze;
        string _predlogOznake = "";

        public Mapa3DElementPodaci Element { get; }

        public Mapa3DElementDlg(Mapa3DElementPodaci element)
        {
            Element = element;
            bool nov = !element.ID.HasValue;
            Text = nov ? "Novi element mape" : "Element " + element.Oznaka;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(860, 680);
            MinimizeBox = false;
            ShowIcon = false;

            var lblNaslov = new Label { Text = nov ? "Novi element" : "Element " + element.Oznaka, AutoSize = true, Location = new Point(20, 16) };
            Controls.Add(lblNaslov);
            Polje("Oznaka na mapi", _txtOznaka, 20, 60, 200);
            Polje("Tip", _cbTip, 236, 60, 220);
            Polje("Redova", _numRedova, 472, 60, 70);
            Polje("Mesta", _numMesta, 556, 60, 70);
            Polje("Max nivo", _numNivo, 640, 60, 70);
            Polje("Sloj", _numSloj, 724, 60, 70);
            Controls.Add(new Label
            {
                Text = "0 = automatska mreža po broju jedinica. Sloj 0 je podloga (zona); viši sloj ima prednost pri kliku.",
                Location = new Point(472, 108), Size = new Size(340, 36)
            });

            Polje("Veza: polje ili objekat bez elementa", _txtFilter, 20, 140, 300);
            _chkBezVeze.Location = new Point(340, 161);
            Controls.Add(_chkBezVeze);
            _grid.SetBounds(20, 192, 804, 300);
            _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(_grid);
            Polje("Napomena", _txtNapomena, 20, 504, 804);
            _txtNapomena.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            foreach (Control c in Controls)
                if (c is Label l && l.Text == "Napomena") l.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

            var btnSacuvaj = new Button { Text = "Sačuvaj", Tag = "primary", Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            var btnOtkazi = new Button { Text = "Otkaži", DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            btnOtkazi.SetBounds(616, 584, 100, SavaTheme.ButtonHeight);
            btnSacuvaj.SetBounds(724, 584, 100, SavaTheme.ButtonHeight);
            Controls.AddRange(new Control[] { btnOtkazi, btnSacuvaj });
            CancelButton = btnOtkazi;

            DataTable tipovi = Mapa3DPodaci.Tipovi();
            _cbTip.DisplayMember = "Naziv";
            _cbTip.ValueMember = "ID";
            _cbTip.DataSource = tipovi;
            if (element.TipID > 0) _cbTip.SelectedValue = element.TipID;
            else
            {
                var polje = tipovi.Select("Oznaka = 'POLJE'").FirstOrDefault();
                if (polje != null) _cbTip.SelectedValue = polje["ID"];
            }

            _txtOznaka.Text = element.Oznaka ?? "";
            _numRedova.Value = element.Redova ?? 0;
            _numMesta.Value = element.Mesta ?? 0;
            _numNivo.Value = element.MaxNivo ?? 0;
            _numSloj.Value = element.Sloj;
            _txtNapomena.Text = element.Napomena ?? "";
            _chkBezVeze.Checked = !nov && !element.SkladistaID.HasValue && !element.ObjekatID.HasValue;

            _veze = Mapa3DPodaci.ZaUparivanje(element.ID ?? 0);
            _grid.DataSource = _veze.DefaultView;
            _txtFilter.TextChanged += (s, e) => Filtriraj();
            _chkBezVeze.CheckedChanged += (s, e) => _grid.Enabled = !_chkBezVeze.Checked;
            _grid.SelectionChanged += (s, e) => PredloziOznaku();
            btnSacuvaj.Click += (s, e) => Sacuvaj();
            Shown += (s, e) =>
            {
                if (_grid.Columns.Contains("ID")) _grid.Columns["ID"].Visible = false;
                IzaberiTrenutnu();
                _grid.Enabled = !_chkBezVeze.Checked;
                _txtOznaka.Focus();
            };

            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblNaslov.ForeColor = SavaTheme.Text;
        }

        static NumericUpDown Broj(int min, int max)
        {
            return new NumericUpDown { Minimum = min, Maximum = max, TextAlign = HorizontalAlignment.Right };
        }

        void Polje(string oznaka, Control polje, int x, int y, int sirina)
        {
            Controls.Add(new Label { Text = oznaka, AutoSize = true, Location = new Point(x, y) });
            polje.SetBounds(x, y + 20, sirina, polje.Height);
            Controls.Add(polje);
        }

        void Filtriraj()
        {
            string t = _txtFilter.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            _veze.DefaultView.RowFilter = t.Length == 0 ? "" :
                string.Format("Oznaka LIKE '%{0}%' OR Naziv LIKE '%{0}%' OR Objekat LIKE '%{0}%' OR Lokacija LIKE '%{0}%'", t);
        }

        void IzaberiTrenutnu()
        {
            string vrsta = Element.SkladistaID.HasValue ? "Polje" : Element.ObjekatID.HasValue ? "Objekat" : null;
            int id = Element.SkladistaID ?? Element.ObjekatID ?? 0;
            _grid.ClearSelection();
            foreach (DataGridViewRow r in _grid.Rows)
            {
                var red = ((DataRowView)r.DataBoundItem).Row;
                if (vrsta != null && (string)red["Vrsta"] == vrsta && Convert.ToInt32(red["ID"]) == id)
                {
                    r.Selected = true;
                    _grid.CurrentCell = r.Cells[_grid.Columns.GetFirstColumn(DataGridViewElementStates.Visible).Index];
                    break;
                }
            }
        }

        // oznaka se predlaže iz izabranog polja dok je korisnik nije sam menjao
        void PredloziOznaku()
        {
            var red = Izabrano();
            if (red == null) return;
            string o = Convert.ToString(red["Oznaka"]).Trim();
            if (_txtOznaka.Text.Trim().Length == 0 || _txtOznaka.Text == _predlogOznake)
            {
                _txtOznaka.Text = o;
                _predlogOznake = o;
            }
        }

        DataRow Izabrano()
        {
            if (_chkBezVeze.Checked || _grid.SelectedRows.Count == 0) return null;
            return (_grid.SelectedRows[0].DataBoundItem as DataRowView)?.Row;
        }

        void Sacuvaj()
        {
            if (_txtOznaka.Text.Trim().Length == 0)
            {
                MessageBox.Show(this, "Unesite oznaku elementa (natpis na mapi).", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                _txtOznaka.Focus();
                return;
            }
            if (_cbTip.SelectedValue == null)
            {
                MessageBox.Show(this, "Izaberite tip elementa.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var red = Izabrano();
            if (red == null && !_chkBezVeze.Checked)
            {
                MessageBox.Show(this, "Izaberite polje ili objekat iz liste, ili označite „Bez veze“.", Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Element.Oznaka = _txtOznaka.Text.Trim();
            Element.TipID = Convert.ToInt32(_cbTip.SelectedValue);
            Element.SkladistaID = red != null && (string)red["Vrsta"] == "Polje" ? Convert.ToInt32(red["ID"]) : (int?)null;
            Element.ObjekatID = red != null && (string)red["Vrsta"] == "Objekat" ? Convert.ToInt32(red["ID"]) : (int?)null;
            Element.Redova = _numRedova.Value > 0 ? (byte)_numRedova.Value : (byte?)null;
            Element.Mesta = _numMesta.Value > 0 ? (byte)_numMesta.Value : (byte?)null;
            Element.MaxNivo = _numNivo.Value > 0 ? (byte)_numNivo.Value : (byte?)null;
            Element.Sloj = (byte)_numSloj.Value;
            Element.Napomena = _txtNapomena.Text.Trim();
            DialogResult = DialogResult.OK;
        }
    }

    // Niz polja (faza 3): od izabranog elementa pravi elemente prefiks+broj (npr. V1–V36) sa korakom u pikselima.
    // Element se vezuje za polje sa istom oznakom (SkNaziv bez razmaka) samo kad je takvo polje jedno i nema element.
    public class Mapa3DNizDlg : Form
    {
        readonly TextBox _txtPrefiks = new TextBox();
        readonly NumericUpDown _numOd = new NumericUpDown { Minimum = 0, Maximum = 999, TextAlign = HorizontalAlignment.Right };
        readonly NumericUpDown _numDo = new NumericUpDown { Minimum = 0, Maximum = 999, TextAlign = HorizontalAlignment.Right };
        readonly NumericUpDown _numDx = new NumericUpDown { Minimum = -2000, Maximum = 2000, DecimalPlaces = 1, TextAlign = HorizontalAlignment.Right };
        readonly NumericUpDown _numDy = new NumericUpDown { Minimum = -2000, Maximum = 2000, DecimalPlaces = 1, TextAlign = HorizontalAlignment.Right };
        readonly TextBox _txtSufiks = new TextBox();

        public string Prefiks => _txtPrefiks.Text.Trim();
        public string Sufiks => _txtSufiks.Text.Trim();
        public int Od => (int)_numOd.Value;
        public int Do => (int)_numDo.Value;
        public decimal KorakX => _numDx.Value;
        public decimal KorakY => _numDy.Value;

        public Mapa3DNizDlg(string oznakaPolaznog, decimal sirina, decimal visina)
        {
            Text = "Niz polja";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(560, 330);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            ShowIcon = false;

            var lblOpis = new Label
            {
                Text = "Polazni element: " + oznakaPolaznog + ". Novi elementi imaju njegovu veličinu i tip, a pomeraju se za korak od prethodnog. " +
                       "Element sa oznakom polaznog se preskače.",
                Location = new Point(20, 16), Size = new Size(500, 54)
            };
            Controls.Add(lblOpis);
            Polje("Prefiks", _txtPrefiks, 20, 76, 110);
            Polje("Od broja", _numOd, 146, 76, 80);
            Polje("Do broja", _numDo, 242, 76, 80);
            Polje("Sufiks", _txtSufiks, 338, 76, 110);
            Polje("Korak X (px)", _numDx, 20, 136, 110);
            Polje("Korak Y (px)", _numDy, 146, 136, 110);

            // predlog iz oznake polaznog elementa: „V1“ → prefiks V, od 1; korak = širina (niz udesno)
            string o = (oznakaPolaznog ?? "").Trim();
            int i = o.Length;
            while (i > 0 && char.IsDigit(o[i - 1])) i--;
            _txtPrefiks.Text = o.Substring(0, i);
            int broj;
            if (int.TryParse(o.Substring(i), out broj)) { _numOd.Value = Math.Min(999, broj); _numDo.Value = Math.Min(999, broj + 9); }
            _numDx.Value = Math.Min(2000, Math.Round(sirina, 1));

            var btnNapravi = new Button { Text = "Napravi niz", Tag = "primary" };
            var btnOtkazi = new Button { Text = "Otkaži", DialogResult = DialogResult.Cancel };
            btnOtkazi.SetBounds(306, 236, 100, SavaTheme.ButtonHeight);
            btnNapravi.SetBounds(414, 236, 110, SavaTheme.ButtonHeight);
            Controls.AddRange(new Control[] { btnOtkazi, btnNapravi });
            CancelButton = btnOtkazi;
            btnNapravi.Click += (s, e) =>
            {
                if (Do < Od || (KorakX == 0 && KorakY == 0))
                {
                    MessageBox.Show(this, "„Do broja“ mora biti veći ili jednak „Od broja“, a korak različit od nule.", Text,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (Do - Od >= 200)
                {
                    MessageBox.Show(this, "Najviše 200 elemenata u jednom nizu.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DialogResult = DialogResult.OK;
            };
            ThemeHelper.Apply(this);
        }

        void Polje(string oznaka, Control polje, int x, int y, int sirina)
        {
            Controls.Add(new Label { Text = oznaka, AutoSize = true, Location = new Point(x, y) });
            polje.SetBounds(x, y + 20, sirina, polje.Height);
            Controls.Add(polje);
        }
    }

    // Raspored pozicija polja (faza 5): red, mesto i nivo za svaku poziciju iz šifarnika Pozicija.
    // Kontejner sa pozicijom se na 3D mapi crta na tom mestu; palete i dalje stoje po polju.
    public class Mapa3DPozicijeDlg : Form
    {
        readonly DataTable _t;
        readonly DataGridView _grid = Mapa3DFRM.NovaTabela();
        readonly int _redova, _mesta;

        public Mapa3DPozicijeDlg(int skladistaId, string oznakaPolja, int? redova, int? mesta)
        {
            Text = "Pozicije polja " + oznakaPolja;
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(760, 600);
            MinimizeBox = false;
            ShowIcon = false;

            var lblNaslov = new Label { Text = "Pozicije polja " + oznakaPolja, AutoSize = true, Location = new Point(20, 16) };
            var lblOpis = new Label
            {
                Text = "Red se broji od gornje ivice polja na planu, mesto od leve. Prazan red briše raspored pozicije. " +
                       "„Rasporedi redom“ popunjava pozicije bez rasporeda po mreži polja.",
                Location = new Point(20, 52), Size = new Size(704, 40),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _grid.ReadOnly = false;
            _grid.EditMode = DataGridViewEditMode.EditOnEnter;
            _grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
            _grid.SetBounds(20, 100, 704, 396);
            _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            var btnRedom = new Button { Text = "Rasporedi redom", Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            var btnSacuvaj = new Button { Text = "Sačuvaj", Tag = "primary", Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            var btnOtkazi = new Button { Text = "Otkaži", DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            btnRedom.SetBounds(20, 512, 150, SavaTheme.ButtonHeight);
            btnOtkazi.SetBounds(516, 512, 100, SavaTheme.ButtonHeight);
            btnSacuvaj.SetBounds(624, 512, 100, SavaTheme.ButtonHeight);
            Controls.AddRange(new Control[] { lblNaslov, lblOpis, _grid, btnRedom, btnOtkazi, btnSacuvaj });
            CancelButton = btnOtkazi;

            _t = Mapa3DPodaci.PozicijePolja(skladistaId);
            _grid.DataSource = _t;
            _redova = redova ?? 0;
            _mesta = mesta ?? 0;
            _grid.DataBindingComplete += (s, e) =>
            {
                foreach (DataGridViewColumn c in _grid.Columns)
                    c.ReadOnly = !(c.Name == "Red" || c.Name == "Mesto" || c.Name == "Nivo");
                if (_grid.Columns.Contains("ID")) _grid.Columns["ID"].Visible = false;
            };
            _grid.DataError += (s, e) =>
            {
                MessageBox.Show(this, "Red, mesto i nivo su celi brojevi od 1 do 255.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                e.Cancel = true;
            };
            btnRedom.Click += (s, e) => RasporediRedom();
            btnSacuvaj.Click += (s, e) => Sacuvaj();

            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblNaslov.ForeColor = SavaTheme.Text;
            lblOpis.ForeColor = SavaTheme.Text;
        }

        // pozicije bez rasporeda dobijaju prva slobodna mesta: red po red, pa sledeći nivo
        void RasporediRedom()
        {
            _grid.EndEdit();
            int n = _t.Rows.Count;
            if (n == 0) return;
            int mesta = _mesta > 0 ? _mesta : Math.Max(1, (int)Math.Ceiling(Math.Sqrt(n)));
            int redova = _redova > 0 ? _redova : Math.Max(1, (int)Math.Ceiling(n / (double)mesta));
            var zauzeto = new HashSet<string>(_t.AsEnumerable().Where(r => !r.IsNull("Red") && !r.IsNull("Mesto"))
                .Select(r => r["Red"] + "." + r["Mesto"] + "." + (r.IsNull("Nivo") ? 1 : r["Nivo"])));
            int i = 0;
            foreach (DataRow r in _t.Rows)
            {
                if (!r.IsNull("Red") && !r.IsNull("Mesto")) continue;
                while (true)
                {
                    int nivo = i / (redova * mesta) + 1, red = i / mesta % redova + 1, mesto = i % mesta + 1;
                    i++;
                    if (nivo > 255) return;
                    if (!zauzeto.Add(red + "." + mesto + "." + nivo)) continue;
                    r["Red"] = red; r["Mesto"] = mesto; r["Nivo"] = nivo;
                    break;
                }
            }
        }

        void Sacuvaj()
        {
            _grid.EndEdit();
            var lista = new List<Tuple<int, int?, int?, int?>>();
            foreach (DataRow r in _t.Rows)
            {
                if (r.RowState == DataRowState.Unchanged) continue;
                int? red = r.IsNull("Red") ? (int?)null : Convert.ToInt32(r["Red"]);
                int? mesto = r.IsNull("Mesto") ? (int?)null : Convert.ToInt32(r["Mesto"]);
                int? nivo = r.IsNull("Nivo") ? (int?)null : Convert.ToInt32(r["Nivo"]);
                if (new[] { red, mesto, nivo }.Any(v => v.HasValue && (v < 1 || v > 255)))
                {
                    MessageBox.Show(this, "Pozicija " + r["Oznaka"] + ": red, mesto i nivo su brojevi od 1 do 255.", Text,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (red.HasValue != mesto.HasValue)
                {
                    MessageBox.Show(this, "Pozicija " + r["Oznaka"] + ": unesite i red i mesto, ili obrišite oba.", Text,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                lista.Add(Tuple.Create(Convert.ToInt32(r["ID"]), red, mesto, nivo));
            }
            try
            {
                if (lista.Count > 0) Mapa3DPodaci.PozicijeSnimi(lista);
                DialogResult = DialogResult.OK;
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show(this, "Raspored nije sačuvan.\n\n" + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
