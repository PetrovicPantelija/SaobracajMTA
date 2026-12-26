using Saobracaj.Theme;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): radni nalog otpreme platforme (RN6). Zajednički deo u RadniNalogSava (traka,
    // polja 9 pt, oznake); ID samo za čitanje. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class RN6OtpremaPlatforme
    {
        private void PrimeniSava()
        {
            RadniNalogSava.Primeni(this, panelHeader, panel8, panel7, meniHeader, button22, button21, button20,
                button24, button4);
            SavaForme.SamoZaCitanje(txtID);
        }
    }
}
