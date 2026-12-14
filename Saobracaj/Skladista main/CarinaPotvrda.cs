using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;

namespace Saobracaj.Skladista_main
{
    // Potvrda prijema i otpreme (PotvrdiPrijem, PotvrdiOtpremu): korisnik se šalje samo ako procedura ima parametar
    // @Korisnik (skripta Carina_PaketA_Potvrda_Palete_2026_12.sql); stara procedura ga nema, pa bi poziv pao.
    public static class CarinaPotvrda
    {
        static readonly Dictionary<string, bool> imaKorisnika = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        public static void DodajKorisnika(SqlCommand cmd)
        {
            string procedura = cmd.CommandText;
            bool ima;
            lock (imaKorisnika)
                if (!imaKorisnika.TryGetValue(procedura, out ima))
                {
                    try
                    {
                        using (var con = new SqlConnection(cmd.Connection.ConnectionString))
                        using (var upit = new SqlCommand("SELECT COUNT(*) FROM sys.parameters WHERE object_id = OBJECT_ID(@p) AND name = '@Korisnik'", con))
                        {
                            upit.Parameters.AddWithValue("@p", "dbo." + procedura);
                            con.Open();
                            ima = Convert.ToInt32(upit.ExecuteScalar()) > 0;
                        }
                    }
                    catch (SqlException)
                    {
                        ima = false;
                    }
                    imaKorisnika[procedura] = ima;
                }
            if (!ima) return;
            string k = (Sifarnici.frmLogovanje.user ?? "").Trim();
            cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 20).Value = k.Length > 20 ? k.Substring(0, 20) : k;
        }
    }
}
