using Saobracaj.Theme;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): potvrda o merenju (ReportViewer). Izveštaj se ne menja; pozadina forme je
    // radna površina. Poziva se na kraju oba konstruktora.
    public partial class IzvestajVaganja
    {
        private void PrimeniSava()
        {
            ThemeHelper.Apply(this);
        }
    }
}
