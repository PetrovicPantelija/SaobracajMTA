using Saobracaj.Theme;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): otprema kontejnera kamionom iz kontejnera. Traka i polja kao
    // SavaForme.ZbijenaFormaSaTrakom (Novo, Sačuvaj plavo i Otvori u jednom redu, polja 9 pt, oznake običnim slovima, tik
    // iznad polja). Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmOtpremaKontejneraKamionomIzKontejnera
    {
        private void PrimeniSava()
        {
            SavaForme.ZbijenaFormaSaTrakom(this, panelHeader, panel8, panel7, meniHeader, button22, button21, null, button23);
        }
    }
}
