using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

namespace Saobracaj.Zeleznicki.Podaci
{
    // Trase (red vožnje), prenos Amtegra SqlZelTraseService (099). Proba i potvrda uvoza idu istim putem u jednoj transakciji:
    // čitanje .xlsx, stanice po nazivu, poređenje sa važećom verzijom godine, nova verzija (stara ARHIVA) i trase. Proba se poništava.
    // Ispravka, ad hoc i ruta trase proveravaju RowVersion. Korisnik u CreatedBy/ModifiedBy je korisnik prijavljen u program.
    public static class ZelTraseServis
    {
        const string List = "Sheet1";

        static DBConcurrencyException Nestao() { return new DBConcurrencyException("Zapis više ne postoji. Osvežite spisak."); }
        static DBConcurrencyException Izmenjen() { return new DBConcurrencyException("Zapis je u međuvremenu izmenjen. Ponovo ga učitajte."); }

        // Poruke za ograničenja tabela trasa (Amtegra Constraint.*); prvo podudaranje važi
        static readonly string[][] PorukeOgranicenja =
        {
            new[] { "CK_ZelTraseVerzije_Naziv", "Naziv verzije reda vožnje je obavezan." },
            new[] { "CK_ZelTraseVerzije_Godina", "Godina reda vožnje mora biti između 2000 i 2100." },
            new[] { "CK_ZelTraseVerzije_Period", "Kraj važenja mora biti posle početka (godina 2000–2100)." },
            new[] { "CK_ZelTraseVerzije_Status", "Status verzije mora biti važeća ili arhiva." },
            new[] { "CK_ZelTraseVerzije_Izvor", "Nepoznat izvor verzije reda vožnje." },
            new[] { "CK_ZelTraseVerzije_Brojevi", "Broj trasa ne može biti negativan." },
            new[] { "UX_ZelTraseVerzije_Vazeca", "Za tu godinu već postoji važeća verzija reda vožnje." },
            new[] { "CK_ZelTrase_BrojVoza", "Broj voza je obavezan." },
            new[] { "CK_ZelTrase_Verzija", "Trasa reda vožnje mora pripadati verziji." },
            new[] { "CK_ZelTrase_DanPlus", "Dolazak može biti najviše 7 dana posle polaska." },
            new[] { "CK_ZelTrase_AdHocStatus", "Status ad hoc trase mora biti zahtev, odobrena ili odbijena." },
            new[] { "CK_ZelTrase_AdHocPeriod", "Kraj važenja ad hoc trase mora biti posle početka." },
            new[] { "CK_ZelTrase_Stanje", "Nepoznato stanje trase." },
            new[] { "CK_ZelTrase_Vrednosti", "Masa, dužina, kočenje, cena i trajanje ne mogu biti negativni." }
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

        static SqlParameter Int(string ime, int? v) { return ZelDb.Param(ime, SqlDbType.Int, v.HasValue ? (object)v.Value : null); }
        static SqlParameter Tekst(string ime, int duzina, string v) { return new SqlParameter(ime, SqlDbType.NVarChar, duzina) { Value = (object)v ?? DBNull.Value }; }
        static SqlParameter Dec(string ime, decimal? v) { return ZelDb.Param(ime, SqlDbType.Decimal, v.HasValue ? (object)v.Value : null); }
        static SqlParameter Vreme(string ime, TimeSpan? v) { return ZelDb.Param(ime, SqlDbType.Time, v.HasValue ? (object)v.Value : null); }
        static SqlParameter Dan(string ime, DateTime? v) { return ZelDb.Param(ime, SqlDbType.Date, v.HasValue ? (object)v.Value.Date : null); }

        static SqlCommand Komanda(SqlConnection con, SqlTransaction tx, string upit, params SqlParameter[] p)
        {
            var cmd = new SqlCommand(upit, con, tx) { CommandTimeout = 120 };
            cmd.Parameters.AddRange(p);
            return cmd;
        }

        static T Upis<T>(Func<SqlConnection, SqlTransaction, T> posao)
        {
            using (var con = ZelDb.Otvori())
            using (var tx = con.BeginTransaction(IsolationLevel.Serializable))
            {
                T r = posao(con, tx);
                tx.Commit();
                return r;
            }
        }

        #region Uvoz

        // Proba: čitanje, stanice, poređenje i upis u transakciji koja se poništava
        public static ZelTrasePregled Proba(ZelTraseUvoz uvoz)
        {
            if (uvoz == null) throw new ArgumentNullException("uvoz");
            var procitano = Procitaj(uvoz);
            using (var con = ZelDb.Otvori())
            using (var tx = con.BeginTransaction(IsolationLevel.Serializable))
            {
                var pregled = Primeni(con, tx, uvoz, procitano);
                tx.Rollback();
                pregled.VerzijaID = null;
                return pregled;
            }
        }

        // Potvrda: nova važeća verzija godine (prethodna ARHIVA); upisuju se sve trase osim ukinutih, i one sa greškom
        public static ZelTrasePregled Potvrdi(ZelTraseUvoz uvoz)
        {
            if (uvoz == null) throw new ArgumentNullException("uvoz");
            var procitano = Procitaj(uvoz);
            return Upis((con, tx) => Primeni(con, tx, uvoz, procitano));
        }

        class Procitano { public List<ZelTrasaUvezena> Redovi; public int Godina; public DateTime VaziOd, VaziDo; }

        static Procitano Procitaj(ZelTraseUvoz uvoz)
        {
            if (uvoz.Sadrzaj == null || uvoz.Sadrzaj.Length == 0) throw new ArgumentException("Izaberite datoteku reda vožnje.");
            if (!string.Equals(Path.GetExtension(uvoz.NazivFajla ?? ""), ".xlsx", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Red vožnje se uvozi samo iz .xlsx datoteke.");
            var list = ZelXlsx.ProcitajList(uvoz.Sadrzaj, List);
            var redovi = ZelTrasePravila.Procitaj(list);
            if (redovi.Count == 0) throw new ArgumentException("U datoteci nije pronađena nijedna trasa (list Sheet1, od 7. reda, kolone C, D i E).");
            int pGodina; DateTime pOd, pDo;
            bool predlog = ZelTrasePravila.PredlogPerioda(list, out pGodina, out pOd, out pDo);
            DateTime? od = uvoz.VaziOd ?? (predlog ? pOd : (DateTime?)null);
            if (!od.HasValue) throw new ArgumentException("Unesite period važenja (naslov fajla ga ne sadrži).");
            var p = new Procitano { Redovi = redovi, VaziOd = od.Value.Date };
            p.VaziDo = (uvoz.VaziDo ?? (predlog ? pDo : p.VaziOd.AddYears(1).AddDays(-1))).Date;
            p.Godina = uvoz.Godina ?? (predlog ? pGodina : p.VaziOd.Year);
            if (p.VaziDo < p.VaziOd || p.Godina < 2000 || p.Godina > 2100) throw new ArgumentException("Kraj važenja mora biti posle početka (godina 2000–2100).");
            return p;
        }

        static ZelTrasePregled Primeni(SqlConnection con, SqlTransaction tx, ZelTraseUvoz uvoz, Procitano p)
        {
            var redovi = p.Redovi;
            string korisnik = ZelDb.Korisnik;
            // Jedan uvoz u isto vreme (i proba čeka potvrdu druge sesije).
            using (var cmd = Komanda(con, tx, "EXEC sp_getapplock @Resource=N'ZelTrase',@LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=30000"))
                cmd.ExecuteNonQuery();
            string sha;
            using (var h = SHA256.Create())
                sha = string.Concat(h.ComputeHash(uvoz.Sadrzaj).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
            bool istiFajl;
            using (var cmd = Komanda(con, tx, "SELECT COUNT(*) FROM dbo.ZelTraseVerzije WHERE Sha256=@s", new SqlParameter("@s", SqlDbType.Char, 64) { Value = sha }))
                istiFajl = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;

            var stanice = new List<ZelStanicaZaTrasu>();
            using (var cmd = Komanda(con, tx, @"SELECT s.ID,s.Naziv,s.AltNazivi,s.NazivRegistar,s.GlavnaStanicaID,s.isActive,
CASE WHEN EXISTS(SELECT 1 FROM dbo.ZelMrezaVeze v WHERE v.isActive=1 AND (v.StanicaAID=s.ID OR v.StanicaBID=s.ID)) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END
FROM dbo.ZelStanice s ORDER BY s.ID"))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    stanice.Add(new ZelStanicaZaTrasu(r.GetInt32(0), r.GetString(1).Trim(), r.IsDBNull(2) ? null : r.GetString(2), r.IsDBNull(3) ? null : r.GetString(3),
                        r.IsDBNull(4) ? (int?)null : r.GetInt32(4), r.GetBoolean(5), r.GetBoolean(6)));

            int? prethodna = null; string prethodniNaziv = null;
            using (var cmd = Komanda(con, tx, "SELECT TOP 1 ID,Naziv FROM dbo.ZelTraseVerzije WITH(UPDLOCK,HOLDLOCK) WHERE Status=N'VAZECA' AND Godina=@g ORDER BY ID DESC", Int("@g", p.Godina)))
            using (var r = cmd.ExecuteReader())
                if (r.Read()) { prethodna = r.GetInt32(0); prethodniNaziv = r.GetString(1); }

            var vazeca = new List<ZelTrasaZaPoredjenje>();
            if (prethodna.HasValue)
                using (var cmd = Komanda(con, tx, "SELECT BrojVoza,PocetnaNaziv,KrajnjaNaziv,VremePolaska,VremeDolaska,MaxMasaT,MaxDuzinaM,Rang,DaniSaobracaja,PocetnaStanicaID,KrajnjaStanicaID "
                    + "FROM dbo.ZelTrase WHERE VerzijaID=@v AND isActive=1 ORDER BY ID", Int("@v", prethodna)))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        vazeca.Add(new ZelTrasaZaPoredjenje
                        {
                            BrojVoza = r.GetString(0), PocetnaNaziv = r.GetString(1), KrajnjaNaziv = r.GetString(2),
                            VremePolaska = r.IsDBNull(3) ? (TimeSpan?)null : r.GetTimeSpan(3), VremeDolaska = r.IsDBNull(4) ? (TimeSpan?)null : r.GetTimeSpan(4),
                            MaxMasaT = r.IsDBNull(5) ? (decimal?)null : r.GetDecimal(5), MaxDuzinaM = r.IsDBNull(6) ? (decimal?)null : r.GetDecimal(6),
                            Rang = r.IsDBNull(7) ? null : r.GetString(7), DaniSaobracaja = r.IsDBNull(8) ? null : r.GetString(8),
                            PocetnaStanicaID = r.IsDBNull(9) ? (int?)null : r.GetInt32(9), KrajnjaStanicaID = r.IsDBNull(10) ? (int?)null : r.GetInt32(10)
                        });
            var ukinute = ZelTrasePravila.Uporedi(redovi, stanice, vazeca);

            if (prethodna.HasValue)
                using (var cmd = Komanda(con, tx, "UPDATE dbo.ZelTraseVerzije SET Status=N'ARHIVA',ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE ID=@id",
                    Tekst("@a", 50, korisnik), Int("@id", prethodna)))
                    cmd.ExecuteNonQuery();

            string naziv = ZelNazivi.Skrati(Path.GetFileNameWithoutExtension(uvoz.NazivFajla ?? "").Trim(), 200);
            if (string.IsNullOrEmpty(naziv)) naziv = "Red vožnje";
            string napomena = string.IsNullOrWhiteSpace(uvoz.Napomena) ? null : ZelNazivi.Skrati(uvoz.Napomena.Trim(), 500);
            int verzija;
            using (var cmd = Komanda(con, tx, @"INSERT dbo.ZelTraseVerzije(Naziv,OriginalniNaziv,Sha256,Sadrzaj,Godina,VaziOd,VaziDo,Status,Izvor,PrethodnaVerzijaID,BrojTrasa,Napomena,PotvrdioID,Potvrdjeno,CreatedBy)
VALUES(@n,@o,@s,@c,@g,@od,@do,N'VAZECA',N'EXCEL',@p,@b,@nap,@a,SYSDATETIME(),@a); SELECT CAST(SCOPE_IDENTITY() AS int);",
                Tekst("@n", 200, naziv), Tekst("@o", 260, ZelNazivi.Skrati(Path.GetFileName(uvoz.NazivFajla ?? ""), 260)),
                new SqlParameter("@s", SqlDbType.Char, 64) { Value = sha }, new SqlParameter("@c", SqlDbType.VarBinary, -1) { Value = uvoz.Sadrzaj },
                Int("@g", p.Godina), Dan("@od", p.VaziOd), Dan("@do", p.VaziDo), Int("@p", prethodna), Int("@b", redovi.Count), Tekst("@nap", 500, napomena), Tekst("@a", 50, korisnik)))
                verzija = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);

            foreach (var t in redovi)
                using (var cmd = Komanda(con, tx, @"INSERT dbo.ZelTrase(VerzijaID,BrojVoza,PocetnaStanicaID,KrajnjaStanicaID,PocetnaNaziv,KrajnjaNaziv,Relacija,VremePolaska,VremeDolaska,DanPlus,TrajanjeMin,
DaniSaobracaja,MaxMasaT,MaxDuzinaM,ProcenatKocenja,Cena,Lokomotive,Napomena,Stanje,OpisPromene,Greska,CreatedBy)
VALUES(@v,@b,@po,@kr,@pn,@kn,@rel,@vp,@vd,@dp,@tr,@dani,@m,@l,@k,@c,@lok,@nap,@st,@op,@gr,@a)",
                    Int("@v", verzija), Tekst("@b", 20, t.BrojVoza), Int("@po", t.PocetnaStanicaID), Int("@kr", t.KrajnjaStanicaID),
                    Tekst("@pn", 100, t.PocetnaNaziv), Tekst("@kn", 100, t.KrajnjaNaziv), Tekst("@rel", 300, t.Relacija),
                    Vreme("@vp", t.VremePolaska), Vreme("@vd", t.VremeDolaska), ZelDb.Param("@dp", SqlDbType.TinyInt, t.DanPlus), Int("@tr", t.TrajanjeMin),
                    Tekst("@dani", 50, t.DaniSaobracaja), Dec("@m", t.MaxMasaT), Dec("@l", t.MaxDuzinaM), Dec("@k", t.ProcenatKocenja), Dec("@c", t.Cena),
                    Tekst("@lok", 50, t.Lokomotive), Tekst("@nap", 1000, t.Napomena), Tekst("@st", 12, t.Stanje), Tekst("@op", 400, t.OpisPromene),
                    Tekst("@gr", 400, t.Greska), Tekst("@a", 50, korisnik)))
                    cmd.ExecuteNonQuery();

            Func<string, int> broj = s => redovi.Count(x => x.Stanje == s);
            return new ZelTrasePregled
            {
                Godina = p.Godina, VaziOd = p.VaziOd, VaziDo = p.VaziDo, PrethodnaVerzija = prethodniNaziv,
                Nove = broj(ZelTrasePravila.Nova), Izmenjene = broj(ZelTrasePravila.Izmenjena), Iste = broj(ZelTrasePravila.Ista), Greske = broj(ZelTrasePravila.Greska),
                Redovi = redovi, Ukinute = ukinute, IstiFajl = istiFajl, VerzijaID = verzija
            };
        }

        #endregion

        #region Pregled

        public static List<ZelTraseVerzija> Verzije()
        {
            var lista = new List<ZelTraseVerzija>();
            foreach (DataRow r in ZelDb.Tabela("SELECT ID,Naziv,OriginalniNaziv,Godina,VaziOd,VaziDo,Status,BrojTrasa,Napomena,PotvrdioID,Potvrdjeno FROM dbo.ZelTraseVerzije ORDER BY ID DESC").Rows)
                lista.Add(new ZelTraseVerzija
                {
                    Id = (int)r["ID"], Naziv = (string)r["Naziv"], OriginalniNaziv = r["OriginalniNaziv"] as string, Godina = (int)r["Godina"],
                    VaziOd = (DateTime)r["VaziOd"], VaziDo = (DateTime)r["VaziDo"], Status = (string)r["Status"], BrojTrasa = (int)r["BrojTrasa"],
                    Napomena = r["Napomena"] as string, Potvrdio = r["PotvrdioID"] as string,
                    Potvrdjeno = r["Potvrdjeno"] == DBNull.Value ? (DateTime?)null : (DateTime)r["Potvrdjeno"]
                });
            return lista;
        }

        // Trase verzije ili, bez verzije, ad hoc trase
        public static List<ZelTrasa> Trase(int? verzijaId)
        {
            using (var con = ZelDb.Otvori())
                return Citaj(con, null, verzijaId, null, false);
        }

        public static ZelTrasa Trasa(int id)
        {
            using (var con = ZelDb.Otvori())
                return Citaj(con, null, null, id, false).SingleOrDefault();
        }

        public static List<ZelTrasaStanicaRed> StaniceTrase(int trasaId)
        {
            var lista = new List<ZelTrasaStanicaRed>();
            foreach (DataRow r in ZelDb.Tabela(@"SELECT t.RB,t.StanicaID,s.Naziv,p.Oznaka,t.Km FROM dbo.ZelTrasaStanice t JOIN dbo.ZelStanice s ON s.ID=t.StanicaID
LEFT JOIN dbo.ZelPruge p ON p.ID=t.PrugaID WHERE t.TrasaID=@t ORDER BY t.RB", Int("@t", trasaId)).Rows)
                lista.Add(new ZelTrasaStanicaRed
                {
                    RB = (int)r["RB"], StanicaID = (int)r["StanicaID"], Stanica = Convert.ToString(r["Naziv"]).Trim(),
                    Pruga = r["Oznaka"] == DBNull.Value ? null : Convert.ToString(r["Oznaka"]).Trim(), Km = (decimal)r["Km"]
                });
            return lista;
        }

        // Stanice za izbor u formi: ID, naziv, aktivna
        public static DataTable Stanice()
        {
            return ZelDb.Tabela("SELECT ID, LTRIM(RTRIM(Naziv)) AS Naziv, isActive FROM dbo.ZelStanice ORDER BY Naziv");
        }

        const string Kolone = "t.ID,t.VerzijaID,t.BrojVoza,t.PocetnaStanicaID,t.KrajnjaStanicaID,t.PocetnaNaziv,t.KrajnjaNaziv,t.Relacija,t.Rang,t.VremePolaska,t.VremeDolaska,"
            + "t.DanPlus,t.TrajanjeMin,t.DaniSaobracaja,t.MaxMasaT,t.MaxDuzinaM,t.ProcenatKocenja,t.Cena,t.Lokomotive,t.Napomena,t.AdHoc,t.AdHocVaziOd,t.AdHocVaziDo,t.AdHocStatus,"
            + "t.Stanje,t.OpisPromene,t.Greska,t.RastojanjeKm,t.KmMagistralno,t.KmRegionalno,t.KmLokalno,t.KmManipulativno,t.KmDizel,t.KmElektro,t.NajmanjiVmax,t.NajveciUspon,"
            + "t.RutaIzracunata,t.isActive,t.CreatedBy,t.CreatedAt,t.ModifiedBy,t.ModifiedAt,t.RowVersion,sp.Naziv AS PocetnaStanica,sk.Naziv AS KrajnjaStanica";

        static List<ZelTrasa> Citaj(SqlConnection con, SqlTransaction tx, int? verzijaId, int? samo, bool zakljucaj)
        {
            string uslov = samo.HasValue ? " WHERE t.ID=@samo" : verzijaId.HasValue ? " WHERE t.VerzijaID=@v" : " WHERE t.AdHoc=1";
            var lista = new List<ZelTrasa>();
            using (var cmd = Komanda(con, tx, "SELECT " + Kolone + " FROM dbo.ZelTrase t" + (zakljucaj ? " WITH(UPDLOCK,HOLDLOCK)" : "")
                + " LEFT JOIN dbo.ZelStanice sp ON sp.ID=t.PocetnaStanicaID LEFT JOIN dbo.ZelStanice sk ON sk.ID=t.KrajnjaStanicaID" + uslov + " ORDER BY t.ID DESC",
                Int("@samo", samo), Int("@v", verzijaId)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    Func<string, object> v = k => r[k] == DBNull.Value ? null : r[k];
                    lista.Add(new ZelTrasa
                    {
                        Id = (int)r["ID"], VerzijaID = (int?)v("VerzijaID"), BrojVoza = (string)r["BrojVoza"],
                        PocetnaStanicaID = (int?)v("PocetnaStanicaID"), KrajnjaStanicaID = (int?)v("KrajnjaStanicaID"),
                        PocetnaNaziv = (string)r["PocetnaNaziv"], KrajnjaNaziv = (string)r["KrajnjaNaziv"], Relacija = (string)v("Relacija"), Rang = (string)v("Rang"),
                        VremePolaska = (TimeSpan?)v("VremePolaska"), VremeDolaska = (TimeSpan?)v("VremeDolaska"), DanPlus = (byte)r["DanPlus"], TrajanjeMin = (int?)v("TrajanjeMin"),
                        DaniSaobracaja = (string)v("DaniSaobracaja"), MaxMasaT = (decimal?)v("MaxMasaT"), MaxDuzinaM = (decimal?)v("MaxDuzinaM"),
                        ProcenatKocenja = (decimal?)v("ProcenatKocenja"), Cena = (decimal?)v("Cena"), Lokomotive = (string)v("Lokomotive"), Napomena = (string)v("Napomena"),
                        AdHoc = (bool)r["AdHoc"], AdHocVaziOd = (DateTime?)v("AdHocVaziOd"), AdHocVaziDo = (DateTime?)v("AdHocVaziDo"), AdHocStatus = (string)v("AdHocStatus"),
                        Stanje = (string)v("Stanje"), OpisPromene = (string)v("OpisPromene"), Greska = (string)v("Greska"),
                        RastojanjeKm = (decimal?)v("RastojanjeKm"), KmMagistralno = (decimal?)v("KmMagistralno"), KmRegionalno = (decimal?)v("KmRegionalno"),
                        KmLokalno = (decimal?)v("KmLokalno"), KmManipulativno = (decimal?)v("KmManipulativno"), KmDizel = (decimal?)v("KmDizel"), KmElektro = (decimal?)v("KmElektro"),
                        NajmanjiVmax = (int?)v("NajmanjiVmax"), NajveciUspon = (decimal?)v("NajveciUspon"), RutaIzracunata = (DateTime?)v("RutaIzracunata"),
                        isActive = (bool)r["isActive"], CreatedBy = (string)r["CreatedBy"], CreatedAt = (DateTime)r["CreatedAt"],
                        ModifiedBy = (string)v("ModifiedBy"), ModifiedAt = (DateTime?)v("ModifiedAt"), RowVersion = (byte[])r["RowVersion"],
                        PocetnaStanica = v("PocetnaStanica") == null ? null : ((string)r["PocetnaStanica"]).Trim(),
                        KrajnjaStanica = v("KrajnjaStanica") == null ? null : ((string)r["KrajnjaStanica"]).Trim()
                    });
                }
            return lista;
        }

        #endregion

        #region Ispravka, ad hoc, ruta

        // Ispravka trase (stanice, vremena, masa, dužina, napomena) ili nova ad hoc trasa (status ZAHTEV); greška se briše kad je trasa ispravna
        public static ZelTrasa Sacuvaj(ZelTrasa model)
        {
            if (model == null) throw new ArgumentNullException("model");
            var kopija = model.Kopija();
            return Upis((con, tx) =>
            {
                ZelTrasa red;
                if (kopija.Id == 0)
                {
                    // Nova trasa iz forme je uvek ad hoc zahtev (trase reda vožnje nastaju samo uvozom).
                    if (kopija.PocetnaStanicaID == null || kopija.KrajnjaStanicaID == null) throw new ArgumentException("Izaberite početnu i krajnju stanicu.");
                    red = new ZelTrasa
                    {
                        AdHoc = true, AdHocStatus = ZelTrasePravila.Zahtev, VerzijaID = null,
                        BrojVoza = string.IsNullOrWhiteSpace(kopija.BrojVoza) ? ZelTrasePravila.AdHocBroj : kopija.BrojVoza.Trim()
                    };
                }
                else
                {
                    red = Citaj(con, tx, null, kopija.Id, true).SingleOrDefault();
                    if (red == null) throw Nestao();
                    if (!Isti(red.RowVersion, kopija.RowVersion)) throw Izmenjen();
                    if (red.AdHoc && red.AdHocStatus == ZelTrasePravila.Zahtev && !string.IsNullOrWhiteSpace(kopija.BrojVoza)) red.BrojVoza = kopija.BrojVoza.Trim();
                }
                ProveriStanicu(con, tx, kopija.PocetnaStanicaID, red.Id == 0 ? null : red.PocetnaStanicaID);
                ProveriStanicu(con, tx, kopija.KrajnjaStanicaID, red.Id == 0 ? null : red.KrajnjaStanicaID);
                bool staniceIzmenjene = red.PocetnaStanicaID != kopija.PocetnaStanicaID || red.KrajnjaStanicaID != kopija.KrajnjaStanicaID;
                red.PocetnaStanicaID = kopija.PocetnaStanicaID; red.KrajnjaStanicaID = kopija.KrajnjaStanicaID;
                red.VremePolaska = kopija.VremePolaska; red.VremeDolaska = kopija.VremeDolaska; red.DaniSaobracaja = Trim(kopija.DaniSaobracaja);
                red.MaxMasaT = kopija.MaxMasaT; red.MaxDuzinaM = kopija.MaxDuzinaM; red.Napomena = Trim(kopija.Napomena);
                if (red.AdHoc)
                {
                    red.AdHocVaziOd = kopija.AdHocVaziOd.HasValue ? kopija.AdHocVaziOd.Value.Date : (DateTime?)null;
                    red.AdHocVaziDo = kopija.AdHocVaziDo.HasValue ? kopija.AdHocVaziDo.Value.Date : (DateTime?)null;
                }
                PostaviTrajanje(red);
                // Nazivi iz fajla ostaju (ključ trase za sledeći uvoz); popunjavaju se samo za novu ad hoc trasu.
                if (red.Id == 0)
                {
                    red.PocetnaNaziv = NazivStanice(con, tx, red.PocetnaStanicaID, red.PocetnaNaziv);
                    red.KrajnjaNaziv = NazivStanice(con, tx, red.KrajnjaStanicaID, red.KrajnjaNaziv);
                    red.Relacija = ZelNazivi.Skrati(red.PocetnaNaziv + " - " + red.KrajnjaNaziv, 300);
                }
                if (red.Stanje == ZelTrasePravila.Greska && ZelTrasePravila.Ispravna(red)) { red.Stanje = ZelTrasePravila.Ispravljena; red.Greska = null; }
                // Promena stanica poništava izračunatu rutu (stanice trase se računaju ponovo).
                if (staniceIzmenjene && red.Id > 0)
                {
                    ObrisiRutu(red);
                    ObrisiStanice(con, tx, red.Id);
                }
                Proveri(red);
                int id = Upisi(con, tx, red);
                return Citaj(con, tx, null, id, false).Single();
            });
        }

        // Odobrenje (pravi broj voza, oba vremena, važenje) ili odbijanje (napomena) ad hoc trase
        public static ZelTrasa PostaviAdHocStatus(ZelTrasa model, string status)
        {
            if (model == null) throw new ArgumentNullException("model");
            var kopija = model.Kopija();
            return Upis((con, tx) =>
            {
                var red = Citaj(con, tx, null, kopija.Id, true).SingleOrDefault();
                if (red == null) throw Nestao();
                if (!Isti(red.RowVersion, kopija.RowVersion)) throw Izmenjen();
                if (!red.AdHoc || red.AdHocStatus != ZelTrasePravila.Zahtev) throw new InvalidOperationException("Odobriti ili odbiti se može samo ad hoc trasa u statusu zahtev.");
                if (status == ZelTrasePravila.Odobrena)
                {
                    string broj = (kopija.BrojVoza ?? "").Trim();
                    if (broj.Length == 0 || string.Equals(broj, ZelTrasePravila.AdHocBroj, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Za odobrenje unesite pravi broj voza (ne ADHOC).");
                    if (kopija.VremePolaska == null || kopija.VremeDolaska == null) throw new ArgumentException("Za odobrenje unesite vreme polaska i dolaska.");
                    if (kopija.AdHocVaziOd == null || kopija.AdHocVaziDo == null || kopija.AdHocVaziDo < kopija.AdHocVaziOd) throw new ArgumentException("Za odobrenje unesite period važenja (od–do).");
                    red.BrojVoza = broj; red.VremePolaska = kopija.VremePolaska; red.VremeDolaska = kopija.VremeDolaska;
                    red.AdHocVaziOd = kopija.AdHocVaziOd.Value.Date; red.AdHocVaziDo = kopija.AdHocVaziDo.Value.Date;
                    PostaviTrajanje(red);
                }
                else if (status == ZelTrasePravila.Odbijena)
                {
                    if (string.IsNullOrWhiteSpace(kopija.Napomena)) throw new ArgumentException("Za odbijanje unesite razlog u napomenu.");
                    red.Napomena = kopija.Napomena.Trim();
                }
                else throw new ArgumentException("Status ad hoc trase mora biti zahtev, odobrena ili odbijena.");
                red.AdHocStatus = status;
                Proveri(red);
                Upisi(con, tx, red);
                return Citaj(con, tx, null, red.Id, false).Single();
            });
        }

        // Ruta trase kroz mrežu (km po kategoriji, dizel/elektro, Vmax, uspon) i stanice trase sa prugom
        public static ZelTrasa IzracunajRutu(int trasaId)
        {
            var mreza = ZelMrezaPodaci.Ucitaj();
            return Upis((con, tx) =>
            {
                var red = Citaj(con, tx, null, trasaId, true).SingleOrDefault();
                if (red == null) throw Nestao();
                if (red.PocetnaStanicaID == null || red.KrajnjaStanicaID == null) throw new ArgumentException("Izaberite početnu i krajnju stanicu.");
                // Podrazumevani uslovi (frmOPTrase): bez obavezne električne vuče; KiM samo ako drugog puta nema (ZelRutiranje).
                var ruta = ZelRutiranje.Izracunaj(mreza, new ZelRutaZahtev { OdID = red.PocetnaStanicaID.Value, DoID = red.KrajnjaStanicaID.Value });
                if (!ruta.Pronadjena) throw new InvalidOperationException("Ruta nije pronađena: " + string.Join("; ", ruta.Upozorenja));
                var pruge = new Dictionary<int, int?>();
                using (var cmd = Komanda(con, tx, "SELECT ID,PrugaID FROM dbo.ZelMrezaVeze"))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) pruge[r.GetInt32(0)] = r.IsDBNull(1) ? (int?)null : r.GetInt32(1);
                Func<char, decimal> km = c => { decimal v; return ruta.KmPoKategoriji != null && ruta.KmPoKategoriji.TryGetValue(c, out v) ? v : 0; };
                red.RastojanjeKm = ruta.UkupnoKm; red.KmMagistralno = km('M'); red.KmRegionalno = km('R'); red.KmLokalno = km('L'); red.KmManipulativno = km('P');
                red.KmDizel = ruta.KmNeelektro; red.KmElektro = ruta.KmElektro; red.NajmanjiVmax = ruta.NajmanjiVmax; red.NajveciUspon = ruta.NajveciUspon;
                red.RutaIzracunata = DateTime.Now;
                ObrisiStanice(con, tx, red.Id);
                var duzine = mreza.Veze.ToDictionary(v => v.Id, v => v.Km);
                decimal ukupno = 0;
                for (int i = 0; i < ruta.Stanice.Count; i++)
                {
                    if (i > 0) ukupno += duzine[ruta.Veze[i - 1]];
                    // Stanica dobija prugu veze kojom voz kreće dalje (poslednja: veze kojom je stigao), kao staro OP_TrasaStanice.
                    int veza = ruta.Veze[Math.Min(i, ruta.Veze.Count - 1)];
                    int? pruga;
                    pruge.TryGetValue(veza, out pruga);
                    using (var cmd = Komanda(con, tx, "INSERT dbo.ZelTrasaStanice(TrasaID,RB,StanicaID,PrugaID,Km,CreatedBy) VALUES(@t,@rb,@s,@p,@km,@a)",
                        Int("@t", red.Id), Int("@rb", i + 1), Int("@s", ruta.Stanice[i]), Int("@p", pruga),
                        new SqlParameter("@km", SqlDbType.Decimal) { Precision = 10, Scale = 3, Value = ukupno }, Tekst("@a", 50, ZelDb.Korisnik)))
                        cmd.ExecuteNonQuery();
                }
                Upisi(con, tx, red);
                return Citaj(con, tx, null, red.Id, false).Single();
            });
        }

        static bool Isti(byte[] a, byte[] b)
        {
            return a != null && b != null && a.SequenceEqual(b);
        }

        static void PostaviTrajanje(ZelTrasa red)
        {
            byte danPlus; int? trajanje;
            ZelTrasePravila.Trajanje(red.VremePolaska, red.VremeDolaska, out danPlus, out trajanje);
            red.DanPlus = danPlus; red.TrajanjeMin = trajanje;
        }

        // Provera dužina i opsega pre upisa (Amtegra: atributi na ZelTrasaRecord)
        static void Proveri(ZelTrasa t)
        {
            if (string.IsNullOrWhiteSpace(t.BrojVoza)) throw new ArgumentException("Broj voza je obavezan.");
            Action<string, string, int> duzina = (v, oznaka, n) => { if (v != null && v.Length > n) throw new ArgumentException(oznaka + ": najviše " + n + " znakova."); };
            duzina(t.BrojVoza, "Broj voza", 20); duzina(t.PocetnaNaziv, "Početna stanica", 100); duzina(t.KrajnjaNaziv, "Krajnja stanica", 100);
            duzina(t.Relacija, "Relacija", 300); duzina(t.Rang, "Rang", 10); duzina(t.DaniSaobracaja, "Saobraća dana", 50);
            duzina(t.Lokomotive, "Lokomotive", 50); duzina(t.Napomena, "Napomena", 1000);
            Action<decimal?, string, decimal> opseg = (v, oznaka, max) => { if (v.HasValue && (v.Value < 0 || v.Value > max)) throw new ArgumentException(oznaka + ": vrednost mora biti između 0 i " + max.ToString("N0", CultureInfo.GetCultureInfo("sr-Latn-RS")) + "."); };
            opseg(t.MaxMasaT, "Najveća masa (t)", 99999999m); opseg(t.MaxDuzinaM, "Najveća dužina (m)", 99999999m);
            opseg(t.ProcenatKocenja, "Procenat kočenja", 9999m); opseg(t.Cena, "Cena", 99999999m);
        }

        // Upis cele trase (nova: INSERT; postojeća: UPDATE zaključanog reda). Vraća ID.
        static int Upisi(SqlConnection con, SqlTransaction tx, ZelTrasa t)
        {
            var p = new List<SqlParameter>
            {
                Int("@VerzijaID", t.VerzijaID), Tekst("@BrojVoza", 20, t.BrojVoza), Int("@PocetnaStanicaID", t.PocetnaStanicaID), Int("@KrajnjaStanicaID", t.KrajnjaStanicaID),
                Tekst("@PocetnaNaziv", 100, t.PocetnaNaziv ?? ""), Tekst("@KrajnjaNaziv", 100, t.KrajnjaNaziv ?? ""), Tekst("@Relacija", 300, t.Relacija), Tekst("@Rang", 10, t.Rang),
                Vreme("@VremePolaska", t.VremePolaska), Vreme("@VremeDolaska", t.VremeDolaska), ZelDb.Param("@DanPlus", SqlDbType.TinyInt, t.DanPlus), Int("@TrajanjeMin", t.TrajanjeMin),
                Tekst("@DaniSaobracaja", 50, t.DaniSaobracaja), Dec("@MaxMasaT", t.MaxMasaT), Dec("@MaxDuzinaM", t.MaxDuzinaM), Dec("@ProcenatKocenja", t.ProcenatKocenja),
                Dec("@Cena", t.Cena), Tekst("@Lokomotive", 50, t.Lokomotive), Tekst("@Napomena", 1000, t.Napomena), ZelDb.Param("@AdHoc", SqlDbType.Bit, t.AdHoc),
                Dan("@AdHocVaziOd", t.AdHocVaziOd), Dan("@AdHocVaziDo", t.AdHocVaziDo), Tekst("@AdHocStatus", 10, t.AdHocStatus), Tekst("@Stanje", 12, t.Stanje),
                Tekst("@OpisPromene", 400, t.OpisPromene), Tekst("@Greska", 400, t.Greska), Dec("@RastojanjeKm", t.RastojanjeKm), Dec("@KmMagistralno", t.KmMagistralno),
                Dec("@KmRegionalno", t.KmRegionalno), Dec("@KmLokalno", t.KmLokalno), Dec("@KmManipulativno", t.KmManipulativno), Dec("@KmDizel", t.KmDizel),
                Dec("@KmElektro", t.KmElektro), Int("@NajmanjiVmax", t.NajmanjiVmax), Dec("@NajveciUspon", t.NajveciUspon),
                ZelDb.Param("@RutaIzracunata", SqlDbType.DateTime2, t.RutaIzracunata.HasValue ? (object)t.RutaIzracunata.Value : null),
                ZelDb.Param("@isActive", SqlDbType.Bit, t.isActive), Tekst("@Korisnik", 50, ZelDb.Korisnik)
            };
            var kolone = p.Select(x => x.ParameterName.Substring(1)).Where(k => k != "Korisnik").ToList();
            if (t.Id == 0)
            {
                using (var cmd = Komanda(con, tx, "INSERT dbo.ZelTrase(" + string.Join(",", kolone) + ",CreatedBy) VALUES(" + string.Join(",", kolone.Select(k => "@" + k))
                    + ",@Korisnik); SELECT CAST(SCOPE_IDENTITY() AS int);", p.ToArray()))
                    return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
            p.Add(Int("@ID", t.Id));
            using (var cmd = Komanda(con, tx, "UPDATE dbo.ZelTrase SET " + string.Join(",", kolone.Select(k => k + "=@" + k)) + ",ModifiedBy=@Korisnik,ModifiedAt=SYSDATETIME() WHERE ID=@ID", p.ToArray()))
                if (cmd.ExecuteNonQuery() == 0) throw Nestao();
            return t.Id;
        }

        // Novi izbor stanice mora biti aktivna stanica; postojeći (i neaktivan) ostaje.
        static void ProveriStanicu(SqlConnection con, SqlTransaction tx, int? stanica, int? stara)
        {
            if (!stanica.HasValue || stanica == stara) return;
            using (var cmd = Komanda(con, tx, "SELECT COUNT(*) FROM dbo.ZelStanice WHERE ID=@id AND isActive=1", Int("@id", stanica)))
                if (Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 0) throw new ArgumentException("Izabrana stanica nije aktivna.");
        }

        static string NazivStanice(SqlConnection con, SqlTransaction tx, int? stanica, string tekuci)
        {
            if (!stanica.HasValue) return tekuci;
            using (var cmd = Komanda(con, tx, "SELECT Naziv FROM dbo.ZelStanice WHERE ID=@id", Int("@id", stanica)))
            {
                var naziv = cmd.ExecuteScalar() as string;
                return ZelNazivi.Skrati(naziv != null ? naziv.Trim() : tekuci, 100);
            }
        }

        // Stanice trase su izvedene iz rute i prave se iznova pri svakom izračunu.
        static void ObrisiStanice(SqlConnection con, SqlTransaction tx, int trasa)
        {
            using (var cmd = Komanda(con, tx, "DELETE FROM dbo.ZelTrasaStanice WHERE TrasaID=@t", Int("@t", trasa)))
                cmd.ExecuteNonQuery();
        }

        static void ObrisiRutu(ZelTrasa t)
        {
            t.RastojanjeKm = t.KmMagistralno = t.KmRegionalno = t.KmLokalno = t.KmManipulativno = t.KmDizel = t.KmElektro = t.NajveciUspon = null;
            t.NajmanjiVmax = null; t.RutaIzracunata = null;
        }

        static string Trim(string s) { return string.IsNullOrWhiteSpace(s) ? null : s.Trim(); }

        #endregion
    }
}
