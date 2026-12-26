using Saobracaj.Theme;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.Promet
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): lager po operateru (mapa skladišta). Skladište i Pretraži u prvom redu, filteri
    // (vrsta robe, tip kontejnera, vlasnik, svaki sa dugmetom „?“) u drugom; oznake iznad polja, bez dvotačke; tabela
    // 12 px ispod (u stilu Sava). Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmLagerOperater
    {
        private void PrimeniSava()
        {
            ThemeHelper.Apply(this);
            int dno = dataGridView1.Bottom;
            int x = dataGridView1.Left;

            Polje(label5, cboSkladiste, x, 8, 230);
            SavaForme.RedDugmadi(cboSkladiste.Right + 12, cboSkladiste.Bottom - SavaTheme.ButtonHeight, btnPregled);

            int y = cboSkladiste.Bottom + 10;
            Polje(label10, cboVrstaRobe, x, y, 300);
            Upit(button1, cboVrstaRobe);
            Polje(label9, cboTipKontejnera, button1.Right + 16, y, 190);
            Upit(button2, cboTipKontejnera);
            Polje(label8, cboVlasnikKontejnera, button2.Right + 16, y, 190);
            Upit(button3, cboVlasnikKontejnera);

            int vrh = cboVrstaRobe.Bottom + 12;
            dataGridView1.SetBounds(x, vrh, dataGridView1.Width, dno - vrh);
        }

        // Oznaka iznad polja, 2 px razmaka
        private static void Polje(Label oznaka, Control polje, int x, int y, int sirina)
        {
            oznaka.AutoSize = true;
            oznaka.Location = new Point(x, y);
            polje.SetBounds(x, oznaka.Bottom + 2, sirina, polje.Height);
        }

        // Dugme „?“ odmah desno od liste, iste visine
        private static void Upit(Button dugme, Control polje)
        {
            dugme.SetBounds(polje.Right + 4, polje.Top, 36, polje.Height);
        }
    }
}
