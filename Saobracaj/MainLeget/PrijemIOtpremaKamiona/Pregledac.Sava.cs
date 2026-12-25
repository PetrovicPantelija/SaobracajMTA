using Saobracaj.Theme;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): pregledač (vizuelni pregled kontejnera). Traka od 52 px sa dugmadima u jednom
    // redu, tabela u stilu Sava. Nijedno dugme nije plavo: radnje su ravnopravne. Poziva se na kraju konstruktora
    // (posle ChangeTextBox, koji postavlja stare fontove).
    public partial class Pregledac
    {
        private void PrimeniSava()
        {
            txtID.Visible = false;   // polje u traci, kod ga ne koristi
            ThemeHelper.Apply(this);
            button2.Text = SavaForme.Natpis(button2.Text);   // Refresh -> Osveži
            SavaForme.TrakaURed(panel6, panel6, button2, button1, button8, button3, button4, button5, button6);
        }
    }
}
