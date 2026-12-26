using Saobracaj.Theme;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): spisak kontejnera na prijemnici (samo tabela u stilu Sava). Poziva se na kraju
    // konstruktora.
    public partial class frmKontejneriNaPrijemnici
    {
        private void PrimeniSava()
        {
            ThemeHelper.Apply(this);
        }
    }
}
