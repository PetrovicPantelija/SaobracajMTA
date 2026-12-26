using Saobracaj.Theme;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): nalog za prevoz. Raspored ostaje; meni sa tekstom umesto ikonica, polja 9 pt
    // (zbijena), oznake bez dvotačke, tik iznad polja; deo „Komercijala“ je bela kartica sa podnaslovom; „Obriši stavku“
    // crveno (bilo „Briši stavku“); tabele u stilu Sava. Poziva se na kraju konstruktora.
    public partial class frmNalogZaPrevoz
    {
        private void PrimeniSava()
        {
            button2.Tag = "danger";
            button2.Text = "Obriši stavku";
            SavaForme.ZbijenaFormaSaTrakom(this, null, null, null, btnManipulacija, null, null, null);
            ThemeHelper.Kartica(panel1);
            label25.Font = SavaTheme.SubtitleFont;   // naslov dela forme
            label25.ForeColor = SavaTheme.Text;
            ThemeHelper.ZameniOznake(this, "Napomena(komercijala)", "Napomena (komercijala)");
            SavaForme.RedDugmadi(button2.Left, button2.Top, button2);
        }
    }
}
