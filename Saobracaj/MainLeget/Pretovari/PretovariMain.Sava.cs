using Saobracaj.Theme;

namespace Saobracaj.MainLeget.Pretovari
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): meni Operacije pretovara. Pločice ostaju iste; pozadina je radna površina,
    // a naslov kao u menijima HR i Održavanje. Poziva se na kraju konstruktora.
    public partial class PretovariMain
    {
        private void PrimeniSava()
        {
            SavaForme.Plocice(this, false);   // tekst pločice je naziv kartice za prava (OtvoriFormuSaPravom)
            btnPretovarSkladista.Top = btnPretovarPrijem.Top;   // pločice u istom redu (bile su pomerene za 5 px)
        }
    }
}
