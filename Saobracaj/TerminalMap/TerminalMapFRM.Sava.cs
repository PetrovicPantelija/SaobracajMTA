using Saobracaj.Theme;
using System.Windows.Forms;

namespace Saobracaj.TerminalMap
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): mapa terminala. Meni iznad mape ostaje taman (Noćna Sava, kao navigaciona
    // traka), jer kod stanje „Pozadina“ i „Edit“ pokazuje zelenom i crvenom bojom teksta koje se na beloj ne vide;
    // panel sa stanjem polja je bela kartica, tabela u stilu Sava. Poziva se na kraju konstruktora.
    public partial class TerminalMapFRM
    {
        private void PrimeniSava()
        {
            ThemeHelper.Apply(this);
            menuStrip1.BackColor = SavaTheme.Night;
            menuStrip1.Font = SavaTheme.ButtonFont;
            foreach (ToolStripItem s in menuStrip1.Items)
                s.ForeColor = SavaTheme.MenuText;
            btnSaveRegions.Text = "Sačuvaj polja";
            btnResetViews.Text = "Vrati prikaz";
            ThemeHelper.Kartica(panel1);

            // 3D mapa polja (Mapa3D/Mapa3DFRM.cs)
            var mnu3D = new ToolStripMenuItem("3D prikaz") { ForeColor = SavaTheme.MenuText };
            mnu3D.Click += (s, e) => Otvori3D();
            menuStrip1.Items.Add(mnu3D);
        }

        private void Otvori3D()
        {
            var main = TopLevelControl as NewMain;
            // isti plan kao u uređivaču, izabrano polje u fokusu (TerminalMapFRM.Mapa3D.cs)
            if (main != null)
                main.OtvoriFormuBezPrava(M3DNova3DForma);
            else
                M3DNova3DForma().Show();
        }
    }
}
