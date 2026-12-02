using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Saobracaj.Mapa3D
{
    // Početni uvoz plana terminala (specifikacija, 4.2): CSV sa koordinatama izmerenim sa slike i slika plana.
    // Element se uparuje sa poljem (Skladista.SkNaziv bez razmaka) ili objektom (SkladisteObjekat.Oznaka/Naziv) samo
    // kad je par jednoznačan; ostali elementi se upisuju bez veze i prijavljuju za ručno uparivanje.
    // Ako polje već ima X, Y, W, H u Skladista, uzimaju se te koordinate (M3D-OP-01).
    public static class Mapa3DUvoz
    {
        public const string OznakaPlana = "SM-TERMINAL";
        const int PodrazumevanaSirina = 1436, PodrazumevanaVisina = 709;

        static readonly string[] TipoviObjekta = { "HALA", "HALA_ADR", "SATOR", "NADSTRESNICA" };

        class Red
        {
            public string Oznaka, Tip, Napomena;
            public decimal X, Y, W, H;
        }

        class Kandidat
        {
            public int ID;
            public decimal? X, Y, W, H;
        }

        // vraća ID plana ili 0 ako je uvoz otkazan
        public static int Pokreni(IWin32Window vlasnik)
        {
            string csv;
            using (var dlg = new OpenFileDialog
            {
                Title = "Početni uvoz: spisak polja sa slike (CSV)",
                Filter = "CSV (*.csv)|*.csv|Svi fajlovi|*.*",
                InitialDirectory = Path.Combine(Application.StartupPath, "Mapa3D"),
                FileName = "Skladiste-3D-polja-sa-slike.csv"
            })
            {
                if (dlg.ShowDialog(vlasnik) != DialogResult.OK) return 0;
                csv = dlg.FileName;
            }

            byte[] slika = null;
            int sirina = PodrazumevanaSirina, visina = PodrazumevanaVisina;
            using (var dlg = new OpenFileDialog
            {
                Title = "Slika plana (npr. TerminalSlika.png); Otkaži = slika ugrađena u program",
                Filter = "Slike (*.png;*.jpg)|*.png;*.jpg;*.jpeg"
            })
            {
                slika = dlg.ShowDialog(vlasnik) == DialogResult.OK ? File.ReadAllBytes(dlg.FileName) : SlikaTerminala.Ugradjena();
                if (slika != null)
                    using (var ms = new MemoryStream(slika))
                    using (var img = Image.FromStream(ms))
                    {
                        sirina = img.Width;
                        visina = img.Height;
                    }
            }

            List<Red> redovi = CitajCsv(csv);
            if (redovi.Count == 0)
            {
                MessageBox.Show(vlasnik, "U fajlu nema redova za uvoz.", "Početni uvoz", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 0;
            }

            int planId = Convert.ToInt32(Mapa3DPodaci.Skalar("SELECT ISNULL((SELECT ID FROM dbo.Mapa3DPlan WHERE Oznaka = @o), 0)",
                new SqlParameter("@o", OznakaPlana)));
            if (planId > 0)
            {
                int broj = Convert.ToInt32(Mapa3DPodaci.Skalar("SELECT COUNT(*) FROM dbo.Mapa3DElement WHERE PlanID = @p", new SqlParameter("@p", planId)));
                if (broj > 0 && MessageBox.Show(vlasnik,
                        "Plan " + OznakaPlana + " već ima " + broj + " elemenata.\n\nObrisati ih i uvesti ponovo? Ručna uparivanja se gube; polja u šifarniku se ne menjaju.",
                        "Početni uvoz", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return 0;
            }

            var izvestaj = new DataTable();
            izvestaj.Columns.Add("Oznaka");
            izvestaj.Columns.Add("Tip");
            izvestaj.Columns.Add("Rezultat");
            izvestaj.Columns.Add("Povezano sa");
            izvestaj.Columns.Add("Napomena");
            int poljem = 0, objektom = 0, bezPara = 0, viseParova = 0, izBaze = 0;

            using (var con = new SqlConnection(Mapa3DPodaci.Konekcija))
            {
                con.Open();
                Dictionary<string, List<Kandidat>> polja = Ucitaj(con, "SELECT ID, SkNaziv, X, Y, W, H FROM dbo.Skladista WHERE ISNULL(SkNaziv, N'') <> N''", true);
                Dictionary<string, List<Kandidat>> objekti = Ucitaj(con,
                    "SELECT ID, Oznaka AS SkNaziv FROM dbo.SkladisteObjekat UNION SELECT ID, Naziv FROM dbo.SkladisteObjekat", false);
                var tipovi = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = new SqlCommand("SELECT ID, Oznaka FROM dbo.Mapa3DTip", con))
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read()) tipovi[rd.GetString(1)] = rd.GetInt32(0);

                using (var tr = con.BeginTransaction())
                {
                    try
                    {
                        planId = SnimiPlan(con, tr, planId, slika, sirina, visina);

                        var zauzetaPolja = new HashSet<int>();
                        var zauzetiObjekti = new HashSet<int>();
                        foreach (var r in redovi)
                        {
                            int tipId;
                            if (!tipovi.TryGetValue(r.Tip, out tipId))
                            {
                                izvestaj.Rows.Add(r.Oznaka, r.Tip, "Nepoznat tip, red preskočen", "", r.Napomena);
                                continue;
                            }

                            List<Kandidat> kp, ko;
                            polja.TryGetValue(Kljuc(r.Oznaka), out kp);
                            objekti.TryGetValue(Kljuc(r.Oznaka), out ko);
                            kp = kp ?? new List<Kandidat>();
                            ko = (ko ?? new List<Kandidat>()).GroupBy(k => k.ID).Select(g => g.First()).ToList();

                            bool objekatPrvo = TipoviObjekta.Contains(r.Tip.ToUpperInvariant());
                            Kandidat polje = null, objekat = null;
                            string rezultat;
                            if (objekatPrvo && ko.Count == 1 && !zauzetiObjekti.Contains(ko[0].ID)) objekat = ko[0];
                            else if (kp.Count == 1 && !zauzetaPolja.Contains(kp[0].ID)) polje = kp[0];
                            else if (!objekatPrvo && kp.Count == 0 && ko.Count == 1 && !zauzetiObjekti.Contains(ko[0].ID)) objekat = ko[0];

                            decimal x = r.X, y = r.Y, w = r.W, h = r.H;
                            string veza = "";
                            if (polje != null)
                            {
                                zauzetaPolja.Add(polje.ID);
                                poljem++;
                                rezultat = "Povezano sa poljem";
                                veza = "Polje ID " + polje.ID;
                                if (polje.X.HasValue && polje.Y.HasValue && polje.W > 0 && polje.H > 0)
                                {
                                    x = polje.X.Value; y = polje.Y.Value; w = polje.W.Value; h = polje.H.Value;
                                    izBaze++;
                                    rezultat += ", koordinate iz baze";
                                }
                            }
                            else if (objekat != null)
                            {
                                zauzetiObjekti.Add(objekat.ID);
                                objektom++;
                                rezultat = "Povezano sa objektom";
                                veza = "Objekat ID " + objekat.ID;
                            }
                            else if (r.Tip.Equals("DEKOR", StringComparison.OrdinalIgnoreCase))
                                rezultat = "Dekor, bez veze";
                            else if (kp.Count > 1 || (objekatPrvo && ko.Count > 1))
                            {
                                viseParova++;
                                rezultat = "Više parova (" + Math.Max(kp.Count, ko.Count) + "), upariti ručno";
                            }
                            else if (kp.Count == 1 || ko.Count == 1)
                            {
                                viseParova++;
                                rezultat = "Polje već ima element, upariti ručno";
                            }
                            else
                            {
                                bezPara++;
                                rezultat = "Nema para, upariti ručno";
                            }

                            using (var cmd = new SqlCommand(@"
                                INSERT dbo.Mapa3DElement (PlanID, TipID, SkladistaID, SkladisteObjekatID, Oznaka, X, Y, W, H, Sloj, Napomena, Datum, Korisnik)
                                VALUES (@plan, @tip, @polje, @objekat, @oznaka, @x, @y, @w, @h, @sloj, @napomena, GETDATE(), @korisnik)", con, tr))
                            {
                                cmd.Parameters.Add("@plan", SqlDbType.Int).Value = planId;
                                cmd.Parameters.Add("@tip", SqlDbType.Int).Value = tipId;
                                cmd.Parameters.Add("@polje", SqlDbType.Int).Value = polje != null ? (object)polje.ID : DBNull.Value;
                                cmd.Parameters.Add("@objekat", SqlDbType.Int).Value = objekat != null ? (object)objekat.ID : DBNull.Value;
                                cmd.Parameters.Add("@oznaka", SqlDbType.NVarChar, 40).Value = Skrati(r.Oznaka, 40);
                                DodajBroj(cmd, "@x", x); DodajBroj(cmd, "@y", y); DodajBroj(cmd, "@w", w); DodajBroj(cmd, "@h", h);
                                // zona je podloga: polja iznad nje imaju prednost pri kliku
                                cmd.Parameters.Add("@sloj", SqlDbType.TinyInt).Value = r.Tip.Equals("ZONA", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                                cmd.Parameters.Add("@napomena", SqlDbType.NVarChar, 200).Value = string.IsNullOrEmpty(r.Napomena) ? (object)DBNull.Value : Skrati(r.Napomena, 200);
                                cmd.Parameters.Add("@korisnik", SqlDbType.NVarChar, 50).Value = Mapa3DPodaci.Korisnik;
                                cmd.ExecuteNonQuery();
                            }
                            izvestaj.Rows.Add(r.Oznaka, r.Tip, rezultat, veza, r.Napomena);
                        }
                        tr.Commit();
                    }
                    catch
                    {
                        tr.Rollback();
                        throw;
                    }
                }
            }

            string opis = "Uvezeno " + redovi.Count + " redova: sa poljem " + poljem + ", sa objektom " + objektom +
                          ", bez para " + bezPara + ", više parova ili zauzeto " + viseParova +
                          (izBaze > 0 ? ". Koordinate iz baze: " + izBaze : "") +
                          ". Element bez veze je providan na mapi; uparuje se dugmetom „Poveži polje“.";
            using (var dlg = new Mapa3DTabelaDlg("Izveštaj uvoza", opis, izvestaj))
                dlg.ShowDialog(vlasnik);
            return planId;
        }

        static int SnimiPlan(SqlConnection con, SqlTransaction tr, int planId, byte[] slika, int sirina, int visina)
        {
            if (planId > 0)
            {
                using (var cmd = new SqlCommand(@"
                    UPDATE dbo.Mapa3DPlan SET RoditeljElementID = NULL
                    WHERE RoditeljElementID IN (SELECT ID FROM dbo.Mapa3DElement WHERE PlanID = @p);
                    DELETE dbo.Mapa3DElement WHERE PlanID = @p;
                    UPDATE dbo.Mapa3DPlan
                    SET Pozadina = ISNULL(@slika, Pozadina),
                        SirinaPx = CASE WHEN @slika IS NULL THEN SirinaPx ELSE @sirina END,
                        VisinaPx = CASE WHEN @slika IS NULL THEN VisinaPx ELSE @visina END,
                        Datum = GETDATE(), Korisnik = @korisnik
                    WHERE ID = @p;", con, tr))
                {
                    cmd.Parameters.Add("@p", SqlDbType.Int).Value = planId;
                    cmd.Parameters.Add("@slika", SqlDbType.VarBinary, -1).Value = (object)slika ?? DBNull.Value;
                    cmd.Parameters.Add("@sirina", SqlDbType.Int).Value = sirina;
                    cmd.Parameters.Add("@visina", SqlDbType.Int).Value = visina;
                    cmd.Parameters.Add("@korisnik", SqlDbType.NVarChar, 50).Value = Mapa3DPodaci.Korisnik;
                    cmd.ExecuteNonQuery();
                }
                return planId;
            }
            using (var cmd = new SqlCommand(@"
                INSERT dbo.Mapa3DPlan (Oznaka, Naziv, Pozadina, SirinaPx, VisinaPx, Datum, Korisnik)
                VALUES (@o, N'Terminal – plan polja', @slika, @sirina, @visina, GETDATE(), @korisnik);
                SELECT CAST(SCOPE_IDENTITY() AS int);", con, tr))
            {
                cmd.Parameters.Add("@o", SqlDbType.NVarChar, 30).Value = OznakaPlana;
                cmd.Parameters.Add("@slika", SqlDbType.VarBinary, -1).Value = (object)slika ?? DBNull.Value;
                cmd.Parameters.Add("@sirina", SqlDbType.Int).Value = sirina;
                cmd.Parameters.Add("@visina", SqlDbType.Int).Value = visina;
                cmd.Parameters.Add("@korisnik", SqlDbType.NVarChar, 50).Value = Mapa3DPodaci.Korisnik;
                return (int)cmd.ExecuteScalar();
            }
        }

        static Dictionary<string, List<Kandidat>> Ucitaj(SqlConnection con, string upit, bool koordinate)
        {
            var d = new Dictionary<string, List<Kandidat>>();
            using (var cmd = new SqlCommand(upit, con))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    string k = Kljuc(Convert.ToString(rd["SkNaziv"]));
                    if (k.Length == 0) continue;
                    var kand = new Kandidat { ID = Convert.ToInt32(rd["ID"]) };
                    if (koordinate)
                    {
                        kand.X = Broj(rd["X"]); kand.Y = Broj(rd["Y"]); kand.W = Broj(rd["W"]); kand.H = Broj(rd["H"]);
                    }
                    List<Kandidat> l;
                    if (!d.TryGetValue(k, out l)) d[k] = l = new List<Kandidat>();
                    l.Add(kand);
                }
            }
            return d;
        }

        static decimal? Broj(object o)
        {
            return o == null || o == DBNull.Value ? (decimal?)null : Convert.ToDecimal(o, CultureInfo.InvariantCulture);
        }

        // ključ za uparivanje: bez razmaka, velika slova
        static string Kljuc(string s)
        {
            return (s ?? "").Replace(" ", "").Trim().ToUpperInvariant();
        }

        static string Skrati(string s, int n)
        {
            return s.Length > n ? s.Substring(0, n) : s;
        }

        static void DodajBroj(SqlCommand cmd, string ime, decimal v)
        {
            var p = cmd.Parameters.Add(ime, SqlDbType.Decimal);
            p.Precision = 9; p.Scale = 2;
            p.Value = Math.Round(v, 2);
        }

        // CSV sa „;“ i navodnicima (Oznaka;Grupa;Tip3D;X;Y;W;H;Napomena); decimalni zarez ili tačka
        static List<Red> CitajCsv(string putanja)
        {
            var lista = new List<Red>();
            string[] linije = File.ReadAllLines(putanja, Encoding.UTF8);
            for (int i = 1; i < linije.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(linije[i])) continue;
                List<string> p = Polja(linije[i]);
                if (p.Count < 7) continue;
                lista.Add(new Red
                {
                    Oznaka = p[0].Trim(),
                    Tip = p[2].Trim(),
                    X = Dec(p[3]), Y = Dec(p[4]), W = Dec(p[5]), H = Dec(p[6]),
                    Napomena = p.Count > 7 ? p[7].Trim() : ""
                });
            }
            return lista;
        }

        static decimal Dec(string s)
        {
            return decimal.Parse(s.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        static List<string> Polja(string linija)
        {
            var polja = new List<string>();
            var sb = new StringBuilder();
            bool uNavodnicima = false;
            for (int i = 0; i < linija.Length; i++)
            {
                char c = linija[i];
                if (c == '"')
                {
                    if (uNavodnicima && i + 1 < linija.Length && linija[i + 1] == '"') { sb.Append('"'); i++; }
                    else uNavodnicima = !uNavodnicima;
                }
                else if (c == ';' && !uNavodnicima) { polja.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(c);
            }
            polja.Add(sb.ToString());
            return polja;
        }
    }
}
