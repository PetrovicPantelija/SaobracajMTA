using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace Saobracaj.Skladista_main
{
    // Tačka 8 (27.12.2026): potvrda prijemnice upisuje samo Promet, a magacinska knjiga se upisuje posebno, čim je
    // prijemnica potvrđena i magacinski predmet popunjen (broj C7, vlasnik, koleta...). Skripta Carina_KnjigaPosebno_2026_12.sql;
    // bez nje PotvrdiPrijem i dalje upisuje oboje, pa program radi kao ranije.
    internal static class KnjigaPrijemnica
    {
        static readonly Dictionary<string, bool> odvojena = new Dictionary<string, bool>();

        // da li je skripta puštena; pamti se po konekciji, jer isti program radi za više firmi
        public static bool Odvojena(string connection)
        {
            bool ima;
            lock (odvojena)
                if (odvojena.TryGetValue(connection, out ima))
                    return ima;
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand(
                    "SELECT CASE WHEN OBJECT_ID('dbo.sp_NalogUKnjigu', 'P') IS NOT NULL " +
                    "AND COL_LENGTH('dbo.RNCarinskoSkladistePrijemnica', 'DatumKnjige') IS NOT NULL THEN 1 ELSE 0 END", conn))
                {
                    conn.Open();
                    ima = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                }
            }
            catch (SqlException)
            {
                return false;   // baza nedostupna: ne pamti se, proverava se ponovo
            }
            lock (odvojena)
                odvojena[connection] = ima;
            return ima;
        }

        // Upisuje u knjigu potvrđene, a još neupisane prijemnice naloga za prijem (poziva se posle Snimi prijemnice
        // i naloga, kad je možda unet broj C7). Vraća poruku za korisnika, "" kad nijedna nije upisana.
        public static string UpisiZaNalog(string connection, int nalogID)
        {
            if (nalogID <= 0 || !Odvojena(connection))
                return "";
            var upisane = new List<string>();
            using (var conn = new SqlConnection(connection))
            using (var cmd = new SqlCommand("sp_NalogUKnjigu", conn) { CommandType = CommandType.StoredProcedure })
            {
                cmd.Parameters.Add("@RN", SqlDbType.Int).Value = nalogID;
                cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 20).Value = Korisnik();
                conn.Open();
                using (var dr = cmd.ExecuteReader())
                    while (dr.Read())
                        if (Convert.ToBoolean(dr["Upisana"]))
                            upisane.Add(dr["Prijemnica"].ToString());
            }
            if (upisane.Count == 0)
                return "";
            return (upisane.Count == 1 ? "Prijemnica " + upisane[0] + " je upisana" : "Prijemnice " + string.Join(", ", upisane) + " su upisane")
                + " u magacinsku knjigu.";
        }

        // Dodatak poruci posle potvrde, iz reda koji vraća PotvrdiPrijem (UKnjizi, Nedostaje).
        public static string PorukaPoslePotvrde(bool uKnjizi, string nedostaje)
        {
            if (uKnjizi)
                return "\nUpisana je i u magacinsku knjigu.";
            return "\nU magacinsku knjigu još nije upisana" + (nedostaje == "" ? "." : " (nedostaje: " + nedostaje + ").")
                + "\nUpisaće se sama kad se magacinski predmet dopuni i snimi (na prijemnici ili na nalogu za prijem).";
        }

        static string Korisnik()
        {
            string k = (Sifarnici.frmLogovanje.user ?? "").Trim();
            return k.Length > 20 ? k.Substring(0, 20) : k;
        }
    }
}
