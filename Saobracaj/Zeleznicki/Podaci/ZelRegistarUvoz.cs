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
    // Uvoz Registra pruga (Amtegra SqlZelRegistarService, 085). Proba i potvrda idu istim putem u jednoj transakciji: čitanje .xlsx,
    // povezivanje mesta sa stanicama (Registar -> naziv -> UIC -> ručno), razlike prema važećoj verziji, nova verzija (stara ARHIVA),
    // pruge i mesta, nove stanice, veze mreže iz susednih mesta, prevezivanje starih veza na pruge nove verzije i podaci Registra na stanicama.
    // Proba se poništava; potvrda se poništava i kada postoji kritično odstupanje (veza čija stanica nije na pruzi veze, stari OP_045 2b.2, prag 0).
    // Država verzije i novih stanica je Srbija (Drzave.DrSifra 'SRB'), kao u učitanom Registru; ako je nema, kolona ostaje prazna.
    public static class ZelRegistarUvoz
    {
        const string List = "Sheet1";
        const string SifraSrbije = "SRB";
        const int NajviseNavedenih = 50;
        const int Cekanje = 300;

        // Proba: čita Registar, povezuje mesta i izvršava potvrdu u transakciji koja se poništava.
        public static ZelRegistarPregled Proba(string nazivFajla, byte[] sadrzaj, IDictionary<string, int> rucno)
        {
            var registar = Procitaj(nazivFajla, sadrzaj);
            using (var con = ZelDb.Otvori())
            using (var tx = con.BeginTransaction(IsolationLevel.Serializable))
            {
                var pregled = Primeni(con, tx, nazivFajla, sadrzaj, registar, rucno, null);
                tx.Rollback();
                return pregled;
            }
        }

        // Potvrda: nova verzija postaje važeća (prethodna ARHIVA), nove stanice i veze, pruga na vezama; kritično odstupanje sprečava potvrdu.
        public static ZelRegistarPregled Potvrdi(string nazivFajla, byte[] sadrzaj, IDictionary<string, int> rucno, string napomena)
        {
            var registar = Procitaj(nazivFajla, sadrzaj);
            using (var con = ZelDb.Otvori())
            using (var tx = con.BeginTransaction(IsolationLevel.Serializable))
            {
                var pregled = Primeni(con, tx, nazivFajla, sadrzaj, registar, rucno, ZelNazivi.Skrati(napomena == null ? null : napomena.Trim(), 500));
                if (!pregled.MozePotvrda)
                {
                    tx.Rollback();
                    throw new ArgumentException(PorukaKriticno(pregled.Kriticno.Count));
                }
                tx.Commit();
                return pregled;
            }
        }

        public static string PorukaKriticno(int broj)
        {
            return "Kritičnih odstupanja: " + broj + ". Potvrda nije moguća dok se ne otklone.";
        }

        // Stanice za ručno povezivanje (iste kao one koje uvoz uzima u obzir: aktivne ili usklađene sa Registrom, bez duplikata)
        public static DataTable StaniceZaIzbor()
        {
            return ZelDb.Tabela("SELECT ID, Naziv, UIC FROM dbo.ZelStanice WHERE (isActive=1 OR RegKljuc IS NOT NULL) AND GlavnaStanicaID IS NULL ORDER BY Naziv, ID");
        }

        // Čitanje fajla pre transakcije (samo .xlsx, list Sheet1 ili prvi list)
        public static ZelRegistarSadrzaj Procitaj(string nazivFajla, byte[] sadrzaj)
        {
            if (sadrzaj == null || sadrzaj.Length == 0) throw new ArgumentException("Izaberite fajl Registra.");
            if (!string.Equals(Path.GetExtension(nazivFajla ?? ""), ".xlsx", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Registar se uvozi samo iz .xlsx fajla.");
            var registar = ZelRegistarPravila.Procitaj(ZelXlsx.ProcitajList(sadrzaj, List));
            if (registar.Pruge.Count == 0) throw new ArgumentException("U fajlu nije pronađena nijedna pruga (list Sheet1, redovi od 5. reda).");
            return registar;
        }

        static ZelRegistarPregled Primeni(SqlConnection con, SqlTransaction tx, string nazivFajla, byte[] fajl, ZelRegistarSadrzaj sadrzaj,
            IDictionary<string, int> rucno, string napomena)
        {
            string korisnik = ZelNazivi.Skrati(ZelDb.Korisnik, 50);
            if (string.IsNullOrEmpty(korisnik)) korisnik = "nepoznat";
            // Jedan uvoz u isto vreme (i proba čeka potvrdu druge sesije).
            Izvrsi(con, tx, "EXEC sp_getapplock @Resource=N'ZelRegistar',@LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=30000");
            string drzava = Skalar(con, tx, "SELECT TOP 1 DrSifra FROM dbo.Drzave WHERE RTRIM(DrSifra)=@s ORDER BY DrSifra", P("@s", SqlDbType.NVarChar, SifraSrbije)) as string;
            string sha;
            using (var h = SHA256.Create()) sha = BitConverter.ToString(h.ComputeHash(fajl)).Replace("-", "").ToLowerInvariant();
            bool istiFajl = Convert.ToInt32(Skalar(con, tx, "SELECT COUNT(*) FROM dbo.ZelRegistarVerzije WHERE Sha256=@s", P("@s", SqlDbType.Char, sha))) > 0;

            var stanice = new List<ZelStanicaZaVezu>();
            using (var cmd = Komanda(con, tx, "SELECT ID,Naziv,UIC,SifraIZS,RegKljuc,NazivRegistar,AltNazivi FROM dbo.ZelStanice WITH(UPDLOCK,HOLDLOCK) WHERE (isActive=1 OR RegKljuc IS NOT NULL) AND GlavnaStanicaID IS NULL ORDER BY ID"))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    string uic = Tekst(r, 2);
                    stanice.Add(new ZelStanicaZaVezu(r.GetInt32(0), r.GetString(1), uic == null ? null : uic.Trim(), Ceo(r, 3), Tekst(r, 4), Tekst(r, 5), Tekst(r, 6)));
                }

            object o = Skalar(con, tx, "SELECT TOP 1 ID FROM dbo.ZelRegistarVerzije WITH(UPDLOCK,HOLDLOCK) WHERE Status=N'VAZECA' AND (Drzava=@d OR (@d IS NULL AND Drzava IS NULL)) ORDER BY ID DESC",
                P("@d", SqlDbType.Char, drzava));
            int? prethodna = o == null ? (int?)null : Convert.ToInt32(o);
            if (prethodna.HasValue)
            {
                var stare = new List<ZelPrugaZaVezu>();
                using (var cmd = Komanda(con, tx, "SELECT IzvorniID,Naziv,IdentBroj,Elektrificirana FROM dbo.ZelPruge WHERE RegistarVerzijaID=@v ORDER BY ID", P("@v", SqlDbType.Int, prethodna.Value)))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) stare.Add(new ZelPrugaZaVezu(Ceo(r, 0), r.GetString(1), Tekst(r, 2), r.IsDBNull(3) ? (bool?)null : r.GetBoolean(3)));
                ZelRegistarPravila.PoveziPruge(sadrzaj, stare);
            }
            ZelRegistarPravila.PoveziMesta(sadrzaj, stanice, rucno);
            var vazeca = new List<ZelMestoZaPoredjenje>();
            if (prethodna.HasValue)
                using (var cmd = Komanda(con, tx, @"SELECT p.Kategorija,p.RedniBroj,m.Naziv,m.Aktivno,m.Klasa,m.VmaxDesni,m.VmaxLevi,m.MaxDuzinaVozaAB,m.MaxDuzinaVozaBA
FROM dbo.ZelPrugaMesta m JOIN dbo.ZelPruge p ON p.ID=m.PrugaID WHERE p.RegistarVerzijaID=@v ORDER BY p.ID,m.RB", P("@v", SqlDbType.Int, prethodna.Value)))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        // Isti ključ kao ZelRegistarPruga.Kljuc: kategorija i broj iz Registra (bez stotine).
                        int broj = r.GetInt32(1);
                        vazeca.Add(new ZelMestoZaPoredjenje((Tekst(r, 0) ?? "") + " " + (broj >= 100 ? broj % 100 : broj).ToString(CultureInfo.InvariantCulture), r.GetString(2),
                            r.GetBoolean(3), Tekst(r, 4), Ceo(r, 5), Ceo(r, 6), Ceo(r, 7), Ceo(r, 8)));
                    }
            var razlike = ZelRegistarPravila.Razlike(sadrzaj, vazeca);
            var mesta = sadrzaj.Pruge.SelectMany(p => p.Mesta.Select(m => new { Pruga = p, Mesto = m })).ToList();
            var nepovezana = mesta.Where(x => ZelRegistarPravila.ZaStanicu(x.Mesto) && !x.Mesto.StanicaID.HasValue)
                .Select(x => new ZelRegistarNepovezano(ZelRegistarPravila.RucniKljuc(x.Pruga, x.Mesto), x.Pruga.Kljuc, x.Mesto.RB, x.Mesto.Naziv, x.Mesto.UIC, x.Mesto.VrstaMesta)).ToList();
            var rucnoPovezana = mesta.Where(x => x.Mesto.PovezanoPo == ZelRegistarPravila.Rucno)
                .Select(x => new ZelRegistarNepovezano(ZelRegistarPravila.RucniKljuc(x.Pruga, x.Mesto), x.Pruga.Kljuc, x.Mesto.RB, x.Mesto.Naziv, x.Mesto.UIC, x.Mesto.VrstaMesta)).ToList();
            Func<string, int> broji = po => mesta.Count(x => x.Mesto.PovezanoPo == po);
            int poRegistru = broji(ZelRegistarPravila.PoRegistru), poNazivu = broji(ZelRegistarPravila.PoNazivu), poUic = broji(ZelRegistarPravila.PoUic), poRucno = broji(ZelRegistarPravila.Rucno);

            // Nova verzija; prethodna važeća prelazi u arhivu (filtrirani jedinstveni indeks dozvoljava jednu važeću po državi).
            if (prethodna.HasValue)
                Izvrsi(con, tx, "UPDATE dbo.ZelRegistarVerzije SET Status=N'ARHIVA',ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE ID=@id",
                    P("@a", SqlDbType.NVarChar, korisnik), P("@id", SqlDbType.Int, prethodna.Value));
            string naziv = ZelNazivi.Skrati(Path.GetFileNameWithoutExtension(nazivFajla).Trim(), 100);
            if (string.IsNullOrEmpty(naziv)) naziv = "Registar";
            int verzija = Convert.ToInt32(Skalar(con, tx, @"INSERT dbo.ZelRegistarVerzije(Naziv,OriginalniNaziv,Sha256,Sadrzaj,Status,Drzava,BrojRedova,BrojPruga,BrojMesta,Napomena,PotvrdioID,Potvrdjeno,CreatedBy)
VALUES(@n,@o,@s,@c,N'VAZECA',@d,@br,@bp,@bm,@nap,@a,SYSDATETIME(),@a); SELECT CAST(SCOPE_IDENTITY() AS int);",
                P("@n", SqlDbType.NVarChar, naziv), P("@o", SqlDbType.NVarChar, ZelNazivi.Skrati(Path.GetFileName(nazivFajla), 260)), P("@s", SqlDbType.Char, sha),
                new SqlParameter("@c", SqlDbType.VarBinary, -1) { Value = fajl },
                P("@d", SqlDbType.Char, drzava), P("@br", SqlDbType.Int, sadrzaj.BrojRedova), P("@bp", SqlDbType.Int, sadrzaj.Pruge.Count), P("@bm", SqlDbType.Int, sadrzaj.BrojMesta),
                P("@nap", SqlDbType.NVarChar, napomena), P("@a", SqlDbType.NVarChar, korisnik)));

            // Pruge, mesta i nove stanice (isti ključ u istom uvozu = ista nova stanica).
            var prugaIds = new List<int>();
            var noveStanice = new Dictionary<string, int>();
            foreach (var p in sadrzaj.Pruge)
            {
                int prugaId = Convert.ToInt32(Skalar(con, tx, @"INSERT dbo.ZelPruge(RegistarVerzijaID,RedniBroj,Oznaka,IdentBroj,Naziv,NazivCir,Kategorija,Elektrificirana,KiM,IzvorniID,CreatedBy)
VALUES(@v,@rb,@o,@i,@n,@c,@k,@e,@kim,@iz,@a); SELECT CAST(SCOPE_IDENTITY() AS int);",
                    P("@v", SqlDbType.Int, verzija), P("@rb", SqlDbType.Int, p.RedniBroj), P("@o", SqlDbType.NVarChar, p.Oznaka), P("@i", SqlDbType.NVarChar, p.IdentBroj),
                    P("@n", SqlDbType.NVarChar, p.Naziv), P("@c", SqlDbType.NVarChar, p.NazivCir), P("@k", SqlDbType.Char, p.Kategorija.HasValue ? p.Kategorija.Value.ToString() : null),
                    P("@e", SqlDbType.Bit, p.Elektrificirana), P("@kim", SqlDbType.Bit, p.KiM), P("@iz", SqlDbType.Int, p.IzvorniID), P("@a", SqlDbType.NVarChar, korisnik)));
                prugaIds.Add(prugaId);
                foreach (var m in p.Mesta)
                {
                    if (!m.StanicaID.HasValue && ZelRegistarPravila.ZaStanicu(m))
                    {
                        string kljuc = m.Kljuc ?? ZelNazivi.NormalizujStanicu(m.Naziv);
                        int ista;
                        if (noveStanice.TryGetValue(kljuc, out ista)) { m.StanicaID = ista; m.PovezanoPo = ZelRegistarPravila.PoNazivu; }
                        else { m.StanicaID = noveStanice[kljuc] = NovaStanica(con, tx, korisnik, m, drzava); m.PovezanoPo = ZelRegistarPravila.Novo; }
                    }
                    UpisiMesto(con, tx, korisnik, prugaId, m);
                }
            }

            // Veze mreže iz susednih mesta; postojećoj vezi ostaje dužina iz geometrije i elektrifikacija, a nova dobija elektrifikaciju pruge.
            int nove = 0, izmenjene = 0;
            foreach (var v in ZelRegistarPravila.Veze(sadrzaj))
            {
                object postojeca = Skalar(con, tx, "SELECT TOP 1 ID FROM dbo.ZelMrezaVeze WITH(UPDLOCK,HOLDLOCK) WHERE (StanicaAID=@a AND StanicaBID=@b) OR (StanicaAID=@b AND StanicaBID=@a) ORDER BY ID",
                    P("@a", SqlDbType.Int, v.A), P("@b", SqlDbType.Int, v.B));
                int? vmax = v.Vmax.HasValue && v.Vmax.Value > 0 ? v.Vmax : null;
                decimal? uspon = Stane(v.Uspon, 9999.99m), pad = Stane(v.Pad, 9999.99m);
                if (postojeca != null)
                {
                    Izvrsi(con, tx, @"UPDATE dbo.ZelMrezaVeze SET PrugaID=@p,Klasa=@kl,OsovinskoT=@os,Vmax=@vm,Dvokolosecna=@dv,MerodavniUspon=@mu,MerodavniPad=@mp,KiM=@ki,
DuzinaKm=CASE WHEN @km>0 AND ISNULL(KmIzvor,N'')<>N'GEOMETRIJA' THEN @km ELSE DuzinaKm END,
KmIzvor=CASE WHEN @km>0 AND ISNULL(KmIzvor,N'')<>N'GEOMETRIJA' THEN N'REGISTAR' ELSE KmIzvor END,ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE ID=@id",
                        P("@p", SqlDbType.Int, prugaIds[v.PrugaIndex]), P("@kl", SqlDbType.NVarChar, v.Klasa), P("@os", SqlDbType.Decimal, v.OsovinskoT), P("@vm", SqlDbType.Int, vmax),
                        P("@dv", SqlDbType.Bit, v.Dvokolosecna), P("@mu", SqlDbType.Decimal, uspon), P("@mp", SqlDbType.Decimal, pad), P("@ki", SqlDbType.Bit, v.KiM), P("@km", SqlDbType.Decimal, v.Km),
                        P("@a", SqlDbType.NVarChar, korisnik), P("@id", SqlDbType.Int, Convert.ToInt32(postojeca)));
                    izmenjene++;
                }
                else if (v.Km > 0)
                {
                    Izvrsi(con, tx, @"INSERT dbo.ZelMrezaVeze(StanicaAID,StanicaBID,DuzinaKm,KmIzvor,PrugaID,Elektrificirana,Klasa,OsovinskoT,Vmax,Dvokolosecna,MerodavniUspon,MerodavniPad,KiM,Izvor,CreatedBy)
VALUES(@a1,@b1,@km,N'REGISTAR',@p,@e,@kl,@os,@vm,@dv,@mu,@mp,@ki,N'REGISTAR',@a)",
                        P("@a1", SqlDbType.Int, v.A), P("@b1", SqlDbType.Int, v.B), P("@km", SqlDbType.Decimal, v.Km), P("@p", SqlDbType.Int, prugaIds[v.PrugaIndex]),
                        P("@e", SqlDbType.Bit, sadrzaj.Pruge[v.PrugaIndex].Elektrificirana), P("@kl", SqlDbType.NVarChar, v.Klasa), P("@os", SqlDbType.Decimal, v.OsovinskoT), P("@vm", SqlDbType.Int, vmax),
                        P("@dv", SqlDbType.Bit, v.Dvokolosecna), P("@mu", SqlDbType.Decimal, uspon), P("@mp", SqlDbType.Decimal, pad), P("@ki", SqlDbType.Bit, v.KiM), P("@a", SqlDbType.NVarChar, korisnik));
                    nove++;
                }
            }

            // Veze koje uvoz ne pravi (ručne, iz mreže) prate prugu prethodne verzije po oznaci (M1, R5…).
            int prevezane = prethodna.HasValue
                ? Izvrsi(con, tx, @"UPDATE v SET PrugaID=n.ID,ModifiedBy=@a,ModifiedAt=SYSDATETIME() FROM dbo.ZelMrezaVeze v
JOIN dbo.ZelPruge s ON s.ID=v.PrugaID AND s.RegistarVerzijaID=@pre JOIN dbo.ZelPruge n ON n.Oznaka=s.Oznaka AND n.RegistarVerzijaID=@nova",
                    P("@a", SqlDbType.NVarChar, korisnik), P("@pre", SqlDbType.Int, prethodna.Value), P("@nova", SqlDbType.Int, verzija))
                : 0;

            UskladiStanice(con, tx, korisnik, sadrzaj, drzava);

            // Kritično (OP_045 2b.2): veza pruge nove verzije čija stanica nije na toj pruzi ni preko glavne stanice, duplikata ili naziva.
            var kriticno = new List<string>();
            using (var cmd = Komanda(con, tx, @"SELECT v.ID,p.Oznaka,p.Naziv,a.Naziv,b.Naziv FROM dbo.ZelMrezaVeze v JOIN dbo.ZelPruge p ON p.ID=v.PrugaID
JOIN dbo.ZelStanice a ON a.ID=v.StanicaAID JOIN dbo.ZelStanice b ON b.ID=v.StanicaBID
WHERE p.RegistarVerzijaID=@nova AND v.isActive=1 AND (
 NOT EXISTS(SELECT 1 FROM dbo.ZelPrugaMesta m WHERE m.PrugaID=v.PrugaID AND (m.StanicaID IN(a.ID,ISNULL(a.GlavnaStanicaID,a.ID)) OR m.StanicaID IN(SELECT d.ID FROM dbo.ZelStanice d WHERE d.GlavnaStanicaID=a.ID) OR m.Naziv=a.Naziv OR m.NazivOriginal=a.NazivRegistar))
 OR NOT EXISTS(SELECT 1 FROM dbo.ZelPrugaMesta m WHERE m.PrugaID=v.PrugaID AND (m.StanicaID IN(b.ID,ISNULL(b.GlavnaStanicaID,b.ID)) OR m.StanicaID IN(SELECT d.ID FROM dbo.ZelStanice d WHERE d.GlavnaStanicaID=b.ID) OR m.Naziv=b.Naziv OR m.NazivOriginal=b.NazivRegistar)))
ORDER BY v.ID", P("@nova", SqlDbType.Int, verzija)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    kriticno.Add("Pruga " + (Tekst(r, 1) ?? r.GetString(2)) + ": veza " + r.GetString(3) + " – " + r.GetString(4) + ", a stanica nije na toj pruzi.");

            var pregled = new ZelRegistarPregled
            {
                BrojRedova = sadrzaj.BrojRedova, BrojPruga = sadrzaj.Pruge.Count, BrojMesta = sadrzaj.BrojMesta, PoRegistru = poRegistru, PoNazivu = poNazivu, PoUic = poUic,
                Rucno = poRucno, NoveStanice = noveStanice.Count, NoveVeze = nove, IzmenjeneVeze = izmenjene, PrevezaneVeze = prevezane, IstiFajl = istiFajl,
                Problemi = sadrzaj.Problemi.ToList(), Razlike = razlike, Nepovezana = nepovezana.Take(1000).ToList(), RucnoPovezana = rucnoPovezana, VerzijaID = verzija
            };
            pregled.Kriticno.AddRange(kriticno.Take(NajviseNavedenih));
            if (kriticno.Count > NajviseNavedenih) pregled.Kriticno.Add("… i još " + (kriticno.Count - NajviseNavedenih) + ".");
            return pregled;
        }

        static int NovaStanica(SqlConnection con, SqlTransaction tx, string korisnik, ZelRegistarMesto m, string drzava)
        {
            string naziv = ZelNazivi.Skrati(ZelRegistarPravila.LatinicaLepo(m.NazivOriginal), 100);
            return Convert.ToInt32(Skalar(con, tx, @"INSERT dbo.ZelStanice(Naziv,NazivCir,NazivRegistar,RegKljuc,SifraIZS,Kod,UIC,Drzava,VrstaMesta,VrstaKod,Izvor,CreatedBy)
VALUES(@n,@c,@r,@kl,@s,@kod,@u,@d,@v,@vk,N'REGISTAR',@a); SELECT CAST(SCOPE_IDENTITY() AS int);",
                P("@n", SqlDbType.NVarChar, naziv), P("@c", SqlDbType.NVarChar, ZelNazivi.Skrati(ZelRegistarPravila.CirilicaLepo(m.NazivOriginal), 100)),
                P("@r", SqlDbType.NVarChar, ZelNazivi.Skrati(m.NazivOriginal, 120)), P("@kl", SqlDbType.NVarChar, ZelNazivi.Skrati(m.Kljuc, 80)), P("@s", SqlDbType.Int, m.SifraIZS),
                P("@kod", SqlDbType.NVarChar, m.SifraIZS.HasValue ? ZelRegistarPravila.KodStanice(m.SifraIZS.Value) : null),
                P("@u", SqlDbType.NVarChar, m.SifraIZS.HasValue ? ZelRegistarPravila.UicStanice(m.SifraIZS.Value) : null),
                P("@d", SqlDbType.Char, drzava), P("@v", SqlDbType.NVarChar, ZelNazivi.Skrati(m.VrstaMesta, 40)), P("@vk", SqlDbType.Int, m.VrstaKod), P("@a", SqlDbType.NVarChar, korisnik)));
        }

        static void UpisiMesto(SqlConnection con, SqlTransaction tx, string korisnik, int prugaId, ZelRegistarMesto m)
        {
            Izvrsi(con, tx, @"INSERT dbo.ZelPrugaMesta(PrugaID,RB,StanicaID,NazivOriginal,Naziv,UIC,VrstaMesta,VrstaKod,StacionazaKM,RastojanjeDoSledecegM,Kolosecnost,Klasa,Kategorija,VmaxDesni,VmaxLevi,
MaxDuzinaVozaAB,MaxDuzinaVozaBA,KoloseciAB,KoloseciBA,NacinRegulisanja,NacinOsiguranja,Vaga,Rampa,Posednutost,OtvorenoZa,MinPoluprecnikM,NagibStanice,MerodavniUspon,MerodavniPad,
MerodavniOtporUspon,MerodavniOtporPad,OsovinskoOpterecenjeT,TovarniProfil,NadmorskaVisina,Granicna,KiM,Inostranstvo,JeOznaka,Aktivno,Promena,OpisPromene,PovezanoPo,RegKljuc,CreatedBy)
VALUES(@p,@rb,@s,@no,@n,@u,@v,@vk,@km,@ra,@ko,@kl,@ka,@vd,@vl,@ab,@ba,@kab,@kba,@nr,@nos,@va,@ram,@po,@ot,@mr,@ns,@mu,@mp,@ou,@op,@os,@tp,@nv,@g,@ki,@in,@oz,@ak,@pr,@opi,@pp,@rk,@a)",
                P("@p", SqlDbType.Int, prugaId), P("@rb", SqlDbType.Int, m.RB), P("@s", SqlDbType.Int, m.StanicaID), P("@no", SqlDbType.NVarChar, m.NazivOriginal), P("@n", SqlDbType.NVarChar, m.Naziv),
                P("@u", SqlDbType.NVarChar, m.UIC), P("@v", SqlDbType.NVarChar, ZelNazivi.Skrati(m.VrstaMesta, 40)), P("@vk", SqlDbType.Int, m.VrstaKod),
                P("@km", SqlDbType.Decimal, m.StacionazaM.HasValue ? Stane(m.StacionazaM.Value / 1000m, 9999999.999m) : null), P("@ra", SqlDbType.Int, m.RastojanjeDoSledecegM),
                P("@ko", SqlDbType.TinyInt, m.Kolosecnost),
                P("@kl", SqlDbType.NVarChar, m.Klasa), P("@ka", SqlDbType.NVarChar, m.Kategorija), P("@vd", SqlDbType.Int, m.VmaxDesni), P("@vl", SqlDbType.Int, m.VmaxLevi),
                P("@ab", SqlDbType.Int, m.MaxDuzinaVozaAB), P("@ba", SqlDbType.Int, m.MaxDuzinaVozaBA), P("@kab", SqlDbType.NVarChar, m.KoloseciAB), P("@kba", SqlDbType.NVarChar, m.KoloseciBA),
                P("@nr", SqlDbType.NVarChar, m.NacinRegulisanja), P("@nos", SqlDbType.NVarChar, m.NacinOsiguranja), P("@va", SqlDbType.NVarChar, m.Vaga), P("@ram", SqlDbType.NVarChar, m.Rampa),
                P("@po", SqlDbType.NVarChar, m.Posednutost), P("@ot", SqlDbType.NVarChar, m.OtvorenoZa), P("@mr", SqlDbType.Int, m.MinPoluprecnikM), P("@ns", SqlDbType.Decimal, Stane(m.NagibStanice, 999999.99m)),
                P("@mu", SqlDbType.Decimal, Stane(m.MerodavniUspon, 999999.99m)), P("@mp", SqlDbType.Decimal, Stane(m.MerodavniPad, 999999.99m)), P("@ou", SqlDbType.Decimal, Stane(m.MerodavniOtporUspon, 999999.99m)),
                P("@op", SqlDbType.Decimal, Stane(m.MerodavniOtporPad, 999999.99m)), P("@os", SqlDbType.Decimal, ZelRegistarPravila.OsovinskoIzKlase(m.Klasa)), P("@tp", SqlDbType.NVarChar, m.TovarniProfil),
                P("@nv", SqlDbType.Decimal, Stane(m.NadmorskaVisina, 99999.99m)), P("@g", SqlDbType.Bit, m.Granicna), P("@ki", SqlDbType.Bit, m.KiM), P("@in", SqlDbType.Bit, m.Inostranstvo),
                P("@oz", SqlDbType.Bit, m.JeOznaka), P("@ak", SqlDbType.Bit, m.Aktivno), P("@pr", SqlDbType.NVarChar, m.Promena), P("@opi", SqlDbType.NVarChar, m.OpisPromene),
                P("@pp", SqlDbType.NVarChar, m.PovezanoPo), P("@rk", SqlDbType.NVarChar, ZelNazivi.Skrati(m.Kljuc, 80)), P("@a", SqlDbType.NVarChar, korisnik));
        }

        // Podaci iz Registra na stanici: prva pojava (stanica ili ukrsnica ima prednost) daje vrednosti; naziv i koordinate se ne menjaju.
        static void UskladiStanice(SqlConnection con, SqlTransaction tx, string korisnik, ZelRegistarSadrzaj sadrzaj, string drzava)
        {
            var poStanici = sadrzaj.Pruge.SelectMany(p => p.Mesta).Where(m => m.StanicaID.HasValue && !m.Inostranstvo).GroupBy(m => m.StanicaID.Value);
            foreach (var g in poStanici)
            {
                var m = g.OrderBy(x => x.VrstaKod == 1 || x.VrstaKod == 2 ? 0 : 1).First();
                string registar = ZelNazivi.Skrati(m.NazivOriginal, 120);
                Izvrsi(con, tx, @"UPDATE dbo.ZelStanice SET NazivRegistar=CASE WHEN ISNULL(AltNazivi,N'') LIKE N'%'+@r+N'%' THEN NazivRegistar ELSE @r END,
RegKljuc=ISNULL(RegKljuc,@kl),SifraIZS=ISNULL(@s,SifraIZS),Kod=ISNULL(@kod,Kod),UIC=ISNULL(@u,UIC),Drzava=ISNULL(Drzava,@d),VrstaMesta=@v,VrstaKod=@vk,
Granicna=@gr,GranicniPrelaz=@gp,AdministrativnaLinija=@al,KiM=@ki,Posednutost=@po,OtvorenaZa=@ot,Vaga=@va,Rampa=@ra,MaxDuzinaVozaAB=@ab,KolosekAB=@kab,MaxDuzinaVozaBA=@ba,KolosekBA=@kba,
Regulisanje=@re,Osiguranje=@os,NagibStanice=@ns,MinRadijus=@mr,NadmorskaVisina=@nv,ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE ID=@id",
                    P("@r", SqlDbType.NVarChar, registar), P("@kl", SqlDbType.NVarChar, ZelNazivi.Skrati(m.Kljuc, 80)), P("@s", SqlDbType.Int, m.SifraIZS),
                    P("@kod", SqlDbType.NVarChar, m.SifraIZS.HasValue ? ZelRegistarPravila.KodStanice(m.SifraIZS.Value) : null),
                    P("@u", SqlDbType.NVarChar, m.SifraIZS.HasValue ? ZelRegistarPravila.UicStanice(m.SifraIZS.Value) : null),
                    P("@d", SqlDbType.Char, drzava), P("@v", SqlDbType.NVarChar, ZelNazivi.Skrati(m.VrstaMesta, 40)), P("@vk", SqlDbType.Int, m.VrstaKod), P("@gr", SqlDbType.Bit, g.Any(x => x.Granicna)),
                    P("@gp", SqlDbType.Bit, m.VrstaKod == 15), P("@al", SqlDbType.Bit, m.NazivOriginal.IndexOf("АДМИНИСТРАТИВНА", StringComparison.Ordinal) >= 0), P("@ki", SqlDbType.Bit, g.Any(x => x.KiM)),
                    P("@po", SqlDbType.NVarChar, ZelNazivi.Skrati(m.Posednutost, 10)), P("@ot", SqlDbType.NVarChar, ZelNazivi.Skrati(m.OtvorenoZa, 10)),
                    P("@va", SqlDbType.NVarChar, ZelNazivi.Skrati(m.Vaga, 10)), P("@ra", SqlDbType.NVarChar, ZelNazivi.Skrati(m.Rampa, 10)), P("@ab", SqlDbType.Int, m.MaxDuzinaVozaAB),
                    P("@kab", SqlDbType.NVarChar, m.KoloseciAB), P("@ba", SqlDbType.Int, m.MaxDuzinaVozaBA), P("@kba", SqlDbType.NVarChar, m.KoloseciBA),
                    P("@re", SqlDbType.NVarChar, ZelNazivi.Skrati(m.NacinRegulisanja, 40)), P("@os", SqlDbType.NVarChar, ZelNazivi.Skrati(m.NacinOsiguranja, 10)),
                    P("@ns", SqlDbType.Decimal, Stane(m.NagibStanice, 9999.99m)), P("@mr", SqlDbType.Int, m.MinPoluprecnikM), P("@nv", SqlDbType.Decimal, Stane(m.NadmorskaVisina, 99999.99m)),
                    P("@a", SqlDbType.NVarChar, korisnik), P("@id", SqlDbType.Int, g.Key));
            }
        }

        // ---------------- Pomoćno ----------------

        static decimal? Stane(decimal? vrednost, decimal max) { return vrednost.HasValue && Math.Abs(vrednost.Value) <= max ? vrednost : null; }
        static string Tekst(SqlDataReader r, int i) { return r.IsDBNull(i) ? null : Convert.ToString(r.GetValue(i), CultureInfo.InvariantCulture).Trim(); }
        static int? Ceo(SqlDataReader r, int i) { return r.IsDBNull(i) ? (int?)null : Convert.ToInt32(r.GetValue(i), CultureInfo.InvariantCulture); }

        static SqlParameter P(string ime, SqlDbType tip, object vrednost)
        {
            var p = new SqlParameter(ime, tip) { Value = vrednost ?? DBNull.Value };
            if (tip == SqlDbType.Decimal) { p.Precision = 18; p.Scale = 3; }
            return p;
        }

        static SqlCommand Komanda(SqlConnection con, SqlTransaction tx, string upit, params SqlParameter[] parametri)
        {
            var cmd = new SqlCommand(upit, con, tx) { CommandTimeout = Cekanje };
            cmd.Parameters.AddRange(parametri);
            return cmd;
        }

        static object Skalar(SqlConnection con, SqlTransaction tx, string upit, params SqlParameter[] parametri)
        {
            using (var cmd = Komanda(con, tx, upit, parametri))
            {
                object o = cmd.ExecuteScalar();
                return o == DBNull.Value ? null : o;
            }
        }

        static int Izvrsi(SqlConnection con, SqlTransaction tx, string upit, params SqlParameter[] parametri)
        {
            using (var cmd = Komanda(con, tx, upit, parametri)) return cmd.ExecuteNonQuery();
        }
    }
}
