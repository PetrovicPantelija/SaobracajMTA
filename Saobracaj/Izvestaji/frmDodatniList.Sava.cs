using Saobracaj.Theme;
using System.Drawing;

namespace Saobracaj.Izvestaji
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): štampa dodatnog lista. Polje „Šifra“ sa oznakom iznad i dugme Štampaj u istom
    // redu, izveštaj 12 px ispod (do dna kao i do sada). Poziva se na kraju konstruktora.
    public partial class frmDodatniList
    {
        private void PrimeniSava()
        {
            ThemeHelper.Apply(this);
            int dno = reportViewer1.Bottom;
            label1.AutoSize = true;
            label1.Location = new Point(reportViewer1.Left, 8);
            txtSifra.SetBounds(reportViewer1.Left, label1.Bottom + 2, 110, txtSifra.Height);
            SavaForme.RedDugmadi(txtSifra.Right + 12, txtSifra.Bottom - SavaTheme.ButtonHeight, btnStampa);
            int vrh = System.Math.Max(txtSifra.Bottom, btnStampa.Bottom) + 12;
            reportViewer1.SetBounds(reportViewer1.Left, vrh, reportViewer1.Width, dno - vrh);
        }
    }
}
