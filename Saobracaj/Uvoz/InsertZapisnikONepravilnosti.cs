using Microsoft.ReportingServices.Diagnostics.Internal;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Saobracaj.Uvoz
{
    internal class InsertZapisnikONepravilnosti
    {
        string connection = Sifarnici.frmLogovanje.connectionString;

        public void InsZapisnikONepravilnosti(int NalogID, string Napomena, string BrojKontejnera, int VrstaKontejnera, string BrojPlombe, string OstalePlombe)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "InsertZapisnikONepravilnosti";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter nalogid = new SqlParameter();
            nalogid.ParameterName = "@NalogID";
            nalogid.SqlDbType = SqlDbType.Int;
            nalogid.Direction = ParameterDirection.Input;
            nalogid.Value = NalogID;
            cmd.Parameters.Add(nalogid);

            SqlParameter napomena = new SqlParameter();
            napomena.ParameterName = "@Napomena";
            napomena.SqlDbType = SqlDbType.NVarChar;
            napomena.Size = 500;
            napomena.Direction = ParameterDirection.Input;
            napomena.Value = Napomena;
            cmd.Parameters.Add(napomena);


            SqlParameter brojkontejnera = new SqlParameter();
            brojkontejnera.ParameterName = "@BrojKontejnera";
            brojkontejnera.SqlDbType = SqlDbType.NVarChar;
            brojkontejnera.Size = 50;
            brojkontejnera.Direction = ParameterDirection.Input;
            brojkontejnera.Value = BrojKontejnera;
            cmd.Parameters.Add(brojkontejnera);

            SqlParameter vrstakontejnera = new SqlParameter();
            vrstakontejnera.ParameterName = "@VrstaKontejnera";
            vrstakontejnera.SqlDbType = SqlDbType.Int;
            vrstakontejnera.Direction = ParameterDirection.Input;
            vrstakontejnera.Value = VrstaKontejnera;
            cmd.Parameters.Add(vrstakontejnera);

            SqlParameter brojplombe = new SqlParameter();
            brojplombe.ParameterName = "@BrojPlombe";
            brojplombe.SqlDbType = SqlDbType.NVarChar;
            brojplombe.Size = 30;
            brojplombe.Direction = ParameterDirection.Input;
            brojplombe.Value = BrojPlombe;
            cmd.Parameters.Add(brojplombe);

            SqlParameter ostaleplombe = new SqlParameter();
            ostaleplombe.ParameterName = "@OstalePlombe";
            ostaleplombe.SqlDbType = SqlDbType.NVarChar;
            ostaleplombe.Size = 50;
            ostaleplombe.Direction = ParameterDirection.Input;
            ostaleplombe.Value = OstalePlombe;
            cmd.Parameters.Add(ostaleplombe);


            conn.Open();
            SqlTransaction myTransaction = conn.BeginTransaction();
            cmd.Transaction = myTransaction;
            try
            {
                cmd.ExecuteNonQuery();
                myTransaction.Commit();
                myTransaction = conn.BeginTransaction();
                cmd.Transaction = myTransaction;
            }

            catch (SqlException ex)
            {
                throw new Exception("Neuspešan upis: " + ex.Message, ex);
            }

            finally
            {
                conn.Close();

            }
        }

        // Izmena zapisnika naloga; ako ih ima više (duplikati iz ranijih upisa), svi dobijaju iste podatke.
        public void UpdZapisnikONepravilnosti(int NalogID, string Napomena, string BrojKontejnera, int VrstaKontejnera, string BrojPlombe, string OstalePlombe)
        {
            using (SqlConnection conn = new SqlConnection(connection))
            using (SqlCommand cmd = new SqlCommand(
                "UPDATE ZapisnikONepravilnosti SET Napomena = @Napomena, BrojKontejnera = @BrojKontejnera, VrstaKontejnera = @VrstaKontejnera, " +
                "BrojPlombe = @BrojPlombe, OstalePlombe = @OstalePlombe WHERE NalogID = @NalogID", conn))
            {
                cmd.Parameters.Add("@NalogID", SqlDbType.Int).Value = NalogID;
                cmd.Parameters.Add("@Napomena", SqlDbType.NVarChar, 500).Value = Napomena;
                cmd.Parameters.Add("@BrojKontejnera", SqlDbType.NVarChar, 50).Value = BrojKontejnera;
                cmd.Parameters.Add("@VrstaKontejnera", SqlDbType.Int).Value = VrstaKontejnera;
                cmd.Parameters.Add("@BrojPlombe", SqlDbType.NVarChar, 30).Value = BrojPlombe;
                cmd.Parameters.Add("@OstalePlombe", SqlDbType.NVarChar, 50).Value = OstalePlombe;
                try
                {
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                catch (SqlException ex)
                {
                    throw new Exception("Neuspešna izmena: " + ex.Message, ex);
                }
            }
        }

        public void DelZapisnikONepravilnosti(int NalogID)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "DeleteZapisnikONepravilnosti";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter nalogid = new SqlParameter();
            nalogid.ParameterName = "@NalogID";
            nalogid.SqlDbType = SqlDbType.Int;
            nalogid.Direction = ParameterDirection.Input;
            nalogid.Value = NalogID;
            cmd.Parameters.Add(nalogid);


            conn.Open();
            SqlTransaction myTransaction = conn.BeginTransaction();
            cmd.Transaction = myTransaction;
            try
            {
                cmd.ExecuteNonQuery();
                myTransaction.Commit();
                myTransaction = conn.BeginTransaction();
                cmd.Transaction = myTransaction;
            }

            catch (SqlException ex)
            {
                throw new Exception("Brisanje neuspešno: " + ex.Message, ex);
            }

            finally
            {
                conn.Close();

            }
        }


    }
}
