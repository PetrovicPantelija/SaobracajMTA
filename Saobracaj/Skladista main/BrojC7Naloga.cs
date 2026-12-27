using System;
using System.Data;
using System.Data.SqlClient;

namespace Saobracaj.Skladista_main
{
    // Broj C7 (smeštajni dokument) je jedan za nalog za prijem i njegove prijemnice (zahtev 27.12.2026, MP). Na nalogu se
    // najčešće još ne zna, nego se unosi na prijemnici, pa se odatle vraća na nalog (RadniNalogSkladista.SmestajniDokument)
    // i na magacinski predmet (MagacinskiPredmet.BrojJCI), odakle ga čitaju potvrda prijemnice, razduženje, knjiga i
    // Skladištenje C7. Prijemnice snimljene pre ove izmene imaju broj samo kod sebe, pa se nalog bez broja dopunjuje sa njih.
    internal static class BrojC7Naloga
    {
        public const int MaxDuzina = 50;   // MagacinskiPredmet.BrojJCI je nvarchar(50); nalog i prijemnica imaju 100

        // broj sa magacinskog predmeta naloga, a ako ga nema, sa naloga; "" kad ga nema ni na jednom
        public static string NaNalogu(SqlConnection conn, int nalogID)
        {
            using (var cmd = new SqlCommand(@"
SELECT COALESCE((SELECT TOP 1 NULLIF(RTRIM(mp.BrojJCI), N'') FROM MagacinskiPredmet mp WHERE mp.RN = rns.ID ORDER BY mp.ID),
                NULLIF(RTRIM(rns.SmestajniDokument), N''), N'')
FROM RadniNalogSkladista rns
WHERE rns.ID = @ID", conn))
            {
                cmd.Parameters.AddWithValue("@ID", nalogID);
                return Convert.ToString(cmd.ExecuteScalar()).Trim();
            }
        }

        // broj sa poslednje prijemnice naloga koja ga ima; "" kad ga nijedna nema
        public static string NaPrijemnici(SqlConnection conn, int nalogID)
        {
            using (var cmd = new SqlCommand(@"
SELECT TOP 1 RTRIM(SmestajniDokument)
FROM RNCarinskoSkladistePrijemnica
WHERE RN = @ID AND NULLIF(RTRIM(SmestajniDokument), N'') IS NOT NULL
ORDER BY ID DESC", conn))
            {
                cmd.Parameters.AddWithValue("@ID", nalogID);
                return Convert.ToString(cmd.ExecuteScalar()).Trim();
            }
        }

        // upisuje broj na nalog i na sve njegove magacinske predmete; bez zamene popunjava samo prazna polja
        public static void Upisi(SqlConnection conn, int nalogID, string c7, bool zameni)
        {
            using (var cmd = new SqlCommand(
                "SET XACT_ABORT ON; BEGIN TRAN; " +
                "UPDATE RadniNalogSkladista SET SmestajniDokument = @C7 WHERE ID = @ID AND (@Zameni = 1 OR NULLIF(RTRIM(SmestajniDokument), N'') IS NULL); " +
                "UPDATE MagacinskiPredmet SET BrojJCI = @C7 WHERE RN = @ID AND (@Zameni = 1 OR NULLIF(RTRIM(BrojJCI), N'') IS NULL); " +
                "COMMIT;", conn))
            {
                cmd.Parameters.Add("@C7", SqlDbType.NVarChar, MaxDuzina).Value = c7.Trim();
                cmd.Parameters.AddWithValue("@ID", nalogID);
                cmd.Parameters.AddWithValue("@Zameni", zameni ? 1 : 0);
                cmd.ExecuteNonQuery();
            }
        }
    }
}
