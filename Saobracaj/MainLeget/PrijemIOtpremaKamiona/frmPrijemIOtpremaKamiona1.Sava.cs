using Saobracaj.Theme;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): meni Prijem i otprema kamiona. Pločice ostaju iste (tekst je naziv kartice
    // za prava, OtvoriFormuSaPravom(btn.Text, ...)); pozadina je radna površina, naslov kao u menijima HR i Održavanje.
    // Poziva se na kraju konstruktora.
    public partial class frmPrijemIOtpremaKamiona1
    {
        private void PrimeniSava()
        {
            SavaForme.Plocice(this, false);
        }
    }
}
