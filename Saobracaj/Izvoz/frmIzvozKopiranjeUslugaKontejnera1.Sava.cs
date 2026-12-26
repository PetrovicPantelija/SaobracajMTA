using Saobracaj.Theme;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): kopiranje usluga kontejnera. Traka od 52 px sa dugmetom Kopiraj (glavna akcija,
    // plavo); ID samo za čitanje, oznake iznad polja, tabela u stilu Sava. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmIzvozKopiranjeUslugaKontejnera1
    {
        private void PrimeniSava()
        {
            button23.Tag = "primary";
            ThemeHelper.Apply(this);
            SavaForme.SamoZaCitanje(txtID);
            ThemeHelper.OznakeIznadPolja(this);
            SavaForme.TrakaURed(panelHeader, panel2, button23);
        }
    }
}
