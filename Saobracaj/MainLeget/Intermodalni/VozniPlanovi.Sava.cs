using Saobracaj.Theme;

namespace Saobracaj.MainLeget.Intermodalni
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): meni Intermodalni terminal - vozni planovi. Pločice još nemaju funkciju
    // (narandžaste) i ostaju iste; pozadina je radna površina, naslov kao u menijima HR i Održavanje, pločice u mreži
    // sa istim razmakom i odmakom od naslova kao u meniju Intermodalni terminal. Poziva se na kraju konstruktora.
    public partial class VozniPlanovi
    {
        private void PrimeniSava()
        {
            SavaForme.Plocice(this, false);
            SavaForme.MrezaPlocica(label2.Left + 7, 106, 32,
                new System.Windows.Forms.Control[] { btmVozniPlanovi1, btmVozniPlanovi2, btmVozniPlanovi3 },
                new System.Windows.Forms.Control[] { btmVozniPlanovi4, btmVozniPlanovi5, btmVozniPlanovi6 });
        }
    }
}
