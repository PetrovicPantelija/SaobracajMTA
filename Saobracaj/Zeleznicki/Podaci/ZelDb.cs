using System;
using System.Data;
using System.Data.SqlClient;

namespace Saobracaj.Zeleznicki.Podaci
{
    // Podaci modula Železnički transport: tabele dbo.Zel* u bazi firme (iste kao u Amtegri,
    // Saobracaj\Zeleznicki\SQL\Zeleznicki_Sema_2026_12.sql). Veza je ista kao za ostatak programa (frmLogovanje.connectionString);
    // korisnik u kolonama CreatedBy/ModifiedBy je korisnik prijavljen u program.
    public static class ZelDb
    {
        public static string Konekcija()
        {
            return Saobracaj.Sifarnici.frmLogovanje.connectionString;
        }

        public static SqlConnection Otvori()
        {
            var con = new SqlConnection(Konekcija());
            con.Open();
            return con;
        }

        public static string Korisnik
        {
            get { return (Saobracaj.Sifarnici.frmLogovanje.user ?? "").Trim(); }
        }

        public static SqlParameter Param(string ime, SqlDbType tip, object vrednost)
        {
            return new SqlParameter(ime, tip) { Value = vrednost ?? DBNull.Value };
        }

        public static DataTable Tabela(string upit, params SqlParameter[] parametri)
        {
            var dt = new DataTable();
            using (var con = Otvori())
            using (var cmd = new SqlCommand(upit, con))
            {
                cmd.Parameters.AddRange(parametri);
                using (var da = new SqlDataAdapter(cmd))
                    da.Fill(dt);
            }
            return dt;
        }

        public static object Vrednost(string upit, params SqlParameter[] parametri)
        {
            using (var con = Otvori())
            using (var cmd = new SqlCommand(upit, con))
            {
                cmd.Parameters.AddRange(parametri);
                object o = cmd.ExecuteScalar();
                return o == DBNull.Value ? null : o;
            }
        }

        public static int Izvrsi(string upit, params SqlParameter[] parametri)
        {
            using (var con = Otvori())
            using (var cmd = new SqlCommand(upit, con))
            {
                cmd.Parameters.AddRange(parametri);
                return cmd.ExecuteNonQuery();
            }
        }

        // Više upisa u jednoj transakciji (uvoz TrainList-a, prenos u teretnicu): sve ili ništa
        public static T UTransakciji<T>(Func<SqlConnection, SqlTransaction, T> posao)
        {
            using (var con = Otvori())
            using (var tx = con.BeginTransaction())
            {
                T rezultat = posao(con, tx);
                tx.Commit();
                return rezultat;
            }
        }

        // Kratka provera za početni ekran modula: da li su tabele modula u bazi firme. Ne baca izuzetak.
        public static string ProveriTabele()
        {
            try
            {
                int broj = Convert.ToInt32(Vrednost("SELECT COUNT(*) FROM sys.tables WHERE name LIKE N'Zel%'"));
                if (broj == 0)
                    return "tabele modula nisu napravljene u ovoj bazi (Zeleznicki\\SQL\\Zeleznicki_Sema_2026_12.sql).";
                int pruga = Convert.ToInt32(Vrednost("SELECT COUNT(*) FROM dbo.ZelPruge"));
                return "tabela modula: " + broj + ", pruga u registru: " + pruga + ".";
            }
            catch (Exception ex)
            {
                return "greška: " + ex.Message;
            }
        }
    }
}
