using Saobracaj.Theme;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): tabela izvoza (grupna promena vrednosti). Traka od 52 px sa dugmetom Osveži
    // (bilo Refresh); u grupi za promenu „Primeni izmenu“ je glavno dugme (plavo), dugmad 32 px uz svoja polja; tabela
    // u stilu Sava. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmIzvozKonacnaTable
    {
        private void PrimeniSava()
        {
            button2.Tag = "primary";
            button4.Text = SavaForme.Natpis(button4.Text);   // Refresh -> Osveži
            ThemeHelper.Apply(this);
            SavaForme.TrakaURed(panelHeader, panel2, button4);
            panel4.Visible = false;   // prazan panel trake (dokovan gore) bi se raširio preko cele trake
            groupBox1.BackColor = SavaTheme.Surface;

            SavaForme.RedDugmadi(button3.Left, cboPolje.Top + (cboPolje.Height - SavaTheme.ButtonHeight) / 2, button3);
            chkOpsti.Top = cboOpsti.Top + (cboOpsti.Height - chkOpsti.Height) / 2;
            // Primeni izmenu desno od kolone Opšti / broj / datum, grupa se širi koliko treba
            int desno = System.Math.Max(chkOpsti.Right, System.Math.Max(nmrOpsti.Right, dtpOpsti.Right)) + 16;
            SavaForme.RedDugmadi(desno, cboOpsti.Top + (cboOpsti.Height - SavaTheme.ButtonHeight) / 2, button2);
            groupBox1.Width = System.Math.Max(groupBox1.Width, button2.Right + 12);
        }
    }
}
