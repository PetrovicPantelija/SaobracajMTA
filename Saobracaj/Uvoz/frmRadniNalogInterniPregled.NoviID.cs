using System;
using System.Data;
using System.Data.SqlClient;

namespace Saobracaj.Uvoz
{
    // ITR-08: ID nove otpreme i novog prijema se uzima na istoj konekciji na kojoj je upis,
    // a ne kao MAX(ID) na drugoj konekciji (dva korisnika istovremeno dobijala su isti ID).
    // Procedure InsertOtpremaKontejnera i InsertPrijemKontejneraVoz ne vraćaju ID, pa se čita
    // @@IDENTITY iste sesije i proverava da taj red postoji u tabeli sa upisanim vremenom.
    public partial class frmRadniNalogInterniPregled
    {
        // Isti parametri kao Dokumenta.InsertOtprema.InsertOtp.
        int UpisiOtpremuVratiID(DateTime DatumOtpreme, int StatusOtpreme, int IdVoza, string RegBrKamiona, string ImeVozaca, DateTime VremeOdlaska, int NacinOtpreme, DateTime Datum, string Korisnik, string Napomena, int PredefinisanePorukeID, int Operater, int VrstaKamiona, int Poreklo)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            using (SqlConnection con = new SqlConnection(s_connection))
            {
                con.Open();
                using (SqlTransaction tr = con.BeginTransaction())
                {
                    try
                    {
                        SqlCommand cmd = new SqlCommand("InsertOtpremaKontejnera", con, tr);
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@DatumOtpreme", SqlDbType.DateTime).Value = DatumOtpreme;
                        cmd.Parameters.Add("@StatusOtpreme", SqlDbType.Int).Value = StatusOtpreme;
                        cmd.Parameters.Add("@IdVoza", SqlDbType.Int).Value = IdVoza;
                        cmd.Parameters.Add("@RegBrKamiona", SqlDbType.NVarChar, 20).Value = RegBrKamiona;
                        cmd.Parameters.Add("@ImeVozaca", SqlDbType.NVarChar, 20).Value = ImeVozaca;
                        cmd.Parameters.Add("@VremeOdlaska", SqlDbType.DateTime).Value = VremeOdlaska;
                        cmd.Parameters.Add("@NacinOtpreme", SqlDbType.TinyInt).Value = NacinOtpreme;
                        cmd.Parameters.Add("@Datum", SqlDbType.DateTime).Value = Datum;
                        cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 20).Value = Korisnik;
                        cmd.Parameters.Add("@Napomena", SqlDbType.NVarChar, 300).Value = Napomena;
                        cmd.Parameters.Add("@PredefinisanePorukeID", SqlDbType.Int).Value = PredefinisanePorukeID;
                        cmd.Parameters.Add("@Operater", SqlDbType.Int).Value = Operater;
                        cmd.Parameters.Add("@VrstaKamiona", SqlDbType.Int).Value = VrstaKamiona;
                        cmd.Parameters.Add("@Poreklo", SqlDbType.Int).Value = Poreklo;
                        cmd.ExecuteNonQuery();

                        int id = NadjiNoviID(con, tr, "OtpremaKontejnera", "VremeOdlaska", VremeOdlaska);
                        tr.Commit();
                        return id;
                    }
                    catch (SqlException ex)
                    {
                        tr.Rollback();
                        throw new Exception("Neuspešan upis otpreme u bazu: " + ex.Message, ex);
                    }
                }
            }
        }

        // Isti parametri kao Dokumeta.InsertPrijemKontejneraVoz.InsertPrijemKontVoz.
        int UpisiPrijemVratiID(DateTime DatumPrijema, int StatusPrijema, int IdVoza, DateTime VremeDolaska, DateTime Datum, string Korisnik, string RegBrKamiona, string ImeVozaca, int Vozom, string Napomena, int PredefinisanePorukeID, int Operater, int VrstaKamiona, int Poreklo, int OperaterHR, int Modul)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            using (SqlConnection con = new SqlConnection(s_connection))
            {
                con.Open();
                using (SqlTransaction tr = con.BeginTransaction())
                {
                    try
                    {
                        SqlCommand cmd = new SqlCommand("InsertPrijemKontejneraVoz", con, tr);
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@DatumPrijema", SqlDbType.DateTime).Value = DatumPrijema;
                        cmd.Parameters.Add("@StatusPrijema", SqlDbType.Int).Value = StatusPrijema;
                        cmd.Parameters.Add("@IdVoza", SqlDbType.Int).Value = IdVoza;
                        cmd.Parameters.Add("@VremeDolaska", SqlDbType.DateTime).Value = VremeDolaska;
                        cmd.Parameters.Add("@Datum", SqlDbType.DateTime).Value = Datum;
                        cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 20).Value = Korisnik;
                        cmd.Parameters.Add("@RegBrKamiona", SqlDbType.NVarChar, 20).Value = RegBrKamiona;
                        cmd.Parameters.Add("@ImeVozaca", SqlDbType.NVarChar, 50).Value = ImeVozaca;
                        cmd.Parameters.Add("@Vozom", SqlDbType.Int).Value = Vozom;
                        cmd.Parameters.Add("@Napomena", SqlDbType.NVarChar, 300).Value = Napomena;
                        cmd.Parameters.Add("@PredefinisanePorukeID", SqlDbType.Int).Value = PredefinisanePorukeID;
                        cmd.Parameters.Add("@Operater", SqlDbType.Int).Value = Operater;
                        cmd.Parameters.Add("@VrstaKamiona", SqlDbType.Int).Value = VrstaKamiona;
                        cmd.Parameters.Add("@Poreklo", SqlDbType.Int).Value = Poreklo;
                        cmd.Parameters.Add("@OperaterHR", SqlDbType.Int).Value = OperaterHR;
                        cmd.Parameters.Add("@Modul", SqlDbType.Int).Value = Modul;
                        cmd.ExecuteNonQuery();

                        int id = NadjiNoviID(con, tr, "PrijemKontejneraVoz", "VremeDolaska", VremeDolaska);
                        tr.Commit();
                        return id;
                    }
                    catch (SqlException ex)
                    {
                        tr.Rollback();
                        throw new Exception("Neuspešan upis prijema u bazu: " + ex.Message, ex);
                    }
                }
            }
        }

        // 1) @@IDENTITY ove sesije, ako je to red ove tabele sa upisanim vremenom;
        // 2) inače red sa upisanim vremenom (procedura je posle upisala još nešto sa identity kolonom);
        // 3) inače @@IDENTITY, ako red sa tim ID postoji u tabeli (procedura menja vreme).
        // Tabela i kolona su konstante iz ovog fajla, ne unos korisnika.
        int NadjiNoviID(SqlConnection con, SqlTransaction tr, string tabela, string kolonaVreme, DateTime vreme)
        {
            SqlCommand cmd = new SqlCommand(
                "DECLARE @id int = CAST(@@IDENTITY AS int); " +
                "SELECT COALESCE(" +
                " (SELECT ID FROM " + tabela + " WHERE ID = @id AND " + kolonaVreme + " = @Vreme)," +
                " (SELECT MAX(ID) FROM " + tabela + " WHERE " + kolonaVreme + " = @Vreme)," +
                " (SELECT ID FROM " + tabela + " WHERE ID = @id))", con, tr);
            cmd.Parameters.Add("@Vreme", SqlDbType.DateTime).Value = vreme;
            object rez = cmd.ExecuteScalar();
            if (rez == null || rez == DBNull.Value)
                throw new Exception("Upis u " + tabela + " je prošao, ali ID novog zapisa nije pronađen.");
            return Convert.ToInt32(rez);
        }
    }
}
