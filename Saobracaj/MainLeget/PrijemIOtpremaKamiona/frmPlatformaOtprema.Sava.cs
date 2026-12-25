using Saobracaj.Theme;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): otprema kamiona - platforma. Traka od 52 px sa dugmadima u jednom redu,
    // tabela u stilu Sava. Nijedno dugme nije plavo: koraci su ravnopravni. Potvrdi dodatne usluge i Skeniraj dokumenta
    // još nemaju funkciju (nema Click), pa su narandžasti. Poziva se na kraju konstruktora (posle ChangeTextBox,
    // koji postavlja stare boje dugmadi).
    public partial class frmPlatformaOtprema
    {
        private void PrimeniSava()
        {
            button3.BackColor = SavaTheme.BezFunkcije;
            button4.BackColor = SavaTheme.BezFunkcije;
            txtKontID.Visible = false;   // polje u traci, kod ga ne koristi
            ThemeHelper.Apply(this);
            button9.Text = SavaForme.Natpis(button9.Text);   // Refresh -> Osveži
            SavaForme.TrakaURed(panel6, panel6,
                button27, button2, button3, button4, button5, button8, button9, button1, button6);
        }
    }
}
