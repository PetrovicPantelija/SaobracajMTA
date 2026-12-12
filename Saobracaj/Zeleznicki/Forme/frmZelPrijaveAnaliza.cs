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
    // Analiza prijava mašinovođa (Amtegra ZelPrijaveAnalizaHome, 104; staro frmPregledMasinovodje). Samo pregled, bez Novi / Izmeni / Sačuvaj (107 N-11).
    // Period (podrazumevano tekući mesec), broj otvorenih prijava, smena i sati. Kartice: Otvorene prijave (uvek, bez obzira na period), Smene u periodu,
    // Po zaposlenom i Po lokomotivi; sati se seku granicama perioda.
    public class frmZelPrijaveAnaliza : Form
    {
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");

        Button btnOsvezi, btnPrikazi;
        Label lblNaslov, lblPoruka, lblOtvoreneHint;
        DateTimePicker dtpOd, dtpDo;
        TextBox txtOtvorenih, txtSmena, txtSati;
        TabControl tabovi;
        TabPage tabOtvorene, tabSmene, tabZaposleni, tabLokomotive;
        DataGridView dgvOtvorene, dgvSmene, dgvZaposleni, dgvLokomotive;

        List<ZelPrijavaPar> otvorene = new List<ZelPrijavaPar>(), zatvorene = new List<ZelPrijavaPar>();
        List<ZelPrijavaZbir> poZaposlenom = new List<ZelPrijavaZbir>(), poLokomotivi = new List<ZelPrijavaZbir>();

        public frmZelPrijaveAnaliza()
        {
            Text = "Analiza prijava mašinovođa";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1200, 700);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            lblPoruka.ForeColor = SavaTheme.Text;
            foreach (var t in new[] { txtOtvorenih, txtSmena, txtSati }) t.TextAlign = HorizontalAlignment.Right;
            Load += (s, e) => Ucitaj();
        }

        #region Izgled

        static DataGridView Tabela()
        {
            var t = new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None, AllowUserToResizeRows = false
            };
            t.RowTemplate.MinimumHeight = SavaTheme.GridRowHeight;
            return t;
        }

        void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            lblNaslov = new Label { Text = "Analiza prijava mašinovođa", AutoSize = true };
            traka.Controls.Add(btnOsvezi);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            ThemeHelper.SirinaPoTekstu(btnOsvezi);
            ThemeHelper.PoredjajLevo(traka, btnOsvezi);
            lblNaslov.Location = new Point(btnOsvezi.Right + 24, 12);

            // Filter i zbirovi: oznaka iznad polja
            var filter = new Panel { Dock = DockStyle.Top, Height = 72, Padding = new Padding(20, 8, 20, 0) };
            dtpOd = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy.", ShowCheckBox = true, Width = 150 };
            dtpDo = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy.", ShowCheckBox = true, Width = 150 };
            btnPrikazi = new Button { Text = "Prikaži", Height = 32, Tag = "primary" };
            txtOtvorenih = new TextBox { ReadOnly = true, Width = 110 };
            txtSmena = new TextBox { ReadOnly = true, Width = 110 };
            txtSati = new TextBox { ReadOnly = true, Width = 130 };
            int x = 20;
            Action<string, Control, int> polje = (oznaka, c, razmak) =>
            {
                filter.Controls.Add(new Label { Text = oznaka, AutoSize = true, Location = new Point(x, 8) });
                c.Location = new Point(x, 28);
                filter.Controls.Add(c);
                x += c.Width + razmak;
            };
            polje("Od", dtpOd, 16);
            polje("Do", dtpDo, 16);
            btnPrikazi.Location = new Point(x, 27);
            filter.Controls.Add(btnPrikazi);
            ThemeHelper.SirinaPoTekstu(btnPrikazi);
            x = btnPrikazi.Right + 40;
            polje("Otvorenih", txtOtvorenih, 16);
            polje("Smena", txtSmena, 16);
            polje("Sati", txtSati, 16);
            // Podrazumevano: tekući mesec
            dtpOd.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); dtpOd.Checked = true;
            dtpDo.Value = DateTime.Today; dtpDo.Checked = true;

            lblPoruka = new Label { Dock = DockStyle.Bottom, Height = 28, AutoSize = false, Padding = new Padding(20, 6, 20, 0), AutoEllipsis = true };

            var okvir = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 4, 20, 8) };
            tabovi = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
            tabOtvorene = new TabPage("Otvorene prijave") { BackColor = SavaTheme.Surface };
            tabSmene = new TabPage("Smene u periodu") { BackColor = SavaTheme.Surface };
            tabZaposleni = new TabPage("Po zaposlenom") { BackColor = SavaTheme.Surface };
            tabLokomotive = new TabPage("Po lokomotivi") { BackColor = SavaTheme.Surface };
            dgvOtvorene = Tabela(); dgvSmene = Tabela(); dgvZaposleni = Tabela(); dgvLokomotive = Tabela();
            lblOtvoreneHint = new Label { Dock = DockStyle.Bottom, Height = 24, ForeColor = SavaTheme.Label, Padding = new Padding(0, 6, 0, 0), Text = "Otvorene prijave su uvek u spisku, bez obzira na period." };
            var pOtv = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            pOtv.Controls.Add(dgvOtvorene); pOtv.Controls.Add(lblOtvoreneHint);
            tabOtvorene.Controls.Add(pOtv);
            foreach (var par in new[] { Tuple.Create(tabSmene, dgvSmene), Tuple.Create(tabZaposleni, dgvZaposleni), Tuple.Create(tabLokomotive, dgvLokomotive) })
            {
                var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
                p.Controls.Add(par.Item2);
                par.Item1.Controls.Add(p);
            }
            tabovi.TabPages.AddRange(new[] { tabOtvorene, tabSmene, tabZaposleni, tabLokomotive });
            okvir.Controls.Add(tabovi);

            Controls.Add(okvir);
            Controls.Add(lblPoruka);
            Controls.Add(filter);
            Controls.Add(traka);

            btnPrikazi.Click += (s, e) => Ucitaj();
            btnOsvezi.Click += (s, e) => { if (Ucitaj()) lblPoruka.Text = "Spisak je osvežen."; };
        }

        // Kolone tabele: zaglavlje, širina (0 = popunjava ostatak), format (broj desno)
        static void Kolone(DataGridView dgv, params object[] opis)
        {
            for (int i = 0; i + 2 < opis.Length; i += 3)
            {
                var ime = (string)opis[i];
                if (!dgv.Columns.Contains(ime)) continue;
                var c = dgv.Columns[ime];
                int w = (int)opis[i + 1];
                if (w > 0) c.Width = w;
                else { c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill; c.MinimumWidth = 160; }
                if (opis[i + 2] is string f)
                {
                    c.DefaultCellStyle.Format = f;
                    c.DefaultCellStyle.FormatProvider = Sr;
                    c.DefaultCellStyle.Alignment = f.StartsWith("dd") ? DataGridViewContentAlignment.MiddleLeft : DataGridViewContentAlignment.MiddleRight;
                }
            }
        }

        #endregion

        #region Podaci

        bool Ucitaj()
        {
            lblPoruka.Text = "";
            var kursor = Cursor.Current;
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                DateTime? od = dtpOd.Checked ? dtpOd.Value.Date : (DateTime?)null;
                DateTime? @do = dtpDo.Checked ? dtpDo.Value.Date.AddDays(1) : (DateTime?)null;
                if (od.HasValue && @do.HasValue && @do.Value <= od.Value) throw new ArgumentException("Datum do mora biti posle datuma od.");
                var parovi = ZelPrijaveServis.Parovi(od, @do);
                otvorene = parovi.Where(p => p.Otvorena).ToList();
                zatvorene = parovi.Where(p => !p.Otvorena).ToList();
                poZaposlenom = ZelPrijavePravila.Zbir(parovi, p => p.Zaposleni, od, @do);
                poLokomotivi = ZelPrijavePravila.Zbir(parovi, p => p.Lokomotiva, od, @do);
                Prikazi();
                return true;
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ZelPrijaveServis.Poruka(ex), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            finally
            {
                Cursor.Current = kursor;
            }
        }

        void Prikazi()
        {
            txtOtvorenih.Text = otvorene.Count.ToString("N0", Sr);
            txtSmena.Text = zatvorene.Count.ToString("N0", Sr);
            txtSati.Text = poZaposlenom.Sum(x => x.Sati).ToString("N2", Sr);
            tabOtvorene.Text = "Otvorene prijave (" + otvorene.Count + ")";
            tabSmene.Text = "Smene u periodu (" + zatvorene.Count + ")";
            PrikaziParove(dgvOtvorene, otvorene);
            PrikaziParove(dgvSmene, zatvorene);
            PrikaziZbir(dgvZaposleni, poZaposlenom, "Zaposleni");
            PrikaziZbir(dgvLokomotive, poLokomotivi, "Lokomotiva");
        }

        static void PrikaziParove(DataGridView dgv, List<ZelPrijavaPar> parovi)
        {
            var dt = new DataTable();
            dt.Columns.Add("ID", typeof(int)); dt.Columns.Add("Zaposleni"); dt.Columns.Add("Lokomotiva"); dt.Columns.Add("Prijava", typeof(DateTime)); dt.Columns.Add("Stanica");
            dt.Columns.Add("Odjava", typeof(DateTime)); dt.Columns.Add("Stanica odjave"); dt.Columns.Add("Sati", typeof(decimal)); dt.Columns.Add("Train");
            foreach (var p in parovi.OrderByDescending(x => x.PrijavaID))
                dt.Rows.Add(p.PrijavaID, p.Zaposleni, p.Lokomotiva, p.Prijava, p.StanicaPrijave, (object)p.Odjava ?? DBNull.Value, p.StanicaOdjave,
                    p.Odjava.HasValue ? (object)ZelPrijavePravila.Sati(p.Prijava, p.Odjava.Value) : DBNull.Value, p.Train);
            dgv.DataSource = dt;
            Kolone(dgv, "ID", 60, null, "Zaposleni", 0, null, "Lokomotiva", 100, null, "Prijava", 125, "dd.MM.yyyy. HH:mm", "Stanica", 140, null,
                "Odjava", 125, "dd.MM.yyyy. HH:mm", "Stanica odjave", 140, null, "Sati", 80, "N2", "Train", 70, null);
        }

        static void PrikaziZbir(DataGridView dgv, List<ZelPrijavaZbir> zbir, string naziv)
        {
            var dt = new DataTable();
            dt.Columns.Add(naziv); dt.Columns.Add("Smena", typeof(int)); dt.Columns.Add("Sati", typeof(decimal)); dt.Columns.Add("Otvorenih", typeof(int));
            foreach (var z in zbir) dt.Rows.Add(z.Naziv, z.Smena, z.Sati, z.Otvorenih);
            dgv.DataSource = dt;
            Kolone(dgv, naziv, 0, null, "Smena", 110, "N0", "Sati", 110, "N2", "Otvorenih", 110, "N0");
        }

        #endregion
    }
}
