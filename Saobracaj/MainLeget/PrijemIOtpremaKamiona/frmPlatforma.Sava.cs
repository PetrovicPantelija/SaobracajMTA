using Saobracaj.Theme;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): prijem kamiona - platforma. Traka od 52 px sa dugmadima u jednom redu,
    // tabela u stilu Sava. Nijedno dugme nije plavo: koraci (kapija, pregled, vaga, kalmar) su ravnopravni.
    // Dozvoli izlaz još nema funkciju (nema Click), pa je narandžast. Sakrivena dugmad (Štampaj, Potvrdi dodatne usluge)
    // se preskaču. Poziva se na kraju konstruktora (posle ChangeTextBox, koji postavlja stare fontove).
    public partial class frmPlatforma
    {
        private void PrimeniSava()
        {
            button10.BackColor = SavaTheme.BezFunkcije;
            txtKontID.Visible = false;   // prazno polje u traci, kod ga ne koristi
            ThemeHelper.Apply(this);
            button8.Text = SavaForme.Natpis(button8.Text);   // Refresh -> Osveži
            SavaForme.TrakaURed(panel6, panel6,
                button27, button21, button2, button3, button4, button5, button6, button8, button9, button10);
        }
    }
}
