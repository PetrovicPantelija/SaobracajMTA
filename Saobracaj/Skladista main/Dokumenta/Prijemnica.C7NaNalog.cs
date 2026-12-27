using System;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main.Dokumenta
{
    // Broj C7 unet na prijemnici vraća se na nalog za prijem i njegov magacinski predmet (BrojC7Naloga.cs, zahtev 27.12.2026,
    // MP): na nalogu se broj najčešće ne zna. Prazan broj na nalogu se popunjava bez pitanja; drugačiji se menja tek kad
    // korisnik potvrdi.
    public partial class Prijemnica
    {
        // poziva se iz Snimi (button24_Click), posle upisa prijemnice
        private void VratiC7NaNalog()
        {
            string c7 = txtSmestajniDokument.Text.Trim();
            if (RN <= 0 || c7 == "")
                return;
            if (c7.Length > BrojC7Naloga.MaxDuzina)
            {
                MessageBox.Show("Broj C7 ima više od " + BrojC7Naloga.MaxDuzina + " znakova i nije upisan na nalog za prijem.",
                    "Broj C7", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                using (var conn = new SqlConnection(connection))
                {
                    conn.Open();
                    string naNalogu = BrojC7Naloga.NaNalogu(conn, RN);
                    bool drugaciji = naNalogu != "" && !string.Equals(naNalogu, c7, StringComparison.OrdinalIgnoreCase);
                    if (drugaciji && MessageBox.Show("Na nalogu za prijem je broj C7 " + naNalogu + ", a na prijemnici " + c7 + ".\n\n"
                            + "Upisati " + c7 + " i na nalog (magacinski predmet)?",
                            "Broj C7", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        return;
                    BrojC7Naloga.Upisi(conn, RN, c7, drugaciji);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Broj C7 nije upisan na nalog za prijem: " + ex.Message);
            }
        }

        // poziva se iz Potvrdi prijemnicu, pre provere magacinskog predmeta: prijemnica snimljena pre ove izmene ima broj
        // samo kod sebe. Uzima se snimljeni broj (ne onaj iz polja) i popunjava samo prazan broj na nalogu.
        private void DopuniC7NaNalogu()
        {
            int idPrijemnice;
            if (RN <= 0 || !int.TryParse(txtPrijemnica.Text, out idPrijemnice))
                return;
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand("SELECT RTRIM(SmestajniDokument) FROM RNCarinskoSkladistePrijemnica WHERE ID = @ID", conn))
                {
                    cmd.Parameters.AddWithValue("@ID", idPrijemnice);
                    conn.Open();
                    string c7 = Convert.ToString(cmd.ExecuteScalar()).Trim();
                    if (c7 != "" && c7.Length <= BrojC7Naloga.MaxDuzina)
                        BrojC7Naloga.Upisi(conn, RN, c7, false);
                }
            }
            catch (Exception)
            {
                // provera magacinskog predmeta javlja ako broj C7 nedostaje
            }
        }
    }
}
