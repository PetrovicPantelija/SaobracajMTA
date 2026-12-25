using Saobracaj.Theme;

namespace Saobracaj.Kapija
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): lista naloga u najavi na kapiji. Traka od 52 px sa dugmadima u jednom redu
    // (Refresh -> Osveži), tabela u stilu Sava; crveno označeni nalozi (neslaganje, KapijaUlaz = 10) ostaju.
    // Nema plavog dugmeta: svako dugme radi nad izabranim redom. Poziva se na kraju konstruktora.
    public partial class frmKapijaOtvoreniNalozi
    {
        private void PrimeniSava()
        {
            ThemeHelper.Apply(this);
            button2.Text = SavaForme.Natpis(button2.Text);   // Refresh -> Osveži

            SavaForme.TrakaURed(panel6, panel6, button27, button1, button2, button3);   // redosled kao i do sada
        }
    }
}
