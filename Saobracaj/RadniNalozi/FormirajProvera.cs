using System.Windows.Forms;

namespace Saobracaj.RadniNalozi
{
    // ITR-22: Formiraj u RN formama (RN1, RN2, RN4, RN5, RN6, RN7, RN12) bez učitanog prijema, otpreme ili naloga
    // padao je na Convert.ToInt32("") sa tehničkom porukom
    internal static class FormirajProvera
    {
        // true ako polje ima ID veći od nule; inače poruka i false. opis: "ID prijema", sta: "prijem"
        public static bool ImaID(TextBox polje, string opis, string sta)
        {
            int id;
            if (int.TryParse(polje.Text.Trim(), out id) && id > 0)
                return true;

            MessageBox.Show("Polje " + opis + " je prazno. Prvo izaberite " + sta + ", pa formirajte radni nalog.",
                "Formiraj", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
    }
}
