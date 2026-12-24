using Saobracaj.Sifarnici;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Saobracaj.Administracija
{
    internal class InsertKorisnici
    {
        public void InsKorisnici(string Korisnik, string Password, int Zakljucavanje, int DeSifra)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "InsertKorisnici";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@Korisnik";
            parameter.SqlDbType = SqlDbType.NChar;
            parameter.Size = 50;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = Korisnik;
            myCommand.Parameters.Add(parameter);

            SqlParameter parameter1 = new SqlParameter();
            parameter1.ParameterName = "@Password";
            parameter1.SqlDbType = SqlDbType.NChar;
            parameter1.Size = 20;
            parameter1.Direction = ParameterDirection.Input;
            parameter1.Value = Password;
            myCommand.Parameters.Add(parameter1);

            SqlParameter parameter2 = new SqlParameter();
            parameter2.ParameterName = "@Zakljucavanje";
            parameter2.SqlDbType = SqlDbType.Int;
            parameter2.Direction = ParameterDirection.Input;
            parameter2.Value = Zakljucavanje;
            myCommand.Parameters.Add(parameter2);

            SqlParameter parameter3 = new SqlParameter();
            parameter3.ParameterName = "@DeSifra";
            parameter3.SqlDbType = SqlDbType.Int;
            parameter3.Direction = ParameterDirection.Input;
            parameter3.Value = DeSifra;
            myCommand.Parameters.Add(parameter3);

            myConnection.Open();
            SqlTransaction myTransaction = myConnection.BeginTransaction();
            myCommand.Transaction = myTransaction;
            try
            {
                myCommand.ExecuteNonQuery();
                myTransaction.Commit();
                myTransaction = myConnection.BeginTransaction();
                myCommand.Transaction = myTransaction;
            }
            catch (SqlException ex)
            {
                throw new Exception("Neuspešan upis NHM brojeva: " + ex.Message, ex);
            }
            finally
            {
                myConnection.Close();

            }
        }

        // Izmena postojećeg korisnika (nema procedure za izmenu). Prazna lozinka se ne menja.
        // Vraća broj izmenjenih redova: 0 znači da korisnik ne postoji.
        public int UpdateKorisnici(string Korisnik, string Password, int DeSifra)
        {
            bool menjaLozinku = !string.IsNullOrEmpty(Password);
            string sql = menjaLozinku
                ? "UPDATE Korisnici SET Password = @Password, DeSifra = @DeSifra WHERE Korisnik = @Korisnik"
                : "UPDATE Korisnici SET DeSifra = @DeSifra WHERE Korisnik = @Korisnik";

            using (SqlConnection myConnection = new SqlConnection(Saobracaj.Sifarnici.frmLogovanje.connectionString))
            using (SqlCommand myCommand = new SqlCommand(sql, myConnection))
            {
                myCommand.Parameters.Add("@Korisnik", SqlDbType.NChar, 50).Value = Korisnik;
                myCommand.Parameters.Add("@DeSifra", SqlDbType.Int).Value = DeSifra;
                if (menjaLozinku)
                    myCommand.Parameters.Add("@Password", SqlDbType.NChar, 20).Value = Password;
                try
                {
                    myConnection.Open();
                    return myCommand.ExecuteNonQuery();
                }
                catch (SqlException ex)
                {
                    throw new Exception("Izmena korisnika neuspešna: " + ex.Message, ex);
                }
            }
        }

        public void DeleteKorisnici(string Korisnik)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "DeleteKorisnici";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@Korisnik";
            parameter.SqlDbType = SqlDbType.NChar;
            parameter.Size = 50;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = Korisnik;
            myCommand.Parameters.Add(parameter);

            myConnection.Open();
            SqlTransaction myTransaction = myConnection.BeginTransaction();
            myCommand.Transaction = myTransaction;
            try
            {
                myCommand.ExecuteNonQuery();
                myTransaction.Commit();
                myTransaction = myConnection.BeginTransaction();
                myCommand.Transaction = myTransaction;
            }
            catch (SqlException ex)
            {
                throw new Exception("Brisanje neuspešno: " + ex.Message, ex);
            }
            finally
            {
                myConnection.Close();

            }
        }
        public void InsertPravo(string Korisnik, int Main, int Kartica, int Forma)
        {
            var s_connection =Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "InsertPravo";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@Korisnik";
            parameter.SqlDbType = SqlDbType.NChar;
            parameter.Size = 50;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = Korisnik;
            myCommand.Parameters.Add(parameter);

            SqlParameter par = new SqlParameter();
            par.ParameterName = "@Main";
            par.SqlDbType = SqlDbType.Int;
            par.Direction = ParameterDirection.Input;
            par.Value = Main;
            myCommand.Parameters.Add(par);

            SqlParameter par2 = new SqlParameter();
            par2.ParameterName = "@Kartica";
            par2.SqlDbType = SqlDbType.Int;
            par2.Direction = ParameterDirection.Input;
            par2.Value = Kartica;
            myCommand.Parameters.Add(par2);


            SqlParameter par3 = new SqlParameter();
            par3.ParameterName = "@Forma";
            par3.SqlDbType = SqlDbType.Int;
            par3.Direction = ParameterDirection.Input;
            par3.Value = Forma;
            myCommand.Parameters.Add(par3);

            myConnection.Open();
            SqlTransaction myTransaction = myConnection.BeginTransaction();
            myCommand.Transaction = myTransaction;
            try
            {
                myCommand.ExecuteNonQuery();
                myTransaction.Commit();
                myTransaction = myConnection.BeginTransaction();
                myCommand.Transaction = myTransaction;
            }
            catch (SqlException ex)
            {
                throw new Exception("Brisanje neuspešno: " + ex.Message, ex);
            }
            finally
            {
                myConnection.Close();

            }
        }
        public void DeletePravo(string Korisnik)
        {
            var s_connection =Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "DeletePravo";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@Korisnik";
            parameter.SqlDbType = SqlDbType.NChar;
            parameter.Size = 50;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = Korisnik;
            myCommand.Parameters.Add(parameter);

            myConnection.Open();
            SqlTransaction myTransaction = myConnection.BeginTransaction();
            myCommand.Transaction = myTransaction;
            try
            {
                myCommand.ExecuteNonQuery();
                myTransaction.Commit();
                myTransaction = myConnection.BeginTransaction();
                myCommand.Transaction = myTransaction;
            }
            catch (SqlException ex)
            {
                throw new Exception("Brisanje neuspešno: " + ex.Message, ex);
            }
            finally
            {
                myConnection.Close();

            }
        }
    }
}