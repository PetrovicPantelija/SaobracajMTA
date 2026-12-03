using Microsoft.ReportingServices.Diagnostics.Internal;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Saobracaj.Uvoz
{
    
    internal class InsertZapisnikOOstecenju
    {
        string connection = Sifarnici.frmLogovanje.connectionString;


        public void InsZapisnikOOStecenju(int NalogID, string Napomena)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "InsertZapisnikOOstecenju";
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

        // OPR-23: da li za nalog vec postoji zapisnik
        public bool PostojiZapisnikOOstecenju(int NalogID)
        {
            using (SqlConnection conn = new SqlConnection(connection))
            using (SqlCommand cmd = new SqlCommand("select count(*) from ZapisnikOOStecenju where NalogID = @NalogID", conn))
            {
                cmd.Parameters.Add("@NalogID", SqlDbType.Int).Value = NalogID;
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // OPR-23: izmena napomene postojeceg zapisnika (nema procedure za izmenu, pa direktan upit)
        public void UpdZapisnikOOstecenju(int NalogID, string Napomena)
        {
            using (SqlConnection conn = new SqlConnection(connection))
            using (SqlCommand cmd = new SqlCommand("update ZapisnikOOStecenju set Napomena = @Napomena where NalogID = @NalogID", conn))
            {
                cmd.Parameters.Add("@NalogID", SqlDbType.Int).Value = NalogID;
                cmd.Parameters.Add("@Napomena", SqlDbType.NVarChar, 500).Value = Napomena ?? "";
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

        public void DelZapisnikOOstecenju(int NalogID)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "DeleteZapisnikOOstecenju";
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
                throw new Exception("Neuspešan upis: " + ex.Message, ex);
            }

            finally
            {
                conn.Close();

            }
        }



    }
}
