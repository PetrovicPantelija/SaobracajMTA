using Saobracaj.Theme;

namespace Saobracaj.Uvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): prijem voza iz plana. Traka i polja kao SavaForme.ZbijenaFormaSaTrakom (Novo,
    // Sačuvaj plavo i četiri dugmeta za otvaranje gate in formi u jednom redu, polja 9 pt, oznake običnim slovima, tik
    // iznad polja). Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmPrijemVozaIzPlana
    {
        private void PrimeniSava()
        {
            button24.Text = "Otvori gate in voz";
            button5.Text = "Otvori gate in kamion uvoz";
            button3.Text = "Otvori gate in kamion izvoz";
            button1.Text = "Otvori gate in terminal";
            SavaForme.ZbijenaFormaSaTrakom(this, panelHeader, panel8, panel7, meniHeader, button22, button21, null,
                button24, button5, button3, button1);
        }
    }
}
