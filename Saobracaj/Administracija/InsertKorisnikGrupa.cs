using Saobracaj.Sifarnici;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Saobracaj.Administracija
{
    class InsertKorisnikGrupa
    {
        public string connect = frmLogovanje.connectionString;
        public void InsKorisnikGrupa(string Korisnik, int IdGrupe)
        {
            SqlConnection conn = new SqlConnection(connect);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "InsertKorisnikGrupa";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter paramKorisnik = new SqlParameter();
            paramKorisnik.ParameterName = "@Korisnik";
            paramKorisnik.SqlDbType = SqlDbType.NChar;
            paramKorisnik.Size = 50;
            paramKorisnik.Direction = ParameterDirection.Input;
            paramKorisnik.Value = Korisnik;
            cmd.Parameters.Add(paramKorisnik);

            SqlParameter paramId = new SqlParameter();
            paramId.ParameterName = "@IdGrupe";
            paramId.SqlDbType = SqlDbType.Int;
            paramId.Direction = ParameterDirection.Input;
            paramId.Value = IdGrupe;
            cmd.Parameters.Add(paramId);

            conn.Open();
            SqlTransaction tran = conn.BeginTransaction();
            cmd.Transaction = tran;
            try
            {
                cmd.ExecuteNonQuery();
                tran.Commit();
                tran = conn.BeginTransaction();
                cmd.Transaction = tran;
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
        /* public void UpdateKorisnikGrupa(string Korisnik, int IdGrupe)
         {
             SqlConnection conn = new SqlConnection(connect);
             SqlCommand cmd = conn.CreateCommand();
             cmd.CommandText = "UpdateKorisnikGrupa";
             cmd.CommandType = CommandType.StoredProcedure;

             SqlParameter paramKorisnik = new SqlParameter();
             paramKorisnik.ParameterName = "@Korisnik";
             paramKorisnik.SqlDbType = SqlDbType.NChar;
             paramKorisnik.Size = 50;
             paramKorisnik.Direction = ParameterDirection.Input;
             paramKorisnik.Value = Korisnik;
             cmd.Parameters.Add(paramKorisnik);

             SqlParameter paramId = new SqlParameter();
             paramId.ParameterName = "@IdGrupe";
             paramId.SqlDbType = SqlDbType.Int;
             paramId.Direction = ParameterDirection.Input;
             paramId.Value = IdGrupe;
             cmd.Parameters.Add(paramId);
             conn.Open();
             SqlTransaction tran = conn.BeginTransaction();
             cmd.Transaction = tran;
             try
             {
                 cmd.ExecuteNonQuery();
                 tran.Commit();
                 tran = conn.BeginTransaction();
                 cmd.Transaction = tran;
             }
             catch (SqlException ex)
             {
                 throw new Exception("Neuspešano brisanje: " + ex.Message, ex);
             }
             finally
             {
                 conn.Close();
             }
         }*/
        public void DeleteKorisnikGrupa(string Korisnik, int IdGrupe)
        {
            SqlConnection conn = new SqlConnection(connect);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "DeleteKorisnikGrupa";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter paramKorisnik = new SqlParameter();
            paramKorisnik.ParameterName = "@Korisnik";
            paramKorisnik.SqlDbType = SqlDbType.NChar;
            paramKorisnik.Size = 50;
            paramKorisnik.Direction = ParameterDirection.Input;
            paramKorisnik.Value = Korisnik;
            cmd.Parameters.Add(paramKorisnik);

            SqlParameter paramId = new SqlParameter();
            paramId.ParameterName = "@IdGrupe";
            paramId.SqlDbType = SqlDbType.Int;
            paramId.Direction = ParameterDirection.Input;
            paramId.Value = IdGrupe;
            cmd.Parameters.Add(paramId);
            conn.Open();
            SqlTransaction tran = conn.BeginTransaction();
            cmd.Transaction = tran;
            try
            {
                cmd.ExecuteNonQuery();
                tran.Commit();
                tran = conn.BeginTransaction();
                cmd.Transaction = tran;
            }
            catch (SqlException ex)
            {
                throw new Exception("Neuspešano brisanje: " + ex.Message, ex);
            }
            finally
            {
                conn.Close();
            }
        }
    }
}
