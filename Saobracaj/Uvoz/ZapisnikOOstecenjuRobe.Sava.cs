using Saobracaj.Theme;

namespace Saobracaj.Uvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): zapisnik o oštećenju robe. Traka od 52 px sa dugmadima sa tekstom umesto
    // ikonica (Sačuvaj plavo, Obriši crveno, Štampaj); polja levo i izveštaj desno ostaju gde su. Traka postoji samo za
    // Leget (ChangeTextBox je za ostale firme sakriva, pa se tada ne pomera ništa). Poziva se na kraju konstruktora.
    public partial class ZapisnikOOstecenjuRobe
    {
        private void PrimeniSava()
        {
            SavaForme.DugmeSaTekstom(button21, "Sačuvaj", "primary");
            SavaForme.DugmeSaTekstom(button20, "Obriši", "danger");

            ThemeHelper.Apply(this);
            bool traka = SavaForme.Postavljena(panelHeader);
            SavaForme.TrakaURed(panelHeader, panelHeader, button21, button20, button23);
            if (traka)
                panel3.Visible = false;   // prazan posle premeštanja dugmadi u traku (dokovan levo, prekrio bi ih)
            ThemeHelper.OznakeIznadPolja(this);
        }
    }
}
