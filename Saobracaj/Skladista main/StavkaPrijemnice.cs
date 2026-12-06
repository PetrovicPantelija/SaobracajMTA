using System;
using System.Collections.Concurrent;
using System.Data;
using System.Data.SqlClient;

namespace Saobracaj.Skladista_main
{
    // OSK-05: veza reda otpreme (RNCarinskoSkladisteOtpremaStavkePom) i stavke otpremnice
    // (RNCarinskoSkladisteOtpremnicaStavke) sa stavkom prijemnice. Posle skripte Carina_StavkaPrijemnice_2026_12.sql
    // oba reda čuvaju ID stavke prijemnice (IDStavkePrijemnice), pa promena naziva ili pozicije ne kida vezu.
    // Redovi bez ID-ja (stari, ili oni koje skripta nije mogla jednoznačno da poveže) i baza bez skripte
    // vezuju se po tekstu, kao do sada.
    internal static class StavkaPrijemnice
    {
        static readonly ConcurrentDictionary<string, bool> imaKolonu = new ConcurrentDictionary<string, bool>();

        public static bool ImaKolonu(string connection)
        {
            bool ima;
            if (imaKolonu.TryGetValue(connection, out ima))
                return ima;
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand(@"SELECT CASE WHEN COL_LENGTH('dbo.RNCarinskoSkladisteOtpremaStavkePom', 'IDStavkePrijemnice') IS NULL
                                                               OR COL_LENGTH('dbo.RNCarinskoSkladisteOtpremnicaStavke', 'IDStavkePrijemnice') IS NULL THEN 0 ELSE 1 END", conn))
                {
                    conn.Open();
                    ima = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                }
            }
            catch (SqlException)
            {
                return false;   // ne pamti se: sledeći put se proverava ponovo
            }
            imaKolonu[connection] = ima;
            return ima;
        }

        // Uslov da red x (otprema ili otpremnica) pripada stavci prijemnice p.
        // prijemnicaX: izraz za prijemnicu reda x (pom.Prijemnica, odnosno ot.Prijemnica za otpremnicu).
        // p mora imati kolone IDSkladisneStavke, Prijemnica, NHM, Naziv, Naimenovanje, JM, Valuta, Pozicija i VrstaPaleta.
        public static string Uslov(bool imaKolonu, string x, string prijemnicaX, string p)
        {
            string poTekstu =
                prijemnicaX + " = " + p + ".Prijemnica" +
                " AND ISNULL(" + x + ".NHM, 0) = ISNULL(" + p + ".NHM, 0)" +
                " AND RTRIM(ISNULL(" + x + ".Naziv, '')) = RTRIM(ISNULL(" + p + ".Naziv, ''))" +
                " AND RTRIM(ISNULL(" + x + ".Naimenovanje, '')) = RTRIM(ISNULL(" + p + ".Naimenovanje, ''))" +
                " AND RTRIM(ISNULL(" + x + ".JM, '')) = RTRIM(ISNULL(" + p + ".JM, ''))" +
                " AND RTRIM(ISNULL(" + x + ".Valuta, '')) = RTRIM(ISNULL(" + p + ".Valuta, ''))" +
                " AND RTRIM(ISNULL(" + x + ".Pozicija, '')) = RTRIM(ISNULL(" + p + ".Pozicija, ''))" +
                " AND ISNULL(" + x + ".VrstaPaleta, 0) = ISNULL(" + p + ".VrstaPaleta, 0)";

            if (!imaKolonu)
                return "(" + poTekstu + ")";

            return "(" + x + ".IDStavkePrijemnice = " + p + ".IDSkladisneStavke OR (" + x + ".IDStavkePrijemnice IS NULL AND " + poTekstu + "))";
        }

        // Otpremljeno i rezervisano po stavci prijemnice, za upit čiji CTE Primljeno ima kolone iz Uslov().
        // Zavrseno: potvrđene otpremnice. PomOstali: otvorene otpreme osim naloga @parametarRN.
        public static string ZavrsenoIPomOstali(bool imaKolonu, string parametarRN)
        {
            return Zavrseno(imaKolonu) + "," + @"
PomOstali AS
(
    SELECT
        p.IDSkladisneStavke,
        SUM(ISNULL(pom.Koleta, 0)) AS PomKoleta,
        SUM(ISNULL(pom.Bruto, 0)) AS PomBruto,
        SUM(ISNULL(pom.Neto, 0)) AS PomNeto,
        SUM(ISNULL(pom.Vrednost, 0)) AS PomVrednost
    FROM RNCarinskoSkladisteOtpremaStavkePom pom
    INNER JOIN Primljeno p
        ON " + Uslov(imaKolonu, "pom", "pom.Prijemnica", "p") + @"
    WHERE ISNULL(pom.IDNadredjena, 0) <> ISNULL(" + parametarRN + @", 0)
    GROUP BY p.IDSkladisneStavke
)";
        }

        public static string Zavrseno(bool imaKolonu)
        {
            return @"
Zavrseno AS
(
    SELECT
        p.IDSkladisneStavke,
        SUM(ISNULL(st.Koleta, 0)) AS ZavrsenoKoleta,
        SUM(ISNULL(st.Bruto, 0)) AS ZavrsenoBruto,
        SUM(ISNULL(st.Neto, 0)) AS ZavrsenoNeto,
        SUM(ISNULL(st.Vrednost, 0)) AS ZavrsenaVrednost
    FROM RNCarinskoSkladisteOtpremnicaStavke st
    INNER JOIN RNCarinskoSkladisteOtpremnica ot
        ON st.IDNadredjena = ot.ID
    INNER JOIN Primljeno p
        ON " + Uslov(imaKolonu, "st", "ot.Prijemnica", "p") + @"
    GROUP BY p.IDSkladisneStavke
)";
        }

        // Posle upisa ili izmene otpremnice: stavke otpremnice dobijaju ID stavke prijemnice iz otpreme
        // (procedura dbo.sp_Otpremnica_PoveziStavkePrijemnice iz skripte). Bez skripte ne radi ništa.
        public static void PoveziOtpremnicu(string connection, int idOtpremnice)
        {
            if (idOtpremnice <= 0 || !ImaKolonu(connection))
                return;
            using (var conn = new SqlConnection(connection))
            using (var cmd = new SqlCommand("IF OBJECT_ID('dbo.sp_Otpremnica_PoveziStavkePrijemnice', 'P') IS NOT NULL EXEC dbo.sp_Otpremnica_PoveziStavkePrijemnice @ID", conn))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = idOtpremnice;
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}
