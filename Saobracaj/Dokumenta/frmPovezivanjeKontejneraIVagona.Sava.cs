using Saobracaj.Theme;
using System.Windows.Forms;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): povezivanje kontejnera i vagona. Obe polovine u boji radne površine, oznake
    // običnim slovima, Sačuvaj plavo (32 px), tabele u stilu Sava. Poziva se na kraju konstruktora.
    public partial class frmPovezivanjeKontejneraIVagona
    {
        private void PrimeniSava()
        {
            button1.Tag = "primary";
            chkPostojeci.Text = "Prikaži istorijske podatke";   // bilo „PRIKAŽI ISTORISKI PODACI“
            ThemeHelper.Apply(this);
            splitContainer1.Panel1.BackColor = SavaTheme.Surface;
            splitContainer1.Panel2.BackColor = SavaTheme.Surface;
            ThemeHelper.OznakeNormalnimSlovima(this);
            SavaForme.OznakeAutoSize(this);

            SavaForme.RedDugmadi(dataGridView2.Right - 117, dataGridView2.Top - SavaTheme.ButtonHeight - 4, button1);
            button1.Left = dataGridView2.Right - button1.Width;
            label1.Top = dataGridView2.Top - label1.Height - 2;
            label2.Top = dataGridView1.Top - label2.Height - 2;
            label15.Top = cboBukingPrijema.Top + (cboBukingPrijema.Height - label15.Height) / 2;
            button5.SetBounds(cboBukingPrijema.Right + 4, cboBukingPrijema.Top, 36, cboBukingPrijema.Height);
        }
    }
}
