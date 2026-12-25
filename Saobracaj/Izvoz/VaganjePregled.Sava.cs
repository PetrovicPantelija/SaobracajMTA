using Saobracaj.Theme;
using System.Windows.Forms;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): spisak kontejnera za vaganje. Traka od 52 px sa dugmadima u jednom redu,
    // tabela u stilu Sava; meni za firme koje ne koriste traku ima tekst bez šarenih ikonica. Poziva se na kraju
    // konstruktora (posle ChangeTextBox, koji bira traku za firmu).
    public partial class VaganjePregled
    {
        private void PrimeniSava()
        {
            ThemeHelper.Apply(this);
            button23.Text = SavaForme.Natpis(button23.Text);   // Refresh -> Osveži
            foreach (ToolStripItem s in meniHeader.Items)
            {
                s.Text = SavaForme.Natpis(s.Text);
                s.DisplayStyle = ToolStripItemDisplayStyle.Text;
                s.Font = SavaTheme.ButtonFont;
            }
            SavaForme.TrakaURed(panelHeader, panel2, button23, button4, button5);
        }
    }
}
