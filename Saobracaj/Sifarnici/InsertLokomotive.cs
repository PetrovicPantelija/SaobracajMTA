using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Saobracaj.Sifarnici
{
    class InsertLokomotive
    {
        public void UpdPassword(string SmSifra, string Password, double Masa, int Dizel, int StatusLokomotive)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "UpdateLokomotivaPassword";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@SmSifra";
            parameter.SqlDbType = SqlDbType.Char;
            parameter.Size = 8;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = SmSifra;
            myCommand.Parameters.Add(parameter);

            SqlParameter parameter2 = new SqlParameter();
            parameter2.ParameterName = "@Password";
            parameter2.SqlDbType = SqlDbType.NVarChar;
            parameter2.Size = 10;
            parameter2.Direction = ParameterDirection.Input;
            parameter2.Value = Password;
            myCommand.Parameters.Add(parameter2);

            SqlParameter parameter3 = new SqlParameter();
            parameter3.ParameterName = "@Masa";
            parameter3.SqlDbType = SqlDbType.Decimal;
            // parameter3.Size = 10;
            parameter3.Direction = ParameterDirection.Input;
            parameter3.Value = Masa;
            myCommand.Parameters.Add(parameter3);

            SqlParameter parameter4 = new SqlParameter();
            parameter4.ParameterName = "@Dizel";
            parameter4.SqlDbType = SqlDbType.Int;
            // parameter3.Size = 10;
            parameter4.Direction = ParameterDirection.Input;
            parameter4.Value = Dizel;
            myCommand.Parameters.Add(parameter4);

            SqlParameter parameter5 = new SqlParameter();
            parameter5.ParameterName = "@StatusLokomotive";
            parameter5.SqlDbType = SqlDbType.Int;
            // parameter3.Size = 10;
            parameter5.Direction = ParameterDirection.Input;
            parameter5.Value = StatusLokomotive;
            myCommand.Parameters.Add(parameter5);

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
                throw new Exception("Neuspešan update Password brojeva: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();

            }


        }

        public void InsLokomotiva(string SmSifra, string SmNaziv, string Password, double Masa, int Dizel, int StatusLokomotive, int Serija)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "InsertLokomotive";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;


            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@SmSifra";
            parameter.SqlDbType = SqlDbType.Char;
            parameter.Size = 8;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = SmSifra;
            myCommand.Parameters.Add(parameter);

            SqlParameter parameter1 = new SqlParameter();
            parameter1.ParameterName = "@SmNaziv";
            parameter1.SqlDbType = SqlDbType.Char;
            parameter1.Size = 17;
            parameter1.Direction = ParameterDirection.Input;
            parameter1.Value = SmNaziv;
            myCommand.Parameters.Add(parameter1);

            SqlParameter parameter2 = new SqlParameter();
            parameter2.ParameterName = "@Password";
            parameter2.SqlDbType = SqlDbType.NVarChar;
            parameter2.Size = 10;
            parameter2.Direction = ParameterDirection.Input;
            parameter2.Value = Password;
            myCommand.Parameters.Add(parameter2);

            SqlParameter parameter3 = new SqlParameter();
            parameter3.ParameterName = "@Masa";
            parameter3.SqlDbType = SqlDbType.Decimal;
            // parameter3.Size = 10;
            parameter3.Direction = ParameterDirection.Input;
            parameter3.Value = Masa;
            myCommand.Parameters.Add(parameter3);

            SqlParameter parameter4 = new SqlParameter();
            parameter4.ParameterName = "@Dizel";
            parameter4.SqlDbType = SqlDbType.Int;
            // parameter3.Size = 10;
            parameter4.Direction = ParameterDirection.Input;
            parameter4.Value = Dizel;
            myCommand.Parameters.Add(parameter4);

            SqlParameter parameter5 = new SqlParameter();
            parameter5.ParameterName = "@StatusLokomotive";
            parameter5.SqlDbType = SqlDbType.Int;
            // parameter3.Size = 10;
            parameter5.Direction = ParameterDirection.Input;
            parameter5.Value = StatusLokomotive;
            myCommand.Parameters.Add(parameter5);

            SqlParameter parameter6 = new SqlParameter();
            parameter6.ParameterName = "@Serija";
            parameter6.SqlDbType = SqlDbType.Int;
            // parameter3.Size = 10;
            parameter6.Direction = ParameterDirection.Input;
            parameter6.Value = Serija;
            myCommand.Parameters.Add(parameter6);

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
                throw new Exception("Neuspešan upis lokomotive: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();

            }


        }


        public void UpdLokomotive(string SmSifra, string SmNaziv, string Password, double Masa, int Dizel, int StatusLokomotive, int Serija)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "UpdateLokomotive";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@SmSifra";
            parameter.SqlDbType = SqlDbType.Char;
            parameter.Size = 8;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = SmSifra;
            myCommand.Parameters.Add(parameter);

            SqlParameter parameter1 = new SqlParameter();
            parameter1.ParameterName = "@SmNaziv";
            parameter1.SqlDbType = SqlDbType.Char;
            parameter1.Size = 17;
            parameter1.Direction = ParameterDirection.Input;
            parameter1.Value = SmNaziv;
            myCommand.Parameters.Add(parameter1);

            SqlParameter parameter2 = new SqlParameter();
            parameter2.ParameterName = "@Password";
            parameter2.SqlDbType = SqlDbType.NVarChar;
            parameter2.Size = 10;
            parameter2.Direction = ParameterDirection.Input;
            parameter2.Value = Password;
            myCommand.Parameters.Add(parameter2);

            SqlParameter parameter3 = new SqlParameter();
            parameter3.ParameterName = "@Masa";
            parameter3.SqlDbType = SqlDbType.Decimal;
            // parameter3.Size = 10;
            parameter3.Direction = ParameterDirection.Input;
            parameter3.Value = Masa;
            myCommand.Parameters.Add(parameter3);

            SqlParameter parameter4 = new SqlParameter();
            parameter4.ParameterName = "@Dizel";
            parameter4.SqlDbType = SqlDbType.Int;
            // parameter3.Size = 10;
            parameter4.Direction = ParameterDirection.Input;
            parameter4.Value = Dizel;
            myCommand.Parameters.Add(parameter4);

            SqlParameter parameter5 = new SqlParameter();
            parameter5.ParameterName = "@StatusLokomotive";
            parameter5.SqlDbType = SqlDbType.Int;
            // parameter3.Size = 10;
            parameter5.Direction = ParameterDirection.Input;
            parameter5.Value = StatusLokomotive;
            myCommand.Parameters.Add(parameter5);

            SqlParameter parameter6 = new SqlParameter();
            parameter6.ParameterName = "@Serija";
            parameter6.SqlDbType = SqlDbType.Int;
            // parameter3.Size = 10;
            parameter6.Direction = ParameterDirection.Input;
            parameter6.Value = Serija;
            myCommand.Parameters.Add(parameter6);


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
                throw new Exception("Neuspešna promena statusa voza: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();

            }


        }


        public void DeleteLokomotive(string SmSifra)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "DeleteLokomotiva";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@SmSifra";
            parameter.SqlDbType = SqlDbType.Char;
            parameter.Size = 8;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = SmSifra;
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
