using Saobracaj.Theme;
using Saobracaj.Zeleznicki.Podaci;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.Zeleznicki.Forme
{
    // Registar pruga (Amtegra ZelRegistarHome, 085): verzije Registra, pruge izabrane verzije i mesta na pruzi.
    // Uvoz nove verzije iz .xlsx (provera, ručno povezivanje mesta, potvrda) je u frmZelRegistarUvoz (dugme „Uvoz Registra“).
    public class frmZelRegistar : Form
    {
        DataGridView dgvVerzije, dgvPruge, dgvMesta;
        Label lblPruge, lblMesta, lblNaslov;
        Button btnOsvezi, btnUvoz;
        bool punim;

        public frmZelRegistar()
        {
            Text = "Registar pruga";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1200, 700);
            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            foreach (var l in new[] { lblPruge, lblMesta }) l.Font = SavaTheme.SubtitleFont;
            Load += (s, e) => UcitajVerzije();
        }

        private static DataGridView Tabela()
        {
            return new DataGridView
            {
                Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            };
        }

        private Panel Deo(Label naslov, DataGridView dgv)
        {
            var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 4, 20, 8) };
            naslov.Dock = DockStyle.Top; naslov.Height = 26; naslov.AutoSize = false;
            p.Controls.Add(dgv);
            p.Controls.Add(naslov);
            return p;
        }

        private void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnOsvezi = new Button { Text = "Osveži", Height = 32 };
            btnUvoz = new Button { Text = "Uvoz Registra", Height = 32 };
            lblNaslov = new Label { Text = "Verzije Registra", AutoSize = true };
            traka.Controls.Add(btnOsvezi); traka.Controls.Add(btnUvoz); traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            ThemeHelper.SirinaPoTekstu(btnOsvezi);
            ThemeHelper.SirinaPoTekstu(btnUvoz);
            ThemeHelper.PoredjajLevo(traka, btnOsvezi, btnUvoz);
            lblNaslov.Location = new Point(btnUvoz.Right + 24, 12);

            dgvVerzije = Tabela(); dgvPruge = Tabela(); dgvMesta = Tabela();
            lblPruge = new Label { Text = "Pruge" }; lblMesta = new Label { Text = "Mesta" };

            var gore = new Panel { Dock = DockStyle.Top, Height = 150, Padding = new Padding(20, 8, 20, 4) };
            gore.Controls.Add(dgvVerzije);
            var dole = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 6 };
            dole.Panel1.Controls.Add(Deo(lblPruge, dgvPruge));
            dole.Panel2.Controls.Add(Deo(lblMesta, dgvMesta));

            Controls.Add(dole);
            Controls.Add(gore);
            Controls.Add(traka);
            Shown += (s, e) => { try { dole.SplitterDistance = (int)(dole.Width * 0.42); } catch { } };

            btnOsvezi.Click += (s, e) => UcitajVerzije();
            btnUvoz.Click += (s, e) => Uvoz();
            dgvVerzije.SelectionChanged += (s, e) => { if (!punim) UcitajPruge(); };
            dgvPruge.SelectionChanged += (s, e) => { if (!punim) UcitajMesta(); };
        }

        // Nova verzija Registra iz .xlsx; posle zatvaranja uvoza verzije se ponovo čitaju
        private void Uvoz()
        {
            using (var f = new frmZelRegistarUvoz())
                f.ShowDialog(this);
            UcitajVerzije();
        }

        private static int? Izabran(DataGridView dgv)
        {
            if (dgv.CurrentRow == null || !dgv.Columns.Contains("ID")) return null;
            return Convert.ToInt32(dgv.CurrentRow.Cells["ID"].Value);
        }

        private void Napuni(DataGridView dgv, string upit, params System.Data.SqlClient.SqlParameter[] p)
        {
            punim = true;
            try
            {
                dgv.DataSource = ZelDb.Tabela(upit, p);
                foreach (DataGridViewColumn c in dgv.Columns)
                    if (c.ValueType == typeof(decimal) || c.ValueType == typeof(int))
                        c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                punim = false;
            }
        }

        private void UcitajVerzije()
        {
            Napuni(dgvVerzije,
                "SELECT v.ID, v.Naziv, CASE v.Status WHEN N'NACRT' THEN N'Nacrt' WHEN N'VAZECA' THEN N'Važeća' ELSE N'Arhiva' END AS Status, "
                + "RTRIM(d.DrNaziv) AS [Država], v.BrojPruga AS Pruge, v.BrojMesta AS Mesta, v.PotvrdioID AS Potvrdio, v.Potvrdjeno AS [Potvrđeno], v.Napomena "
                + "FROM dbo.ZelRegistarVerzije v LEFT JOIN dbo.Drzave d ON d.DrSifra = v.Drzava "
                + "ORDER BY CASE v.Status WHEN N'VAZECA' THEN 0 WHEN N'NACRT' THEN 1 ELSE 2 END, v.ID DESC");
            UcitajPruge();
        }

        private void UcitajPruge()
        {
            int? v = Izabran(dgvVerzije);
            if (!v.HasValue) { dgvPruge.DataSource = null; dgvMesta.DataSource = null; return; }
            Napuni(dgvPruge,
                "SELECT p.ID, p.RedniBroj AS Broj, p.Oznaka, CASE p.Kategorija WHEN 'M' THEN N'Magistralna' WHEN 'R' THEN N'Regionalna' WHEN 'L' THEN N'Lokalna' "
                + "WHEN 'P' THEN N'Manipulativna' ELSE N'' END AS Kategorija, p.Naziv, (SELECT COUNT(*) FROM dbo.ZelPrugaMesta m WHERE m.PrugaID = p.ID) AS Mesta, p.KiM "
                + "FROM dbo.ZelPruge p WHERE p.RegistarVerzijaID = @V ORDER BY p.RedniBroj",
                ZelDb.Param("@V", SqlDbType.Int, v.Value));
            lblPruge.Text = "Pruge verzije „" + Convert.ToString(dgvVerzije.CurrentRow.Cells["Naziv"].Value) + "“ (" + dgvPruge.Rows.Count + ")";
            UcitajMesta();
        }

        private void UcitajMesta()
        {
            int? p = Izabran(dgvPruge);
            if (!p.HasValue) { dgvMesta.DataSource = null; lblMesta.Text = "Mesta"; return; }
            Napuni(dgvMesta,
                "SELECT m.ID, m.RB, m.Naziv AS Mesto, s.Naziv AS Stanica, m.UIC, m.VrstaMesta AS [Vrsta mesta], m.StacionazaKM AS [Stacionaža km], "
                + "m.Klasa AS [Klasa pruge], m.VmaxDesni AS [Vmax km/h], m.Aktivno, m.PovezanoPo AS [Povezano po], "
                + "CASE m.Promena WHEN N'NOVO' THEN N'Novo' WHEN N'IZMENJENO' THEN N'Izmenjeno' ELSE N'' END + ISNULL(N' ' + m.OpisPromene, N'') AS Promena "
                + "FROM dbo.ZelPrugaMesta m LEFT JOIN dbo.ZelStanice s ON s.ID = m.StanicaID WHERE m.PrugaID = @P ORDER BY m.RB",
                ZelDb.Param("@P", SqlDbType.Int, p.Value));
            if (dgvMesta.Columns.Contains("ID")) dgvMesta.Columns["ID"].Visible = false;
            if (dgvMesta.Columns.Contains("Stacionaža km")) dgvMesta.Columns["Stacionaža km"].DefaultCellStyle.Format = "N3";
            lblMesta.Text = "Mesta na pruzi " + Convert.ToString(dgvPruge.CurrentRow.Cells["Oznaka"].Value) + " – " + Convert.ToString(dgvPruge.CurrentRow.Cells["Naziv"].Value);
        }
    }
}
