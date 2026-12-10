using System;
using System.Windows.Forms;

namespace Saobracaj
{
    // LG-37: potvrda brisanja kaže šta se briše. Kad ništa nije izabrano, javlja to
    // pre pitanja, pa se više ne pita „Obrisati?“ za zapis koji ne postoji.
    internal static class PotvrdaBrisanja
    {
        // Jedan zapis. sta je u akuzativu („vrstu plombe“), oznaka je ID, šifra ili naziv iz polja.
        // nazivOznake prazan: oznaka se prikazuje pod navodnicima („Obrisati korisnika „pera.p“?“).
        public static bool Pitaj(string sta, object oznaka, string nazivOznake = "ID", string naslov = "Brisanje")
        {
            string o = oznaka == null || oznaka == DBNull.Value ? "" : oznaka.ToString().Trim();
            if (o == "")
            {
                MessageBox.Show("Izaberite " + sta + " za brisanje.", naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            string opis = string.IsNullOrEmpty(nazivOznake)
                ? sta + " „" + o + "“"
                : sta + " (" + nazivOznake + " " + o + ")";
            return MessageBox.Show("Obrisati " + opis + "?", naslov, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        // Izabrani redovi tabele. sta je u akuzativu množine („rute putnog naloga“).
        public static bool PitajRedove(DataGridView dgv, string sta, string naslov = "Brisanje")
        {
            int n = dgv.SelectedRows.Count;
            if (n == 0)
            {
                MessageBox.Show("Izaberite " + sta + " u tabeli za brisanje.", naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            return MessageBox.Show("Obrisati " + sta + " (izabranih redova: " + n + ")?", naslov, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
        }

        // Svi redovi tabele (brisanje ne zavisi od izbora).
        public static bool PitajSve(DataGridView dgv, string sta, string naslov = "Brisanje")
        {
            int n = dgv.Rows.Count - (dgv.AllowUserToAddRows ? 1 : 0);
            if (n <= 0)
            {
                MessageBox.Show("Tabela je prazna, nema šta da se obriše.", naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            return MessageBox.Show("Obrisati SVE " + sta + " iz tabele (redova: " + n + ")?", naslov, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
        }
    }
}
