using Saobracaj.Theme;

namespace Saobracaj.MainLeget.Intermodalni
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): meni Intermodalni terminal. Pločice ostaju iste (tekst je naziv kartice za
    // prava, OtvoriFormuSaPravom(btn.Text, ...)); pozadina je radna površina, naslov kao u menijima HR i Održavanje,
    // pločice u mreži sa istim razmakom. Poziva se na kraju konstruktora.
    public partial class Intermodalni1
    {
        private void PrimeniSava()
        {
            SavaForme.Plocice(this, false);
            SavaForme.MrezaPlocica(57, 117, 32,
                new System.Windows.Forms.Control[] { btnIntermodalni11, btnIntermodalni12, btnIntermodalni13 },
                new System.Windows.Forms.Control[] { btnIntermodalni14, btnIntermodalni15 });
        }
    }
}
