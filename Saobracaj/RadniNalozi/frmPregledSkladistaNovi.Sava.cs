using Saobracaj.Theme;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): mapa skladišta. Crtež terena, boje polja (zauzetost, postavlja ih Load) i tekst
    // polja (Load i klik ga porede sa nazivom skladišta) ostaju isti; menja se samo font u Segoe UI iste veličine.
    // Poziva se na kraju konstruktora.
    public partial class frmPregledSkladistaNovi
    {
        private void PrimeniSava()
        {
            var fontovi = new Dictionary<float, Font>();
            foreach (var c in SavaForme.SveKontrole(this))
            {
                if (!(c is Button) && !(c is Label))
                    continue;
                Font f;
                if (!fontovi.TryGetValue(c.Font.Size, out f))
                    fontovi[c.Font.Size] = f = new Font("Segoe UI", c.Font.Size);
                c.Font = f;
            }
        }
    }
}
