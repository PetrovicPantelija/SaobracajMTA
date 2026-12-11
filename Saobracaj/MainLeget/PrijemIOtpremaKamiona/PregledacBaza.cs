using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Vrednosti kontejnera koje evidencija nepravilnosti menja (IzvozKonacna). DBNull ostaje DBNull.
    internal class KontejnerVrednosti
    {
        public object BrojKontejnera = DBNull.Value;
        public object VrstaKontejnera = DBNull.Value;
        public object BrodskaPlomba = DBNull.Value;
        public object OstalePlombe = DBNull.Value;

        public bool IstoKao(KontejnerVrednosti d)
        {
            return PregledacBaza.Isto(BrojKontejnera, d.BrojKontejnera)
                && PregledacBaza.Isto(VrstaKontejnera, d.VrstaKontejnera)
                && PregledacBaza.Isto(BrodskaPlomba, d.BrodskaPlomba)
                && PregledacBaza.Isto(OstalePlombe, d.OstalePlombe);
        }
    }

    // Pregledač (Pregledac-zahtevi.md): evidencija nepravilnosti, dodatne usluge, CIR i potvrda.
    // Svaka radnja koja piše u više tabela ide u jednoj transakciji. Skripta: Pregledac_Nepravilnosti_2026_12.sql.
    // RNPrijemPlatforme se menja samo za nalog iz Pregledača (NalogID = KomNalogID), ne za sve naloge
    // sa istim brojem kontejnera, jer isti kontejner može imati stare naloge.
    internal static class PregledacBaza
    {
        static string Konekcija { get { return Saobracaj.Sifarnici.frmLogovanje.connectionString; } }
        static string Korisnik { get { return Saobracaj.Sifarnici.frmLogovanje.user; } }

        // Poređenje koje radi i za NULL: (kolona = @p OR (kolona IS NULL AND @p IS NULL))
        static string Jednako(string kolona, string parametar)
        {
            return "(" + kolona + " = " + parametar + " OR (" + kolona + " IS NULL AND " + parametar + " IS NULL))";
        }

        internal static bool Isto(object a, object b)
        {
            bool aNull = a == null || a == DBNull.Value;
            bool bNull = b == null || b == DBNull.Value;
            if (aNull || bNull)
                return aNull && bNull;
            return Convert.ToString(a).Trim() == Convert.ToString(b).Trim();
        }

        static void Dodaj(SqlCommand cmd, string ime, SqlDbType tip, object vrednost)
        {
            cmd.Parameters.Add(ime, tip).Value = vrednost ?? DBNull.Value;
        }

        static void DodajVrednosti(SqlCommand cmd, string prefiks, KontejnerVrednosti v)
        {
            Dodaj(cmd, "@" + prefiks + "BrojKontejnera", SqlDbType.NVarChar, v.BrojKontejnera);
            Dodaj(cmd, "@" + prefiks + "VrstaKontejnera", SqlDbType.Int, v.VrstaKontejnera);
            Dodaj(cmd, "@" + prefiks + "BrodskaPlomba", SqlDbType.NVarChar, v.BrodskaPlomba);
            Dodaj(cmd, "@" + prefiks + "OstalePlombe", SqlDbType.NVarChar, v.OstalePlombe);
        }

        static KontejnerVrednosti Procitaj(IDataRecord dr)
        {
            return new KontejnerVrednosti
            {
                BrojKontejnera = dr["BrojKontejnera"],
                VrstaKontejnera = dr["VrstaKontejnera"],
                BrodskaPlomba = dr["BrodskaPlomba"],
                OstalePlombe = dr["OstalePlombe"]
            };
        }

        static DataTable Tabela(string upit, params SqlParameter[] parametri)
        {
            var dt = new DataTable();
            using (var con = new SqlConnection(Konekcija))
            using (var da = new SqlDataAdapter(upit, con))
            {
                da.SelectCommand.Parameters.AddRange(parametri);
                da.Fill(dt);
            }
            return dt;
        }

        static SqlParameter Int(string ime, int vrednost)
        {
            return new SqlParameter(ime, SqlDbType.Int) { Value = vrednost };
        }

        #region Kontejner (IzvozKonacna)

        internal static KontejnerVrednosti UcitajKontejner(int kontID)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                return UcitajKontejner(con, null, kontID, false);
            }
        }

        static KontejnerVrednosti UcitajKontejner(SqlConnection con, SqlTransaction tx, int kontID, bool zakljucaj)
        {
            string upit = "SELECT BrojKontejnera, VrstaKontejnera, BrodskaPlomba, OstalePlombe FROM IzvozKonacna" +
                (zakljucaj ? " WITH (UPDLOCK, ROWLOCK)" : "") + " WHERE ID = @ID";
            using (var cmd = new SqlCommand(upit, con, tx))
            {
                Dodaj(cmd, "@ID", SqlDbType.Int, kontID);
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read())
                        return null;
                    return Procitaj(dr);
                }
            }
        }

        // Najveća dužina tekstualnih kolona IzvozKonacna (za MaxLength polja); -1 = max
        internal static Dictionary<string, int> DuzineKolona()
        {
            var d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var dt = Tabela("SELECT COLUMN_NAME, CHARACTER_MAXIMUM_LENGTH FROM INFORMATION_SCHEMA.COLUMNS " +
                "WHERE TABLE_NAME = 'IzvozKonacna' AND COLUMN_NAME IN ('BrojKontejnera', 'BrodskaPlomba', 'OstalePlombe') " +
                "AND CHARACTER_MAXIMUM_LENGTH IS NOT NULL");
            foreach (DataRow r in dt.Rows)
                d[r["COLUMN_NAME"].ToString()] = Convert.ToInt32(r["CHARACTER_MAXIMUM_LENGTH"]);
            return d;
        }

        internal static DataTable VrsteKontejnera()
        {
            return Tabela("SELECT ID, SkNaziv FROM TipKontenjera ORDER BY SkNaziv");
        }

        static string NazivVrste(SqlConnection con, SqlTransaction tx, object vrsta)
        {
            if (vrsta == null || vrsta == DBNull.Value)
                return "";
            using (var cmd = new SqlCommand("SELECT SkNaziv FROM TipKontenjera WHERE ID = @ID", con, tx))
            {
                Dodaj(cmd, "@ID", SqlDbType.Int, vrsta);
                object o = cmd.ExecuteScalar();
                return o == null || o == DBNull.Value ? Convert.ToString(vrsta) : o.ToString();
            }
        }

        #endregion

        #region Zadatak 1: evidencija nepravilnosti

        static void UpisiKontejner(SqlConnection con, SqlTransaction tx, int kontID, int komNalogID, KontejnerVrednosti trenutne, KontejnerVrednosti nove)
        {
            using (var cmd = new SqlCommand(
                "UPDATE IzvozKonacna SET BrojKontejnera = @NoviBrojKontejnera, VrstaKontejnera = @NoviVrstaKontejnera, " +
                "BrodskaPlomba = @NoviBrodskaPlomba, OstalePlombe = @NoviOstalePlombe WHERE ID = @KontID", con, tx))
            {
                DodajVrednosti(cmd, "Novi", nove);
                Dodaj(cmd, "@KontID", SqlDbType.Int, kontID);
                cmd.ExecuteNonQuery();
            }

            // Prijem platforme: nove vrednosti u SET, trenutne (pre izmene) u WHERE
            using (var cmd = new SqlCommand(
                "UPDATE RNPrijemPlatforme SET BrojKontejnera = @NoviBrojKontejnera, VrstaKontejnera = @NoviVrstaKontejnera, " +
                "BrojPlombe = @NoviBrodskaPlomba " +
                "WHERE NalogID = @KomNalogID AND " + Jednako("BrojKontejnera", "@StariBrojKontejnera") +
                " AND " + Jednako("VrstaKontejnera", "@StariVrstaKontejnera") +
                " AND " + Jednako("BrojPlombe", "@StariBrodskaPlomba"), con, tx))
            {
                DodajVrednosti(cmd, "Novi", nove);
                DodajVrednosti(cmd, "Stari", trenutne);
                Dodaj(cmd, "@KomNalogID", SqlDbType.Int, komNalogID);
                cmd.ExecuteNonQuery();
            }
        }

        static int UpisiZapis(SqlConnection con, SqlTransaction tx, int komNalogID, KontejnerVrednosti v, string napomena, bool ponisten)
        {
            using (var cmd = new SqlCommand(
                "INSERT INTO RadniNalogInterniNepravilnosti (IDUsluga, BrojKontejnera, VrstaKontejnera, BrodskaPlomba, OstalePlombe, " +
                "Napomena, Izmenio, DatumIzmene, Ponisten) " +
                "VALUES (@IDUsluga, @BrojKontejnera, @VrstaKontejnera, @BrodskaPlomba, @OstalePlombe, @Napomena, @Izmenio, GETDATE(), @Ponisten); " +
                "SELECT CAST(SCOPE_IDENTITY() AS int);", con, tx))
            {
                Dodaj(cmd, "@IDUsluga", SqlDbType.Int, komNalogID);
                DodajVrednosti(cmd, "", v);
                Dodaj(cmd, "@Napomena", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(napomena) ? (object)DBNull.Value : napomena.Trim());
                Dodaj(cmd, "@Izmenio", SqlDbType.NVarChar, Korisnik);
                Dodaj(cmd, "@Ponisten", SqlDbType.Bit, ponisten);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        // Snimi: stare vrednosti u RadniNalogInterniNepravilnosti, nove u IzvozKonacna i RNPrijemPlatforme.
        // Vraća ID zapisa (broj evidencije). Ako je kontejner u međuvremenu izmenjen, ništa ne upisuje.
        internal static int SnimiNepravilnost(int kontID, int komNalogID, KontejnerVrednosti stare, KontejnerVrednosti nove, string napomena)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    var trenutne = UcitajKontejner(con, tx, kontID, true);
                    if (trenutne == null)
                        throw new InvalidOperationException("Kontejner " + kontID + " više ne postoji u izvozu.");
                    if (!trenutne.IstoKao(stare))
                        throw new InvalidOperationException("Podaci kontejnera su izmenjeni posle otvaranja forme. Zatvorite formu i otvorite je ponovo.");

                    int id = UpisiZapis(con, tx, komNalogID, trenutne, napomena, false);
                    UpisiKontejner(con, tx, kontID, komNalogID, trenutne, nove);
                    tx.Commit();
                    return id;
                }
            }
        }

        // Poslednji zapisnik naloga koji nije poništen; null ako ga nema
        internal static int? PoslednjaNepravilnost(int komNalID)
        {
            var dt = Tabela("SELECT TOP 1 ID FROM RadniNalogInterniNepravilnosti WHERE IDUsluga = @KomNalID AND Ponisten = 0 ORDER BY ID DESC",
                Int("@KomNalID", komNalID));
            return dt.Rows.Count == 0 ? (int?)null : Convert.ToInt32(dt.Rows[0][0]);
        }

        // Obriši zapisnik (ikonica na formi zapisnika): briše se samo zapis, podaci kontejnera ostaju kakvi jesu.
        // Vraćanje starih podataka je Poništi u Pregledaču na Platformi. Vraća broj obrisanih redova.
        internal static int ObrisiNepravilnost(int idZapisa)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand("DELETE FROM RadniNalogInterniNepravilnosti WHERE ID = @ID AND Ponisten = 0", con))
            {
                Dodaj(cmd, "@ID", SqlDbType.Int, idZapisa);
                con.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        internal static DataTable Nepravilnosti(int komNalID)
        {
            return Tabela(
                "SELECT n.ID AS [Evidencija broj], n.BrojKontejnera AS [Broj kontejnera], t.SkNaziv AS [Vrsta kontejnera], " +
                "n.BrodskaPlomba AS [Brodska plomba], n.OstalePlombe AS [Ostale plombe], n.Napomena, " +
                "n.Izmenio, n.DatumIzmene AS [Datum izmene] " +
                "FROM RadniNalogInterniNepravilnosti n LEFT JOIN TipKontenjera t ON t.ID = n.VrstaKontejnera " +
                "WHERE n.IDUsluga = @KomNalID AND n.Ponisten = 0 ORDER BY n.ID DESC",
                Int("@KomNalID", komNalID));
        }

        // Poništi: jedan korak unazad (najnoviji zapis sa Ponisten = 0). Vraća ID poništenog zapisa, 0 ako nema šta.
        internal static int PonistiNepravilnost(int kontID, int komNalID)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    // 1. aktuelne vrednosti
                    var trenutne = UcitajKontejner(con, tx, kontID, true);
                    if (trenutne == null)
                        throw new InvalidOperationException("Kontejner " + kontID + " više ne postoji u izvozu.");

                    // 2. najnoviji zapis koji nije poništen
                    int idZapisa;
                    KontejnerVrednosti vrati;
                    using (var cmd = new SqlCommand(
                        "SELECT TOP 1 ID, BrojKontejnera, VrstaKontejnera, BrodskaPlomba, OstalePlombe " +
                        "FROM RadniNalogInterniNepravilnosti WITH (UPDLOCK, ROWLOCK) WHERE IDUsluga = @KomNalID AND Ponisten = 0 ORDER BY ID DESC", con, tx))
                    {
                        Dodaj(cmd, "@KomNalID", SqlDbType.Int, komNalID);
                        using (var dr = cmd.ExecuteReader())
                        {
                            if (!dr.Read())
                            {
                                dr.Close();
                                tx.Rollback();
                                return 0;
                            }
                            idZapisa = Convert.ToInt32(dr["ID"]);
                            vrati = Procitaj(dr);
                        }
                    }

                    // 3. trag poništavanja: aktuelne vrednosti, Ponisten = 1
                    UpisiZapis(con, tx, komNalID, trenutne, "Poništena evidencija broj " + idZapisa, true);

                    // 4. i 5. vraćanje u IzvozKonacna i RNPrijemPlatforme (WHERE po vrednostima pre vraćanja)
                    UpisiKontejner(con, tx, kontID, komNalID, trenutne, vrati);

                    // 6. zapis je poništen
                    using (var cmd = new SqlCommand("UPDATE RadniNalogInterniNepravilnosti SET Ponisten = 1 WHERE ID = @ID", con, tx))
                    {
                        Dodaj(cmd, "@ID", SqlDbType.Int, idZapisa);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return idZapisa;
                }
            }
        }

        // Podaci za izveštaj „Evidencija o nepravilnosti“: stari podatak = izabrani zapis,
        // tačan podatak = sledeći zapis sa Ponisten = 0, a ako ga nema, aktuelne vrednosti iz IzvozKonacna.
        internal static DataTable IzvestajNepravilnosti(int idZapisa, int kontID)
        {
            DataTable dt = PregledacIzvestaji.TabelaNepravilnosti();
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                KontejnerVrednosti stare;
                int komNalID;
                DateTime datum;
                using (var cmd = new SqlCommand(
                    "SELECT IDUsluga, DatumIzmene, BrojKontejnera, VrstaKontejnera, BrodskaPlomba, OstalePlombe " +
                    "FROM RadniNalogInterniNepravilnosti WHERE ID = @ID", con))
                {
                    Dodaj(cmd, "@ID", SqlDbType.Int, idZapisa);
                    using (var dr = cmd.ExecuteReader())
                    {
                        if (!dr.Read())
                            throw new InvalidOperationException("Evidencija broj " + idZapisa + " ne postoji.");
                        komNalID = Convert.ToInt32(dr["IDUsluga"]);
                        datum = Convert.ToDateTime(dr["DatumIzmene"]);
                        stare = Procitaj(dr);
                    }
                }

                KontejnerVrednosti tacne = null;
                using (var cmd = new SqlCommand(
                    "SELECT TOP 1 BrojKontejnera, VrstaKontejnera, BrodskaPlomba, OstalePlombe FROM RadniNalogInterniNepravilnosti " +
                    "WHERE IDUsluga = @KomNalID AND Ponisten = 0 AND ID > @ID ORDER BY ID", con))
                {
                    Dodaj(cmd, "@KomNalID", SqlDbType.Int, komNalID);
                    Dodaj(cmd, "@ID", SqlDbType.Int, idZapisa);
                    using (var dr = cmd.ExecuteReader())
                        if (dr.Read())
                            tacne = Procitaj(dr);
                }
                if (tacne == null)
                    tacne = UcitajKontejner(con, null, kontID, false) ?? new KontejnerVrednosti();

                dt.Rows.Add(PregledacIzvestaji.NazivFirme(), PregledacIzvestaji.Logo(),
                    idZapisa.ToString(), PregledacIzvestaji.Lokacija(), datum.ToString("dd.MM.yyyy. HH:mm"),
                    Convert.ToString(stare.BrojKontejnera), NazivVrste(con, null, stare.VrstaKontejnera),
                    Convert.ToString(stare.BrodskaPlomba), Convert.ToString(stare.OstalePlombe),
                    Convert.ToString(tacne.BrojKontejnera), NazivVrste(con, null, tacne.VrstaKontejnera),
                    Convert.ToString(tacne.BrodskaPlomba), Convert.ToString(tacne.OstalePlombe));
            }
            return dt;
        }

        #endregion

        #region Zadatak 2: dodatne usluge

        internal static DataTable UslugeZaIzbor()
        {
            return Tabela("SELECT DISTINCT ID, Naziv FROM VrstaManipulacije WHERE Dodatna = 1 ORDER BY Naziv");
        }

        internal static DataTable DodatneUsluge(int kontID)
        {
            return Tabela(
                "SELECT r.ID AS IDNalogaDodatneUsluge, r.KonkretaIDUsluge, v.Naziv AS Usluga, m.NapomenaDodUsluge AS Napomena, " +
                "r.DatumIzdavanja AS [Datum], r.KorisnikIzdao AS [Korisnik] " +
                "FROM IzvozKonacnaVrstaManipulacije m " +
                "JOIN RadniNalogInterni r ON r.KonkretaIDUsluge = m.ID AND r.IDManipulacijaJed = m.IDVrstaManipulacije " +
                "JOIN RadniNalogInterniPotvrda p ON p.IDNaloga = r.ID AND p.DodatnaUsluga = 1 " +
                "JOIN VrstaManipulacije v ON v.ID = m.IDVrstaManipulacije " +
                "WHERE m.IDNadredjena = @KontID ORDER BY r.ID DESC",
                Int("@KontID", kontID));
        }

        // Sačuvaj promenu (Pregledač): usluga na kontejneru, radni nalog i potvrda u jednoj transakciji.
        // Vraća ID novog radnog naloga. Kolone i podrazumevane vrednosti kao u procedurama
        // InsUbaciDodatnuUsluguIzvoz i InsertRadniNalogInterniDodatnaIzvoz (ID = MAX + 1, tabele nemaju identity).
        // RadniNalogInterni nema kolonu BrojKontejnera: kontejner je BrojOsnov (IzvozKonacna.ID); OJ izvršavanja je OJRealizacije.
        internal static int DodajDodatnuUslugu(int kontID, string brojKontejnera, int idUsluge, string napomena)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    // 1. IzvozKonacnaVrstaManipulacije, ID = MAX + 1 (zaključano do kraja transakcije)
                    int noviIDUsluge;
                    using (var cmd = new SqlCommand(
                        "DECLARE @NoviID int = (SELECT ISNULL(MAX(ID), 0) + 1 FROM IzvozKonacnaVrstaManipulacije WITH (UPDLOCK, HOLDLOCK)); " +
                        "INSERT INTO IzvozKonacnaVrstaManipulacije (ID, IDNadredjena, IDVrstaManipulacije, Cena, Kolicina, OrgJed, Platilac, SaPDV, " +
                        "Pokret, StatusKontejnera, Forma, NapomenaDodUsluge, PotvrdiUradjen) " +
                        "VALUES (@NoviID, @KontID, @IDUsluge, 0, 1, 4, 0, 0, '', 0, '', @Napomena, 1); " +
                        "SELECT @NoviID;", con, tx))
                    {
                        Dodaj(cmd, "@KontID", SqlDbType.Int, kontID);
                        Dodaj(cmd, "@IDUsluge", SqlDbType.Int, idUsluge);
                        Dodaj(cmd, "@Napomena", SqlDbType.NVarChar, napomena ?? "");
                        noviIDUsluge = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // 2. RadniNalogInterni, ID = MAX + 1
                    int noviIDNaloga;
                    using (var cmd = new SqlCommand(
                        "DECLARE @NoviID int = (SELECT ISNULL(MAX(ID), 0) + 1 FROM RadniNalogInterni WITH (UPDLOCK, HOLDLOCK)); " +
                        "DECLARE @Status nvarchar(50) = CASE WHEN EXISTS (SELECT 1 FROM RadniNalogInterni WHERE BrojOsnov = @KontID) THEN 'DOPUNA' ELSE 'POCETNI' END; " +
                        "INSERT INTO RadniNalogInterni (ID, OJIzdavanja, OJRealizacije, DatumIzdavanja, DatumRealizacije, Napomena, Uradjen, Osnov, BrojOsnov, " +
                        "KorisnikIzdao, KorisnikZavrsio, IDManipulacijaJed, PlanID, StatusIzdavanja, KonkretaIDUsluge, Pokret, StatusKontejnera) " +
                        "VALUES (@NoviID, 4, 4, GETDATE(), GETDATE(), @Napomena, 1, 'PlanUtovara', @KontID, " +
                        "@Korisnik, @Korisnik, @IDUsluge, @KontID, @Status, @KonkretaIDUsluge, '', 0); " +
                        "SELECT @NoviID;", con, tx))
                    {
                        Dodaj(cmd, "@IDUsluge", SqlDbType.Int, idUsluge);
                        Dodaj(cmd, "@KonkretaIDUsluge", SqlDbType.Int, noviIDUsluge);
                        Dodaj(cmd, "@Korisnik", SqlDbType.NVarChar, Korisnik);
                        Dodaj(cmd, "@KontID", SqlDbType.Int, kontID);
                        Dodaj(cmd, "@Napomena", SqlDbType.NVarChar, "Dodatna usluga Pregledač, kontejner " + (brojKontejnera ?? ""));
                        noviIDNaloga = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // 3. RadniNalogInterniPotvrda: DodatnaUsluga = 1, DodatnaUslugaUradjena = 1, ostale brojčane kolone 0
                    var statusne = new List<string>();
                    using (var cmd = new SqlCommand(
                        "SELECT c.name FROM sys.columns c JOIN sys.types t ON t.user_type_id = c.user_type_id " +
                        "WHERE c.object_id = OBJECT_ID('dbo.RadniNalogInterniPotvrda') AND c.is_identity = 0 AND c.is_computed = 0 " +
                        "AND t.name IN ('bit', 'tinyint', 'smallint', 'int', 'bigint', 'decimal', 'numeric') " +
                        "AND c.name NOT IN ('ID', 'IDNaloga', 'DodatnaUsluga', 'DodatnaUslugaUradjena')", con, tx))
                    using (var dr = cmd.ExecuteReader())
                        while (dr.Read())
                            statusne.Add(dr.GetString(0));

                    string kol = "IDNaloga, DodatnaUsluga, DodatnaUslugaUradjena" + string.Concat(statusne.Select(s => ", [" + s + "]"));
                    string vr = "@IDNaloga, 1, 1" + string.Concat(statusne.Select(s => ", 0"));
                    using (var cmd = new SqlCommand("INSERT INTO RadniNalogInterniPotvrda (" + kol + ") VALUES (" + vr + ")", con, tx))
                    {
                        Dodaj(cmd, "@IDNaloga", SqlDbType.Int, noviIDNaloga);
                        cmd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    return noviIDNaloga;
                }
            }
        }

        #endregion

        #region Zadatak 3: Pregledač na Platformi

        // Poništi dodatnu uslugu: potvrda, usluga na kontejneru, radni nalog (tim redom)
        internal static void PonistiDodatnuUslugu(int idNaloga)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    object konkretna;
                    using (var cmd = new SqlCommand("SELECT KonkretaIDUsluge FROM RadniNalogInterni WITH (UPDLOCK) WHERE ID = @ID", con, tx))
                    {
                        Dodaj(cmd, "@ID", SqlDbType.Int, idNaloga);
                        konkretna = cmd.ExecuteScalar();
                    }
                    if (konkretna == null)
                        throw new InvalidOperationException("Radni nalog " + idNaloga + " više ne postoji.");

                    using (var cmd = new SqlCommand(
                        "DELETE FROM RadniNalogInterniPotvrda WHERE IDNaloga = @IDNaloga AND DodatnaUsluga = 1; " +
                        "DELETE FROM IzvozKonacnaVrstaManipulacije WHERE ID = @KonkretaIDUsluge; " +
                        "DELETE FROM RadniNalogInterni WHERE ID = @IDNaloga;", con, tx))
                    {
                        Dodaj(cmd, "@IDNaloga", SqlDbType.Int, idNaloga);
                        Dodaj(cmd, "@KonkretaIDUsluge", SqlDbType.Int, konkretna);
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
            }
        }

        // Podaci za „Potvrda o izvršenoj usluzi“: za sada samo broj i vrsta kontejnera i usluga
        internal static DataTable IzvestajUsluge(int idNaloga, int kontID)
        {
            DataTable dt = PregledacIzvestaji.TabelaUsluge();
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                string usluga = "";
                using (var cmd = new SqlCommand(
                    "SELECT v.Naziv FROM RadniNalogInterni r JOIN VrstaManipulacije v ON v.ID = r.IDManipulacijaJed WHERE r.ID = @ID", con))
                {
                    Dodaj(cmd, "@ID", SqlDbType.Int, idNaloga);
                    usluga = Convert.ToString(cmd.ExecuteScalar());
                }
                var k = UcitajKontejner(con, null, kontID, false) ?? new KontejnerVrednosti();
                dt.Rows.Add(PregledacIzvestaji.NazivFirme(), PregledacIzvestaji.Logo(), "", "", "",
                    Convert.ToString(k.BrojKontejnera), NazivVrste(con, null, k.VrstaKontejnera), usluga, "");
            }
            return dt;
        }

        internal static DataTable Cir(int komNalID)
        {
            return Tabela("SELECT ID AS [CIR broj], BrKontejnera AS [Broj kontejnera], Datum, Korisnik FROM CIR WHERE NalogID = @KomNalID ORDER BY ID DESC",
                Int("@KomNalID", komNalID));
        }

        // Status CIR-a na potvrdi naloga (RadniNalogInterniPotvrda.CIR); null ako potvrde nema
        internal static int? StatusCir(int komNalID)
        {
            var dt = Tabela("SELECT TOP 1 CIR FROM RadniNalogInterniPotvrda WHERE IDNaloga = @KomNalID", Int("@KomNalID", komNalID));
            if (dt.Rows.Count == 0 || dt.Rows[0][0] == DBNull.Value)
                return null;
            return Convert.ToInt32(dt.Rows[0][0]);
        }

        // Podaci za „Izveštaj o pregledu kontejnera“ (CIR): iste procedure koje koristi forma CIR (SelectCIR, SelectCIRGreske).
        // Značenje polja kao u frmCIR: incoming 1 = otprema, Plomba1/2 = 1 plomba neispravna, Prevoz = 1 transportno nesposoban.
        internal static DataTable IzvestajCir(int cirID)
        {
            DataTable cir = new DataTable();
            DataTable greske = new DataTable();
            using (var con = new SqlConnection(Konekcija))
            {
                using (var da = new SqlDataAdapter("SelectCIR", con))
                {
                    da.SelectCommand.CommandType = CommandType.StoredProcedure;
                    Dodaj(da.SelectCommand, "@ID", SqlDbType.Int, cirID);
                    da.Fill(cir);
                }
                using (var da = new SqlDataAdapter("SelectCIRGreske", con))
                {
                    da.SelectCommand.CommandType = CommandType.StoredProcedure;
                    da.Fill(greske);
                }
            }
            if (cir.Rows.Count == 0)
                throw new InvalidOperationException("CIR broj " + cirID + " ne postoji.");
            DataRow r = cir.Rows[0];

            Func<string, string> tekst = k => cir.Columns.Contains(k) && r[k] != DBNull.Value ? Convert.ToString(r[k]).Trim() : "";
            Func<string, bool> da1 = k => tekst(k) == "1";
            Func<bool, string> daNe = b => b ? "Da" : "Ne";

            string tip = tekst("Naziv");
            if (tekst("Size") != "" && tekst("Size") != "0")
                tip = tekst("Size") + "' / " + tip;

            string datum = "";
            DateTime d;
            if (DateTime.TryParse(tekst("DatumIn"), out d) || DateTime.TryParse(tekst("Datum"), out d))
                datum = d.ToString("dd.MM.yyyy.");

            string tezina = "";
            decimal t;
            if (decimal.TryParse(tekst("Tezina"), out t) && t != 0)
                tezina = t.ToString("0.##");

            var ostecenja = new List<string>();
            if (greske.Columns.Contains("IDNadredjenog"))
                foreach (DataRow g in greske.Rows)
                    if (g["IDNadredjenog"] != DBNull.Value && Convert.ToInt32(g["IDNadredjenog"]) == cirID)
                        ostecenja.Add((Convert.ToString(g["Naziv"]) + " " + (greske.Columns.Contains("Deo") ? Convert.ToString(g["Deo"]) : "")).Trim());

            string plomba1 = tekst("sPlomba"), plomba2 = tekst("sPlomba2");
            bool neispravna1 = da1("Plomba1"), neispravna2 = da1("Plomba2");

            DataTable dt = PregledacIzvestaji.TabelaCir();
            dt.Rows.Add(PregledacIzvestaji.NazivFirmeCir(), PregledacIzvestaji.Logo(), cirID.ToString(),
                tekst("BrKontejnera"), tezina, datum, tip, tekst("Vagon"), tekst("TruckNo"),
                daNe(da1("MaterijalCelik")), daNe(da1("MaterijalAlumini")), daNe(!da1("incoming")), daNe(da1("incoming")),
                daNe(da1("Pun")), daNe(!da1("Pun")),
                plomba1, daNe(plomba1 != "" && neispravna1), daNe(plomba1 != "" && !neispravna1),
                plomba2, daNe(plomba2 != "" && neispravna2), daNe(plomba2 != "" && !neispravna2),
                daNe(da1("Damaged")), daNe(da1("Ispravan")), daNe(!da1("Prevoz")),
                tekst("primedbe"), tekst("Containerresponsible"), string.Join(Environment.NewLine, ostecenja),
                tekst("Received"), tekst("Inspected"), tekst("Delivery"));
            return dt;
        }

        internal static void PonistiCir(int komNalID, int kontID)
        {
            using (var con = new SqlConnection(Konekcija))
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                using (var cmd = new SqlCommand(
                    "UPDATE RadniNalogInterniPotvrda SET CIR = -1 WHERE IDNaloga = @KomNalID; " +
                    "UPDATE p SET p.PotrebanCiR = 0 FROM RNPrijemPlatforme p JOIN IzvozKonacna k ON " +
                    Jednako("p.BrojKontejnera", "k.BrojKontejnera") + " AND " + Jednako("p.VrstaKontejnera", "k.VrstaKontejnera") +
                    " AND " + Jednako("p.BrojPlombe", "k.BrodskaPlomba") +
                    " WHERE k.ID = @KontID AND p.NalogID = @KomNalID;", con, tx))
                {
                    Dodaj(cmd, "@KomNalID", SqlDbType.Int, komNalID);
                    Dodaj(cmd, "@KontID", SqlDbType.Int, kontID);
                    cmd.ExecuteNonQuery();
                    tx.Commit();
                }
            }
        }

        // Potvrdi sve: Pregledac = 2 za glavni nalog i naloge dodatnih usluga kontejnera. Vraća broj potvrđenih naloga.
        internal static int PotvrdiSve(int komNalID, int kontID)
        {
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand(
                "UPDATE RadniNalogInterniPotvrda SET Pregledac = 2 WHERE IDNaloga = @KomNalID OR (DodatnaUsluga = 1 AND IDNaloga IN (" +
                "SELECT r.ID FROM IzvozKonacnaVrstaManipulacije m " +
                "JOIN RadniNalogInterni r ON r.KonkretaIDUsluge = m.ID AND r.IDManipulacijaJed = m.IDVrstaManipulacije " +
                "WHERE m.IDNadredjena = @KontID))", con))
            {
                Dodaj(cmd, "@KomNalID", SqlDbType.Int, komNalID);
                Dodaj(cmd, "@KontID", SqlDbType.Int, kontID);
                con.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        #endregion
    }
}
