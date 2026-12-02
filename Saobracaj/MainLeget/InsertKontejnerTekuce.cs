using System;
using System.Data;
using System.Data.SqlClient;

namespace Saobracaj.MainLeget
{
    internal class InsertKontejnerTekuce
    {
        public string connect = Sifarnici.frmLogovanje.connectionString;

        public void InsKontejnerTerkuce(string Kontejner, int Skladiste, int Pozicija, int Kvalitet, int TipKontejnera, double Kolicina)
        {
            Izvrsi(Komanda("InsertKontejnerTekuce", Kontejner, Skladiste, Pozicija, Kvalitet, TipKontejnera, Kolicina));
        }

        // Upis u transakciju pozivaoca (više stavki odjednom)
        public void InsKontejnerTerkuce(SqlTransaction tr, string Kontejner, int Skladiste, int Pozicija, int Kvalitet, int TipKontejnera, double Kolicina)
        {
            Izvrsi(Komanda("InsertKontejnerTekuce", Kontejner, Skladiste, Pozicija, Kvalitet, TipKontejnera, Kolicina), tr);
        }

        public void UpdKontejnerTerkuce(string Kontejner, int Skladiste, int Pozicija, int Kvalitet, int TipKontejnera, double Kolicina)
        {
            Izvrsi(Komanda("UpdateKontejnerTekuce", Kontejner, Skladiste, Pozicija, Kvalitet, TipKontejnera, Kolicina));
        }

        public void UpdKontejnerTerkuce(SqlTransaction tr, string Kontejner, int Skladiste, int Pozicija, int Kvalitet, int TipKontejnera, double Kolicina)
        {
            Izvrsi(Komanda("UpdateKontejnerTekuce", Kontejner, Skladiste, Pozicija, Kvalitet, TipKontejnera, Kolicina), tr);
        }

        private static SqlCommand Komanda(string procedura, string Kontejner, int Skladiste, int Pozicija, int Kvalitet, int TipKontejnera, double Kolicina)
        {
            SqlCommand cmd = new SqlCommand(procedura);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add("@Kontejner", SqlDbType.NVarChar, 50).Value = Kontejner;
            cmd.Parameters.Add("@Skladiste", SqlDbType.Int).Value = Skladiste;
            cmd.Parameters.Add("@Pozicija", SqlDbType.Int).Value = Pozicija;
            cmd.Parameters.Add("@Kvalitet", SqlDbType.Int).Value = Kvalitet;
            cmd.Parameters.Add("@TipKontejnera", SqlDbType.Int).Value = TipKontejnera;
            cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = Kolicina;
            return cmd;
        }

        // Bez transakcije pozivaoca upis ide u svojoj konekciji, kao do sada
        private void Izvrsi(SqlCommand cmd, SqlTransaction tr = null)
        {
            using (cmd)
            {
                try
                {
                    if (tr != null)
                    {
                        cmd.Connection = tr.Connection;
                        cmd.Transaction = tr;
                        cmd.ExecuteNonQuery();
                        return;
                    }
                    using (SqlConnection conn = new SqlConnection(connect))
                    {
                        conn.Open();
                        cmd.Connection = conn;
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (SqlException ex)
                {
                    throw new Exception("Neuspešna promena podataka: " + ex.Message, ex);
                }
            }
        }
    }
}
