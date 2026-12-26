using Saobracaj.Theme;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): dodela polja skladišta. Glavna akcija (dodela izabranog polja izabranom zapisu,
    // bilo narandžasto „Seleckovano polje >> Selectovan zapis“) je plavo dugme „Dodeli izabrano polje“; PrijemID samo za
    // čitanje, oznake i kvačice običnim slovima, stranice u boji radne površine, tabele u stilu Sava; meni sa tekstom.
    // Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmDodelaSkladista
    {
        private void PrimeniSava()
        {
            btnUnesi.BackColor = System.Drawing.SystemColors.Control;   // ima funkciju, nije narandžasto „bez funkcije“
            btnUnesi.Tag = "primary";
            btnUnesi.Text = "Dodeli izabrano polje";
            ThemeHelper.Apply(this);
            SavaForme.Stranice(tabSplitterContainer1);
            SavaForme.KarticeNormalnimSlovima(this);
            SavaForme.OznakeBezPozadine(this);
            ThemeHelper.OznakeNormalnimSlovima(this);
            SavaForme.Meni(toolStrip1);
            toolStripButton7.Text = "Mapa skladišta";
            SavaForme.SamoZaCitanje(textBox1);

            // oznake levo od polja, na sredini po visini polja
            label1.Top = textBox2.Top + (textBox2.Height - label1.Height) / 2;
            label5.Top = textBox1.Top + (textBox1.Height - label5.Height) / 2;
            label5.Left = textBox1.Left - label5.Width - 8;
            SavaForme.RedDugmadi(btnUnesi.Left, btnUnesi.Top, btnUnesi);
        }
    }
}
