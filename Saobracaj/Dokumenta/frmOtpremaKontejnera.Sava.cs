using Saobracaj.Theme;

namespace Saobracaj.Dokumeta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): otprema kontejnera. Raspored ostaje; meni sa tekstom umesto ikonica, polja 9 pt
    // (zbijena), oznake bez dvotačke, običnim slovima, tik iznad polja; dugmad stavke u jednom redu, 32 px, Izbriši i
    // Obriši postupak crveno; „Promeni sve“ još nema funkciju (narandžasto). Poziva se na kraju konstruktora.
    public partial class frmOtpremaKontejnera
    {
        private void PrimeniSava()
        {
            button3.Tag = "danger";
            btnObrisiPostupak.Tag = "danger";
            SavaForme.ZbijenaFormaSaTrakom(this, null, null, null, btnManipulacija, null, null, null);
            ThemeHelper.ZameniOznake(this, "Ime Vozača", "Ime vozača");
            SavaForme.RedDugmadi(button1.Left, button1.Top, button1, button2, button3, button4, button9);
            SavaForme.RedDugmadi(btnDodajPostupak.Left, btnDodajPostupak.Top, btnDodajPostupak, btnObrisiPostupak);
        }
    }
}
