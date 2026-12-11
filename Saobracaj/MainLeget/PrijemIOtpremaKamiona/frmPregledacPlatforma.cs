using Saobracaj.Theme;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Zadatak 3 (Pregledac-zahtevi.md): Platforma -> Pregledač. Pregled onoga što je pregledač evidentirao
    // za jedan kontejner (nepravilnosti, CIR, dodatne usluge), poništavanje, štampa i potvrda svega (Pregledac = 2).
    public class frmPregledacPlatforma : Form
    {
        readonly int kontID;     // IzvozKonacna.ID (KontID na Platformi)
        readonly int komNalID;   // RadniNalogInterni.ID (KomNalID na Platformi)

        DataGridView dgvNepravilnosti, dgvCir, dgvUsluge;
        Button btnPonistiNepravilnost, btnStampajNepravilnost, btnPonistiCir, btnStampajCir,
               btnPonistiUslugu, btnStampajUslugu, btnPotvrdi, btnOsvezi;
        Label lblNaslov, lblCir;

        public frmPregledacPlatforma(int kontID, int komNalID)
        {
            this.kontID = kontID;
            this.komNalID = komNalID;

            Text = "Pregledač";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1100, 760);
            MinimumSize = new Size(800, 600);
            Font = new Font("Segoe UI", 9f);
            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
                Icon = Saobracaj.Properties.Resources.LegetIconPNG;
            else
                ShowIcon = false;

            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            Load += (s, e) => Osvezi();
        }

        private static Button Dugme(string tekst, string tag = null)
        {
            var b = new Button { Text = tekst, Height = 32, Tag = tag, Margin = new Padding(0, 0, 0, 8) };
            return b;
        }

        // Deo forme: naslov, tabela i dugmad desno
        private Panel Deo(string naslov, out DataGridView dgv, Label dodatak, params Button[] dugmad)
        {
            var deo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 0, 12) };

            var vrh = new Panel { Dock = DockStyle.Top, Height = 28 };
            var lbl = new Label { Text = naslov, AutoSize = true, Location = new Point(0, 4), Font = SavaTheme.SubtitleFont };
            vrh.Controls.Add(lbl);
            if (dodatak != null)
            {
                dodatak.AutoSize = true;
                dodatak.Location = new Point(360, 6);
                vrh.Controls.Add(dodatak);
            }

            var desno = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 140, FlowDirection = FlowDirection.TopDown, Padding = new Padding(12, 0, 0, 0) };
            foreach (var b in dugmad)
            {
                b.Width = 120;
                desno.Controls.Add(b);
            }

            dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                RowHeadersVisible = false
            };

            deo.Controls.Add(dgv);
            deo.Controls.Add(desno);
            deo.Controls.Add(vrh);
            return deo;
        }

        private void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            lblNaslov = new Label { AutoSize = true, Text = "Pregledač" };
            btnOsvezi = Dugme("Osveži");
            btnOsvezi.Margin = new Padding(0);
            traka.Controls.Add(lblNaslov);
            traka.Controls.Add(btnOsvezi);
            ThemeHelper.Toolbar(traka);
            ThemeHelper.SirinaPoTekstu(btnOsvezi);
            btnOsvezi.Location = new Point(12, (traka.Height - 32) / 2);
            lblNaslov.Location = new Point(btnOsvezi.Right + 20, 12);

            btnPonistiNepravilnost = Dugme("Poništi", "danger");
            btnStampajNepravilnost = Dugme("Štampaj");
            btnPonistiCir = Dugme("Poništi", "danger");
            btnStampajCir = Dugme("Štampaj");
            btnPonistiUslugu = Dugme("Poništi", "danger");
            btnStampajUslugu = Dugme("Štampaj");
            lblCir = new Label();

            var raspored = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(20, 16, 20, 0) };
            raspored.RowStyles.Add(new RowStyle(SizeType.Percent, 36f));
            raspored.RowStyles.Add(new RowStyle(SizeType.Percent, 28f));
            raspored.RowStyles.Add(new RowStyle(SizeType.Percent, 36f));
            raspored.Controls.Add(Deo("Evidentirane nepravilnosti", out dgvNepravilnosti, null, btnPonistiNepravilnost, btnStampajNepravilnost), 0, 0);
            raspored.Controls.Add(Deo("CIR", out dgvCir, lblCir, btnPonistiCir, btnStampajCir), 0, 1);
            raspored.Controls.Add(Deo("Dodatne usluge", out dgvUsluge, null, btnPonistiUslugu, btnStampajUslugu), 0, 2);

            var dno = new Panel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(20, 12, 20, 16) };
            btnPotvrdi = Dugme("Potvrdi sve", "primary");
            btnPotvrdi.Dock = DockStyle.Right;
            btnPotvrdi.Width = 140;
            dno.Controls.Add(btnPotvrdi);
            dno.Controls.Add(new Label
            {
                Text = "Potvrda svega što je pregledač evidentirao (nalog i dodatne usluge kontejnera)",
                AutoSize = true,
                Location = new Point(20, 20)
            });

            Controls.Add(raspored);
            Controls.Add(dno);
            Controls.Add(traka);

            btnStampajCir.Click += (s, e) => StampajCir();
            btnOsvezi.Click += (s, e) => Osvezi();
            btnPonistiNepravilnost.Click += (s, e) => PonistiNepravilnost();
            btnStampajNepravilnost.Click += (s, e) => StampajNepravilnost();
            btnPonistiCir.Click += (s, e) => PonistiCir();
            btnPonistiUslugu.Click += (s, e) => PonistiUslugu();
            btnStampajUslugu.Click += (s, e) => StampajUslugu();
            btnPotvrdi.Click += (s, e) => PotvrdiSve();
        }

        private void Osvezi()
        {
            try
            {
                var k = PregledacBaza.UcitajKontejner(kontID);
                lblNaslov.Text = "Nalog " + komNalID + (k == null ? "" : ", kontejner " + Convert.ToString(k.BrojKontejnera));
            }
            catch (Exception ex)
            {
                lblNaslov.Text = "Nalog " + komNalID;
                MessageBox.Show("Kontejner nije učitan: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            Napuni(dgvNepravilnosti, () => PregledacBaza.Nepravilnosti(komNalID), "Evidentirane nepravilnosti");
            Napuni(dgvCir, () => PregledacBaza.Cir(komNalID), "CIR");
            Napuni(dgvUsluge, () => PregledacBaza.DodatneUsluge(kontID), "Dodatne usluge");

            try
            {
                int? status = PregledacBaza.StatusCir(komNalID);
                string sacinjen = dgvCir.Rows.Count > 0 ? "CIR je sačinjen" : "CIR nije sačinjen";
                lblCir.Text = status == -1 ? sacinjen + " (poništen)" : sacinjen;
            }
            catch (Exception ex)
            {
                lblCir.Text = "Status CIR-a nije učitan: " + ex.Message;
            }

            btnPonistiNepravilnost.Enabled = dgvNepravilnosti.Rows.Count > 0;
            btnStampajNepravilnost.Enabled = dgvNepravilnosti.Rows.Count > 0;
            btnStampajCir.Enabled = dgvCir.Rows.Count > 0;
            btnPonistiUslugu.Enabled = dgvUsluge.Rows.Count > 0;
            btnStampajUslugu.Enabled = dgvUsluge.Rows.Count > 0;
            if (dgvUsluge.Columns.Contains("KonkretaIDUsluge"))
                dgvUsluge.Columns["KonkretaIDUsluge"].Visible = false;
            if (dgvUsluge.Columns.Contains("IDNalogaDodatneUsluge"))
                dgvUsluge.Columns["IDNalogaDodatneUsluge"].HeaderText = "Nalog usluge";
        }

        private void Napuni(DataGridView dgv, Func<DataTable> upit, string deo)
        {
            try
            {
                dgv.DataSource = upit();
            }
            catch (Exception ex)
            {
                dgv.DataSource = null;
                MessageBox.Show(deo + ": podaci nisu učitani. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static int? IzabraniID(DataGridView dgv, string kolona)
        {
            if (dgv.CurrentRow == null || !dgv.Columns.Contains(kolona))
                return null;
            object o = dgv.CurrentRow.Cells[kolona].Value;
            if (o == null || o == DBNull.Value)
                return null;
            return Convert.ToInt32(o);
        }

        private bool Pitaj(string pitanje)
        {
            return MessageBox.Show(pitanje, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private void PonistiNepravilnost()
        {
            // Poništava se uvek najnovija evidencija (prvi red), jedan korak unazad
            if (dgvNepravilnosti.Rows.Count == 0)
                return;
            object najnovija = dgvNepravilnosti.Rows[0].Cells["Evidencija broj"].Value;
            if (!Pitaj("Da li ste sigurni da želite da poništite poslednju evidenciju nepravilnosti (broj " + najnovija + ")? " +
                "Kontejneru se vraćaju podaci pre te izmene."))
                return;
            try
            {
                int id = PregledacBaza.PonistiNepravilnost(kontID, komNalID);
                MessageBox.Show(id == 0 ? "Nema evidencije za poništavanje." : "Evidencija broj " + id + " je poništena.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Evidencija nije poništena. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            Osvezi();
        }

        private void StampajNepravilnost()
        {
            int? id = IzabraniID(dgvNepravilnosti, "Evidencija broj");
            if (!id.HasValue)
            {
                MessageBox.Show("Izaberite evidenciju u tabeli.", Text);
                return;
            }
            try
            {
                PregledacIzvestaji.OtvoriProzor(this, "Evidencija o nepravilnosti " + id, PregledacIzvestaji.Nepravilnost,
                    PregledacBaza.IzvestajNepravilnosti(id.Value, kontID));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Štampaj", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PonistiCir()
        {
            if (!Pitaj("Da li ste sigurni da želite da poništite CIR za nalog " + komNalID + "?"))
                return;
            try
            {
                PregledacBaza.PonistiCir(komNalID, kontID);
                MessageBox.Show("CIR je poništen.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("CIR nije poništen. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            Osvezi();
        }

        // Izveštaj o pregledu kontejnera za CIR izabran u tabeli (obrazac CIR.pdf koji je dostavio Leget)
        private void StampajCir()
        {
            int? id = IzabraniID(dgvCir, "CIR broj");
            if (!id.HasValue)
            {
                MessageBox.Show("Izaberite CIR u tabeli.", Text);
                return;
            }
            try
            {
                PregledacIzvestaji.OtvoriProzor(this, "Izveštaj o pregledu kontejnera " + id, PregledacIzvestaji.Cir,
                    PregledacBaza.IzvestajCir(id.Value));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Štampaj", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PonistiUslugu()
        {
            int? id = IzabraniID(dgvUsluge, "IDNalogaDodatneUsluge");
            if (!id.HasValue)
            {
                MessageBox.Show("Izaberite dodatnu uslugu u tabeli.", Text);
                return;
            }
            string naziv = Convert.ToString(dgvUsluge.CurrentRow.Cells["Usluga"].Value);
            if (!Pitaj("Da li ste sigurni da želite da poništite dodatnu uslugu „" + naziv + "“ (nalog " + id + ")? Usluga i njen radni nalog se brišu."))
                return;
            try
            {
                PregledacBaza.PonistiDodatnuUslugu(id.Value);
                MessageBox.Show("Dodatna usluga je poništena.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Dodatna usluga nije poništena. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            Osvezi();
        }

        private void StampajUslugu()
        {
            int? id = IzabraniID(dgvUsluge, "IDNalogaDodatneUsluge");
            if (!id.HasValue)
            {
                MessageBox.Show("Izaberite dodatnu uslugu u tabeli.", Text);
                return;
            }
            try
            {
                PregledacIzvestaji.OtvoriProzor(this, "Potvrda o izvršenoj usluzi " + id, PregledacIzvestaji.Usluga,
                    PregledacBaza.IzvestajUsluge(id.Value, kontID));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Štampaj", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PotvrdiSve()
        {
            if (MessageBox.Show("Potvrditi sve što je pregledač evidentirao za nalog " + komNalID + " i dodatne usluge kontejnera?",
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                int broj = PregledacBaza.PotvrdiSve(komNalID, kontID);
                if (broj == 0)
                {
                    MessageBox.Show("Nalog " + komNalID + " nema potvrdu (RadniNalogInterniPotvrda), ništa nije potvrđeno.", Text,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                MessageBox.Show("Potvrđeno naloga: " + broj + ".", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Potvrda nije upisana. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
