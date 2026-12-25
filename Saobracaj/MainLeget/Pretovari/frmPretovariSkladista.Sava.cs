using Saobracaj.Theme;

namespace Saobracaj.MainLeget.Pretovari
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): meni Operacije pretovara - Skladišta. Pločice ostaju iste; pozadina je radna
    // površina, a naslov kao u menijima HR i Održavanje. Poziva se na kraju konstruktora.
    public partial class frmPretovariSkladista
    {
        private void PrimeniSava()
        {
            SavaForme.Plocice(this, false);
        }
    }
}
