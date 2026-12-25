using Saobracaj.Theme;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): prijem kamiona - cerada. Traka od 52 px sa dugmadima u jednom redu
    // (dugmad više nisu svetlo plava), tabela u stilu Sava. Poziva se na kraju konstruktora (posle ChangeTextBox,
    // koji traku prikazuje samo za Leget i postavlja stare boje dugmadi).
    public partial class frmCerada
    {
        private void PrimeniSava()
        {
            ThemeHelper.Apply(this);
            button8.Text = SavaForme.Natpis(button8.Text);   // Refresh -> Osveži
            SavaForme.TrakaURed(panelHeader, panelHeader, button27, button8);
        }
    }
}
