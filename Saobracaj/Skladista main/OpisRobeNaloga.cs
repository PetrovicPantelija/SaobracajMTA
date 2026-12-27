using System;
using System.Data.SqlClient;

namespace Saobracaj.Skladista_main
{
    // Opis robe je jedan za nalog za prijem i njegovu prijemnicu (zahtev 27.12.2026): izmena na jednoj formi vidi se na drugoj.
    // Čuva se na nalogu (RadniNalogSkladista.VrstaRobe: prijemnica i Carinsko obeležje je čitaju, a niko je nije upisivao) i na
    // magacinskom predmetu naloga (MagacinskiPredmet.OpisRobe, odakle ga nalog čita). Procedura UpdateRadniNalogSkladistaDirektni
    // menja opis na magacinskom predmetu samo kad se promeni magacinski broj, pa izmena opisa na nalogu nije ostajala u bazi.
    internal static class OpisRobeNaloga
    {
        public const int MaxDuzina = 500;   // obe kolone su nvarchar(500)

        // opis sa magacinskog predmeta naloga, a ako ga nema, sa naloga; "" kad nema nijednog
        public static string Ucitaj(string connection, int nalogID)
        {
            if (nalogID <= 0)
                return "";
            using (var conn = new SqlConnection(connection))
            using (var cmd = new SqlCommand(@"
SELECT COALESCE((SELECT TOP 1 NULLIF(RTRIM(CONVERT(nvarchar(500), mp.OpisRobe)), N'')
                 FROM MagacinskiPredmet mp WHERE mp.RN = @ID ORDER BY mp.ID),
                NULLIF(RTRIM(CONVERT(nvarchar(500), rns.VrstaRobe)), N''), N'')
FROM RadniNalogSkladista rns
WHERE rns.ID = @ID", conn))
            {
                cmd.Parameters.AddWithValue("@ID", nalogID);
                conn.Open();
                object opis = cmd.ExecuteScalar();
                return opis == null || opis == DBNull.Value ? "" : opis.ToString().Trim();
            }
        }

        // prazan opis briše opis i na nalogu i na magacinskom predmetu
        public static void Snimi(string connection, int nalogID, string opis)
        {
            if (nalogID <= 0)
                return;
            opis = (opis ?? "").Trim();
            if (opis.Length > MaxDuzina)
                opis = opis.Substring(0, MaxDuzina);
            using (var conn = new SqlConnection(connection))
            using (var cmd = new SqlCommand(
                "UPDATE RadniNalogSkladista SET VrstaRobe = @Opis WHERE ID = @ID; " +
                "UPDATE MagacinskiPredmet SET OpisRobe = @Opis WHERE RN = @ID", conn))
            {
                cmd.Parameters.Add("@Opis", System.Data.SqlDbType.NVarChar, MaxDuzina).Value = opis == "" ? (object)DBNull.Value : opis;
                cmd.Parameters.AddWithValue("@ID", nalogID);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}
