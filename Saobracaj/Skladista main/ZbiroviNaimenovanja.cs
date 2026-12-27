using System.Data.SqlClient;

namespace Saobracaj.Skladista_main
{
    // Koleta, neto i bruto magacinskog predmeta su zbir njegovih naimenovanja (RNCarinskoStavke).
    // Ekran naloga ih je samo prikazivao, a u MagacinskiPredmet su ostajali prazni dok nalog nije LO,
    // pa je potvrda prijemnice javljala da magacinski predmet nije popunjen (27.12.2026).
    public static class ZbiroviNaimenovanja
    {
        // Upisuje zbirove u sve magacinske predmete naloga. Predmet bez naimenovanja se ne dira,
        // osim kad je iPrazne = true (posle brisanja poslednjeg naimenovanja zbir se prazni).
        public static void Upisi(string connection, int nalogID, bool iPrazne = false)
        {
            if (nalogID <= 0)
                return;
            using (var conn = new SqlConnection(connection))
            using (var cmd = new SqlCommand(
                "UPDATE mp SET Koleta = z.Koleta, Neto = z.Neto, Bruto = z.Bruto " +
                "FROM dbo.MagacinskiPredmet mp " +
                "CROSS APPLY (SELECT COUNT(*) AS Broj, SUM(s.Koleta) AS Koleta, SUM(s.Neto) AS Neto, SUM(s.Bruto) AS Bruto " +
                "             FROM dbo.RNCarinskoStavke s WHERE s.IDNadredjena = mp.ID) z " +
                "WHERE mp.RN = @RN AND (@IPrazne = 1 OR z.Broj > 0)", conn))
            {
                cmd.Parameters.AddWithValue("@RN", nalogID);
                cmd.Parameters.AddWithValue("@IPrazne", iPrazne ? 1 : 0);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}
