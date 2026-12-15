using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Mapa3D
{
    // Faze 3–5 (skripta Mapa3D_Faze3do5_2026_12.sql): uređivač u 2D mapi, izbor polja, planovi hala i pozicije.
    // Piše se samo u Mapa3DElement, Mapa3DPlan i Mapa3DPozicija; polja i pozicije se ne menjaju (M3D-03, M3D-07).
    public static partial class Mapa3DPodaci
    {
        // kartica u MainNovi koja daje pravo na uređivanje rasporeda; dok kartica ne postoji, uređuju svi (kao do sada)
        public const string KarticaUredjivanje = "Mapa – Uređivanje";

        public static bool UredjivacPostoji()
        {
            try
            {
                return Skalar("SELECT CASE WHEN OBJECT_ID('dbo.sp_Mapa3D_ElementSnimi', 'P') IS NOT NULL AND OBJECT_ID('dbo.Mapa3DPozicija', 'U') IS NOT NULL THEN 1 ELSE 0 END") is int i && i == 1;
            }
            catch (SqlException)
            {
                return false;
            }
        }

        public static bool ImaPravoUredjivanja()
        {
            try
            {
                object n = Skalar(@"
                    IF OBJECT_ID('dbo.mainNoviKartice', 'U') IS NULL OR OBJECT_ID('dbo.MainNoviPrava', 'U') IS NULL
                        SELECT 1
                    ELSE IF NOT EXISTS (SELECT 1 FROM dbo.mainNoviKartice WHERE LTRIM(RTRIM(Naziv)) = @k)
                        SELECT 1
                    ELSE
                        SELECT COUNT(*) FROM dbo.MainNoviPrava p
                        JOIN dbo.mainNoviKartice k ON k.ID = p.KarticaID AND k.MainID = p.MainID
                        WHERE LTRIM(RTRIM(k.Naziv)) = @k AND LOWER(RTRIM(p.Korisnik)) = LOWER(RTRIM(@u))",
                    new SqlParameter("@k", KarticaUredjivanje), new SqlParameter("@u", Korisnik));
                return n != null && Convert.ToInt32(n) > 0;
            }
            catch (SqlException)
            {
                return true;
            }
        }

        public static DataTable Tipovi()
        {
            return Tabela("SELECT ID, Oznaka, Naziv, Oblik, BojaHex FROM dbo.Mapa3DTip WHERE Aktivan = 1 ORDER BY Naziv");
        }

        public static DataTable Plan(int planId)
        {
            return Tabela(@"SELECT ID, Oznaka, Naziv, RoditeljElementID, SirinaPx, VisinaPx, MetaraPoPx,
                                   CAST(CASE WHEN Pozadina IS NULL THEN 0 ELSE 1 END AS bit) AS ImaPozadinu
                            FROM dbo.Mapa3DPlan WHERE ID = @p", new SqlParameter("@p", planId));
        }

        public static DataTable ElementiPlana(int planId)
        {
            return Procedura("dbo.sp_Mapa3D_ElementiPlana", new SqlParameter("@PlanID", planId));
        }

        // novi element (id null) ili izmena; vraća ID
        public static int ElementSnimi(Mapa3DElementPodaci e)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand("dbo.sp_Mapa3D_ElementSnimi", con) { CommandType = CommandType.StoredProcedure })
            {
                var id = cmd.Parameters.Add("@ID", SqlDbType.Int);
                id.Direction = ParameterDirection.InputOutput;
                id.Value = (object)e.ID ?? DBNull.Value;
                cmd.Parameters.Add("@PlanID", SqlDbType.Int).Value = e.PlanID;
                cmd.Parameters.Add("@TipID", SqlDbType.Int).Value = e.TipID;
                cmd.Parameters.Add("@SkladistaID", SqlDbType.Int).Value = (object)e.SkladistaID ?? DBNull.Value;
                cmd.Parameters.Add("@SkladisteObjekatID", SqlDbType.Int).Value = (object)e.ObjekatID ?? DBNull.Value;
                cmd.Parameters.Add("@Oznaka", SqlDbType.NVarChar, 40).Value = Skrati(e.Oznaka, 40);
                Dec(cmd, "@X", e.X, 9, 2); Dec(cmd, "@Y", e.Y, 9, 2); Dec(cmd, "@W", e.W, 9, 2); Dec(cmd, "@H", e.H, 9, 2);
                Dec(cmd, "@Rotacija", e.Rotacija, 6, 2);
                cmd.Parameters.Add("@Tacke", SqlDbType.NVarChar, -1).Value = (object)e.Tacke ?? DBNull.Value;
                cmd.Parameters.Add("@Sloj", SqlDbType.TinyInt).Value = e.Sloj;
                var v = cmd.Parameters.Add("@VisinaM", SqlDbType.Decimal);
                v.Precision = 6; v.Scale = 2;
                v.Value = (object)e.VisinaM ?? DBNull.Value;
                cmd.Parameters.Add("@Redova", SqlDbType.TinyInt).Value = (object)e.Redova ?? DBNull.Value;
                cmd.Parameters.Add("@Mesta", SqlDbType.TinyInt).Value = (object)e.Mesta ?? DBNull.Value;
                cmd.Parameters.Add("@MaxNivo", SqlDbType.TinyInt).Value = (object)e.MaxNivo ?? DBNull.Value;
                cmd.Parameters.Add("@Napomena", SqlDbType.NVarChar, 200).Value = string.IsNullOrWhiteSpace(e.Napomena) ? (object)DBNull.Value : Skrati(e.Napomena, 200);
                cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = Korisnik;
                con.Open();
                cmd.ExecuteNonQuery();
                return Convert.ToInt32(id.Value);
            }
        }

        // položaji i veličine posle pomeranja, sve u jednoj transakciji
        public static void ElementiPomeri(IEnumerable<Mapa3DElementPodaci> elementi)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                using (var tr = con.BeginTransaction())
                {
                    foreach (var e in elementi)
                        using (var cmd = new SqlCommand("dbo.sp_Mapa3D_ElementPomeri", con, tr) { CommandType = CommandType.StoredProcedure })
                        {
                            cmd.Parameters.Add("@ID", SqlDbType.Int).Value = e.ID.Value;
                            Dec(cmd, "@X", e.X, 9, 2); Dec(cmd, "@Y", e.Y, 9, 2); Dec(cmd, "@W", e.W, 9, 2); Dec(cmd, "@H", e.H, 9, 2);
                            cmd.Parameters.Add("@Tacke", SqlDbType.NVarChar, -1).Value = (object)e.Tacke ?? DBNull.Value;
                            cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = Korisnik;
                            cmd.ExecuteNonQuery();
                        }
                    tr.Commit();
                }
            }
        }

        public static void ElementObrisi(int id)
        {
            Izvrsi("dbo.sp_Mapa3D_ElementObrisi", new SqlParameter("@ID", id));
        }

        // plan i element na kome se vidi polje (null ako polje nema element ni preko objekta)
        public static Tuple<int, int> PlanPolja(int skladistaId)
        {
            DataTable t = Procedura("dbo.sp_Mapa3D_PlanPolja", new SqlParameter("@SkladistaID", skladistaId));
            return t.Rows.Count == 0 ? null : Tuple.Create(Convert.ToInt32(t.Rows[0]["PlanID"]), Convert.ToInt32(t.Rows[0]["ElementID"]));
        }

        // plan unutrašnjosti hale (pravi ga ako ne postoji); dodato = broj novih elemenata polja
        public static int PlanHale(int elementId, out int dodato)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand("dbo.sp_Mapa3D_PlanHale", con) { CommandType = CommandType.StoredProcedure })
            {
                cmd.Parameters.Add("@ElementID", SqlDbType.Int).Value = elementId;
                cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = Korisnik;
                var plan = cmd.Parameters.Add("@PlanID", SqlDbType.Int);
                plan.Direction = ParameterDirection.Output;
                var d = cmd.Parameters.Add("@Dodato", SqlDbType.Int);
                d.Direction = ParameterDirection.Output;
                con.Open();
                cmd.ExecuteNonQuery();
                dodato = d.Value == DBNull.Value ? 0 : Convert.ToInt32(d.Value);
                return Convert.ToInt32(plan.Value);
            }
        }

        public static DataTable PozicijePolja(int skladistaId)
        {
            return Procedura("dbo.sp_Mapa3D_PozicijePolja", new SqlParameter("@SkladistaID", skladistaId));
        }

        // raspored pozicija jednog polja u jednoj transakciji; red null briše raspored pozicije
        public static void PozicijeSnimi(IEnumerable<Tuple<int, int?, int?, int?>> pozicije)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                using (var tr = con.BeginTransaction())
                {
                    // prvo brisanja, da premeštanje dve pozicije jedne na mesto druge ne prijavi zauzeto mesto
                    foreach (var p in pozicije.OrderBy(x => x.Item2.HasValue ? 1 : 0))
                        using (var cmd = new SqlCommand("dbo.sp_Mapa3D_PozicijaSnimi", con, tr) { CommandType = CommandType.StoredProcedure })
                        {
                            cmd.Parameters.Add("@PozicijaID", SqlDbType.Int).Value = p.Item1;
                            cmd.Parameters.Add("@Red", SqlDbType.TinyInt).Value = (object)p.Item2 ?? DBNull.Value;
                            cmd.Parameters.Add("@Mesto", SqlDbType.TinyInt).Value = (object)p.Item3 ?? DBNull.Value;
                            cmd.Parameters.Add("@Nivo", SqlDbType.TinyInt).Value = (object)p.Item4 ?? DBNull.Value;
                            cmd.Parameters.Add("@Korisnik", SqlDbType.NVarChar, 50).Value = Korisnik;
                            cmd.ExecuteNonQuery();
                        }
                    tr.Commit();
                }
            }
        }

        // polja čija je oznaka (SkNaziv bez razmaka) jednoznačna i koja nemaju element: za „Niz polja“
        public static Dictionary<string, int> SlobodnaPoljaPoOznaci()
        {
            DataTable t = Tabela(@"
                WITH k AS (
                    SELECT REPLACE(RTRIM(s.SkNaziv), N' ', N'') AS Kljuc, MIN(s.ID) AS ID
                    FROM dbo.Skladista s
                    WHERE LTRIM(RTRIM(ISNULL(s.SkNaziv, N''))) <> N''
                    GROUP BY REPLACE(RTRIM(s.SkNaziv), N' ', N'')
                    HAVING COUNT(*) = 1)
                SELECT k.Kljuc, k.ID FROM k
                WHERE NOT EXISTS (SELECT 1 FROM dbo.Mapa3DElement e WHERE e.SkladistaID = k.ID)");
            var d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow r in t.Rows)
                d[Convert.ToString(r["Kljuc"])] = Convert.ToInt32(r["ID"]);
            return d;
        }

        // ------------------------------------------------------------------ tačke linije (kolosek): JSON [[x,y],…]
        public static string TackeUJson(IEnumerable<System.Drawing.PointF> tacke)
        {
            return "[" + string.Join(",", tacke.Select(p => "[" + p.X.ToString("0.##", CultureInfo.InvariantCulture) + ","
                                                            + p.Y.ToString("0.##", CultureInfo.InvariantCulture) + "]")) + "]";
        }

        public static List<System.Drawing.PointF> TackeIzJsona(string json)
        {
            var lista = new List<System.Drawing.PointF>();
            if (string.IsNullOrWhiteSpace(json)) return lista;
            try
            {
                foreach (var t in Newtonsoft.Json.Linq.JArray.Parse(json))
                    lista.Add(new System.Drawing.PointF((float)t[0], (float)t[1]));
            }
            catch (Newtonsoft.Json.JsonException) { }
            return lista;
        }

        // ------------------------------------------------------------------ pomoćno
        static DataTable Procedura(string ime, params SqlParameter[] parametri)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand(ime, con) { CommandType = CommandType.StoredProcedure })
            {
                cmd.Parameters.AddRange(parametri);
                var dt = new DataTable();
                using (var da = new SqlDataAdapter(cmd))
                    da.Fill(dt);
                return dt;
            }
        }

        static void Izvrsi(string ime, params SqlParameter[] parametri)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand(ime, con) { CommandType = CommandType.StoredProcedure })
            {
                cmd.Parameters.AddRange(parametri);
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        static void Dec(SqlCommand cmd, string ime, decimal v, byte preciznost, byte decimale)
        {
            var p = cmd.Parameters.Add(ime, SqlDbType.Decimal);
            p.Precision = preciznost;
            p.Scale = decimale;
            p.Value = Math.Round(v, decimale);
        }

        static string Skrati(string s, int n)
        {
            s = (s ?? "").Trim();
            return s.Length > n ? s.Substring(0, n) : s;
        }
    }

    // jedan element za snimanje (uređivač, niz polja)
    public class Mapa3DElementPodaci
    {
        public int? ID;
        public int PlanID, TipID;
        public int? SkladistaID, ObjekatID;
        public string Oznaka, Tacke, Napomena;
        public decimal X, Y, W, H, Rotacija;
        public byte Sloj = 1;
        public decimal? VisinaM;
        public byte? Redova, Mesta, MaxNivo;

        public static Mapa3DElementPodaci IzReda(DataRow r)
        {
            Func<string, byte?> b = k => r.IsNull(k) ? (byte?)null : Convert.ToByte(r[k]);
            Func<string, int?> i = k => r.IsNull(k) ? (int?)null : Convert.ToInt32(r[k]);
            return new Mapa3DElementPodaci
            {
                ID = Convert.ToInt32(r["ID"]),
                PlanID = Convert.ToInt32(r["PlanID"]),
                TipID = Convert.ToInt32(r["TipID"]),
                SkladistaID = i("SkladistaID"),
                ObjekatID = i("SkladisteObjekatID"),
                Oznaka = Convert.ToString(r["Oznaka"]),
                Tacke = r.IsNull("Tacke") ? null : Convert.ToString(r["Tacke"]),
                Napomena = r.IsNull("Napomena") ? null : Convert.ToString(r["Napomena"]),
                X = Convert.ToDecimal(r["X"]), Y = Convert.ToDecimal(r["Y"]),
                W = Convert.ToDecimal(r["W"]), H = Convert.ToDecimal(r["H"]),
                Rotacija = Convert.ToDecimal(r["Rotacija"]),
                Sloj = Convert.ToByte(r["Sloj"]),
                VisinaM = r.IsNull("VisinaM") ? (decimal?)null : Convert.ToDecimal(r["VisinaM"]),
                Redova = b("Redova"), Mesta = b("Mesta"), MaxNivo = b("MaxNivo")
            };
        }
    }
}
