using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Poslednji kamion i vozač: isti kamion najčešće spušta jedan i odmah preuzima drugi kontejner, pa se za drugu potvrdu
    // VOZILO i VOZAČ prepisuju iz prethodnog upisa (drugog kontejnera, bez obzira koji je kontejner izabran). Polja se samo
    // popune; čuvaju se dugmetom 'Potvrdi promenu'. Dugme je u žutom okviru, u redu oznaka, desno od oznake VOZAČ.
    public partial class frmTerminalPrivremeni
    {
        private Button btnPoslednjiKamion;

        private void DodajDugmeKamion()
        {
            btnPoslednjiKamion = new Button
            {
                Name = "btnPoslednjiKamion",
                Text = "Poslednji kamion i vozač",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(0x17, 0x24, 0x33),
                Font = new Font("Arial", 8.25F),
                Padding = Padding.Empty,   // dugme je niže od uobičajenog (između vrha trake i polja)
                TabStop = false,
                UseVisualStyleBackColor = false
            };
            btnPoslednjiKamion.FlatAppearance.BorderColor = Color.FromArgb(0xB9, 0xC6, 0xD3);

            // od kraja oznake VOZAČ do desne ivice polja VOZAČ, iznad polja (polje i okvir fokusa počinju na txtVozac.Top - 2)
            int levo = lblVozac.Left + TextRenderer.MeasureText(lblVozac.Text, lblVozac.Font).Width + 8;
            int vrh = pnlVozilo.Top + 1;
            btnPoslednjiKamion.Bounds = new Rectangle(levo, vrh, txtVozac.Right - levo, txtVozac.Top - 3 - vrh);
            btnPoslednjiKamion.Click += btnPoslednjiKamion_Click;

            // ispred žute trake (traka je poslednja, iza polja)
            tabSplitterPage2.Controls.Add(btnPoslednjiKamion);
            tabSplitterPage2.Controls.SetChildIndex(btnPoslednjiKamion, 0);
        }

        private void btnPoslednjiKamion_Click(object sender, EventArgs e)
        {
            const string naslov = "Poslednji kamion i vozač";

            DataRow poslednji;
            try
            {
                poslednji = new insertTerminalPriv().PoslednjiKamionIVozac(IzabraniId());
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (poslednji == null)
            {
                MessageBox.Show("Nije nađen prethodni upis sa popunjenim poljem VOZILO ili VOZAČ.", naslov,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            txtVozilo.Text = poslednji["VOZILO"] == DBNull.Value ? "" : Convert.ToString(poslednji["VOZILO"]).Trim();
            txtVozac.Text = poslednji["VOZAC"] == DBNull.Value ? "" : Convert.ToString(poslednji["VOZAC"]).Trim();

            // odakle su vrednosti: u opisu dugmeta, dok se ne prepišu ponovo
            toolTipKamion.SetToolTip(btnPoslednjiKamion, "Prepisano iz kontejnera " + poslednji["KONTEJNER"]
                + ", " + Convert.ToDateTime(poslednji["Datum"]).ToString(FormatDatuma));
            txtVozilo.Focus();
        }

        private readonly ToolTip toolTipKamion = new ToolTip();
    }
}
