using Saobracaj.Theme;

namespace Saobracaj.MainLeget.Kapija
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): meni Kapija. Pločice ostaju iste; pozadina je radna površina, a naslov kao
    // u menijima HR i Održavanje. Poziva se na kraju konstruktora.
    public partial class frmKapija1
    {
        private void PrimeniSava()
        {
            SavaForme.Plocice(this, false);
            // pločice se otvaraju preko ShowChild / Show, tekst se nigde ne poredi: obična slova umesto delova velikim slovima
            sfButton6.Text = "Lista svih naloga";
            sfButton4.Text = "Lista naloga u najavi";
            sfButton5.Font = sfButton1.Font;   // jedina pločica bez fonta iz Designer-a (imala je sitan font forme)

            // pločice u mreži: ista leva ivica i širina u koloni
            sfButton4.SetBounds(sfButton1.Left, sfButton4.Top, sfButton1.Width, sfButton4.Height);
            sfButton3.Width = sfButton6.Width = sfButton1.Width;
        }
    }
}
