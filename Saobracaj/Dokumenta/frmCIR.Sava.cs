using Saobracaj.Theme;
using System.Windows.Forms;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): CIR (pregled stanja kontejnera). Traka je panel1 (vidi se za sve firme;
    // panelHeader je visok 0 px): Novo, Sačuvaj plavo, Obriši (još bez funkcije, narandžasto) i akcije u jednom redu,
    // 52 px. Polja 9 pt, oznake bez dvotačke, običnim slovima, tik iznad polja; dugmad 32 px. Poziva se na kraju
    // konstruktora, posle ChangeTextBox.
    public partial class frmCIR
    {
        private void PrimeniSava()
        {
            button3.Tag = "danger";
            button7.Text = "Štampaj";
            button2.Text = "Povuci manipulacije";
            chkInterni.Text = "Interni";
            tsDelete.BackColor = SavaTheme.BezFunkcije;   // „Obriši“ u meniju ima prazan handler (tsDelete_Click_1)
            SavaForme.ZbijenaFormaSaTrakom(this, panel1, panel4, null, meniHeader, button6, button5, button4,
                button7, button8, button9, button10);
            ThemeHelper.ZameniOznake(this, "NA SKLADISTE", "Na skladište");

            SavaForme.RedDugmadi(button1.Left, button1.Top, button1, button3);
            int w = TextRenderer.MeasureText(button2.Text, button2.Font).Width + 28;
            button2.SetBounds(txtOstecenje.Left - 12 - w, button2.Top, w, SavaTheme.ButtonHeight);
        }
    }
}
