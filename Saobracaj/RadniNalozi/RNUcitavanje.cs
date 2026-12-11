using System;
using System.Windows.Forms;

namespace Saobracaj.RadniNalozi
{
    // ITR-04: punjenje polja radnog naloga kad kolona u bazi moze biti NULL.
    // Ranije je Convert.ToInt32("") / Convert.ToDateTime("") prekidao ucitavanje
    // na pola, pa su ostala polja ostajala sa prethodnog naloga.
    internal static class RNUcitavanje
    {
        // NULL ili vrednost koje nema u listi ostavlja combo prazan
        public static void Combo(ComboBox cbo, object vrednost)
        {
            if (vrednost == null || vrednost == DBNull.Value || vrednost.ToString().Trim() == "")
                cbo.SelectedIndex = -1;
            else
                cbo.SelectedValue = Convert.ToInt32(vrednost);
        }

        // NULL prikazuje trenutno vreme, ne datum prethodnog naloga
        public static void Datum(DateTimePicker dtp, object vrednost)
        {
            if (vrednost == null || vrednost == DBNull.Value || vrednost.ToString().Trim() == "")
                dtp.Value = DateTime.Now;
            else
                dtp.Value = Convert.ToDateTime(vrednost);
        }

        // IT-16: datum realizacije sa stiklom. NULL = neoznacen (prazan), pa Sacuvaj
        // ne upisuje datum nerealizovanom nalogu. Poziva se i za nov nalog (vrednost null).
        public static void DatumRealizacije(DateTimePicker dtp, object vrednost)
        {
            dtp.ShowCheckBox = true;
            if (vrednost == null || vrednost == DBNull.Value || vrednost.ToString().Trim() == "")
            {
                dtp.Value = DateTime.Now; // predlog kad korisnik oznaci stiklu
                dtp.Checked = false;
            }
            else
            {
                dtp.Value = Convert.ToDateTime(vrednost);
                dtp.Checked = true;
            }
        }

        // Vrednost za upis: null kad stikla nije oznacena
        public static DateTime? DatumIliNull(DateTimePicker dtp)
        {
            if (dtp.ShowCheckBox && !dtp.Checked)
                return null;
            return dtp.Value;
        }

        public static void PorukaGreske(Exception ex)
        {
            MessageBox.Show("Radni nalog nije učitan: " + ex.Message + Environment.NewLine +
                "Izaberite nalog ponovo ili kliknite Novi.", "Učitavanje naloga", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // Sacuvaj posle neuspelog ucitavanja bi upisao polja prethodnog naloga
        public static bool SmeDaSnimi(bool ucitavanjeNeuspelo)
        {
            if (!ucitavanjeNeuspelo)
                return true;
            MessageBox.Show("Podaci izabranog naloga nisu učitani, pa Sačuvaj nije dozvoljen." + Environment.NewLine +
                "Izaberite nalog ponovo ili kliknite Novi.", "Sačuvaj", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
    }
}
