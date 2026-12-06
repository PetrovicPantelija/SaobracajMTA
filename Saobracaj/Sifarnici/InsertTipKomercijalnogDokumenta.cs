using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.Sifarnici
{
    class InsertTipKomercijalnogDokumenta
    {

        public void InsTipKomercijalnogDokumenta(string Naziv, int? PotrebnoZaFakturu)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "InsertTipKomercijanogDokumenta";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter naziv = new SqlParameter();
            naziv.ParameterName = "@Naziv";
            naziv.SqlDbType = SqlDbType.NVarChar;
            naziv.Size = 200;
            naziv.Direction = ParameterDirection.Input;
            naziv.Value = Naziv;
            myCommand.Parameters.Add(naziv);

            SqlParameter potrebnoZaFakturu = new SqlParameter();
            potrebnoZaFakturu.ParameterName = "@PotrebnoZaFakturu";
            potrebnoZaFakturu.SqlDbType = SqlDbType.Int;
            potrebnoZaFakturu.Direction = ParameterDirection.Input;
            potrebnoZaFakturu.Value = PotrebnoZaFakturu.HasValue ? (object)PotrebnoZaFakturu.Value : DBNull.Value; 
            myCommand.Parameters.Add(potrebnoZaFakturu);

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
                throw new Exception("Neuspešan upis u bazu: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();

            }
        }

        public void UpdTipKomercijalnogDokumenta(int ID, string Naziv, int? PotrebnoZaFakturu)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "UpdateKomercijlnogDokumenta";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;

            SqlParameter iD = new SqlParameter();
            iD.ParameterName = "@ID";
            iD.SqlDbType = SqlDbType.Int;
            iD.Direction = ParameterDirection.Input;
            iD.Value = ID;
            myCommand.Parameters.Add(iD);

            SqlParameter naziv = new SqlParameter();
            naziv.ParameterName = "@Naziv";
            naziv.SqlDbType = SqlDbType.NVarChar;
            naziv.Size = 200;
            naziv.Direction = ParameterDirection.Input;
            naziv.Value = Naziv;
            myCommand.Parameters.Add(naziv);

            SqlParameter potrebnoZaFakturu = new SqlParameter();
            potrebnoZaFakturu.ParameterName = "@PotrebnoZaFakturu";
            potrebnoZaFakturu.SqlDbType = SqlDbType.Int;
            potrebnoZaFakturu.Direction = ParameterDirection.Input;
            potrebnoZaFakturu.Value = PotrebnoZaFakturu.HasValue ? (object)PotrebnoZaFakturu.Value : DBNull.Value;
            myCommand.Parameters.Add(potrebnoZaFakturu);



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
                throw new Exception("Neuspešna promena podataka: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();

            }


        }

        public void DelTipKomercijalogDokumenta(int ID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            SqlCommand myCommand = myConnection.CreateCommand();
            myCommand.CommandText = "DeleteTipKomercijalnogDokumenta";
            myCommand.CommandType = System.Data.CommandType.StoredProcedure;


            SqlParameter iD = new SqlParameter();
            iD.ParameterName = "@ID";
            iD.SqlDbType = SqlDbType.Int;
            iD.Direction = ParameterDirection.Input;
            iD.Value = ID;
            myCommand.Parameters.Add(iD);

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
                throw new Exception("Neuspešna promena podataka: " + ex.Message, ex);
            }

            finally
            {
                myConnection.Close();

            }


        }
    }
}
