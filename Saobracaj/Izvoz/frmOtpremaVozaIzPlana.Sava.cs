using Saobracaj.Theme;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): otprema voza iz plana utovara. Traka i polja kao SavaForme.ZbijenaFormaSaTrakom
    // (Novo, Sačuvaj plavo i Otvori u jednom redu, polja 9 pt, oznake običnim slovima, tik iznad polja); „Voz iz plana“ i
    // „Prenesi stavke iz plana“ su obična dugmad u visini liste planova. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmOtpremaVozaIzPlana
    {
        private void PrimeniSava()
        {
            SavaForme.ZbijenaFormaSaTrakom(this, panelHeader, panel8, panel7, meniHeader, button22, button21, null, button24);
            SavaForme.RedDugmadi(button2.Left, cboPlanUtovara.Bottom - SavaTheme.ButtonHeight, button2, button1);
        }
    }
}
