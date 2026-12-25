using Saobracaj.Theme;

namespace Saobracaj.MainLeget.LegNew.Podesavanjesistema
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): meni Šifarnici (Podešavanja sistema). Pločice ostaju iste; pozadina je radna
    // površina, a naslov kao u menijima HR i Održavanje. Poziva se na kraju konstruktora (posle DodajSifarnike).
    public partial class Podesavanje1
    {
        private void PrimeniSava()
        {
            SavaForme.Plocice(this, false);   // tekst pločice je naziv kartice za prava (OtvoriFormuSaPravom)
        }
    }
}
