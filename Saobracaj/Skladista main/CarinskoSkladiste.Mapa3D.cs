using System.Drawing;

namespace Saobracaj.Skladista_main
{
    // Pločica „3D mapa polja“ (Mapa3D/Mapa3DFRM.cs): treći red, ispod Pregleda lagera, pored Kartice prometa.
    public partial class CarinskoSkladiste
    {
        private void Init3DMapa()
        {
            int razmakRedova = btnMagacinskaKnjiga.Top - btnPrijemRobe.Top;
            Mapa3D.Mapa3DDugme.Plocica(this, btnMagacinskaKnjiga,
                new Point(btnPregledLagera.Left, btnPregledLagera.Top + razmakRedova));
        }
    }
}
