using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Testiranje.Dokumeta
{
    class InsertPutniNalogKvarovi
    {
        public void InsPutniNalogKvarovi(int IDNadredjeni, string Tekst, int PoslatEmail)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "InsertPutniNalogKvarovi";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;



            SqlParameter parameter1 = new SqlParameter();
            parameter1.ParameterName = "@IDNadredjenog";
            parameter1.SqlDbType = SqlDbType.Int;
            parameter1.Direction = ParameterDirection.Input;
            parameter1.Value = IDNadredjeni;
            myCommand.Parameters.Add(parameter1);




            SqlParameter parameter3 = new SqlParameter();
            parameter3.ParameterName = "@Tekst";
            parameter3.SqlDbType = SqlDbType.NVarChar;
            parameter3.Size = 500;
            parameter3.Direction = ParameterDirection.Input;
            parameter3.Value = Tekst;
            myCommand.Parameters.Add(parameter3);




            SqlParameter parameter4 = new SqlParameter();
            parameter4.ParameterName = "@PoslatEmail";
            parameter4.SqlDbType = SqlDbType.Int;
            parameter4.Direction = ParameterDirection.Input;
            parameter4.Value = PoslatEmail;
            myCommand.Parameters.Add(parameter4);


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
                throw new Exception("Neuspešan upis u bazu: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();



            }
        }

        public void UpdPutniNalogKvarovi(int ID, int IDNadredjeni, string Tekst, int PoslatEmail)

        {

            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "UpdatePutniNalogKvarovi";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parameter0 = new SqlParameter();
            parameter0.ParameterName = "@ID";
            parameter0.SqlDbType = SqlDbType.Int;
            parameter0.Direction = ParameterDirection.Input;
            parameter0.Value = ID;
            myCommand.Parameters.Add(parameter0);



            SqlParameter parameter1 = new SqlParameter();
            parameter1.ParameterName = "@IDNadredjenog";
            parameter1.SqlDbType = SqlDbType.Int;
            parameter1.Direction = ParameterDirection.Input;
            parameter1.Value = IDNadredjeni;
            myCommand.Parameters.Add(parameter1);


            SqlParameter parameter3 = new SqlParameter();
            parameter3.ParameterName = "@Tekst";
            parameter3.SqlDbType = SqlDbType.NVarChar;
            parameter3.Size = 500;
            parameter3.Direction = ParameterDirection.Input;
            parameter3.Value = Tekst;
            myCommand.Parameters.Add(parameter3);




            SqlParameter parameter4 = new SqlParameter();
            parameter4.ParameterName = "@PoslatEmail";
            parameter4.SqlDbType = SqlDbType.Int;
            parameter4.Direction = ParameterDirection.Input;
            parameter4.Value = PoslatEmail;
            myCommand.Parameters.Add(parameter4);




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
                throw new Exception("Neuspešan upis ekipe u Bazu: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();



            }
        }

        public void DeletePutniNalogKvarovi(int ID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "DeletePutniNalogKvarovi";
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
