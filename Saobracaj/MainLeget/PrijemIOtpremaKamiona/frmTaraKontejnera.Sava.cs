using Saobracaj.Theme;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): izmena tare kontejnera. Traka od 52 px sa dugmetom Sačuvaj (plavo, tekst
    // umesto ikonice); oznake iznad polja, margina 20 px, tara u kg kao na formi za vaganje. Poziva se na kraju
    // konstruktora (posle ChangeTextBox, koji postavlja stare fontove).
    public partial class frmTaraKontejnera
    {
        private void PrimeniSava()
        {
            button2.BackgroundImage = null;
            button2.Image = null;
            button2.Text = "Sačuvaj";
            button2.Tag = "primary";
            button2.TextImageRelation = TextImageRelation.Overlay;
            button2.Padding = new Padding(0);

            label2.Text = "Trenutna tara kg";
            label3.Text = "Nova tara kg";

            ThemeHelper.Apply(this);
            txtTaraKontejnera.BackColor = SavaTheme.Surface;   // samo za čitanje, kao TextBox sa ReadOnly
            SavaForme.TrakaURed(panelHeader, panel3, button2);
            RasporedPolja();
        }

        // Kontejner (ID i broj u istom redu), ispod trenutna i nova tara jedna pored druge; forma po sadržaju
        private void RasporedPolja()
        {
            const int margina = 20, razmakRedova = 10;
            int y = panelHeader.Bottom + 16;

            Polje(label1, txtID, margina, y, 90);
            txtBrKontejnera.SetBounds(txtID.Right + 8, txtID.Top, 200, txtBrKontejnera.Height);
            y = txtID.Bottom + razmakRedova;

            Polje(label2, txtTaraKontejnera, margina, y, 150);
            Polje(label3, txtNovaTaraKontejnera, txtTaraKontejnera.Right + 16, y, 150);

            ClientSize = new Size(System.Math.Max(txtBrKontejnera.Right, txtNovaTaraKontejnera.Right) + margina + 40,
                txtNovaTaraKontejnera.Bottom + margina);

            int i = 1;
            foreach (Control c in new Control[] { txtNovaTaraKontejnera, txtBrKontejnera, txtTaraKontejnera, txtID })
                c.TabIndex = i++;
        }

        // Oznaka iznad polja, 2 px razmaka
        private static void Polje(Label oznaka, Control polje, int x, int y, int sirina)
        {
            oznaka.AutoSize = true;
            oznaka.Location = new Point(x, y);
            polje.SetBounds(x, oznaka.Bottom + 2, sirina, polje.Height);
        }
    }
}
