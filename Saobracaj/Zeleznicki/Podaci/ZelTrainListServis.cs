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
    // TrainList po pravcu Train-a, prenos Amtegra SqlZelTrainListService (102). Proba i potvrda uvoza idu istim putem u jednoj transakciji (kao trase):
    // čitanje .xlsx, kontrole po šifarnicima, zaglavlje (novo ili postojeće), brisanje prethodnih stavki (D-09) i upis novih sa listama. Proba se poništava.
    // Prenos zbirova menja pravac (IzvorZbirova TRAINLIST) i piše istoriju Train-a. Javne metode koristiće i Teretnice (prenos stavki u teretnicu).
    // Šifarnici za kontrolu su Leget tabele: serije ZelSerijeVagona, tipovi kontejnera TipKontenjera (SkNaziv, Naziv, ISO), NHM (Broj), ADR VrstaRobeADR (UNKod).
    public static class ZelTrainListServis
    {
        static SqlParameter Int(string ime, int? v) { return ZelTrainServis.Int(ime, v); }
        static SqlParameter Tekst(string ime, int n, string v) { return ZelTrainServis.Tekst(ime, n, v); }
        static SqlParameter Dec(string ime, decimal? v, byte skala = 4) { return ZelTrainServis.Dec(ime, v, skala); }
        static SqlCommand Komanda(SqlConnection con, SqlTransaction tx, string upit, params SqlParameter[] p) { return ZelTrainServis.Komanda(con, tx, upit, p); }

        #region Pregled

        // TrainList pravca (prazan kad još nije uvezen) sa stavkama i listama
        public static ZelTrainListPrikaz Prikaz(int trainPravacId)
        {
            using (var con = ZelDb.Otvori())
                return CitajPrikaz(con, null, trainPravacId, false);
        }

        // Pravci Train-ova za izbor u formi (najnoviji Train prvi); bez „svi“ samo Train-ovi čiji status nije zatvoren
        public static List<ZelTrainPravacIzbor> Pravci(bool svi)
        {
            var lista = new List<ZelTrainPravacIzbor>();
            foreach (DataRow r in ZelDb.Tabela(@"SELECT p.ID,p.TrainID,p.Pravac,t.IzvorniID,so.Naziv AS Od,sd.Naziv AS Do,s.Naziv AS Status,s.Zatvoren,t.ETD,
CASE WHEN EXISTS(SELECT 1 FROM dbo.ZelTrainListe l WHERE l.TrainPravacID=p.ID) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS ImaTrainList
FROM dbo.ZelTrainPravci p JOIN dbo.ZelTrain t ON t.ID=p.TrainID JOIN dbo.ZelStatusiVozova s ON s.ID=t.StatusID
JOIN dbo.ZelStanice so ON so.ID=p.OdStaniceID JOIN dbo.ZelStanice sd ON sd.ID=p.DoStaniceID
WHERE @svi=1 OR s.Zatvoren=0 ORDER BY p.TrainID DESC,p.Pravac", ZelDb.Param("@svi", SqlDbType.Bit, svi)).Rows)
                lista.Add(new ZelTrainPravacIzbor
                {
                    PravacID = (int)r["ID"], TrainID = (int)r["TrainID"], Pravac = (byte)r["Pravac"],
                    TrainBroj = new ZelTrain { Id = (int)r["TrainID"], IzvorniID = r["IzvorniID"] == DBNull.Value ? (int?)null : (int)r["IzvorniID"] }.BrojText,
                    Relacija = Convert.ToString(r["Od"]).Trim() + " → " + Convert.ToString(r["Do"]).Trim(), Status = Convert.ToString(r["Status"]).Trim(),
                    Zatvoren = (bool)r["Zatvoren"], ImaTrainList = (bool)r["ImaTrainList"], ETD = r["ETD"] == DBNull.Value ? (DateTime?)null : (DateTime)r["ETD"]
                });
            return lista;
        }

        const string KoloneZaglavlja = "ID,TrainPravacID,VremePolaska,Napomena,OriginalniNaziv,Sha256,Uvezeno,ZbiroviPreneti,CreatedBy,CreatedAt,ModifiedBy,ModifiedAt,RowVersion";

        // Zaglavlje po ID-ju ili po pravcu (tačno jedan uslov); null kad ne postoji
        public static ZelTrainList CitajZaglavlje(SqlConnection con, SqlTransaction tx, int? id, int? pravacId, bool zakljucaj)
        {
            using (var cmd = Komanda(con, tx, "SELECT " + KoloneZaglavlja + " FROM dbo.ZelTrainListe" + (zakljucaj ? " WITH(UPDLOCK,HOLDLOCK)" : "")
                + (id.HasValue ? " WHERE ID=@id" : " WHERE TrainPravacID=@p"), Int("@id", id), Int("@p", pravacId)))
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read()) return null;
                Func<string, object> v = k => r[k] == DBNull.Value ? null : r[k];
                return new ZelTrainList
                {
                    Id = (int)r["ID"], TrainPravacID = (int)r["TrainPravacID"], VremePolaska = (DateTime?)v("VremePolaska"), Napomena = (string)v("Napomena"),
                    OriginalniNaziv = (string)v("OriginalniNaziv"), Sha256 = v("Sha256") == null ? null : ((string)r["Sha256"]).Trim(), Uvezeno = (DateTime?)v("Uvezeno"),
                    ZbiroviPreneti = (DateTime?)v("ZbiroviPreneti"), CreatedBy = (string)r["CreatedBy"], CreatedAt = (DateTime)r["CreatedAt"], ModifiedBy = (string)v("ModifiedBy"),
                    ModifiedAt = (DateTime?)v("ModifiedAt"), RowVersion = (byte[])r["RowVersion"]
                };
            }
        }

        // Pravac, Train, zaglavlje i stavke sa listama (u transakciji pozivaoca; koristi i prenos u teretnicu)
        public static ZelTrainListPrikaz CitajPrikaz(SqlConnection con, SqlTransaction tx, int pravacId, bool zakljucaj)
        {
            var v = new ZelTrainListPrikaz { TrainPravacID = pravacId };
            int? izvorni;
            using (var cmd = Komanda(con, tx, @"SELECT p.TrainID,p.Pravac,so.Naziv,sd.Naziv,p.IzvorZbirova,p.TrainListID,t.IzvorniID FROM dbo.ZelTrainPravci p JOIN dbo.ZelTrain t ON t.ID=p.TrainID
JOIN dbo.ZelStanice so ON so.ID=p.OdStaniceID JOIN dbo.ZelStanice sd ON sd.ID=p.DoStaniceID WHERE p.ID=@id", Int("@id", pravacId)))
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read()) throw ZelTrainServis.Nestao();
                v.TrainID = r.GetInt32(0); v.Pravac = r.GetByte(1); v.Relacija = r.GetString(2).Trim() + " → " + r.GetString(3).Trim(); v.IzvorZbirova = r.GetString(4).Trim();
                v.PravacTrainListID = r.IsDBNull(5) ? (int?)null : r.GetInt32(5); izvorni = r.IsDBNull(6) ? (int?)null : r.GetInt32(6);
            }
            v.TrainBroj = new ZelTrain { Id = v.TrainID, IzvorniID = izvorni }.BrojText;
            v.TrainList = CitajZaglavlje(con, tx, null, pravacId, zakljucaj);
            if (v.TrainList == null) return v;
            var poId = new Dictionary<int, ZelTrainListStavka>();
            using (var cmd = Komanda(con, tx, @"SELECT ID,RB,PozicijaKola,BrojKola,BrojKolaIspravan,SerijaKola,SerijaVagonaID,TaraKolaKg,KocnaMasaG,KocnaMasaP,DuzinaKolaM,BrojOsovina,BrojKontejnera,KontejnerIspravan,
TipKontejneraTekst,TipKontejneraID,TaraKontejneraKg,NetoKg,RIDMasaKg,BrojKomada,CIM,OtpravnaTekst,UputnaTekst,Posiljalac,Primalac,Klijent,Roba,T1,Booking,Greska FROM dbo.ZelTrainListeStavke WHERE TrainListID=@l ORDER BY RB",
                Int("@l", v.TrainList.Id)))
            using (var r = cmd.ExecuteReader())
            {
                Func<int, string> s_ = i => r.IsDBNull(i) ? null : r.GetString(i);
                Func<int, decimal?> d_ = i => r.IsDBNull(i) ? (decimal?)null : r.GetDecimal(i);
                Func<int, int?> i_ = i => r.IsDBNull(i) ? (int?)null : r.GetInt32(i);
                while (r.Read())
                {
                    var s = new ZelTrainListStavka
                    {
                        Id = r.GetInt32(0), RB = r.GetInt32(1), PozicijaKola = r.GetInt32(2), BrojKola = s_(3), BrojKolaIspravan = r.GetBoolean(4), SerijaKola = s_(5), SerijaVagonaID = i_(6),
                        TaraKolaKg = d_(7), KocnaMasaG = d_(8), KocnaMasaP = d_(9), DuzinaKolaM = d_(10), BrojOsovina = r.IsDBNull(11) ? (byte?)null : r.GetByte(11), BrojKontejnera = s_(12),
                        KontejnerIspravan = r.IsDBNull(13) ? (bool?)null : r.GetBoolean(13), TipKontejneraTekst = s_(14), TipKontejneraID = i_(15), TaraKontejneraKg = d_(16), NetoKg = d_(17),
                        RIDMasaKg = d_(18), BrojKomada = i_(19), CIM = s_(20), OtpravnaTekst = s_(21), UputnaTekst = s_(22), Posiljalac = s_(23), Primalac = s_(24), Klijent = s_(25),
                        Roba = s_(26), T1 = s_(27), Booking = s_(28), Greska = s_(29)
                    };
                    v.Stavke.Add(s); poId[s.Id] = s;
                }
            }
            Action<string, Action<ZelTrainListStavka, string, int?>> liste = (upit, dodaj) =>
            {
                using (var cmd = Komanda(con, tx, upit, Int("@l", v.TrainList.Id)))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        ZelTrainListStavka s;
                        if (poId.TryGetValue(r.GetInt32(0), out s)) dodaj(s, r.GetString(1).Trim(), r.FieldCount > 2 && !r.IsDBNull(2) ? r.GetInt32(2) : (int?)null);
                    }
            };
            liste("SELECT x.StavkaID,x.NHMKod,x.NHMID FROM dbo.ZelTrainListeNHM x JOIN dbo.ZelTrainListeStavke s ON s.ID=x.StavkaID WHERE s.TrainListID=@l ORDER BY x.ID", (s, x, id) => s.NHM.Add(new ZelTrainListKod(x, id)));
            liste("SELECT x.StavkaID,x.UNBroj,x.VrstaRobeADRID FROM dbo.ZelTrainListeUN x JOIN dbo.ZelTrainListeStavke s ON s.ID=x.StavkaID WHERE s.TrainListID=@l ORDER BY x.ID", (s, x, id) => s.UN.Add(new ZelTrainListKod(x, id)));
            liste("SELECT x.StavkaID,x.MRN FROM dbo.ZelTrainListeMRN x JOIN dbo.ZelTrainListeStavke s ON s.ID=x.StavkaID WHERE s.TrainListID=@l ORDER BY x.ID", (s, x, id) => s.MRN.Add(x));
            liste("SELECT x.StavkaID,x.Plomba FROM dbo.ZelTrainListePlombe x JOIN dbo.ZelTrainListeStavke s ON s.ID=x.StavkaID WHERE s.TrainListID=@l ORDER BY x.ID", (s, x, id) => s.Plombe.Add(x));
            return v;
        }

        #endregion

        #region Uvoz

        // Proba uvoza: čitanje, kontrole i upis u transakciji koja se poništava
        public static ZelTrainListPregled Proba(ZelTrainListUvoz uvoz)
        {
            if (uvoz == null) throw new ArgumentNullException("uvoz");
            using (var con = ZelDb.Otvori())
            using (var tx = con.BeginTransaction(IsolationLevel.Serializable))
            {
                var pregled = Primeni(con, tx, uvoz);
                tx.Rollback();
                pregled.TrainListID = null;
                return pregled;
            }
        }

        // Potvrda: TrainList pravca (nov ili postojeći) dobija nove stavke; prethodne se brišu (D-09). Istorija Train-a TRAINLIST.
        public static ZelTrainListPregled Potvrdi(ZelTrainListUvoz uvoz)
        {
            if (uvoz == null) throw new ArgumentNullException("uvoz");
            return ZelTrainServis.Upis((con, tx) => Primeni(con, tx, uvoz));
        }

        static ZelTrainListPregled Primeni(SqlConnection con, SqlTransaction tx, ZelTrainListUvoz uvoz)
        {
            if (uvoz.Sadrzaj == null || uvoz.Sadrzaj.Length == 0) throw new ArgumentException("Izaberite datoteku TrainList-a.");
            if (!string.Equals(Path.GetExtension(uvoz.NazivFajla ?? ""), ".xlsx", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("TrainList se uvozi samo iz .xlsx datoteke.");
            int preskoceno;
            var stavke = ZelTrainListPravila.Procitaj(ZelXlsx.ProcitajList(uvoz.Sadrzaj, null), out preskoceno);
            if (stavke.Count == 0) throw new ArgumentException("Fajl nema nijedan red sa pozicijom kola (od 2. reda).");
            int trainId; byte pravac;
            TrainOd(con, tx, uvoz.TrainPravacID, out trainId, out pravac);
            ZelTrainListPravila.Proveri(stavke, Sifarnici(con, tx));
            string korisnik = ZelDb.Korisnik;

            string sha;
            using (var h = SHA256.Create())
                sha = string.Concat(h.ComputeHash(uvoz.Sadrzaj).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
            var zaglavlje = CitajZaglavlje(con, tx, null, uvoz.TrainPravacID, true);
            int prethodnoStavki = 0, prethodnoKola = 0;
            if (zaglavlje != null)
            {
                ProveriBezTeretnice(con, tx, zaglavlje.Id);
                using (var cmd = Komanda(con, tx, "SELECT COUNT(*),COUNT(DISTINCT PozicijaKola) FROM dbo.ZelTrainListeStavke WHERE TrainListID=@id", Int("@id", zaglavlje.Id)))
                using (var r = cmd.ExecuteReader())
                    if (r.Read()) { prethodnoStavki = r.GetInt32(0); prethodnoKola = r.GetInt32(1); }
                ObrisiStavke(con, tx, zaglavlje.Id);
            }
            bool istiFajl = zaglavlje != null && zaglavlje.Sha256 == sha;
            string fajl = ZelNazivi.Skrati(Path.GetFileName(uvoz.NazivFajla), 260);
            int listId;
            if (zaglavlje == null)
            {
                using (var cmd = Komanda(con, tx, "INSERT dbo.ZelTrainListe(TrainPravacID,OriginalniNaziv,Sha256,Uvezeno,CreatedBy) VALUES(@p,@o,@s,SYSDATETIME(),@a); SELECT CAST(SCOPE_IDENTITY() AS int);",
                    Int("@p", uvoz.TrainPravacID), Tekst("@o", 260, fajl), new SqlParameter("@s", SqlDbType.Char, 64) { Value = sha }, Tekst("@a", 50, korisnik)))
                    listId = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
            else
            {
                listId = zaglavlje.Id;
                using (var cmd = Komanda(con, tx, "UPDATE dbo.ZelTrainListe SET OriginalniNaziv=@o,Sha256=@s,Uvezeno=SYSDATETIME(),ZbiroviPreneti=NULL,ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE ID=@id",
                    Tekst("@o", 260, fajl), new SqlParameter("@s", SqlDbType.Char, 64) { Value = sha }, Tekst("@a", 50, korisnik), Int("@id", listId)))
                    cmd.ExecuteNonQuery();
            }
            foreach (var s in stavke) UpisiStavku(con, tx, listId, korisnik, s);
            var zbir = ZelTrainListPravila.Zbirovi(stavke);
            int greske = stavke.Count(x => x.ImaGresku);
            ZelTrainServis.Log(con, tx, trainId, ZelTrainPravila.TrainList, string.Format(CultureInfo.InvariantCulture,
                "Pravac {0}: uvezen TrainList {1} ({2} stavki, {3} kola, {4} sa greškom)", pravac, fajl ?? "", stavke.Count, zbir.BrojKola, greske));
            return new ZelTrainListPregled
            {
                Stavke = stavke, Preskoceno = preskoceno, PrethodnoStavki = prethodnoStavki, PrethodnoKola = prethodnoKola, IstiFajl = istiFajl, TrainListID = listId
            };
        }

        static void UpisiStavku(SqlConnection con, SqlTransaction tx, int listId, string korisnik, ZelTrainListStavka s)
        {
            using (var cmd = Komanda(con, tx, @"INSERT dbo.ZelTrainListeStavke(TrainListID,RB,PozicijaKola,BrojKola,BrojKolaIspravan,SerijaKola,SerijaVagonaID,TaraKolaKg,KocnaMasaG,KocnaMasaP,DuzinaKolaM,BrojOsovina,
BrojKontejnera,KontejnerIspravan,TipKontejneraTekst,TipKontejneraID,TaraKontejneraKg,NetoKg,RIDMasaKg,BrojKomada,CIM,OtpravnaTekst,UputnaTekst,Posiljalac,Primalac,Klijent,Roba,T1,Booking,Greska,CreatedBy)
VALUES(@l,@rb,@poz,@bk,@bki,@ser,@sid,@tk,@g,@p,@dz,@os,@kont,@ki,@tip,@tid,@tkont,@neto,@rid,@kom,@cim,@otp,@up,@pos,@pri,@kli,@roba,@t1,@book,@gr,@a); SELECT CAST(SCOPE_IDENTITY() AS int);",
                Int("@l", listId), Int("@rb", s.RB), Int("@poz", s.PozicijaKola), Tekst("@bk", 20, ZelNazivi.Skrati(s.BrojKola, 20)), ZelDb.Param("@bki", SqlDbType.Bit, s.BrojKolaIspravan),
                Tekst("@ser", 30, s.SerijaKola), Int("@sid", s.SerijaVagonaID), Dec("@tk", s.TaraKolaKg), Dec("@g", s.KocnaMasaG), Dec("@p", s.KocnaMasaP),
                new SqlParameter("@dz", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = s.DuzinaKolaM.HasValue ? (object)s.DuzinaKolaM.Value : DBNull.Value },
                ZelDb.Param("@os", SqlDbType.TinyInt, s.BrojOsovina.HasValue ? (object)s.BrojOsovina.Value : null),
                Tekst("@kont", 20, s.BrojKontejnera), ZelDb.Param("@ki", SqlDbType.Bit, s.KontejnerIspravan.HasValue ? (object)s.KontejnerIspravan.Value : null),
                Tekst("@tip", 30, s.TipKontejneraTekst), Int("@tid", s.TipKontejneraID), Dec("@tkont", s.TaraKontejneraKg), Dec("@neto", s.NetoKg), Dec("@rid", s.RIDMasaKg),
                Int("@kom", s.BrojKomada), Tekst("@cim", 30, s.CIM), Tekst("@otp", 50, s.OtpravnaTekst), Tekst("@up", 50, s.UputnaTekst),
                Tekst("@pos", 100, s.Posiljalac), Tekst("@pri", 100, s.Primalac), Tekst("@kli", 100, s.Klijent), Tekst("@roba", 255, s.Roba), Tekst("@t1", 50, s.T1),
                Tekst("@book", 50, s.Booking), Tekst("@gr", 400, s.Greska), Tekst("@a", 50, korisnik)))
                s.Id = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            foreach (var n in s.NHM)
                Lista(con, tx, "INSERT dbo.ZelTrainListeNHM(StavkaID,NHMKod,NHMID,CreatedBy) VALUES(@s,@v,@ref,@a)", s.Id, Tekst("@v", 24, n.Kod), n.Id, korisnik);
            foreach (var u in s.UN)
                Lista(con, tx, "INSERT dbo.ZelTrainListeUN(StavkaID,UNBroj,VrstaRobeADRID,CreatedBy) VALUES(@s,@v,@ref,@a)", s.Id, Tekst("@v", 4, u.Kod), u.Id, korisnik);
            foreach (var m in s.MRN)
                Lista(con, tx, "INSERT dbo.ZelTrainListeMRN(StavkaID,MRN,CreatedBy) VALUES(@s,@v,@a)", s.Id, Tekst("@v", 30, m), null, korisnik);
            foreach (var p in s.Plombe)
                Lista(con, tx, "INSERT dbo.ZelTrainListePlombe(StavkaID,Plomba,CreatedBy) VALUES(@s,@v,@a)", s.Id, Tekst("@v", 50, p), null, korisnik);
        }

        static void Lista(SqlConnection con, SqlTransaction tx, string upit, int stavka, SqlParameter vrednost, int? veza, string korisnik)
        {
            using (var cmd = Komanda(con, tx, upit, Int("@s", stavka), vrednost, Tekst("@a", 50, korisnik)))
            {
                if (upit.Contains("@ref")) cmd.Parameters.Add(Int("@ref", veza));
                cmd.ExecuteNonQuery();
            }
        }

        // Šifarnici za kontrolu: brojčane serije, tipovi kontejnera (oznaka, naziv, ISO), NHM brojevi i UN kodovi. Prvi po ID-ju važi kod ponovljenog ključa.
        public static ZelTrainListSifarnici Sifarnici(SqlConnection con, SqlTransaction tx)
        {
            var s = new ZelTrainListSifarnici();
            Citaj(con, tx, "SELECT ID,BrojcanaSerija FROM dbo.ZelSerijeVagona WHERE isActive=1 AND BrojcanaSerija IS NOT NULL ORDER BY ID", s.Serije, x => x.Trim());
            // Leget TipKontenjera: SkNaziv je oznaka (Amtegra TipoviKontejnera.Oznaka); Aktivan (int) samo ako kolona postoji, prazan = aktivan
            var tip = new List<string>();
            bool imaTabelu = ZelTrainServis.Broj(con, tx, "SELECT CASE WHEN OBJECT_ID(N'dbo.TipKontenjera',N'U') IS NULL THEN 0 ELSE 1 END") == 1;
            if (imaTabelu)
            {
                foreach (var k in new[] { "SkNaziv", "Naziv", "ISO" })
                    if (ZelTrainServis.Broj(con, tx, "SELECT CASE WHEN COL_LENGTH(N'dbo.TipKontenjera',@k) IS NULL THEN 0 ELSE 1 END", Tekst("@k", 128, k)) == 1) tip.Add(k);
                bool aktivan = ZelTrainServis.Broj(con, tx, "SELECT CASE WHEN COL_LENGTH(N'dbo.TipKontenjera',N'Aktivan') IS NULL THEN 0 ELSE 1 END") == 1;
                if (tip.Count > 0)
                    Citaj(con, tx, "SELECT ID," + string.Join(",", tip.Select(k => "CAST(" + k + " AS nvarchar(100))")) + " FROM dbo.TipKontenjera"
                        + (aktivan ? " WHERE ISNULL(Aktivan,1)<>0" : "") + " ORDER BY ID", s.TipoviKontejnera, ZelTrainListPravila.Kljuc);
            }
            // Leget NHM i VrstaRobeADR nemaju oznaku aktivnosti
            Citaj(con, tx, "SELECT ID,CAST(Broj AS nvarchar(50)) FROM dbo.NHM ORDER BY ID", s.NHM, x => string.Concat(x.Where(c => !char.IsWhiteSpace(c))));
            if (ZelTrainServis.Broj(con, tx, "SELECT CASE WHEN OBJECT_ID(N'dbo.VrstaRobeADR',N'U') IS NULL THEN 0 ELSE 1 END") == 1)
                Citaj(con, tx, "SELECT ID,CAST(UNKod AS nvarchar(50)) FROM dbo.VrstaRobeADR ORDER BY ID", s.UN, x => x.Trim());
            return s;
        }

        static void Citaj(SqlConnection con, SqlTransaction tx, string upit, Dictionary<string, int> mapa, Func<string, string> kljuc)
        {
            using (var cmd = Komanda(con, tx, upit))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    for (int i = 1; i < r.FieldCount; i++)
                    {
                        if (r.IsDBNull(i)) continue;
                        string k = kljuc(Convert.ToString(r.GetValue(i), CultureInfo.InvariantCulture));
                        if (!string.IsNullOrEmpty(k) && !mapa.ContainsKey(k)) mapa[k] = Convert.ToInt32(r.GetValue(0), CultureInfo.InvariantCulture);
                    }
        }

        #endregion

        #region Zaglavlje, prenos, brisanje

        // Vreme polaska i napomena TrainList-a; pravac, fajl i datumi uvoza i prenosa postavlja servis
        public static ZelTrainList SacuvajZaglavlje(ZelTrainList model)
        {
            if (model == null) throw new ArgumentNullException("model");
            var kopija = model.Kopija();
            return ZelTrainServis.Upis((con, tx) =>
            {
                var red = CitajZaglavlje(con, tx, kopija.Id, null, true);
                if (red == null) throw ZelTrainServis.Nestao();
                if (!ZelTrainServis.Isti(red.RowVersion, kopija.RowVersion)) throw ZelTrainServis.Izmenjen();
                string napomena = string.IsNullOrWhiteSpace(kopija.Napomena) ? null : kopija.Napomena.Trim();
                ZelTrainPravila.Duzina(napomena, "Napomena", 500);
                using (var cmd = Komanda(con, tx, "UPDATE dbo.ZelTrainListe SET VremePolaska=@vp,Napomena=@n,ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE ID=@id",
                    ZelDb.Param("@vp", SqlDbType.DateTime2, kopija.VremePolaska.HasValue ? (object)kopija.VremePolaska.Value : null), Tekst("@n", 500, napomena),
                    Tekst("@a", 50, ZelDb.Korisnik), Int("@id", red.Id)))
                    cmd.ExecuteNonQuery();
                return CitajZaglavlje(con, tx, red.Id, null, false);
            });
        }

        // Prenos zbirova na pravac (IzvorZbirova TRAINLIST); istorija Train-a TRAINLIST sa razlikama
        public static ZelTrainPravac PrenesiZbirove(int trainPravacId)
        {
            return ZelTrainServis.Upis((con, tx) =>
            {
                var v = CitajPrikaz(con, tx, trainPravacId, true);
                if (v.TrainList == null || v.Stavke.Count == 0) throw new InvalidOperationException("TrainList nema stavki.");
                var pravac = ZelTrainServis.CitajPravac(con, tx, trainPravacId, true);
                if (pravac == null) throw ZelTrainServis.Nestao();
                var pre = ZelTrainServis.SnimakRobe(con, tx, pravac, true);
                var prenos = ZelTrainListPravila.Prenos(v.Stavke);
                pravac.NetoT = prenos.NetoT; pravac.TaraT = prenos.TaraT; pravac.BrutoT = prenos.BrutoT; pravac.BrojKola = prenos.BrojKola; pravac.DuzinaM = prenos.DuzinaM;
                pravac.NHMID = prenos.NHMID ?? pravac.NHMID; pravac.SerijaVagonaID = prenos.SerijaVagonaID ?? pravac.SerijaVagonaID; pravac.OMBroj = prenos.OMBroj ?? pravac.OMBroj;
                pravac.IzvorZbirova = ZelTrainPravila.TrainList; pravac.TrainListID = v.TrainList.Id;
                var t = new ZelTrain { Pravci = new List<ZelTrainPravac> { pravac } };
                ZelTrainPravila.ProveriOpsege(t);
                ZelTrainServis.UpisiPravac(con, tx, pravac);
                using (var cmd = Komanda(con, tx, "UPDATE dbo.ZelTrainListe SET ZbiroviPreneti=SYSDATETIME(),ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE ID=@id",
                    Tekst("@a", 50, ZelDb.Korisnik), Int("@id", v.TrainList.Id)))
                    cmd.ExecuteNonQuery();
                var posle = ZelTrainServis.CitajPravac(con, tx, trainPravacId, false);
                string razlike = ZelTrainPravila.Razlike(pre, ZelTrainServis.SnimakRobe(con, tx, posle, true));
                ZelTrainServis.Log(con, tx, v.TrainID, ZelTrainPravila.TrainList, string.Format(CultureInfo.InvariantCulture,
                    "Pravac {0}: zbirovi preneti iz TrainList-a ({1} stavki)", v.Pravac, v.Stavke.Count) + (razlike == null ? "" : ": " + razlike));
                return posle;
            });
        }

        // Briše TrainList sa stavkama; pravac zadržava zbirove kao ručne. Istorija Train-a TRAINLIST.
        public static void Obrisi(int trainListId, byte[] rowVersion)
        {
            ZelTrainServis.Upis((con, tx) =>
            {
                var red = CitajZaglavlje(con, tx, trainListId, null, true);
                if (red == null) throw ZelTrainServis.Nestao();
                if (!ZelTrainServis.Isti(red.RowVersion, rowVersion)) throw ZelTrainServis.Izmenjen();
                ProveriBezTeretnice(con, tx, red.Id);
                int broj = ObrisiStavke(con, tx, red.Id);
                // Pravac zadržava prenete zbirove kao ručne (veza na TrainList nestaje).
                using (var cmd = Komanda(con, tx, "UPDATE dbo.ZelTrainPravci SET TrainListID=NULL,IzvorZbirova=N'RUCNO',ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE TrainListID=@id",
                    Tekst("@a", 50, ZelDb.Korisnik), Int("@id", red.Id)))
                    cmd.ExecuteNonQuery();
                using (var cmd = Komanda(con, tx, "DELETE dbo.ZelTrainListe WHERE ID=@id AND RowVersion=@v", Int("@id", red.Id), new SqlParameter("@v", SqlDbType.Binary, 8) { Value = red.RowVersion }))
                    if (cmd.ExecuteNonQuery() != 1) throw ZelTrainServis.Izmenjen();
                int trainId; byte pravac;
                TrainOd(con, tx, red.TrainPravacID, out trainId, out pravac);
                ZelTrainServis.Log(con, tx, trainId, ZelTrainPravila.TrainList, string.Format(CultureInfo.InvariantCulture, "Pravac {0}: TrainList obrisan ({1} stavki)", pravac, broj));
                return 0;
            });
        }

        // Briše stavke (liste se brišu kaskadno); pravac koji je preneo zbirove ostaje, uz vezu na zaglavlje
        static int ObrisiStavke(SqlConnection con, SqlTransaction tx, int listId)
        {
            using (var cmd = Komanda(con, tx, "DELETE FROM dbo.ZelTrainListeStavke WHERE TrainListID=@id", Int("@id", listId)))
                return cmd.ExecuteNonQuery();
        }

        // 103: TrainList čije su stavke prenete u teretnicu se ne menja (stavke teretnice nastale prenosom ostaju tačne)
        public static void ProveriBezTeretnice(SqlConnection con, SqlTransaction tx, int listId)
        {
            if (ZelTrainServis.Broj(con, tx, "SELECT CASE WHEN OBJECT_ID(N'dbo.ZelTeretnice',N'U') IS NULL THEN 0 ELSE 1 END") == 0) return;
            if (ZelTrainServis.Broj(con, tx, "SELECT COUNT(*) FROM dbo.ZelTeretnice WHERE TrainListID=@id", Int("@id", listId)) > 0)
                throw new InvalidOperationException("Stavke TrainList-a su prenete u teretnicu; prvo obrišite tu teretnicu.");
        }

        // Train i broj pravca (1 ili 2) za pravac
        public static void TrainOd(SqlConnection con, SqlTransaction tx, int pravacId, out int trainId, out byte pravac)
        {
            using (var cmd = Komanda(con, tx, "SELECT TrainID,Pravac FROM dbo.ZelTrainPravci WHERE ID=@id", Int("@id", pravacId)))
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read()) throw ZelTrainServis.Nestao();
                trainId = r.GetInt32(0); pravac = r.GetByte(1);
            }
        }

        #endregion
    }
}
