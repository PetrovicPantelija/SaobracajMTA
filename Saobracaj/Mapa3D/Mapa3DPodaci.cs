using System;
using System.Data;
using System.Data.SqlClient;

namespace Saobracaj.Mapa3D
{
    // Pristup bazi za 3D mapu polja: procedure i upiti sa parametrima (bez lepljenja vrednosti u SQL tekst).
    // Postojeće tabele (Skladista, SkladisteObjekat, SkladistaGrupa) se samo čitaju; piše se samo u Mapa3D* tabele.
    public static partial class Mapa3DPodaci
    {
        public static string Konekcija => Sifarnici.frmLogovanje.connectionString;

        public static string Korisnik
        {
            get
            {
                string k = (Sifarnici.frmLogovanje.user ?? "").Trim();
                return k.Length > 50 ? k.Substring(0, 50) : k;
            }
        }

        // da li je pokrenuta skripta Mapa3D_2026_12.sql
        public static bool Postoji()
        {
            return Skalar("SELECT CASE WHEN OBJECT_ID('dbo.sp_Mapa3D_Scena', 'P') IS NOT NULL AND OBJECT_ID('dbo.Mapa3DElement', 'U') IS NOT NULL THEN 1 ELSE 0 END") is int i && i == 1;
        }

        // pet skupova: plan, elementi, kontejneri, palete, roba van mape
        public static DataSet Scena(int planId)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand("dbo.sp_Mapa3D_Scena", con) { CommandType = CommandType.StoredProcedure, CommandTimeout = 120 })
            {
                cmd.Parameters.Add("@PlanID", SqlDbType.Int).Value = planId;
                var ds = new DataSet();
                using (var da = new SqlDataAdapter(cmd))
                    da.Fill(ds);
                return ds;
            }
        }

        public static DataTable Planovi()
        {
            return Tabela(@"SELECT p.ID, p.Oznaka, p.Naziv, p.RoditeljElementID
                            FROM dbo.Mapa3DPlan p WHERE p.Aktivan = 1
                            ORDER BY CASE WHEN p.RoditeljElementID IS NULL THEN 0 ELSE 1 END, p.Naziv");
        }

        public static byte[] Pozadina(int planId)
        {
            return Skalar("SELECT Pozadina FROM dbo.Mapa3DPlan WHERE ID = @id", new SqlParameter("@id", planId)) as byte[];
        }

        // ručno uparivanje elementa (oba null = element bez veze)
        public static void Povezi(int elementId, int? skladistaId, int? objekatId)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand("dbo.sp_Mapa3D_ElementPovezi", con) { CommandType = CommandType.StoredProcedure })
            {
                cmd.Parameters.Add("@ElementID", SqlDbType.Int).Value = elementId;
                cmd.Parameters.Add("@SkladistaID", SqlDbType.Int).Value = (object)skladistaId ?? DBNull.Value;
                cmd.Parameters.Add("@SkladisteObjekatID", SqlDbType.Int).Value = (object)objekatId ?? DBNull.Value;
                cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = Korisnik;
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // polja i objekti koji još nemaju element (za uparivanje); trenutna veza elementa je uvek u listi
        public static DataTable ZaUparivanje(int elementId)
        {
            return Tabela(@"
                SELECT N'Polje' AS Vrsta, s.ID, RTRIM(s.SkNaziv) AS Oznaka, RTRIM(s.Naziv) AS Naziv,
                       RTRIM(ISNULL(o.Oznaka, N'')) AS Objekat, RTRIM(ISNULL(g.Oznaka, N'')) AS Lokacija,
                       CASE WHEN ISNULL(s.Aktivan, 0) = 1 THEN N'Da' ELSE N'Ne' END AS Aktivno
                FROM dbo.Skladista s
                LEFT JOIN dbo.SkladisteObjekat o ON o.ID = s.SkladisteObjekatID
                LEFT JOIN dbo.SkladistaGrupa g   ON g.ID = ISNULL(o.SkladistaGrupaID, s.GrupaPoljaID)
                WHERE NOT EXISTS (SELECT 1 FROM dbo.Mapa3DElement e WHERE e.SkladistaID = s.ID AND e.ID <> @el)
                UNION ALL
                SELECT N'Objekat', o.ID, RTRIM(o.Oznaka), RTRIM(o.Naziv), N'', RTRIM(ISNULL(g.Oznaka, N'')),
                       CASE WHEN o.Aktivan = 1 THEN N'Da' ELSE N'Ne' END
                FROM dbo.SkladisteObjekat o
                LEFT JOIN dbo.SkladistaGrupa g ON g.ID = o.SkladistaGrupaID
                WHERE NOT EXISTS (SELECT 1 FROM dbo.Mapa3DElement e WHERE e.SkladisteObjekatID = o.ID AND e.ID <> @el)
                ORDER BY Vrsta DESC, Oznaka", new SqlParameter("@el", elementId));
        }

        // element mape povezan sa poljem (direktno); null ako polje nema element
        public static DataRow ElementPolja(int skladistaId)
        {
            DataTable t = Tabela(@"SELECT e.ID, e.PlanID, e.Oznaka, p.Naziv AS PlanNaziv
                                   FROM dbo.Mapa3DElement e JOIN dbo.Mapa3DPlan p ON p.ID = e.PlanID
                                   WHERE e.SkladistaID = @s", new SqlParameter("@s", skladistaId));
            return t.Rows.Count > 0 ? t.Rows[0] : null;
        }

        // elementi svih planova za izbor sa šifarnika Polja; zauzeti (vezani za drugo polje ili objekat) se ne nude
        public static DataTable ElementiZaPolje(int skladistaId)
        {
            return Tabela(@"
                SELECT e.ID, p.Naziv AS [Plan], e.Oznaka, t.Naziv AS Tip,
                       CASE WHEN e.SkladistaID = @s THEN N'Ovo polje' ELSE N'' END AS Veza,
                       e.Napomena
                FROM dbo.Mapa3DElement e
                JOIN dbo.Mapa3DPlan p ON p.ID = e.PlanID
                JOIN dbo.Mapa3DTip t  ON t.ID = e.TipID
                WHERE (e.SkladistaID IS NULL AND e.SkladisteObjekatID IS NULL) OR e.SkladistaID = @s
                ORDER BY p.Naziv, e.Oznaka", new SqlParameter("@s", skladistaId));
        }

        // aktivna polja koja nemaju element ni preko objekta
        public static DataTable PoljaBezElementa()
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand("dbo.sp_Mapa3D_Uparivanje", con) { CommandType = CommandType.StoredProcedure })
            {
                var dt = new DataTable();
                using (var da = new SqlDataAdapter(cmd))
                    da.Fill(dt);
                return dt;
            }
        }

        public static DataTable Tabela(string upit, params SqlParameter[] parametri)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand(upit, con))
            {
                cmd.Parameters.AddRange(parametri);
                var dt = new DataTable();
                using (var da = new SqlDataAdapter(cmd))
                    da.Fill(dt);
                return dt;
            }
        }

        public static object Skalar(string upit, params SqlParameter[] parametri)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand(upit, con))
            {
                cmd.Parameters.AddRange(parametri);
                con.Open();
                object o = cmd.ExecuteScalar();
                return o == DBNull.Value ? null : o;
            }
        }
    }
}
