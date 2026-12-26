using Saobracaj.Theme;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): kontakt osobe na mestu utovara. Traka od 52 px sa dugmadima sa tekstom umesto
    // okruglih ikonica (Novo, Sačuvaj plavo, Obriši crveno); meni ostalih firmi sa tekstom; oznake tik iznad polja, tabela
    // u stilu Sava. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmKontaktOsobeMU
    {
        private void PrimeniSava()
        {
            SavaForme.DugmeSaTekstom(button22, "Novo", null);
            SavaForme.DugmeSaTekstom(button21, "Sačuvaj", "primary");
            SavaForme.DugmeSaTekstom(button20, "Obriši", "danger");
            ThemeHelper.Apply(this);
            SavaForme.Meni(meniHeader);
            ThemeHelper.OznakeIznadPolja(this);
            SavaForme.TrakaURed(panelHeader, panel3, button22, button21, button20);
        }
    }
}
