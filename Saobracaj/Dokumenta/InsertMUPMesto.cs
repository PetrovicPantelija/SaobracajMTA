using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Saobracaj.Dokumenta
{
    class InsertMUPMesto
    {
        public void InsMUPMesto(int Zaposleni, string AdresaStanovanja, string AdresaStana, int Stan)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "InsertMUPMesto";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;


            SqlParameter parameter0 = new SqlParameter();
            parameter0.ParameterName = "@Zaposleni";
            parameter0.SqlDbType = SqlDbType.Int;

            parameter0.Direction = ParameterDirection.Input;
            parameter0.Value = Zaposleni;
            myCommand.Parameters.Add(parameter0);


            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@AdresaStanovanja";
            parameter.SqlDbType = SqlDbType.NVarChar;
            parameter.Size = 60;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = AdresaStanovanja;
            myCommand.Parameters.Add(parameter);

            SqlParameter parameter2 = new SqlParameter();
            parameter2.ParameterName = "@AdresaStana";
            parameter2.SqlDbType = SqlDbType.NVarChar;
            parameter.Size = 60;
            parameter2.Direction = ParameterDirection.Input;
            parameter2.Value = AdresaStana;
            myCommand.Parameters.Add(parameter2);

            SqlParameter parameter3 = new SqlParameter();
            parameter3.ParameterName = "@Stan";
            parameter3.SqlDbType = SqlDbType.Int;

            parameter3.Direction = ParameterDirection.Input;
            parameter3.Value = Stan;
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


        public void UpdMUPMesto(int ID, int Zaposleni, string AdresaStanovanja, string AdresaStana, int Stan)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "UpdateMUPMesto";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;


            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@ID";
            parameter.SqlDbType = SqlDbType.Int;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = ID;
            myCommand.Parameters.Add(parameter);

            SqlParameter parameter0 = new SqlParameter();
            parameter0.ParameterName = "@Zaposleni";
            parameter0.SqlDbType = SqlDbType.Int;

            parameter0.Direction = ParameterDirection.Input;
            parameter0.Value = Zaposleni;
            myCommand.Parameters.Add(parameter0);


            SqlParameter parameter1 = new SqlParameter();
            parameter1.ParameterName = "@AdresaStanovanja";
            parameter1.SqlDbType = SqlDbType.NVarChar;
            parameter1.Size = 60;
            parameter1.Direction = ParameterDirection.Input;
            parameter1.Value = AdresaStanovanja;
            myCommand.Parameters.Add(parameter1);

            SqlParameter parameter2 = new SqlParameter();
            parameter2.ParameterName = "@AdresaStana";
            parameter2.SqlDbType = SqlDbType.NVarChar;
            parameter.Size = 60;
            parameter2.Direction = ParameterDirection.Input;
            parameter2.Value = AdresaStana;
            myCommand.Parameters.Add(parameter2);

            SqlParameter parameter3 = new SqlParameter();
            parameter3.ParameterName = "@Stan";
            parameter3.SqlDbType = SqlDbType.Int;

            parameter3.Direction = ParameterDirection.Input;
            parameter3.Value = Stan;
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
                throw new Exception("Neuspešna promena NHM brojeva: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();

            }


        }


        public void DeleteMUPMesto(int ID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "DeleteMUPMesto";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@ID";
            parameter.SqlDbType = SqlDbType.Int;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = ID;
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
