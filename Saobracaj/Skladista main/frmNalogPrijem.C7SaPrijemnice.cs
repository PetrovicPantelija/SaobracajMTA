using System;
using System.Data.SqlClient;

namespace Saobracaj.Skladista_main
{
    // Broj C7 (zahtev 27.12.2026, MP): na nalogu se najčešće ne zna, nego se unosi na prijemnici, koja ga pri snimanju vraća
    // na nalog i magacinski predmet (BrojC7Naloga.cs). Nalog bez broja ga ovde preuzima iz baze (prijemnica snimljena dok je
    // nalog bio otvoren) ili sa prijemnice snimljene pre ove izmene, koja ga ima samo kod sebe; tada ga upisuje i na nalog.
    // Kad je polje popunjeno, ništa se ne menja.
    public partial class frmNalogPrijem
    {
        private bool c7Povezan;

        // poziva se na kraju VratiPodatkeMP (učitavanje naloga i posle Snimi)
        private void PreuzmiC7SaPrijemnice()
        {
            if (!c7Povezan)
            {
                c7Povezan = true;
                VisibleChanged += (s, e) => { if (Visible) PreuzmiC7SaPrijemnice(); };
                Activated += (s, e) => PreuzmiC7SaPrijemnice();
            }

            int nalogID;
            if (txtSmestajniDokument.Text.Trim() != "" || !int.TryParse(txtID.Text, out nalogID) || nalogID <= 0)
                return;
            try
            {
                using (var conn = new SqlConnection(connection))
                {
                    conn.Open();
                    string c7 = BrojC7Naloga.NaNalogu(conn, nalogID);
                    if (c7 == "")
                    {
                        c7 = BrojC7Naloga.NaPrijemnici(conn, nalogID);
                        if (c7 == "" || c7.Length > BrojC7Naloga.MaxDuzina)
                            return;
                        BrojC7Naloga.Upisi(conn, nalogID, c7, false);
                    }
                    txtSmestajniDokument.Text = c7;   // TextChanged ga prepisuje i u Broj JCI
                }
            }
            catch (Exception)
            {
                // polje ostaje prazno, kao do sada; broj se unosi na prijemnici
            }
        }
    }
}
