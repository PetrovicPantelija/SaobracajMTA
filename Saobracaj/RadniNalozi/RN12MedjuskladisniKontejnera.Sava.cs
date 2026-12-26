using Saobracaj.Theme;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): radni nalog međuskladišnog prenosa kontejnera (RN12). Zajednički deo u
    // RadniNalogSava (traka je na stranici OPSTE, polja 9 pt, oznake); ID samo za čitanje, „Uradi CIR“ još nema funkciju
    // (narandžasto), „Dodela polja“ je obično dugme ispod polja Na polje. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class RN12MedjuskladisniKontejnera
    {
        private void PrimeniSava()
        {
            button4.BackColor = SavaTheme.BezFunkcije;
            button3.Text = "Kontejner na skladištu";   // bilo „KONTEJNER NA SKLADISTU“
            RadniNalogSava.Primeni(this, panelHeader, panel8, panel7, meniHeader, button22, button21, button20,
                button24, button5, button3);
            SavaForme.SamoZaCitanje(txtID);
            button4.Height = SavaTheme.ButtonHeight;
            RadniNalogSava.DugmeIspod(button6, cboNaSklad);
        }
    }
}
