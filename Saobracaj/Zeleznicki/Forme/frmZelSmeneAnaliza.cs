using Saobracaj.Theme;
using Saobracaj.Zeleznicki.Podaci;
using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Zeleznicki.Forme
{
    // Analiza prijava terenaca (Amtegra ZelSmeneAnalizaHome, 105; staro SyncForm\frmPregledMobilni). Samo pregled, bez unosa.
    // Otvorene smene (uvek, bez obzira na period), smene u periodu (po vremenu prijave) i sati po zaposlenom (sati se seku granicama perioda).
    public class frmZelSmeneAnaliza : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");
        const string Naslov = "Analiza prijava terenaca";

        Button btnOsvezi, btnPrikazi;
        Label lblNaslov, lblPoruka, lblOtvoreneHint;
        DateTimePicker dtpOd, dtpDo;
        TextBox txtOtvorenih, txtSmena, txtSati;
        TabControl tabovi;
        TabPage tabOtvorene, tabSmene, tabZaposleni;
        DataGridView dgvOtvorene, dgvSmene, dgvZaposleni;

        public frmZelSmeneAnaliza()
        {
            Text = Naslov;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1200, 680);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblPoruka.ForeColor = SavaTheme.Text;
            foreach (var t in new[] { txtOtvorenih, txtSmena, txtSati })
            {
                t.ReadOnly = true; t.TabStop = false; t.TextAlign = HorizontalAlignment.Right; t.BackColor = SavaTheme.Surface; t.ForeColor = SavaTheme.Text;
            }
            Load += (s, e) => Prikazi();
        }

        #region Izgled

        static DataGridView Tabela()
        {
            var t = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false, AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None
            };
            t.RowTemplate.MinimumHeight = SavaTheme.GridRowHeight;
            return t;
        }

        void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = Naslov, AutoSize = true };
            traka.Controls.Add(btnOsvezi);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            ThemeHelper.SirinaPoTekstu(btnOsvezi);
            ThemeHelper.PoredjajLevo(traka, btnOsvezi);
            lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12);

            // Filteri (od, do, Prikaži) i zbirovi
            var filteri = new Panel { Dock = DockStyle.Top, Height = 74 };
            dtpOd = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy.", ShowCheckBox = true, Width = 150 };
            dtpDo = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy.", ShowCheckBox = true, Width = 150 };
            // Podrazumevano: tekući mesec
            dtpOd.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); dtpOd.Checked = true;
            dtpDo.Value = DateTime.Today; dtpDo.Checked = true;
            btnPrikazi = new Button { Text = "Prikaži", Height = 32, Width = 100, Tag = "primary" };
            txtOtvorenih = new TextBox { Width = 90 }; txtSmena = new TextBox { Width = 90 }; txtSati = new TextBox { Width = 110 };
            int x = 20;
            Action<string, Control, int> polje = (oznaka, c, razmak) =>
            {
                filteri.Controls.Add(new Label { Text = oznaka, AutoSize = true, Location = new Point(x, 10) });
                c.Location = new Point(x, 32);
                filteri.Controls.Add(c);
                x += c.Width + razmak;
            };
            polje("Od", dtpOd, 16);
            polje("Do", dtpDo, 16);
            btnPrikazi.Location = new Point(x, 29);
            filteri.Controls.Add(btnPrikazi);
            x += btnPrikazi.Width + 40;
            polje("Otvorenih", txtOtvorenih, 16);
            polje("Smena", txtSmena, 16);
            polje("Sati", txtSati, 16);

            tabovi = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
            tabOtvorene = new TabPage("Otvorene smene") { BackColor = SavaTheme.Surface };
            tabSmene = new TabPage("Smene u periodu") { BackColor = SavaTheme.Surface };
            tabZaposleni = new TabPage("Po zaposlenom") { BackColor = SavaTheme.Surface };
            dgvOtvorene = Tabela(); dgvSmene = Tabela(); dgvZaposleni = Tabela();
            lblOtvoreneHint = new Label { Text = ZelEvidencijaPravila.NapomenaOtvoreneUvek, Dock = DockStyle.Bottom, Height = 24, Padding = new Padding(0, 6, 0, 0) };
            foreach (var par in new[] { Tuple.Create(tabOtvorene, dgvOtvorene), Tuple.Create(tabSmene, dgvSmene), Tuple.Create(tabZaposleni, dgvZaposleni) })
            {
                var okvir = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 8) };
                okvir.Controls.Add(par.Item2);
                if (par.Item1 == tabOtvorene) okvir.Controls.Add(lblOtvoreneHint);
                par.Item1.Controls.Add(okvir);
                tabovi.TabPages.Add(par.Item1);
            }
            var sredina = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 0, 20, 4) };
            sredina.Controls.Add(tabovi);

            lblPoruka = new Label { Dock = DockStyle.Bottom, Height = 28, AutoSize = false, Padding = new Padding(20, 6, 20, 0), AutoEllipsis = true };

            Controls.Add(sredina);
            Controls.Add(lblPoruka);
            Controls.Add(filteri);
            Controls.Add(traka);

            btnPrikazi.Click += (s, e) => Prikazi();
            btnOsvezi.Click += (s, e) => { if (Prikazi()) lblPoruka.Text = "Spisak je osvežen."; };
        }

        static void Kolone(DataGridView dgv, params object[] opis)
        {
            for (int i = 0; i + 2 < opis.Length; i += 3)
            {
                var ime = (string)opis[i];
                if (!dgv.Columns.Contains(ime)) continue;
                var c = dgv.Columns[ime];
                int w = (int)opis[i + 1];
                if (w > 0) c.Width = w;
                else { c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; c.MinimumWidth = 180; }
                if (opis[i + 2] is string f)
                {
                    c.DefaultCellStyle.Format = f;
                    c.DefaultCellStyle.FormatProvider = Sr;
                    c.DefaultCellStyle.Alignment = f.StartsWith("dd") ? DataGridViewContentAlignment.MiddleLeft : DataGridViewContentAlignment.MiddleRight;
                    c.HeaderCell.Style.Alignment = c.DefaultCellStyle.Alignment;
                }
            }
        }

        #endregion

        #region Prikaz

        // Učitava smene za period i puni tri kartice i zbirove; vraća true ako je uspelo
        bool Prikazi()
        {
            lblPoruka.Text = "";
            var kursor = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                DateTime? od = dtpOd.Checked ? dtpOd.Value.Date : (DateTime?)null;
                DateTime? @do = dtpDo.Checked ? dtpDo.Value.Date.AddDays(1) : (DateTime?)null;
                ZelEvidencijaPravila.ProveriPeriod(od, @do);
                var redovi = ZelEvidencijaServis.Smene(false, od, @do);
                var otvorene = redovi.Where(r => r.Otvorena).ToList();
                var zatvorene = redovi.Where(r => !r.Otvorena).ToList();
                var zbir = ZelEvidencijaPravila.Zbir(redovi, od, @do);
                PrikaziSmene(dgvOtvorene, otvorene);
                PrikaziSmene(dgvSmene, zatvorene);
                var dt = new DataTable();
                dt.Columns.Add("Zaposleni"); dt.Columns.Add("Smena", typeof(int)); dt.Columns.Add("Sati", typeof(decimal)); dt.Columns.Add("Otvorenih", typeof(int));
                foreach (var z in zbir) dt.Rows.Add(z.Naziv, z.Smena, z.Sati, z.Otvorenih);
                dgvZaposleni.DataSource = dt;
                Kolone(dgvZaposleni, "Zaposleni", 0, null, "Smena", 110, "N0", "Sati", 110, "N2", "Otvorenih", 110, "N0");
                txtOtvorenih.Text = otvorene.Count.ToString("N0", Sr);
                txtSmena.Text = zatvorene.Count.ToString("N0", Sr);
                txtSati.Text = zbir.Sum(x => x.Sati).ToString("N2", Sr);
                tabOtvorene.Text = "Otvorene smene (" + otvorene.Count + ")";
                tabSmene.Text = "Smene u periodu (" + zatvorene.Count + ")";
                tabZaposleni.Text = "Po zaposlenom (" + zbir.Count + ")";
                return true;
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ZelEvidencijaServis.Poruka(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            finally
            {
                Cursor.Current = kursor;
            }
        }

        static void PrikaziSmene(DataGridView dgv, List<ZelSmena> smene)
        {
            var dt = new DataTable();
            dt.Columns.Add("ID", typeof(int)); dt.Columns.Add("Zaposleni"); dt.Columns.Add("Prijava", typeof(DateTime)); dt.Columns.Add("Odjava", typeof(DateTime));
            dt.Columns.Add("Sati", typeof(decimal)); dt.Columns.Add("Train", typeof(int)); dt.Columns.Add("Izvor");
            foreach (var s in smene)
                dt.Rows.Add(s.Id, s.Zaposleni, s.Prijava, (object)s.Odjava ?? DBNull.Value, (object)s.Sati ?? DBNull.Value, (object)s.TrainID ?? DBNull.Value, s.IzvorText);
            dgv.DataSource = dt;
            Kolone(dgv, "ID", 70, "0", "Zaposleni", 0, null, "Prijava", 140, "dd.MM.yyyy. HH:mm", "Odjava", 140, "dd.MM.yyyy. HH:mm", "Sati", 90, "N2", "Train", 80, "0", "Izvor", 90, null);
        }

        #endregion
    }
}
