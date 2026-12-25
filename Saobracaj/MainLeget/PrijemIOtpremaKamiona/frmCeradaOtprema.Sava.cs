using Saobracaj.Theme;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): otprema kamiona - cerada. Traka od 52 px sa dugmadima u jednom redu,
    // tabela u stilu Sava. Urađen još nema funkciju (nema Click), pa je narandžast. Poziva se na kraju konstruktora
    // (posle ChangeTextBox, koji traku prikazuje samo za Leget i postavlja stare boje dugmadi).
    public partial class frmCeradaOtprema
    {
        private void PrimeniSava()
        {
            button27.BackColor = SavaTheme.BezFunkcije;
            button27.Text = "Urađen";
            ThemeHelper.Apply(this);
            button8.Text = SavaForme.Natpis(button8.Text);   // Refresh -> Osveži
            SavaForme.TrakaURed(panelHeader, panelHeader, button27, button8);
        }
    }
}
