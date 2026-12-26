using Saobracaj.Theme;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): radni nalog prijema platforme za brodara (RN5). Zajednički deo u RadniNalogSava
    // (traka, polja 9 pt, oznake); ID samo za čitanje, „Dodela polja“ (još bez funkcije, narandžasto) ispod polja U polje.
    // Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class RN5PrijemPlatforme2
    {
        private void PrimeniSava()
        {
            RadniNalogSava.Primeni(this, panelHeader, panel8, panel7, meniHeader, button22, button21, button20,
                button24, button3, button4);
            SavaForme.SamoZaCitanje(txtID);
            ThemeHelper.ZameniOznake(this, "Sa kamioina", "Sa kamiona");
            RadniNalogSava.DugmeIspod(button2, cboNaSklad);
            button1.Height = SavaTheme.ButtonHeight;   // Uradi CIR (još bez funkcije)
        }
    }
}
