using Saobracaj.Theme;
using Saobracaj.Zeleznicki.Podaci;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Zeleznicki.Forme
{
    // Lista: više stavki iz druge tabele (veza M:N, npr. grupe vrste aktivnosti); nije kolona glavne tabele
    public enum ZelTip { Tekst, Ceo, Decimalni, DaNe, Izbor, Veza, Datum, Lista, DatumVreme, Vreme }

    // Stavka liste izbora: vrednost u bazi i tekst na ekranu
    public class ZelIzbor
    {
        public readonly string Vrednost, Tekst;
        public ZelIzbor(string vrednost, string tekst) { Vrednost = vrednost; Tekst = tekst; }
        public override string ToString() { return Tekst; }
    }

    // Polje šifarnika: kolona tabele dbo.Zel*, oznaka i provera unosa (kao Amtegra BusinessMaps + CatalogPage)
    public class ZelPolje
    {
        public string Kolona;
        public string Oznaka;
        public ZelTip Tip = ZelTip.Tekst;
        public bool Obavezno;
        public int MaxDuzina;
        public decimal? Min, Max;
        public int Decimala = 3;
        public string[] Vrednosti;          // Izbor: dozvoljene vrednosti (prazno = NULL ako nije obavezno)
        public string[] Nazivi;             // Izbor: tekst na listi za svaku vrednost (prazno = vrednost)
        public string NazivPraznog = "";    // Izbor: tekst prazne stavke
        public string VezaUpit;             // Veza: SELECT ID, Naziv ...
        public string Napomena;             // tekst ispod polja
        public bool SamoPrikaz;             // vidi se, ne menja se iz forme
        public object Podrazumevano;        // vrednost za nov zapis
        public bool Siroko;                 // zauzima ceo red
        public bool Visered;                // Tekst u više redova
        public string ListaTabela, ListaVlasnik, ListaStavka;   // Lista: tabela veze, kolona zapisa, kolona stavke

        internal Control Kontrola;
        internal bool JeKolona { get { return Tip != ZelTip.Lista; } }
    }

    // Opis šifarnika: tabela, naslov, polja, upit za tabelu i dodatna provera
    public class ZelSifarnikOpis
    {
        public string Tabela;
        public string Naslov;
        public List<ZelPolje> Polja = new List<ZelPolje>();
        public string UpitSpiska;           // SELECT ID, ... (kolone za prikaz) FROM ... ; mora imati kolonu ID
        public Action<Dictionary<string, object>> Priprema;              // sređivanje vrednosti pre provere (npr. broj lokomotive)
        public Func<Dictionary<string, object>, int?, string> Provera;   // vrednosti, ID (null = nov) -> poruka ili null
        public bool SamoCitanje;
    }

    // Šifarnik modula Železnički transport: levo unos (Novi, Izmeni, Sačuvaj, Otkaži), desno spisak sa pretragom.
    // Isto ponašanje kao Amtegra CatalogPage: nema brisanja (zapis se isključuje poljem Aktivan), izmena proverava RowVersion.
    public class ZelSifarnikForma : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");

        readonly ZelSifarnikOpis opis;
        DataGridView dgv;
        TextBox txtPretraga;
        Label lblAudit, lblNaslov;
        Button btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnOsvezi;
        DataTable spisak;
        int? tekuciID;
        byte[] rowVersion;
        bool menjam, punim;

        public ZelSifarnikForma(ZelSifarnikOpis opis)
        {
            this.opis = opis;
            Text = opis.Naslov;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1200, 680);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            // Tema ne menja izgled onemogućenog glavnog dugmeta: Sačuvaj van izmene je sivo, ne plavo
            btnSacuvaj.EnabledChanged += (s, e) =>
            {
                btnSacuvaj.BackColor = btnSacuvaj.Enabled ? SavaTheme.Primary : SavaTheme.Line;
                btnSacuvaj.ForeColor = btnSacuvaj.Enabled ? Color.White : SavaTheme.Label;
            };
            Load += (s, e) => { Osvezi(null); Rezim(false); };
        }

        #region Izgled

        private void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnNovi = new Button { Text = "Novi", Height = 32 };
            btnIzmeni = new Button { Text = "Izmeni", Height = 32 };
            btnSacuvaj = new Button { Text = "Sačuvaj", Height = 32, Tag = "primary" };
            btnOtkazi = new Button { Text = "Otkaži", Height = 32 };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = opis.Naslov, AutoSize = true };
            foreach (var b in new[] { btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnOsvezi })
                traka.Controls.Add(b);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            foreach (var b in new[] { btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnOsvezi })
                ThemeHelper.SirinaPoTekstu(b);
            ThemeHelper.PoredjajLevo(traka, btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi, btnOsvezi);
            lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12);

            var podela = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1, SplitterWidth = 6 };

            // Levo: polja (dve kolone), audit
            var unos = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(20, 12, 12, 12) };
            lblAudit = new Label { AutoSize = true, Location = new Point(20, 12), ForeColor = SavaTheme.Label };
            unos.Controls.Add(lblAudit);
            int x0 = 20, sirina = 230, razmak = 16, y = 40, kol = 0, visinaReda = 0;
            foreach (var p in opis.Polja)
            {
                bool siroko = p.Siroko;
                if (siroko && kol == 1) { y += visinaReda; kol = 0; visinaReda = 0; }
                int x = x0 + kol * (sirina + razmak);
                int w = siroko ? sirina * 2 + razmak : sirina;
                int h = NapraviPolje(unos, p, x, y, w);
                visinaReda = Math.Max(visinaReda, h);
                if (siroko || kol == 1) { y += visinaReda; kol = 0; visinaReda = 0; }
                else kol = 1;
            }
            UnosPanel = unos;
            DnoUnosa = y + visinaReda;
            DesnaIvicaUnosa = x0 + 2 * sirina + razmak;
            podela.Panel1.Controls.Add(unos);

            // Desno: pretraga i spisak
            var desno = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 12, 20, 12) };
            var gore = new Panel { Dock = DockStyle.Top, Height = 40 };
            gore.Controls.Add(new Label { Text = "Pretraga", AutoSize = true, Location = new Point(0, 9) });
            txtPretraga = new TextBox { Location = new Point(64, 5), Width = 280 };
            gore.Controls.Add(txtPretraga);
            GornjiDeoSpiska = gore;
            dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
            desno.Controls.Add(dgv);
            desno.Controls.Add(gore);
            podela.Panel2.Controls.Add(desno);

            Controls.Add(podela);
            Controls.Add(traka);
            Shown += (s, e) => { try { podela.SplitterDistance = 2 * sirina + razmak + 60; } catch { } };

            btnNovi.Click += (s, e) => Novi();
            btnIzmeni.Click += (s, e) => { if (tekuciID.HasValue) Rezim(true); };
            btnSacuvaj.Click += (s, e) => Sacuvaj();
            btnOtkazi.Click += (s, e) => { Rezim(false); Prikazi(tekuciID); };
            btnOsvezi.Click += (s, e) => Osvezi(tekuciID);
            txtPretraga.TextChanged += (s, e) => Filtriraj();
            dgv.SelectionChanged += (s, e) =>
            {
                if (punim || menjam || dgv.CurrentRow == null)
                    return;
                Prikazi(Convert.ToInt32(dgv.CurrentRow.Cells["ID"].Value));
            };
            if (opis.SamoCitanje)
                foreach (var b in new[] { btnNovi, btnIzmeni, btnSacuvaj, btnOtkazi })
                    b.Visible = false;
        }

        private int NapraviPolje(Control roditelj, ZelPolje p, int x, int y, int w)
        {
            string oznaka = p.Oznaka + (p.Obavezno && p.Tip != ZelTip.DaNe ? " *" : "");
            Control c;
            int visina;
            if (p.Tip == ZelTip.DaNe)
            {
                c = new CheckBox { Text = oznaka, AutoSize = true, Location = new Point(x, y + 20) };
                roditelj.Controls.Add(c);
                visina = 50;
            }
            else
            {
                roditelj.Controls.Add(new Label { Text = oznaka, AutoSize = true, Location = new Point(x, y) });
                if (p.Tip == ZelTip.Izbor)
                {
                    var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                    if (!p.Obavezno) cb.Items.Add(new ZelIzbor("", p.NazivPraznog));
                    for (int i = 0; i < p.Vrednosti.Length; i++)
                        cb.Items.Add(new ZelIzbor(p.Vrednosti[i], p.Nazivi != null ? p.Nazivi[i] : p.Vrednosti[i]));
                    c = cb;
                }
                else if (p.Tip == ZelTip.Veza)
                {
                    var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
                    c = cb;
                }
                else if (p.Tip == ZelTip.Datum || p.Tip == ZelTip.DatumVreme)
                {
                    c = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = p.Tip == ZelTip.Datum ? "dd.MM.yyyy." : "dd.MM.yyyy. HH:mm", ShowCheckBox = !p.Obavezno };
                }
                else if (p.Tip == ZelTip.Lista)
                {
                    c = new CheckedListBox { CheckOnClick = true, IntegralHeight = false, Height = 120 };
                }
                else
                {
                    var t = new TextBox();
                    if (p.Tip == ZelTip.Vreme) t.MaxLength = 5;
                    if (p.MaxDuzina > 0) t.MaxLength = p.MaxDuzina;
                    if (p.Tip != ZelTip.Tekst) t.TextAlign = HorizontalAlignment.Right;
                    if (p.Visered) { t.Multiline = true; t.Height = 52; t.ScrollBars = ScrollBars.Vertical; }
                    c = t;
                }
                c.Location = new Point(x, y + 20);
                c.Width = w;
                roditelj.Controls.Add(c);
                visina = c.Height + 32;
            }
            if (!string.IsNullOrEmpty(p.Napomena))
            {
                var n = new Label { Text = p.Napomena, AutoSize = false, Width = w, Height = 32, Location = new Point(x, y + (p.Tip == ZelTip.DaNe ? 42 : c.Height + 26)), ForeColor = SavaTheme.Label, Font = new Font("Segoe UI", 8f) };
                roditelj.Controls.Add(n);
                visina += 30;
            }
            p.Kontrola = c;
            return visina;
        }

        #endregion

        #region Podaci

        private void PunjenjeVeza()
        {
            foreach (var p in opis.Polja.Where(p => p.Tip == ZelTip.Veza))
            {
                var cb = (ComboBox)p.Kontrola;
                var dt = ZelDb.Tabela(p.VezaUpit);
                var r = dt.NewRow();
                r[0] = DBNull.Value;
                r[1] = "";
                dt.Rows.InsertAt(r, 0);
                cb.DataSource = dt;
                cb.DisplayMember = dt.Columns[1].ColumnName;
                cb.ValueMember = dt.Columns[0].ColumnName;
            }
            foreach (var p in opis.Polja.Where(p => p.Tip == ZelTip.Lista))
            {
                var lb = (CheckedListBox)p.Kontrola;
                lb.Items.Clear();
                foreach (DataRow r in ZelDb.Tabela(p.VezaUpit).Rows)
                    lb.Items.Add(new ZelIzbor(Convert.ToString(r[0]), Convert.ToString(r[1])));
            }
        }

        bool vezeUcitane;

        // Proširenja za izvedene forme (npr. telegrami: prilozi i izbor prikaza)
        protected Panel UnosPanel;
        protected Panel GornjiDeoSpiska;
        protected int DnoUnosa, DesnaIvicaUnosa;
        protected int? TekuciID { get { return tekuciID; } }
        protected ZelSifarnikOpis Opis { get { return opis; } }
        protected virtual void Prikazan(int? id) { }
        protected void OsveziSpisak() { Osvezi(tekuciID); }

        private void Osvezi(int? izaberi)
        {
            try
            {
                if (!vezeUcitane)
                {
                    PunjenjeVeza();
                    vezeUcitane = true;
                }
                punim = true;
                spisak = ZelDb.Tabela(opis.UpitSpiska);
                dgv.DataSource = spisak.DefaultView;
                Filtriraj();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Podaci nisu učitani: " + ex.Message, opis.Naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                punim = false;
            }

            int? id = izaberi ?? (spisak.Rows.Count > 0 ? (int?)Convert.ToInt32(spisak.Rows[0]["ID"]) : null);
            IzaberiURedu(id);
            Prikazi(id);
        }

        private void Filtriraj()
        {
            if (spisak == null)
                return;
            string t = txtPretraga.Text.Trim().Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");
            if (t == "")
            {
                spisak.DefaultView.RowFilter = "";
                return;
            }
            var uslovi = spisak.Columns.Cast<DataColumn>()
                .Select(c => "CONVERT([" + c.ColumnName + "], 'System.String') LIKE '%" + t + "%'");
            spisak.DefaultView.RowFilter = string.Join(" OR ", uslovi);
        }

        private void IzaberiURedu(int? id)
        {
            if (!id.HasValue)
                return;
            punim = true;
            try
            {
                foreach (DataGridViewRow r in dgv.Rows)
                    if (Convert.ToInt32(r.Cells["ID"].Value) == id.Value)
                    {
                        dgv.CurrentCell = r.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                        break;
                    }
            }
            finally
            {
                punim = false;
            }
        }

        private void Prikazi(int? id)
        {
            tekuciID = id;
            rowVersion = null;
            if (opis.Polja.Count == 0)
                return;
            if (!id.HasValue)
            {
                Ocisti(false);
                lblAudit.Text = "";
                Prikazan(null);
                return;
            }
            try
            {
                string kolone = string.Join(", ", opis.Polja.Where(p => p.JeKolona).Select(p => "[" + p.Kolona + "]"));
                var dt = ZelDb.Tabela("SELECT " + kolone + ", CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion FROM dbo." + opis.Tabela + " WHERE ID = @ID",
                    ZelDb.Param("@ID", SqlDbType.Int, id.Value));
                if (dt.Rows.Count == 0)
                {
                    Ocisti(false);
                    return;
                }
                DataRow r = dt.Rows[0];
                foreach (var p in opis.Polja)
                {
                    if (p.JeKolona)
                        Postavi(p, r[p.Kolona]);
                    else
                        Postavi(p, ZelDb.Tabela("SELECT " + p.ListaStavka + " FROM dbo." + p.ListaTabela + " WHERE " + p.ListaVlasnik + " = @ID",
                            ZelDb.Param("@ID", SqlDbType.Int, id.Value)).Rows.Cast<DataRow>().Select(x => Convert.ToString(x[0])).ToList());
                }
                rowVersion = (byte[])r["RowVersion"];
                Prikazan(id);
                lblAudit.Text = "ID " + id + " · kreirao " + r["CreatedBy"] + ", " + Datum(r["CreatedAt"])
                    + (r["ModifiedAt"] == DBNull.Value ? "" : " · izmenio " + r["ModifiedBy"] + ", " + Datum(r["ModifiedAt"]));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, opis.Naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string Datum(object o)
        {
            return o == DBNull.Value ? "" : Convert.ToDateTime(o).ToString("dd.MM.yyyy. HH:mm");
        }

        private void Ocisti(bool podrazumevano)
        {
            foreach (var p in opis.Polja)
                Postavi(p, podrazumevano ? p.Podrazumevano ?? DBNull.Value : DBNull.Value);
        }

        private void Postavi(ZelPolje p, object v)
        {
            bool prazno = v == null || v == DBNull.Value;
            switch (p.Tip)
            {
                case ZelTip.DaNe:
                    ((CheckBox)p.Kontrola).Checked = !prazno && Convert.ToBoolean(v);
                    break;
                case ZelTip.Izbor:
                    var cb = (ComboBox)p.Kontrola;
                    string vr = prazno ? "" : Convert.ToString(v).Trim();
                    cb.SelectedItem = cb.Items.Cast<ZelIzbor>().FirstOrDefault(i => i.Vrednost == vr);
                    break;
                case ZelTip.Veza:
                    var cv = (ComboBox)p.Kontrola;
                    if (prazno) cv.SelectedIndex = cv.Items.Count > 0 ? 0 : -1;
                    else cv.SelectedValue = v is string ? (object)((string)v).Trim() : v;
                    break;
                case ZelTip.Decimalni:
                    p.Kontrola.Text = prazno ? "" : Convert.ToDecimal(v).ToString("0.####", Sr);
                    break;
                case ZelTip.Vreme:
                    p.Kontrola.Text = prazno ? "" : ((TimeSpan)v).ToString(@"hh\:mm");
                    break;
                case ZelTip.Datum:
                case ZelTip.DatumVreme:
                    var dtp = (DateTimePicker)p.Kontrola;
                    if (prazno) { dtp.Value = p.Tip == ZelTip.Datum ? DateTime.Today : DateTime.Now.Date.AddHours(DateTime.Now.Hour); if (dtp.ShowCheckBox) dtp.Checked = false; }
                    else { dtp.Value = Convert.ToDateTime(v); if (dtp.ShowCheckBox) dtp.Checked = true; }
                    break;
                case ZelTip.Lista:
                    var lb = (CheckedListBox)p.Kontrola;
                    var izabrane = v as List<string> ?? new List<string>();
                    for (int i = 0; i < lb.Items.Count; i++)
                        lb.SetItemChecked(i, izabrane.Contains(((ZelIzbor)lb.Items[i]).Vrednost));
                    break;
                default:
                    p.Kontrola.Text = prazno ? "" : Convert.ToString(v, Sr).Trim();
                    break;
            }
        }

        // Vrednost polja ili poruka o grešci
        private object Procitaj(ZelPolje p, out string greska)
        {
            greska = null;
            switch (p.Tip)
            {
                case ZelTip.DaNe:
                    return ((CheckBox)p.Kontrola).Checked;
                case ZelTip.Datum:
                case ZelTip.DatumVreme:
                    var dtp = (DateTimePicker)p.Kontrola;
                    if (dtp.ShowCheckBox && !dtp.Checked)
                    {
                        if (p.Obavezno) greska = "Unesite: " + p.Oznaka + ".";
                        return DBNull.Value;
                    }
                    return p.Tip == ZelTip.Datum ? dtp.Value.Date : dtp.Value.Date.AddMinutes(Math.Floor(dtp.Value.TimeOfDay.TotalMinutes));
                case ZelTip.Vreme:
                    string vt = p.Kontrola.Text.Trim();
                    if (vt == "")
                    {
                        if (p.Obavezno) greska = "Unesite: " + p.Oznaka + ".";
                        return DBNull.Value;
                    }
                    TimeSpan vr;
                    if (!TimeSpan.TryParseExact(vt, new[] { @"h\:mm", @"hh\:mm", "hhmm", "hmm" }, CultureInfo.InvariantCulture, out vr) || vr.TotalHours >= 24)
                    {
                        greska = p.Oznaka + ": unesite vreme u obliku hh:mm.";
                        return DBNull.Value;
                    }
                    return vr;
                case ZelTip.Lista:
                    return ((CheckedListBox)p.Kontrola).CheckedItems.Cast<ZelIzbor>().Select(i => int.Parse(i.Vrednost)).ToList();
                case ZelTip.Izbor:
                    var stavka = ((ComboBox)p.Kontrola).SelectedItem as ZelIzbor;
                    string izbor = stavka == null ? "" : stavka.Vrednost;
                    if (string.IsNullOrEmpty(izbor))
                    {
                        if (p.Obavezno) greska = "Izaberite: " + p.Oznaka + ".";
                        return DBNull.Value;
                    }
                    return izbor;
                case ZelTip.Veza:
                    var cb = (ComboBox)p.Kontrola;
                    if (cb.Text.Trim() == "")
                    {
                        if (p.Obavezno) greska = "Izaberite: " + p.Oznaka + ".";
                        return DBNull.Value;
                    }
                    if (cb.SelectedValue == null || cb.SelectedValue == DBNull.Value || !string.Equals(cb.Text.Trim(), Convert.ToString(((DataRowView)cb.SelectedItem)[1]).Trim(), StringComparison.CurrentCultureIgnoreCase))
                    {
                        greska = p.Oznaka + ": izaberite vrednost sa liste.";
                        return DBNull.Value;
                    }
                    return cb.SelectedValue;
            }

            string t = p.Kontrola.Text.Trim();
            if (t == "")
            {
                if (p.Obavezno) greska = "Unesite: " + p.Oznaka + ".";
                return DBNull.Value;
            }
            if (p.Tip == ZelTip.Tekst)
            {
                if (p.MaxDuzina > 0 && t.Length > p.MaxDuzina) greska = p.Oznaka + ": najviše " + p.MaxDuzina + " znakova.";
                return t;
            }

            decimal d;
            string normalno = t.Replace(" ", "");
            bool ok = decimal.TryParse(normalno.Replace('.', ','), NumberStyles.Number, Sr, out d)
                   || decimal.TryParse(normalno, NumberStyles.Number, CultureInfo.InvariantCulture, out d);
            if (!ok)
            {
                greska = p.Oznaka + ": unesite broj.";
                return DBNull.Value;
            }
            if (p.Tip == ZelTip.Ceo && d != Math.Truncate(d)) { greska = p.Oznaka + ": unesite ceo broj."; return DBNull.Value; }
            if (p.Tip == ZelTip.Decimalni && decimal.Round(d, p.Decimala) != d) { greska = p.Oznaka + ": najviše " + p.Decimala + " decimale."; return DBNull.Value; }
            if (p.Min.HasValue && d < p.Min.Value) { greska = p.Oznaka + ": najmanje " + p.Min.Value.ToString(Sr) + "."; return DBNull.Value; }
            if (p.Max.HasValue && d > p.Max.Value) { greska = p.Oznaka + ": najviše " + p.Max.Value.ToString(Sr) + "."; return DBNull.Value; }
            return p.Tip == ZelTip.Ceo ? (object)(int)d : d;
        }

        #endregion

        #region Radnje

        private void Rezim(bool izmena)
        {
            menjam = izmena;
            foreach (var p in opis.Polja)
                p.Kontrola.Enabled = izmena && !p.SamoPrikaz;
            btnNovi.Enabled = !izmena;
            btnIzmeni.Enabled = !izmena && tekuciID.HasValue;
            btnSacuvaj.Enabled = izmena;
            btnOtkazi.Enabled = izmena;
            btnOsvezi.Enabled = !izmena;
            dgv.Enabled = !izmena;
            txtPretraga.Enabled = !izmena;
        }

        private void Novi()
        {
            tekuciID = null;
            rowVersion = null;
            Ocisti(true);
            lblAudit.Text = "Nov zapis";
            Prikazan(null);
            Rezim(true);
            var prvo = opis.Polja.FirstOrDefault(p => !p.SamoPrikaz);
            if (prvo != null) prvo.Kontrola.Focus();
        }

        private void Sacuvaj()
        {
            var vrednosti = new Dictionary<string, object>();
            foreach (var p in opis.Polja)
            {
                string greska;
                object v = Procitaj(p, out greska);
                if (greska != null)
                {
                    MessageBox.Show(greska, opis.Naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    p.Kontrola.Focus();
                    return;
                }
                vrednosti[p.Kolona] = v;
            }

            try
            {
                if (opis.Priprema != null)
                    opis.Priprema(vrednosti);
                if (opis.Provera != null)
                {
                    string poruka = opis.Provera(vrednosti, tekuciID);
                    if (poruka != null)
                    {
                        MessageBox.Show(poruka, opis.Naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                }

                var upisuje = opis.Polja.Where(p => p.JeKolona && (!p.SamoPrikaz || !tekuciID.HasValue)).ToList();
                int id;
                using (var con = ZelDb.Otvori())
                using (var tx = con.BeginTransaction())
                using (var cmd = con.CreateCommand())
                {
                    cmd.Transaction = tx;
                    foreach (var p in upisuje)
                        cmd.Parameters.Add(new SqlParameter("@" + p.Kolona, vrednosti[p.Kolona] ?? DBNull.Value));
                    cmd.Parameters.Add(ZelDb.Param("@Korisnik", SqlDbType.NVarChar, ZelDb.Korisnik));
                    if (!tekuciID.HasValue)
                    {
                        cmd.CommandText = "INSERT INTO dbo." + opis.Tabela + " (" + string.Join(", ", upisuje.Select(p => "[" + p.Kolona + "]")) + ", CreatedBy) VALUES ("
                            + string.Join(", ", upisuje.Select(p => "@" + p.Kolona)) + ", @Korisnik); SELECT CAST(SCOPE_IDENTITY() AS int);";
                        id = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    else
                    {
                        cmd.CommandText = "UPDATE dbo." + opis.Tabela + " SET " + string.Join(", ", upisuje.Select(p => "[" + p.Kolona + "] = @" + p.Kolona))
                            + ", ModifiedBy = @Korisnik, ModifiedAt = SYSDATETIME() WHERE ID = @ID AND RowVersion = @RV";
                        cmd.Parameters.Add(ZelDb.Param("@ID", SqlDbType.Int, tekuciID.Value));
                        cmd.Parameters.Add(ZelDb.Param("@RV", SqlDbType.Timestamp, rowVersion));
                        if (cmd.ExecuteNonQuery() == 0)
                        {
                            tx.Rollback();
                            MessageBox.Show("Zapis je u međuvremenu izmenio drugi korisnik. Podaci su ponovo učitani; ponovite izmenu.", opis.Naslov, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            Rezim(false);
                            Osvezi(tekuciID);
                            return;
                        }
                        id = tekuciID.Value;
                    }

                    // Liste (veza M:N): briše se ono što nije izabrano, dodaje novo
                    foreach (var p in opis.Polja.Where(p => p.Tip == ZelTip.Lista))
                    {
                        var izabrane = (List<int>)vrednosti[p.Kolona];
                        using (var c2 = con.CreateCommand())
                        {
                            c2.Transaction = tx;
                            c2.Parameters.Add(ZelDb.Param("@ID", SqlDbType.Int, id));
                            c2.Parameters.Add(ZelDb.Param("@Korisnik", SqlDbType.NVarChar, ZelDb.Korisnik));
                            string spisakID = izabrane.Count == 0 ? "NULL" : string.Join(",", izabrane);
                            c2.CommandText = "DELETE FROM dbo." + p.ListaTabela + " WHERE " + p.ListaVlasnik + " = @ID AND " + p.ListaStavka + " NOT IN (" + spisakID + ");"
                                + (izabrane.Count == 0 ? "" : " INSERT INTO dbo." + p.ListaTabela + " (" + p.ListaVlasnik + ", " + p.ListaStavka + ", CreatedBy) SELECT @ID, s.ID, @Korisnik FROM ("
                                    + string.Join(" UNION ALL ", izabrane.Select(i => "SELECT " + i + " AS ID")) + ") s WHERE NOT EXISTS (SELECT 1 FROM dbo." + p.ListaTabela
                                    + " x WHERE x." + p.ListaVlasnik + " = @ID AND x." + p.ListaStavka + " = s.ID);");
                            c2.ExecuteNonQuery();
                        }
                    }
                    tx.Commit();
                }
                Rezim(false);
                Osvezi(id);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(PorukaBaze(ex), opis.Naslov, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, opis.Naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string PorukaBaze(SqlException ex)
        {
            if (ex.Number == 2627 || ex.Number == 2601)
                return "Takav zapis već postoji (isti naziv ili šifra). Zapis nije sačuvan.";
            if (ex.Number == 547)
                return "Uneta vrednost nije dozvoljena, zapis nije sačuvan.\n\n" + ex.Message;
            return ex.Message;
        }

        #endregion
    }
}
