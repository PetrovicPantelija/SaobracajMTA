using Saobracaj.Theme;

namespace Saobracaj.MainLeget.Intermodalni
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): meni Intermodalni terminal - komercijalni nalozi. Pločice ostaju iste (tekst je
    // naziv kartice za prava); pozadina je radna površina, naslov kao u menijima HR i Održavanje, pločice u mreži sa
    // istim razmakom kao u meniju Intermodalni terminal. Poziva se na kraju konstruktora.
    public partial class IntermodalniKomN
    {
        private void PrimeniSava()
        {
            SavaForme.Plocice(this, false);
            SavaForme.MrezaPlocica(83, 112, 32,
                new System.Windows.Forms.Control[] { btmKomercijalni1, btmKomercijalni2, btmKomercijalni3 },
                new System.Windows.Forms.Control[] { btmKomercijalni4, btmKomercijalni5, btmKomercijalni6 });
        }
    }
}
