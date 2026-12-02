using Microsoft.IdentityModel.Tokens;
using Saobracaj.Uvoz;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Saobracaj.Izvoz
{
    class InsertProdajniNalogIzvoz
    {

        string connection = Sifarnici.frmLogovanje.connectionString;

        public int InsProdajniNalogIzvoz(string Korisnik, int Nalogodavac, string OpisPosla, int Brodar, int Izvoznik, string Link, DateTime CuttofPort, string BukingNumber)
        {
            int IDPom = 0;
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "InsertProdajniNalogIzvoz";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter sifra = new SqlParameter();
            sifra.ParameterName = "@Korisnik";
            sifra.SqlDbType = SqlDbType.NVarChar;
            sifra.Size = 50;
            sifra.Direction = ParameterDirection.Input;
            sifra.Value = Korisnik;
            cmd.Parameters.Add(sifra);

            SqlParameter nalogodavac = new SqlParameter();
            nalogodavac.ParameterName = "@Nalogodavac";
            nalogodavac.SqlDbType = SqlDbType.Int;
            nalogodavac.Direction = ParameterDirection.Input;
            nalogodavac.Value = Nalogodavac;
            cmd.Parameters.Add(nalogodavac);

            SqlParameter opisposla = new SqlParameter();
            opisposla.ParameterName = "@OpisPosla";
            opisposla.SqlDbType = SqlDbType.NVarChar;
            opisposla.Size = 300;
            opisposla.Direction = ParameterDirection.Input;
            opisposla.Value = OpisPosla;
            cmd.Parameters.Add(opisposla);

            SqlParameter brodar = new SqlParameter();
            brodar.ParameterName = "@Brodar";
            brodar.SqlDbType = SqlDbType.Int;
            brodar.Direction = ParameterDirection.Input;
            brodar.Value = Brodar;
            cmd.Parameters.Add(brodar);

            SqlParameter izvoznik = new SqlParameter();
            izvoznik.ParameterName = "@Izvoznik";
            izvoznik.SqlDbType = SqlDbType.Int;
            izvoznik.Direction = ParameterDirection.Input;
            izvoznik.Value = Izvoznik;
            cmd.Parameters.Add(izvoznik);

            SqlParameter link = new SqlParameter();
            link.ParameterName = "@Link";
            link.SqlDbType = SqlDbType.NVarChar;
            link.Size = 300;
            link.Direction = ParameterDirection.Input;
            link.Value = Link;
            cmd.Parameters.Add(link);

            SqlParameter cuttofport = new SqlParameter();
            cuttofport.ParameterName = "@CuttOfPort";
            cuttofport.SqlDbType = SqlDbType.DateTime;
            cuttofport.Direction = ParameterDirection.Input;
            cuttofport.Value = CuttofPort;
            cmd.Parameters.Add(cuttofport);

            SqlParameter bukingnumber = new SqlParameter();
            bukingnumber.ParameterName = "@BukingNumber";
            bukingnumber.SqlDbType = SqlDbType.NVarChar;
            bukingnumber.Size = 300;
            bukingnumber.Direction = ParameterDirection.Input;
            bukingnumber.Value = BukingNumber;
            cmd.Parameters.Add(bukingnumber);

            SqlParameter idParam = new SqlParameter("@IDPom", SqlDbType.Int);
            idParam.Direction = ParameterDirection.Output;
            cmd.Parameters.Add(idParam);


            conn.Open();
            SqlTransaction myTransaction = conn.BeginTransaction();
            cmd.Transaction = myTransaction;
            try
            {
                cmd.ExecuteNonQuery();
                myTransaction.Commit();
                myTransaction = conn.BeginTransaction();
                cmd.Transaction = myTransaction;
                IDPom = (int)cmd.Parameters["@IDPom"].Value;
            }

            catch (SqlException ex)
            {
                throw new Exception("Neuspešan upis: " + ex.Message, ex);
            }

            finally
            {
                conn.Close();

            }
            return IDPom;
        }

        public void UpdProdajniNalogIzvoz(int ID, string Korisnik, int Nalogodavac, string OpisPosla, int Brodar, int Izvoznik, string Link, DateTime CuttofPort, string BukingNumber)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "UpdateProdajniNalogIzvoz";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter id = new SqlParameter();
            id.ParameterName = "@ID";
            id.SqlDbType = SqlDbType.Int;
            id.Direction = ParameterDirection.Input;
            id.Value = ID;
            cmd.Parameters.Add(id);

            SqlParameter sifra = new SqlParameter();
            sifra.ParameterName = "@Korisnik";
            sifra.SqlDbType = SqlDbType.NVarChar;
            sifra.Size = 50;
            sifra.Direction = ParameterDirection.Input;
            sifra.Value = Korisnik;
            cmd.Parameters.Add(sifra);

            SqlParameter nalogodavac = new SqlParameter();
            nalogodavac.ParameterName = "@Nalogodavac";
            nalogodavac.SqlDbType = SqlDbType.Int;
            nalogodavac.Direction = ParameterDirection.Input;
            nalogodavac.Value = Nalogodavac;
            cmd.Parameters.Add(nalogodavac);

            SqlParameter opisposla = new SqlParameter();
            opisposla.ParameterName = "@OpisPosla";
            opisposla.SqlDbType = SqlDbType.NVarChar;
            opisposla.Size = 300;
            opisposla.Direction = ParameterDirection.Input;
            opisposla.Value = OpisPosla;
            cmd.Parameters.Add(opisposla);

            SqlParameter brodar = new SqlParameter();
            brodar.ParameterName = "@Brodar";
            brodar.SqlDbType = SqlDbType.Int;
            brodar.Direction = ParameterDirection.Input;
            brodar.Value = Brodar;
            cmd.Parameters.Add(brodar);

            SqlParameter izvoznik = new SqlParameter();
            izvoznik.ParameterName = "@Izvoznik";
            izvoznik.SqlDbType = SqlDbType.Int;
            izvoznik.Direction = ParameterDirection.Input;
            izvoznik.Value = Izvoznik;
            cmd.Parameters.Add(izvoznik);

            SqlParameter link = new SqlParameter();
            link.ParameterName = "@Link";
            link.SqlDbType = SqlDbType.NVarChar;
            link.Size = 300;
            link.Direction = ParameterDirection.Input;
            link.Value = Link;
            cmd.Parameters.Add(link);

            SqlParameter cuttofport = new SqlParameter();
            cuttofport.ParameterName = "@CuttOfPort";
            cuttofport.SqlDbType = SqlDbType.DateTime;
            cuttofport.Direction = ParameterDirection.Input;
            cuttofport.Value = CuttofPort;
            cmd.Parameters.Add(cuttofport);

            SqlParameter bukingnumber = new SqlParameter();
            bukingnumber.ParameterName = "@BukingNumber";
            bukingnumber.SqlDbType = SqlDbType.NVarChar;
            bukingnumber.Size = 300;
            bukingnumber.Direction = ParameterDirection.Input;
            bukingnumber.Value = BukingNumber;
            cmd.Parameters.Add(bukingnumber);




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
                //MessageBox.Show("Greška u SQL izvršavanju: " + ex.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //myTransaction.Rollback(); // Ne zaboravi i rollback
            }

            finally
            {
                conn.Close();

            }
        }

        public void InsProdajniNalogIzvozStavke( int IDNadredjena, double  Kolicina, string JM, int TipKontejnera, int KvalitetKontejnera,  string RefZaFakturisanje, string StatusStavke)
        {
            IzvrsiStavku(KomandaStavke("InsertProdajniNalogIzvozStavke", "@IDNAdredjenog", IDNadredjena, Kolicina, JM, TipKontejnera, KvalitetKontejnera, RefZaFakturisanje, StatusStavke));
        }

        // Upis u transakciju pozivaoca (više stavki odjednom)
        public void InsProdajniNalogIzvozStavke(SqlTransaction tr, int IDNadredjena, double Kolicina, string JM, int TipKontejnera, int KvalitetKontejnera, string RefZaFakturisanje, string StatusStavke)
        {
            IzvrsiStavku(KomandaStavke("InsertProdajniNalogIzvozStavke", "@IDNAdredjenog", IDNadredjena, Kolicina, JM, TipKontejnera, KvalitetKontejnera, RefZaFakturisanje, StatusStavke), tr);
        }

        public void UpdProdajniNalogIzvozStavke(int ID, double Kolicina, string JM, int TipKontejnera, int KvalitetKontejnera, string RefZaFakturisanje, string StatusStavke)
        {
            IzvrsiStavku(KomandaStavke("UpdateProdajniNalogIzvozStavke", "@ID", ID, Kolicina, JM, TipKontejnera, KvalitetKontejnera, RefZaFakturisanje, StatusStavke));
        }

        public void UpdProdajniNalogIzvozStavke(SqlTransaction tr, int ID, double Kolicina, string JM, int TipKontejnera, int KvalitetKontejnera, string RefZaFakturisanje, string StatusStavke)
        {
            IzvrsiStavku(KomandaStavke("UpdateProdajniNalogIzvozStavke", "@ID", ID, Kolicina, JM, TipKontejnera, KvalitetKontejnera, RefZaFakturisanje, StatusStavke), tr);
        }

        private static SqlCommand KomandaStavke(string procedura, string kljucParametar, int kljuc, double Kolicina, string JM, int TipKontejnera, int KvalitetKontejnera, string RefZaFakturisanje, string StatusStavke)
        {
            SqlCommand cmd = new SqlCommand(procedura);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.Add(kljucParametar, SqlDbType.Int).Value = kljuc;
            cmd.Parameters.Add("@Kolicina", SqlDbType.Decimal).Value = Kolicina;
            cmd.Parameters.Add("@JM", SqlDbType.NVarChar, 3).Value = JM;
            cmd.Parameters.Add("@TipKontejnera", SqlDbType.Int).Value = TipKontejnera;
            cmd.Parameters.Add("@KvalitetKontejnera", SqlDbType.Int).Value = KvalitetKontejnera;
            cmd.Parameters.Add("@ReferencaZaFakturisanje", SqlDbType.NVarChar, 300).Value = RefZaFakturisanje;
            cmd.Parameters.Add("@StatusStavke", SqlDbType.NVarChar, 30).Value = StatusStavke;
            return cmd;
        }

        // Bez transakcije pozivaoca stavka se upisuje u svojoj konekciji, kao do sada
        private void IzvrsiStavku(SqlCommand cmd, SqlTransaction tr = null)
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
                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();
                        cmd.Connection = conn;
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (SqlException ex)
                {
                    throw new Exception("Neuspešan upis: " + ex.Message, ex);
                }
            }
        }


        public void UpdKolicinaStavke(int ID, double Kolicina)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "UpdateProdajniNalogStavkeKolicina";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter sifra = new SqlParameter();
            sifra.ParameterName = "@ID";
            sifra.SqlDbType = SqlDbType.Int;
            sifra.Direction = ParameterDirection.Input;
            sifra.Value = ID;
            cmd.Parameters.Add(sifra);

            SqlParameter naziv = new SqlParameter();
            naziv.ParameterName = "@Kolicina";
            naziv.SqlDbType = SqlDbType.Decimal;
            naziv.Size = 35;
            naziv.Direction = ParameterDirection.Input;
            naziv.Value = Kolicina;
            cmd.Parameters.Add(naziv);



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
        public void DelPorudzbenice(int ID)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "DeleteProdajniNalogIzvoz";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter id = new SqlParameter();
            id.ParameterName = "@ID";
            id.SqlDbType = SqlDbType.Int;
            id.Direction = ParameterDirection.Input;
            id.Value = ID;
            cmd.Parameters.Add(id);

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
        public bool UpdKolicinaStavkeVecFormirane(int ID, decimal Kolicina)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "UpdateProdajniNalogStavkeKolicinaVecFormirano";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter sifra = new SqlParameter();
            sifra.ParameterName = "@ID";
            sifra.SqlDbType = SqlDbType.Int;
            sifra.Direction = ParameterDirection.Input;
            sifra.Value = ID;
            cmd.Parameters.Add(sifra);

            SqlParameter kolicinaParam = new SqlParameter();
            kolicinaParam.ParameterName = "@Kolicina";
            kolicinaParam.SqlDbType = SqlDbType.Decimal;
            kolicinaParam.Precision = 18;
            kolicinaParam.Scale = 2;
            kolicinaParam.Direction = ParameterDirection.Input;
            kolicinaParam.Value = Kolicina;
            cmd.Parameters.Add(kolicinaParam);

            var successParam = cmd.Parameters.Add("@Success", SqlDbType.Bit);
            successParam.Direction = ParameterDirection.Output;

            conn.Open();
            SqlTransaction myTransaction = conn.BeginTransaction();
            cmd.Transaction = myTransaction;
            bool success = false;
            try
            {
                cmd.ExecuteNonQuery();
                myTransaction.Commit();
                myTransaction = conn.BeginTransaction();
                cmd.Transaction = myTransaction;
                success = Convert.ToBoolean(successParam.Value);
            }

            catch (SqlException ex)
            {
                throw new Exception("Neuspešan upis: " + ex.Message, ex);
            }

            finally
            {
                conn.Close();

            }
            return success;

        }

        public void UpdStornirajStavku(int ID)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "UpdateProdajniNalogStavkeStorno";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter sifra = new SqlParameter();
            sifra.ParameterName = "@ID";
            sifra.SqlDbType = SqlDbType.Int;
            sifra.Direction = ParameterDirection.Input;
            sifra.Value = ID;
            cmd.Parameters.Add(sifra);

         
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

        public void UpdDrumski(int ID, int Drumski)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "UpdateProdajniNalogStavkeDrumski";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter sifra = new SqlParameter();
            sifra.ParameterName = "@ID";
            sifra.SqlDbType = SqlDbType.Int;
            sifra.Direction = ParameterDirection.Input;
            sifra.Value = ID;
            cmd.Parameters.Add(sifra);

            SqlParameter drumski = new SqlParameter();
            drumski.ParameterName = "@Drumski";
            drumski.SqlDbType = SqlDbType.Int;
            drumski.Direction = ParameterDirection.Input;
            drumski.Value = Drumski;
            cmd.Parameters.Add(drumski);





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

        public void UpdScenario(int ID, int Scenario,int TransportDrumski)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "UpdateProdajniNalogStavkeScenario";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter sifra = new SqlParameter();
            sifra.ParameterName = "@ID";
            sifra.SqlDbType = SqlDbType.Int;
            sifra.Direction = ParameterDirection.Input;
            sifra.Value = ID;
            cmd.Parameters.Add(sifra);

            SqlParameter scenario = new SqlParameter();
            scenario.ParameterName = "@Scenario";
            scenario.SqlDbType = SqlDbType.Int;
            scenario.Direction = ParameterDirection.Input;
            scenario.Value = Scenario;
            cmd.Parameters.Add(scenario);


            SqlParameter transportLeget = new SqlParameter();
            transportLeget.ParameterName = "@TransportDrumski";
            transportLeget.SqlDbType = SqlDbType.Int;
            transportLeget.Direction = ParameterDirection.Input;
            transportLeget.Value = TransportDrumski;
            cmd.Parameters.Add(transportLeget);
            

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
        public void DelValute(string Sifra)
        {
            SqlConnection conn = new SqlConnection(connection);
            SqlCommand cmd = conn.CreateCommand();
            cmd.CommandText = "DeleteValute";
            cmd.CommandType = CommandType.StoredProcedure;

            SqlParameter sifra = new SqlParameter();
            sifra.ParameterName = "@Sifra";
            sifra.SqlDbType = SqlDbType.NVarChar;
            sifra.Size = 3;
            sifra.Direction = ParameterDirection.Input;
            sifra.Value = Sifra;
            cmd.Parameters.Add(sifra);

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
