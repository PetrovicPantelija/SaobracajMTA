using Saobracaj.Theme;
using System.Windows.Forms;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): pregled prijemnica sa izveštajem. Polje „Šifra“ i dugme u jednom redu,
    // tabela u stilu Sava (PodesiDatagridView), izveštaj ispod ostaje gde je. Dugme prikazuje izveštaj izabrane
    // prijemnice, pa se zove „Prikaži“ (bilo „Izvezi“). Poziva se na kraju konstruktora.
    public partial class PrijemnicaPregled
    {
        private void PrimeniSava()
        {
            button1.Text = "Prikaži";
            label1.Text = "Šifra";
            Pregled.PoljeIDugme(this, label1, txtSifra, button1, dataGridView1);
        }
    }

    // Zajednički raspored za PrijemnicaPregled i OtpremnicaPregled: oznaka, polje i dugme u redu na vrhu, tabela 12 px
    // ispod polja (do izveštaja, koji ostaje gde je)
    internal static class Pregled
    {
        public static void PoljeIDugme(Form forma, Label oznaka, TextBox polje, Button dugme, DataGridView tabela)
        {
            ThemeHelper.Apply(forma);
            oznaka.AutoSize = true;
            oznaka.Location = new System.Drawing.Point(tabela.Left, 8);
            polje.SetBounds(tabela.Left, oznaka.Bottom + 2, 100, polje.Height);
            SavaForme.RedDugmadi(polje.Right + 12, polje.Bottom - SavaTheme.ButtonHeight, dugme);
            int vrh = System.Math.Max(polje.Bottom, dugme.Bottom) + 12;
            tabela.SetBounds(tabela.Left, vrh, tabela.Width, tabela.Bottom - vrh);
        }
    }
}
