using Saobracaj.Theme;

namespace Saobracaj.Administracija
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): meni Administracija. Pločice ostaju iste; pozadina je radna površina,
    // a naslov kao u menijima HR i Održavanje. Poziva se na kraju konstruktora.
    public partial class Administracija1
    {
        private void PrimeniSava()
        {
            SavaForme.Plocice(this, false);   // tekst pločice je naziv kartice za prava (OtvoriFormuSaPravom)
        }
    }
}
