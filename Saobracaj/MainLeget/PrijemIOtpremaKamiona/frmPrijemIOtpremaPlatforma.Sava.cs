using Saobracaj.Theme;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): meni Prijem i otprema kamiona - Platforma. Pločice ostaju iste; pozadina je
    // radna površina, naslov kao u menijima HR i Održavanje. Poziva se na kraju konstruktora.
    public partial class frmPrijemIOtpremaPlatforma
    {
        private void PrimeniSava()
        {
            SavaForme.Plocice(this, false);
        }
    }
}
