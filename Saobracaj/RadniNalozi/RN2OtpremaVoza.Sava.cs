namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): radni nalog otpreme voza (RN2). Zajednički deo u RadniNalogSava (traka sa
    // Novo / Sačuvaj / Obriši i akcijama naloga, polja 9 pt, oznake). Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class RN2OtpremaVoza
    {
        private void PrimeniSava()
        {
            RadniNalogSava.Primeni(this, panelHeader, panel8, panel7, meniHeader, button22, button21, button20,
                button24, button25);
        }
    }
}
