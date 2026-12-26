using Saobracaj.Theme;
using Syncfusion.Drawing;
using Syncfusion.Windows.Forms.Tools;
using System.Windows.Forms;

namespace Saobracaj.Uvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): pregled internih radnih naloga. Traka od 52 px sa akcijama u jednom redu
    // (Storniraj i Briši naloge crveno, nema plavog dugmeta jer svaka akcija radi nad izabranim nalozima); levo polja
    // izabranog naloga u belim karticama, samo za čitanje umesto isključenih, oznake običnim slovima; tabele u stilu Sava
    // (bojenje redova po statusu ostaje). Polja 9 pt (zbijena). Poziva se na kraju konstruktora.
    public partial class frmRadniNalogInterniPregled
    {
        private void PrimeniSava()
        {
            button25.Tag = "danger";   // Storniraj
            button3.Tag = "danger";
            button3.Text = "Briši naloge";
            ThemeHelper.ApplyZbijeno(this);
            SavaForme.Meni(meniHeader);
            splitContainer1.Panel1.BackColor = SavaTheme.Surface;
            splitContainer1.Panel2.BackColor = SavaTheme.Surface;
            foreach (var p in new[] { gradientPanel1, gradientPanel2, gradientPanel3, gradientPanel4 })
                Kartica(p);
            SavaForme.Stranice(tabSplitterContainer1);
            SavaForme.KarticeNormalnimSlovima(this);
            ThemeHelper.OznakeNormalnimSlovima(this);
            ThemeHelper.ZameniOznake(this, "IZDALA ORG JED", "Izdala org. jedinica");
            SavaForme.SamoZaCitanje(textBox1, txtNALOGID, txtBrojKontejnera, txtTip, txtTipBroj, txtRNTip, txtRNBroj);
            SavaForme.OznakeAutoSize(this);
            ThemeHelper.OznakeIznadPolja(this);
            SavaForme.TrakaURed(panelHeader, panel2, button23, button24, button25, button26, button27, button3, button4, button5,
                button6, button7);
        }

        // Syncfusion GradientPanel kao bela kartica sa okvirom boje Linija (bez gradijenta i 3D ivice)
        private static void Kartica(GradientPanel p)
        {
            p.BackgroundColor = new BrushInfo(SavaTheme.White);   // pun BrushInfo = bez gradijenta (GradientBackground je zastareo)
            p.BackColor = SavaTheme.White;
            p.BorderStyle = BorderStyle.FixedSingle;
            p.BorderSingle = ButtonBorderStyle.Solid;
            p.BorderColor = SavaTheme.Line;
        }
    }
}
