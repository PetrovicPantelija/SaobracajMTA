using Saobracaj.Theme;

namespace Saobracaj.Testiranje
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): tovarni list (CIM). Raspored ostaje (polja i brojevi polja CIM obrasca,
    // narandžasti jer nemaju funkciju); meni sa tekstom umesto ikonica, polja 9 pt (zbijena), oznake bez dvotačke, tik
    // iznad polja. Duple podebljane oznake koje su se preklapale sa poljima (Pošiljalac, Korisnička šifra pošiljalac,
    // Izjave pošiljaoca, Prilozi, RID; kod ih ne koristi) su sakrivene. Poziva se na kraju konstruktora.
    public partial class frmTovarniList
    {
        private void PrimeniSava()
        {
            foreach (var l in new[] { label63, label64, label65, label66, label6, label8, label22 })
                l.Visible = false;
            SavaForme.ZbijenaFormaSaTrakom(this, null, null, null, toolStrip1, null, null, null);
            label33.Font = SavaTheme.SubtitleFont;   // naslov dela forme (Masa dodatni list)
            label33.ForeColor = SavaTheme.Text;

            // polje 3 (Frankirane troškove) je stajalo desno, daleko od svoje oznake: ispod oznake, uz broj polja „3“;
            // ispod „Izjave pošiljaoca“ je bilo i prazno polje koje kod ne koristi (textBox2), preko pravog polja
            textBox2.Visible = false;
            txtFrankiraneTroskove.SetBounds(txtKorisnickaSIfraPosiljalac.Left, label4.Bottom + 2, button2.Left - 5 - txtKorisnickaSIfraPosiljalac.Left,
                txtFrankiraneTroskove.Height);
            label61.Location = new System.Drawing.Point(txtIzjavePosiljaoca.Left, txtIzjavePosiljaoca.Top - label61.Height - 2);
        }
    }
}
