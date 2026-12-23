using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Podaci
{
    // Train (stari JOBS), prenos Amtegra SqlZelTrainService (101). Zaglavlje, pravci (1 ili 2, po stanici 2) i poslovna istorija (ZelTrainLog,
    // „polje: staro → novo“ sa nazivima) u jednoj transakciji. Brisanje briše pravce, a istorija ostaje (bez FK). Upis proverava RowVersion.
    // Korisnik u CreatedBy/ModifiedBy i u istoriji je korisnik prijavljen u program. Javne metode koristi i TrainList, a koristiće ih i Teretnice.
    public static class ZelTrainServis
    {
        public static DBConcurrencyException Nestao() { return new DBConcurrencyException("Zapis više ne postoji. Osvežite spisak."); }
        public static DBConcurrencyException Izmenjen() { return new DBConcurrencyException("Zapis je u međuvremenu izmenjen. Ponovo ga učitajte."); }

        // Poruke za ograničenja tabela Train-a i TrainList-a (Amtegra Constraint.*); prvo podudaranje važi
        static readonly string[][] PorukeOgranicenja =
        {
            new[] { "CK_ZelTrain_Stanice", "Bez stanice 2, stanica prijema i stanica predaje moraju biti različite." },
            new[] { "CK_ZelTrain_Stanica2", "Stanica 2 mora biti različita od stanice prijema i stanice predaje." },
            new[] { "CK_ZelTrainPravci_Pravac", "Pravac je 1 ili 2." },
            new[] { "CK_ZelTrainPravci_Stanice", "Početna i krajnja stanica pravca moraju biti različite." },
            new[] { "CK_ZelTrainPravci_IzvorZbirova", "Izvor zbirova je ručno ili TrainList." },
            new[] { "CK_ZelTrainPravci_Vrednosti", "Mase, broj kola i dužina ne mogu biti negativni." },
            new[] { "CK_ZelTrainLog_Akcija", "Nepoznata akcija istorije Train-a." },
            new[] { "CK_ZelTrainListeStavke_Vrednosti", "Pozicija i redni broj moraju biti veći od nule, a mase, dužina i komadi ne mogu biti negativni." },
            new[] { "FK_ZelTeretnice", "Train ili pravac ima teretnicu; prvo obrišite teretnicu." },
            new[] { "FK_ZelPrijaveLokomotiva_Train", "Train ima prijave lokomotiva; prvo uklonite vezu sa prijavama." },
            new[] { "FK_ZelSmene_Train", "Train je naveden u smenama; prvo uklonite vezu sa smenama." },
            new[] { "CK_ZelTrain_Smer", "Train je dolazni ili odlazni." },
            new[] { "'InternaOznaka'", "Baza nije dopunjena za ovu verziju programa. Pustite Zeleznicki\\SQL\\Zeleznicki_Nalog_2026_12.sql." },
            new[] { "FK_ZelNalozi_Train", "Train ima nalog za prevoz; prvo obrišite nalog." },
            new[] { "FK_ZelTrainListe_Pravac", "Pravac ima TrainList; prvo obrišite TrainList." }
        };

        // Tekst greške za korisnika (ograničenja u bazi prevedena, ostalo kako jeste)
        public static string Poruka(Exception ex)
        {
            var sql = ex as SqlException;
            if (sql == null) return ex.Message;
            foreach (var par in PorukeOgranicenja)
                if (sql.Message.IndexOf(par[0], StringComparison.OrdinalIgnoreCase) >= 0) return par[1];
            return "Akcija nije izvršena.\n\n" + sql.Message;
        }

        internal static SqlParameter Int(string ime, int? v) { return ZelDb.Param(ime, SqlDbType.Int, v.HasValue ? (object)v.Value : null); }
        internal static SqlParameter Tekst(string ime, int duzina, string v) { return new SqlParameter(ime, SqlDbType.NVarChar, duzina) { Value = (object)v ?? DBNull.Value }; }
        internal static SqlParameter Dec(string ime, decimal? v, byte skala = 4)
        {
            return new SqlParameter(ime, SqlDbType.Decimal) { Precision = 18, Scale = skala, Value = v.HasValue ? (object)v.Value : DBNull.Value };
        }

        internal static SqlCommand Komanda(SqlConnection con, SqlTransaction tx, string upit, params SqlParameter[] p)
        {
            var cmd = new SqlCommand(upit, con, tx) { CommandTimeout = 120 };
            cmd.Parameters.AddRange(p);
            return cmd;
        }

        internal static int Broj(SqlConnection con, SqlTransaction tx, string upit, params SqlParameter[] p)
        {
            using (var cmd = Komanda(con, tx, upit, p))
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        // Upis u serijalizovanoj transakciji (sve ili ništa)
        internal static T Upis<T>(Func<SqlConnection, SqlTransaction, T> posao)
        {
            using (var con = ZelDb.Otvori())
            using (var tx = con.BeginTransaction(IsolationLevel.Serializable))
            {
                T r = posao(con, tx);
                tx.Commit();
                return r;
            }
        }

        internal static bool Isti(byte[] a, byte[] b) { return a != null && b != null && a.SequenceEqual(b); }

        #region Pregled

        // Train-ovi (najnoviji prvi); bez „svi“ samo oni čiji status nije zatvoren
        public static List<ZelTrain> Trainovi(bool svi)
        {
            using (var con = ZelDb.Otvori())
            {
                var redovi = Citaj(con, null, null, false);
                return svi ? redovi : redovi.Where(r => !r.Zatvoren).ToList();
            }
        }

        // Train sa pravcima
        public static ZelTrain Train(int id)
        {
            using (var con = ZelDb.Otvori())
            {
                var red = Citaj(con, null, id, false).SingleOrDefault();
                if (red == null) throw Nestao();
                return red;
            }
        }

        // Poslovna istorija Train-a (najnovije prvo); ostaje i posle brisanja Train-a
        public static List<ZelTrainLogRed> Istorija(int trainId)
        {
            var lista = new List<ZelTrainLogRed>();
            foreach (DataRow r in ZelDb.Tabela("SELECT ID,Vreme,KorisnikID,Akcija,Opis FROM dbo.ZelTrainLog WHERE TrainID=@id ORDER BY ID DESC", Int("@id", trainId)).Rows)
                lista.Add(new ZelTrainLogRed
                {
                    Id = (int)r["ID"], Vreme = (DateTime)r["Vreme"], Korisnik = Convert.ToString(r["KorisnikID"]).Trim(), Akcija = Convert.ToString(r["Akcija"]).Trim(),
                    Opis = r["Opis"] as string
                });
            return lista;
        }

        // Šifarnici za izbor u formi: ID, Naziv, Aktivan (neaktivni se ne nude, ali postojeća vrednost ostaje)
        public const string SifStatusi = "Statusi", SifTipoviPrevoza = "TipoviPrevoza", SifPartneri = "Partneri", SifStanice = "Stanice", SifNhm = "NHM", SifSerije = "SerijeVagona";

        public static DataTable Izbor(string sifarnik)
        {
            switch (sifarnik)
            {
                case SifStatusi: return ZelDb.Tabela("SELECT ID, Naziv, isActive AS Aktivan FROM dbo.ZelStatusiVozova ORDER BY ISNULL(Redosled,2147483647), ID");
                case SifTipoviPrevoza: return ZelDb.Tabela("SELECT ID, Naziv, isActive AS Aktivan FROM dbo.ZelTipoviPrevoza ORDER BY Naziv");
                case SifPartneri: return ZelDb.Tabela("SELECT PaSifra AS ID, RTRIM(PaNaziv) AS Naziv, CAST(1 AS bit) AS Aktivan FROM dbo.Partnerji ORDER BY PaNaziv");
                case SifStanice: return ZelDb.Tabela("SELECT ID, Naziv + ISNULL(N' (' + UIC + N')', N'') AS Naziv, isActive AS Aktivan FROM dbo.ZelStanice ORDER BY Naziv");
                case SifNhm: return ZelDb.Tabela("SELECT ID, RTRIM(Broj) + ISNULL(N' – ' + RTRIM(Naziv), N'') AS Naziv, CAST(1 AS bit) AS Aktivan FROM dbo.NHM ORDER BY Broj");
                case SifSerije: return ZelDb.Tabela("SELECT ID, Serija AS Naziv, isActive AS Aktivan FROM dbo.ZelSerijeVagona ORDER BY Serija");
                default: throw new ArgumentException("Nepoznat šifarnik: " + sifarnik);
            }
        }

        const string KoloneTrain = "ID,PlatilacID,OrganizatorID,PreuzimaOdID,PredajeOperateruID,TipPrevozaID,StatusID,OtpravnaID,UputnaID,Stanica1ID,Stanica2ID,Stanica3ID,ETD,Napomena,InternaOznaka,Smer,IzvorniID,"
            + "CreatedBy,CreatedAt,ModifiedBy,ModifiedAt,RowVersion";
        const string KolonePravac = "ID,TrainID,Pravac,OdStaniceID,DoStaniceID,NHMID,BrutoT,NetoT,TaraT,BrojKola,DuzinaM,SerijaVagonaID,RIDBroj,OMBroj,IzvorZbirova,TrainListID,"
            + "CreatedBy,CreatedAt,ModifiedBy,ModifiedAt,RowVersion";

        static object V(IDataRecord r, string k) { object o = r[k]; return o == DBNull.Value ? null : o; }

        public static ZelTrainPravac CitajPravac(IDataRecord r)
        {
            return new ZelTrainPravac
            {
                Id = (int)r["ID"], TrainID = (int)r["TrainID"], Pravac = (byte)r["Pravac"], OdStaniceID = (int)r["OdStaniceID"], DoStaniceID = (int)r["DoStaniceID"],
                NHMID = (int?)V(r, "NHMID"), BrutoT = (decimal?)V(r, "BrutoT"), NetoT = (decimal?)V(r, "NetoT"), TaraT = (decimal?)V(r, "TaraT"), BrojKola = (int?)V(r, "BrojKola"),
                DuzinaM = (decimal?)V(r, "DuzinaM"), SerijaVagonaID = (int?)V(r, "SerijaVagonaID"), RIDBroj = (string)V(r, "RIDBroj"), OMBroj = (string)V(r, "OMBroj"),
                IzvorZbirova = ((string)r["IzvorZbirova"]).Trim(), TrainListID = (int?)V(r, "TrainListID"),
                CreatedBy = (string)r["CreatedBy"], CreatedAt = (DateTime)r["CreatedAt"], ModifiedBy = (string)V(r, "ModifiedBy"), ModifiedAt = (DateTime?)V(r, "ModifiedAt"),
                RowVersion = (byte[])r["RowVersion"]
            };
        }

        // Pravac po ID-ju (sa zaključavanjem za upis); null kad ne postoji
        public static ZelTrainPravac CitajPravac(SqlConnection con, SqlTransaction tx, int pravacId, bool zakljucaj)
        {
            using (var cmd = Komanda(con, tx, "SELECT " + KolonePravac + " FROM dbo.ZelTrainPravci" + (zakljucaj ? " WITH(UPDLOCK,HOLDLOCK)" : "") + " WHERE ID=@id", Int("@id", pravacId)))
            using (var r = cmd.ExecuteReader())
                return r.Read() ? CitajPravac(r) : null;
        }

        // Train-ovi sa pravcima i nazivima za prikaz (samo jedan kad je dat ID)
        public static List<ZelTrain> Citaj(SqlConnection con, SqlTransaction tx, int? samo, bool zakljucaj)
        {
            string hint = zakljucaj ? " WITH(UPDLOCK,HOLDLOCK)" : "";
            var redovi = new List<ZelTrain>();
            using (var cmd = Komanda(con, tx, "SELECT " + KoloneTrain + " FROM dbo.ZelTrain" + hint + " WHERE (@samo IS NULL OR ID=@samo) ORDER BY ID DESC", Int("@samo", samo)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    redovi.Add(new ZelTrain
                    {
                        Id = (int)r["ID"], PlatilacID = (int?)V(r, "PlatilacID"), OrganizatorID = (int?)V(r, "OrganizatorID"), PreuzimaOdID = (int?)V(r, "PreuzimaOdID"),
                        PredajeOperateruID = (int?)V(r, "PredajeOperateruID"), TipPrevozaID = (int?)V(r, "TipPrevozaID"), StatusID = (int)r["StatusID"],
                        OtpravnaID = (int?)V(r, "OtpravnaID"), UputnaID = (int?)V(r, "UputnaID"), Stanica1ID = (int)r["Stanica1ID"], Stanica2ID = (int?)V(r, "Stanica2ID"),
                        Stanica3ID = (int)r["Stanica3ID"], ETD = (DateTime?)V(r, "ETD"), Napomena = (string)V(r, "Napomena"),
                        InternaOznaka = (string)V(r, "InternaOznaka"), Smer = (string)V(r, "Smer"), IzvorniID = (int?)V(r, "IzvorniID"),
                        CreatedBy = (string)r["CreatedBy"], CreatedAt = (DateTime)r["CreatedAt"], ModifiedBy = (string)V(r, "ModifiedBy"), ModifiedAt = (DateTime?)V(r, "ModifiedAt"),
                        RowVersion = (byte[])r["RowVersion"]
                    });
            if (redovi.Count == 0) return redovi;
            var poId = redovi.ToDictionary(x => x.Id);
            var pravci = new List<ZelTrainPravac>();
            using (var cmd = Komanda(con, tx, "SELECT " + KolonePravac + " FROM dbo.ZelTrainPravci" + hint + " WHERE (@samo IS NULL OR TrainID=@samo) ORDER BY TrainID,Pravac", Int("@samo", samo)))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) pravci.Add(CitajPravac(r));
            var nazivi = new Dictionary<int, string>();
            using (var cmd = Komanda(con, tx, "SELECT ID,Naziv FROM dbo.ZelStanice"))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) nazivi[r.GetInt32(0)] = r.GetString(1).Trim();
            // 108 (N-14): NHM označen kao RID roba (Leget NHM.RID > 0)
            var rid = new HashSet<int>();
            using (var cmd = Komanda(con, tx, "SELECT ID FROM dbo.NHM WHERE ISNULL(RID,0)<>0"))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) rid.Add(Convert.ToInt32(r.GetValue(0), CultureInfo.InvariantCulture));
            foreach (var p in pravci)
            {
                string n;
                p.NhmRid = p.NHMID.HasValue && rid.Contains(p.NHMID.Value);
                p.OdStanice = nazivi.TryGetValue(p.OdStaniceID, out n) ? n : null;
                p.DoStanice = nazivi.TryGetValue(p.DoStaniceID, out n) ? n : null;
                ZelTrain t;
                if (poId.TryGetValue(p.TrainID, out t)) t.Pravci.Add(p);
            }
            using (var cmd = Komanda(con, tx, @"SELECT t.ID,RTRIM(p.PaNaziv),s.Naziv,s.Zatvoren FROM dbo.ZelTrain t LEFT JOIN dbo.Partnerji p ON p.PaSifra=t.PlatilacID
JOIN dbo.ZelStatusiVozova s ON s.ID=t.StatusID WHERE (@samo IS NULL OR t.ID=@samo)", Int("@samo", samo)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    ZelTrain t;
                    if (!poId.TryGetValue(r.GetInt32(0), out t)) continue;
                    t.Platilac = r.IsDBNull(1) ? null : r.GetString(1).Trim();
                    t.Status = r.GetString(2).Trim();
                    t.Zatvoren = r.GetBoolean(3);
                }
            foreach (var t in redovi)
            {
                t.Relacija = string.Join(" → ", new[] { (int?)t.Stanica1ID, t.Stanica2ID, t.Stanica3ID }.Where(x => x.HasValue)
                    .Select(x => { string n; return nazivi.TryGetValue(x.Value, out n) ? n : x.Value.ToString(CultureInfo.InvariantCulture); }));
                var prvi = t.Pravci.FirstOrDefault();
                t.BrutoT = prvi == null ? null : prvi.BrutoT;
                t.BrojKola = prvi == null ? null : prvi.BrojKola;
            }
            return redovi;
        }

        #endregion

        #region Upis

        // Novi ili izmenjen Train sa pravcima; istorija NOV ili IZMENA u istoj transakciji
        public static ZelTrain Sacuvaj(ZelTrain model)
        {
            if (model == null) throw new ArgumentNullException("model");
            var kopija = model.Kopija();
            ZelTrainPravila.Proveri(kopija);
            return Upis((con, tx) =>
            {
                // Bez izabranog statusa: prvi aktivan po redosledu (Najava), kao staro DEFAULT 1.
                if (kopija.StatusID <= 0)
                {
                    using (var cmd = Komanda(con, tx, "SELECT TOP 1 ID FROM dbo.ZelStatusiVozova WHERE isActive=1 ORDER BY ISNULL(Redosled,2147483647),ID"))
                    {
                        object o = cmd.ExecuteScalar();
                        if (!(o is int)) throw new ArgumentException("Nema aktivnog statusa voza; dodajte ga u šifarniku Statusi vozova.");
                        kopija.StatusID = (int)o;
                    }
                }
                ZelTrainPravila.ProveriOpsege(kopija);
                ZelTrain staro = null;
                if (kopija.Id > 0)
                {
                    staro = Citaj(con, tx, kopija.Id, true).SingleOrDefault();
                    if (staro == null) throw Nestao();
                    if (!Isti(staro.RowVersion, kopija.RowVersion)) throw Izmenjen();
                }
                ProveriIzbore(con, tx, kopija, staro);

                int id = UpisiTrain(con, tx, kopija);
                foreach (var p in kopija.Pravci)
                {
                    p.TrainID = id;
                    var pre = staro == null ? null : staro.Pravci.FirstOrDefault(x => x.Pravac == p.Pravac);
                    if (pre == null) { p.Id = 0; p.IzvorZbirova = ZelTrainPravila.Rucno; p.TrainListID = null; }
                    else
                    {
                        if (p.Id != pre.Id || !Isti(pre.RowVersion, p.RowVersion)) throw Izmenjen();
                        // Zbirove iz TrainList-a čuva servis; ručna izmena robe vraća izvor na RUCNO.
                        p.IzvorZbirova = ZelTrainPravila.RobaPromenjena(pre, p) ? ZelTrainPravila.Rucno : pre.IzvorZbirova;
                        p.TrainListID = pre.TrainListID;
                    }
                    UpisiPravac(con, tx, p);
                }
                // Pravac 2 bez stanice 2 se uklanja; pravac sa TrainList-om se ne uklanja.
                if (staro != null)
                    foreach (var uklonjen in staro.Pravci.Where(x => kopija.Pravci.All(p => p.Pravac != x.Pravac)))
                    {
                        ProveriBezTrainListe(con, tx, uklonjen.Id);
                        ObrisiPravac(con, tx, uklonjen);
                    }

                var rezultat = Citaj(con, tx, id, false).Single();
                if (staro == null)
                    Log(con, tx, id, ZelTrainPravila.Nov, "Nov Train, pravaca: " + rezultat.Pravci.Count.ToString(CultureInfo.InvariantCulture) + ".");
                else
                {
                    string razlike = ZelTrainPravila.Razlike(Snimak(con, tx, staro), Snimak(con, tx, rezultat));
                    if (razlike != null) Log(con, tx, id, ZelTrainPravila.Izmena, razlike);
                }
                return rezultat;
            });
        }

        // Brisanje sa pravcima; istorija BRISANJE ostaje
        public static void Obrisi(int id, byte[] rowVersion)
        {
            Upis((con, tx) =>
            {
                var red = Citaj(con, tx, id, true).SingleOrDefault();
                if (red == null) throw Nestao();
                if (!Isti(red.RowVersion, rowVersion)) throw Izmenjen();
                foreach (var p in red.Pravci) ProveriBezTrainListe(con, tx, p.Id);
                if (Broj(con, tx, "SELECT COUNT(*) FROM dbo.ZelTeretnice WHERE TrainID=@id", Int("@id", id)) > 0)
                    throw new InvalidOperationException("Train ili pravac ima teretnicu; prvo obrišite teretnicu.");
                string opis = ZelTrainPravila.Razlike(Snimak(con, tx, red), new List<KeyValuePair<string, string>>());
                foreach (var p in red.Pravci) ObrisiPravac(con, tx, p);
                using (var cmd = Komanda(con, tx, "DELETE dbo.ZelTrain WHERE ID=@id AND RowVersion=@v", Int("@id", id), new SqlParameter("@v", SqlDbType.Binary, 8) { Value = red.RowVersion }))
                    if (cmd.ExecuteNonQuery() != 1) throw Izmenjen();
                Log(con, tx, id, ZelTrainPravila.Brisanje, opis);
                return 0;
            });
        }

        // Red poslovne istorije Train-a (u transakciji pozivaoca: Train, TrainList, Teretnice)
        public static void Log(SqlConnection con, SqlTransaction tx, int trainId, string akcija, string opis)
        {
            using (var cmd = Komanda(con, tx, "INSERT dbo.ZelTrainLog(TrainID,KorisnikID,Akcija,Opis) VALUES(@t,@k,@a,@o)",
                Int("@t", trainId), Tekst("@k", 50, ZelDb.Korisnik), Tekst("@a", 20, akcija), Tekst("@o", -1, opis)))
                cmd.ExecuteNonQuery();
        }

        // 102/103: pravac sa TrainList-om ili teretnicom se ne briše (ni Train ni pravac 2); prvo se brišu TrainList i teretnice.
        public static void ProveriBezTrainListe(SqlConnection con, SqlTransaction tx, int pravacId)
        {
            if (Broj(con, tx, "SELECT COUNT(*) FROM dbo.ZelTrainListe WHERE TrainPravacID=@id", Int("@id", pravacId)) > 0)
                throw new InvalidOperationException("Pravac ima TrainList; prvo obrišite TrainList.");
            if (Broj(con, tx, "SELECT COUNT(*) FROM dbo.ZelTeretnice WHERE TrainPravacID=@id", Int("@id", pravacId)) > 0
                || Broj(con, tx, "SELECT COUNT(*) FROM dbo.ZelTeretniceStavke WHERE TrainPravacID=@id", Int("@id", pravacId)) > 0)
                throw new InvalidOperationException("Train ili pravac ima teretnicu; prvo obrišite teretnicu.");
        }

        // Novi izbor mora biti aktivan; postojeći (i neaktivan) ostaje.
        static void ProveriIzbore(SqlConnection con, SqlTransaction tx, ZelTrain t, ZelTrain staro)
        {
            Action<int?, int?, string, string> trazi = (v, pre, upit, poruka) =>
            {
                if (v.HasValue && v != pre && Broj(con, tx, upit, Int("@id", v)) == 0) throw new ArgumentException(poruka);
            };
            const string stanica = "SELECT COUNT(*) FROM dbo.ZelStanice WHERE ID=@id AND isActive=1", partner = "SELECT COUNT(*) FROM dbo.Partnerji WHERE PaSifra=@id";
            const string staNeakt = "Izabrana stanica ne postoji ili nije aktivna.", izbNeakt = "Izabrana stavka šifarnika ne postoji ili nije aktivna.";
            trazi(t.Stanica1ID, staro == null ? (int?)null : staro.Stanica1ID, stanica, staNeakt);
            trazi(t.Stanica2ID, staro == null ? null : staro.Stanica2ID, stanica, staNeakt);
            trazi(t.Stanica3ID, staro == null ? (int?)null : staro.Stanica3ID, stanica, staNeakt);
            trazi(t.OtpravnaID, staro == null ? null : staro.OtpravnaID, stanica, staNeakt);
            trazi(t.UputnaID, staro == null ? null : staro.UputnaID, stanica, staNeakt);
            trazi(t.PlatilacID, staro == null ? null : staro.PlatilacID, partner, "Izabrani partner ne postoji.");
            trazi(t.OrganizatorID, staro == null ? null : staro.OrganizatorID, partner, "Izabrani partner ne postoji.");
            trazi(t.PreuzimaOdID, staro == null ? null : staro.PreuzimaOdID, partner, "Izabrani partner ne postoji.");
            trazi(t.PredajeOperateruID, staro == null ? null : staro.PredajeOperateruID, partner, "Izabrani partner ne postoji.");
            trazi(t.StatusID, staro == null ? (int?)null : staro.StatusID, "SELECT COUNT(*) FROM dbo.ZelStatusiVozova WHERE ID=@id AND isActive=1", izbNeakt);
            trazi(t.TipPrevozaID, staro == null ? null : staro.TipPrevozaID, "SELECT COUNT(*) FROM dbo.ZelTipoviPrevoza WHERE ID=@id AND isActive=1", izbNeakt);
            foreach (var p in t.Pravci)
            {
                var pre = staro == null ? null : staro.Pravci.FirstOrDefault(x => x.Pravac == p.Pravac);
                // Leget NHM nema oznaku aktivnosti: dovoljno je da šifra postoji
                trazi(p.NHMID, pre == null ? null : pre.NHMID, "SELECT COUNT(*) FROM dbo.NHM WHERE ID=@id", izbNeakt);
                trazi(p.SerijaVagonaID, pre == null ? null : pre.SerijaVagonaID, "SELECT COUNT(*) FROM dbo.ZelSerijeVagona WHERE ID=@id AND isActive=1", izbNeakt);
            }
        }

        static int UpisiTrain(SqlConnection con, SqlTransaction tx, ZelTrain t)
        {
            var p = new List<SqlParameter>
            {
                Int("@PlatilacID", t.PlatilacID), Int("@OrganizatorID", t.OrganizatorID), Int("@PreuzimaOdID", t.PreuzimaOdID), Int("@PredajeOperateruID", t.PredajeOperateruID),
                Int("@TipPrevozaID", t.TipPrevozaID), Int("@StatusID", t.StatusID), Int("@OtpravnaID", t.OtpravnaID), Int("@UputnaID", t.UputnaID),
                Int("@Stanica1ID", t.Stanica1ID), Int("@Stanica2ID", t.Stanica2ID), Int("@Stanica3ID", t.Stanica3ID),
                ZelDb.Param("@ETD", SqlDbType.DateTime2, t.ETD.HasValue ? (object)t.ETD.Value : null), Tekst("@Napomena", 1000, t.Napomena),
                Tekst("@InternaOznaka", 50, t.InternaOznaka), Tekst("@Smer", 10, t.Smer)
            };
            return Upisi(con, tx, "ZelTrain", t.Id, p);
        }

        // Pravac: nov (INSERT) ili postojeći (UPDATE); vraća ID
        public static int UpisiPravac(SqlConnection con, SqlTransaction tx, ZelTrainPravac x)
        {
            var p = new List<SqlParameter>
            {
                Int("@TrainID", x.TrainID), ZelDb.Param("@Pravac", SqlDbType.TinyInt, x.Pravac), Int("@OdStaniceID", x.OdStaniceID), Int("@DoStaniceID", x.DoStaniceID),
                Int("@NHMID", x.NHMID), Dec("@BrutoT", x.BrutoT, 3), Dec("@NetoT", x.NetoT, 3), Dec("@TaraT", x.TaraT, 3), Int("@BrojKola", x.BrojKola), Dec("@DuzinaM", x.DuzinaM, 2),
                Int("@SerijaVagonaID", x.SerijaVagonaID), Tekst("@RIDBroj", 50, x.RIDBroj), Tekst("@OMBroj", 50, x.OMBroj), Tekst("@IzvorZbirova", 10, x.IzvorZbirova),
                Int("@TrainListID", x.TrainListID)
            };
            x.Id = Upisi(con, tx, "ZelTrainPravci", x.Id, p);
            return x.Id;
        }

        static int Upisi(SqlConnection con, SqlTransaction tx, string tabela, int id, List<SqlParameter> p)
        {
            var kolone = p.Select(x => x.ParameterName.Substring(1)).ToList();
            p.Add(Tekst("@Korisnik", 50, ZelDb.Korisnik));
            if (id == 0)
            {
                using (var cmd = Komanda(con, tx, "INSERT dbo." + tabela + "(" + string.Join(",", kolone) + ",CreatedBy) VALUES(" + string.Join(",", kolone.Select(k => "@" + k))
                    + ",@Korisnik); SELECT CAST(SCOPE_IDENTITY() AS int);", p.ToArray()))
                    return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
            p.Add(Int("@ID", id));
            using (var cmd = Komanda(con, tx, "UPDATE dbo." + tabela + " SET " + string.Join(",", kolone.Select(k => k + "=@" + k)) + ",ModifiedBy=@Korisnik,ModifiedAt=SYSDATETIME() WHERE ID=@ID", p.ToArray()))
                if (cmd.ExecuteNonQuery() == 0) throw Nestao();
            return id;
        }

        static void ObrisiPravac(SqlConnection con, SqlTransaction tx, ZelTrainPravac p)
        {
            using (var cmd = Komanda(con, tx, "DELETE dbo.ZelTrainPravci WHERE ID=@id AND RowVersion=@v", Int("@id", p.Id), new SqlParameter("@v", SqlDbType.Binary, 8) { Value = p.RowVersion }))
                if (cmd.ExecuteNonQuery() != 1) throw Izmenjen();
        }

        // Naziv za istoriju (ili ID kad zapisa više nema)
        internal static string Naziv(SqlConnection con, SqlTransaction tx, string upit, int? id)
        {
            if (!id.HasValue) return null;
            using (var cmd = Komanda(con, tx, upit, Int("@id", id)))
            {
                object o = cmd.ExecuteScalar();
                return o == null || o == DBNull.Value ? id.Value.ToString(CultureInfo.InvariantCulture) : Convert.ToString(o).Trim();
            }
        }

        // Snimak Train-a za istoriju: naziv polja -> vrednost za prikaz (nazivi partnera, stanica, statusa, NHM, serije; ne ID-jevi)
        static List<KeyValuePair<string, string>> Snimak(SqlConnection con, SqlTransaction tx, ZelTrain t)
        {
            const string stanica = "SELECT Naziv FROM dbo.ZelStanice WHERE ID=@id", partner = "SELECT PaNaziv FROM dbo.Partnerji WHERE PaSifra=@id";
            var m = new List<KeyValuePair<string, string>>();
            Action<string, string> dodaj = (k, v) => m.Add(new KeyValuePair<string, string>(k, v));
            dodaj(ZelTrainPravila.Platilac, Naziv(con, tx, partner, t.PlatilacID));
            dodaj(ZelTrainPravila.Organizator, Naziv(con, tx, partner, t.OrganizatorID));
            dodaj(ZelTrainPravila.PreuzimaOd, Naziv(con, tx, partner, t.PreuzimaOdID));
            dodaj(ZelTrainPravila.PredajeOperateru, Naziv(con, tx, partner, t.PredajeOperateruID));
            dodaj(ZelTrainPravila.TipPrevoza, Naziv(con, tx, "SELECT Naziv FROM dbo.ZelTipoviPrevoza WHERE ID=@id", t.TipPrevozaID));
            dodaj(ZelTrainPravila.Status, Naziv(con, tx, "SELECT Naziv FROM dbo.ZelStatusiVozova WHERE ID=@id", t.StatusID));
            dodaj(ZelTrainPravila.Otpravna, Naziv(con, tx, stanica, t.OtpravnaID));
            dodaj(ZelTrainPravila.Uputna, Naziv(con, tx, stanica, t.UputnaID));
            dodaj(ZelTrainPravila.Stanica1, Naziv(con, tx, stanica, t.Stanica1ID));
            dodaj(ZelTrainPravila.Stanica2, Naziv(con, tx, stanica, t.Stanica2ID));
            dodaj(ZelTrainPravila.Stanica3, Naziv(con, tx, stanica, t.Stanica3ID));
            dodaj(ZelTrainPravila.Etd, t.ETD.HasValue ? t.ETD.Value.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) : null);
            dodaj(ZelTrainPravila.InternaOznaka, t.InternaOznaka);
            dodaj(ZelTrainPravila.Smer, t.SmerText);
            dodaj(ZelTrainPravila.Napomena, t.Napomena);
            foreach (var p in t.Pravci) m.AddRange(SnimakRobe(con, tx, p, false));
            return m;
        }

        // Snimak robe pravca (Train: i RID broj; prenos iz TrainList-a: i izvor zbirova)
        internal static List<KeyValuePair<string, string>> SnimakRobe(SqlConnection con, SqlTransaction tx, ZelTrainPravac p, bool zaPrenos)
        {
            var m = new List<KeyValuePair<string, string>>();
            Action<string, string> dodaj = (k, v) => m.Add(new KeyValuePair<string, string>(ZelTrainPravila.PoljePravca(p.Pravac, k), v));
            dodaj(ZelTrainPravila.Nhm, Naziv(con, tx, "SELECT Broj FROM dbo.NHM WHERE ID=@id", p.NHMID));
            dodaj(ZelTrainPravila.BrutoT, ZelTrainPravila.Broj(p.BrutoT));
            dodaj(ZelTrainPravila.NetoT, ZelTrainPravila.Broj(p.NetoT));
            dodaj(ZelTrainPravila.TaraT, ZelTrainPravila.Broj(p.TaraT));
            dodaj(ZelTrainPravila.BrojKola, p.BrojKola.HasValue ? p.BrojKola.Value.ToString(CultureInfo.InvariantCulture) : null);
            dodaj(ZelTrainPravila.DuzinaM, ZelTrainPravila.Broj(p.DuzinaM));
            dodaj(ZelTrainPravila.SerijaKola, Naziv(con, tx, "SELECT Serija FROM dbo.ZelSerijeVagona WHERE ID=@id", p.SerijaVagonaID));
            if (!zaPrenos) dodaj(ZelTrainPravila.RidBroj, p.RIDBroj);
            dodaj(ZelTrainPravila.OmBroj, p.OMBroj);
            if (zaPrenos) dodaj(ZelTrainPravila.IzvorZbirova, ZelTrainPravila.NazivIzvora(p.IzvorZbirova));
            return m;
        }

        #endregion
    }
}
