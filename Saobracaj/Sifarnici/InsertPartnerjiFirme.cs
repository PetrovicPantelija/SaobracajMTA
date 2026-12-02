using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Saobracaj.Sifarnici
{
    class InsertPartnerjiFirme
    {
        public string connect = Sifarnici.frmLogovanje.connectionString;


        public int InsParnerjiFirme(int Parnerid, int SifraApp, string Firma)
        {
            int IDPom = 0;
            SqlConnection myConnection = new SqlConnection(connect);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "InsertPartnerjiFirma";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parnerid = new SqlParameter();
            parnerid.ParameterName = "@Parnerid";
            parnerid.SqlDbType = SqlDbType.Int;
            parnerid.Direction = ParameterDirection.Input;
            parnerid.Value = Parnerid;
            myCommand.Parameters.Add(parnerid);

            SqlParameter sifraApp = new SqlParameter();
            sifraApp.ParameterName = "@SifraApp";
            sifraApp.SqlDbType = SqlDbType.Int;
            sifraApp.Direction = ParameterDirection.Input;
            sifraApp.Value = SifraApp;
            myCommand.Parameters.Add(sifraApp);

            SqlParameter firma = new SqlParameter();
            firma.ParameterName = "@Firma";
            firma.SqlDbType = SqlDbType.VarChar;
            firma.Size = 250;
            firma.Direction = ParameterDirection.Input;
            firma.Value = string.IsNullOrWhiteSpace(Firma) ? (object)DBNull.Value : (object)Firma;
            myCommand.Parameters.Add(firma);

            SqlParameter idParam = new SqlParameter("@IDPom", SqlDbType.Int);
            idParam.Direction = ParameterDirection.Output;
            myCommand.Parameters.Add(idParam);

            myConnection.Open();
            SqlTransaction myTransaction = myConnection.BeginTransaction();
            myCommand.Transaction = myTransaction;
           // IDPom = (int)myCommand.Parameters["@IDPom"].Value;
            try
            {
                myCommand.ExecuteNonQuery();
                myTransaction.Commit();
                myTransaction = myConnection.BeginTransaction();
                myCommand.Transaction = myTransaction;
                
            }

            catch (SqlException ex)
            {
                throw new Exception("Neuspešna promena podataka: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();

            }
            return IDPom;
        }

        public void UpdPartneriFirme(int ID, int Parnerid, int SifraApp, string Firma)
        {
            SqlConnection myConnection = new SqlConnection(connect);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "UpdatePartnerjiFirma";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter parameter = new SqlParameter();
            parameter.ParameterName = "@ID";
            parameter.SqlDbType = SqlDbType.Int;
            parameter.Direction = ParameterDirection.Input;
            parameter.Value = ID;
            myCommand.Parameters.Add(parameter);

            SqlParameter parnerid = new SqlParameter();
            parnerid.ParameterName = "@Parnerid";
            parnerid.SqlDbType = SqlDbType.Int;
            parnerid.Direction = ParameterDirection.Input;
            parnerid.Value = Parnerid;
            myCommand.Parameters.Add(parnerid);

            SqlParameter sifraApp = new SqlParameter();
            sifraApp.ParameterName = "@SifraApp";
            sifraApp.SqlDbType = SqlDbType.Int;
            sifraApp.Direction = ParameterDirection.Input;
            sifraApp.Value = SifraApp;
            myCommand.Parameters.Add(sifraApp);

            SqlParameter firma = new SqlParameter();
            firma.ParameterName = "@Firma";
            firma.SqlDbType = SqlDbType.VarChar;
            firma.Size = 250;
            firma.Direction = ParameterDirection.Input;
            firma.Value = string.IsNullOrWhiteSpace(Firma) ? (object)DBNull.Value : (object)Firma;
            myCommand.Parameters.Add(firma);
            /*
            
            */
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
                throw new Exception("Neuspešna promena podataka\n" + ex.ToString());
            }

            finally
            {
                myConnection.Close();

            }


        }

        public void DelPartneriFirme(int ID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "DeleteParnerjiFirma";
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
                myTransaction.Rollback();
                throw new Exception("Brisanje neuspešno: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();

            }


        }
    }
}
