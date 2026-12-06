using System.Drawing;

namespace Saobracaj.Skladista_main
{
    // Pločica „3D mapa polja“ (Mapa3D/Mapa3DFRM.cs): treći red, ispod Magacinske knjige.
    public partial class KomercijalnoSkladiste
    {
        private void Init3DMapa()
        {
            int razmakRedova = btnMagacinskaKnjiga.Top - btnPrijemRobe.Top;
            var plocica = Mapa3D.Mapa3DDugme.Plocica(this, btnMagacinskaKnjiga,
                new Point(btnMagacinskaKnjiga.Left, btnMagacinskaKnjiga.Top + razmakRedova));

            // Magacinska knjiga je ovde narandžasta (OS-10, još nema funkciju); 3D mapa radi, pa dobija boju pločice Prijem robe
            plocica.BackColor = btnPrijemRobe.BackColor;
            plocica.Style.BackColor = btnPrijemRobe.Style.BackColor;
            plocica.Style.DisabledBackColor = btnPrijemRobe.Style.BackColor;
            plocica.Style.FocusedBackColor = btnPrijemRobe.Style.BackColor;
            plocica.Style.PressedBackColor = btnPrijemRobe.Style.BackColor;
        }
    }
}
