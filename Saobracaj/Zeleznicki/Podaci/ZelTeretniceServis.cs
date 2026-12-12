using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Podaci
{
    // Teretnice, prenos Amtegra SqlZelTeretniceService (103). Zaglavlje i stavke u jednoj transakciji (RowVersion); nova je FO sa datumom servera;
    // RE se ne menja (servis i okidači u bazi). Svaka promena stavki menja i zaglavlje (RowVersion), da otvorena forma ne prepiše stavke dodate prenosom
    // ili kopiranjem. Prenos iz TrainList-a, zaključenje i brisanje pišu istoriju Train-a (TERETNICA). Korisnik u CreatedBy/ModifiedBy i istoriji je
    // korisnik prijavljen u program. Amtegra audit log, tenant i prava se ne prenose.
    public static class ZelTeretniceServis
    {
        static SqlParameter Int(string ime, int? v) { return ZelTrainServis.Int(ime, v); }
        static SqlParameter Tekst(string ime, int n, string v) { return ZelTrainServis.Tekst(ime, n, v); }
        static SqlParameter Dec(string ime, decimal? v, byte skala) { return ZelTrainServis.Dec(ime, v, skala); }
        static SqlParameter Verzija(byte[] v) { return new SqlParameter("@v", SqlDbType.Binary, 8) { Value = (object)v ?? DBNull.Value }; }
        static SqlCommand Komanda(SqlConnection con, SqlTransaction tx, string upit, params SqlParameter[] p) { return ZelTrainServis.Komanda(con, tx, upit, p); }

        // Poruke za ograničenja i okidače tabela teretnica (Amtegra Constraint.*); ostalo kao za Train
        static readonly string[][] PorukeOgranicenja =
        {
            new[] { "CK_ZelTeretniceStavke_Vrednosti", "Redni broj mora biti veći od nule, broj kola obavezan, a mase i dužina ne mogu biti negativne." },
            new[] { "CK_ZelTeretnice_Status", "Status teretnice je FO ili RE." },
            new[] { "CK_ZelTeretnice_Zakljucenje", "Datum zaključenja postoji samo kod zaključene teretnice." },
            new[] { "CK_ZelTeretnice_Vreme", ZelTeretnicePravila.VremeDoPreOd },
            new[] { "FK_ZelTeretnice_Stanica", "Izabrana stanica ne postoji ili nije aktivna." },
            new[] { "FK_ZelTeretniceStavke_Uvrstena", "Izabrana stanica ne postoji ili nije aktivna." },
            new[] { "FK_ZelTeretniceStavke_Otkacena", "Izabrana stanica ne postoji ili nije aktivna." },
            new[] { "FK_ZelTeretniceStavke_Otpravna", "Izabrana stanica ne postoji ili nije aktivna." },
            new[] { "FK_ZelTeretniceStavke_Uputna", "Izabrana stanica ne postoji ili nije aktivna." },
            new[] { "FK_ZelTeretniceStavke_Uvozna", "Izabrana stanica ne postoji ili nije aktivna." },
            new[] { "FK_ZelTeretniceStavke_Izvozna", "Izabrana stanica ne postoji ili nije aktivna." },
            new[] { "Zaključena teretnica (RE)", ZelTeretnicePravila.Zakljucana },
            new[] { "Stavke zaključene teretnice (RE)", ZelTeretnicePravila.Zakljucana }
        };

        // Tekst greške za korisnika (ograničenja i okidači teretnica prevedeni, ostalo kao za Train)
        public static string Poruka(Exception ex)
        {
            var sql = ex as SqlException;
            if (sql != null)
                foreach (var par in PorukeOgranicenja)
                    if (sql.Message.IndexOf(par[0], StringComparison.OrdinalIgnoreCase) >= 0) return par[1];
            return ZelTrainServis.Poruka(ex);
        }

        #region Pregled

        // Teretnice (najnovije prve) sa brojem kola i bruto masom, bez stavki
        public static List<ZelTeretnica> Teretnice()
        {
            using (var con = ZelDb.Otvori())
                return Citaj(con, null, null, false, false);
        }

        // Teretnica sa stavkama
        public static ZelTeretnica Teretnica(int id)
        {
            using (var con = ZelDb.Otvori())
            {
                var t = Citaj(con, null, id, false, true).SingleOrDefault();
                if (t == null) throw ZelTrainServis.Nestao();
                return t;
            }
        }

        // TrainList-ovi sa stavkama za prenos (uz broj postojećih teretnica), najnoviji prvi
        public static List<ZelTrainListZaTeretnicu> TrainListZaPrenos()
        {
            var lista = new List<ZelTrainListZaTeretnicu>();
            foreach (DataRow r in ZelDb.Tabela(@"SELECT l.ID,t.ID AS TrainID,t.IzvorniID,p.Pravac,so.Naziv AS Od,sd.Naziv AS Do,
(SELECT COUNT(DISTINCT s.PozicijaKola) FROM dbo.ZelTrainListeStavke s WHERE s.TrainListID=l.ID) AS Kola,(SELECT COUNT(*) FROM dbo.ZelTeretnice r WHERE r.TrainListID=l.ID) AS Teretnica
FROM dbo.ZelTrainListe l JOIN dbo.ZelTrainPravci p ON p.ID=l.TrainPravacID JOIN dbo.ZelTrain t ON t.ID=p.TrainID
JOIN dbo.ZelStanice so ON so.ID=p.OdStaniceID JOIN dbo.ZelStanice sd ON sd.ID=p.DoStaniceID
WHERE EXISTS(SELECT 1 FROM dbo.ZelTrainListeStavke s WHERE s.TrainListID=l.ID) ORDER BY l.ID DESC").Rows)
                lista.Add(new ZelTrainListZaTeretnicu
                {
                    TrainListID = (int)r["ID"], TrainID = (int)r["TrainID"], Pravac = (byte)r["Pravac"],
                    TrainBroj = new ZelTrain { Id = (int)r["TrainID"], IzvorniID = r["IzvorniID"] == DBNull.Value ? (int?)null : (int)r["IzvorniID"] }.BrojText,
                    Relacija = Convert.ToString(r["Od"]).Trim() + " → " + Convert.ToString(r["Do"]).Trim(), BrojKola = (int)r["Kola"], Teretnica = (int)r["Teretnica"]
                });
            return lista;
        }

        // Predlog za kola: poslednja stavka istih kola (serija, osovine, dužina, tara, P, ručna kočnica), inače serija iz šifarnika po brojčanoj seriji; null kad nema
        public static ZelTeretnicaStavka Predlog(string brojKola)
        {
            string broj = ZelTeretnicePravila.NormalizujBrojKola(brojKola);
            if (broj.Length == 0) return null;
            using (var con = ZelDb.Otvori())
            {
                using (var cmd = Komanda(con, null, "SELECT TOP 1 Serija,BrojOsovina,DuzinaM,TaraT,KocnaP,RucnaKocnicaT FROM dbo.ZelTeretniceStavke WHERE BrojKola=@b ORDER BY ID DESC", Tekst("@b", 20, broj)))
                using (var r = cmd.ExecuteReader())
                    if (r.Read())
                        return new ZelTeretnicaStavka
                        {
                            BrojKola = broj, Serija = r.IsDBNull(0) ? null : r.GetString(0), BrojOsovina = r.IsDBNull(1) ? (byte?)null : r.GetByte(1),
                            DuzinaM = r.IsDBNull(2) ? (decimal?)null : r.GetDecimal(2), TaraT = r.IsDBNull(3) ? (decimal?)null : r.GetDecimal(3),
                            KocnaP = r.IsDBNull(4) ? (decimal?)null : r.GetDecimal(4), RucnaKocnicaT = r.IsDBNull(5) ? (decimal?)null : r.GetDecimal(5)
                        };
                string serija = ZelTrainListPravila.BrojcanaSerija(broj);
                if (serija == null) return null;
                using (var cmd = Komanda(con, null, "SELECT Serija,BrojOsovina,DuzinaM,TaraKg FROM dbo.ZelSerijeVagona WHERE BrojcanaSerija=@s AND isActive=1",
                    new SqlParameter("@s", SqlDbType.Char, 4) { Value = serija }))
                using (var r = cmd.ExecuteReader())
                    if (r.Read())
                        return new ZelTeretnicaStavka
                        {
                            BrojKola = broj, Serija = ZelNazivi.Skrati(r.GetString(0).Trim(), 20), BrojOsovina = r.IsDBNull(1) ? (byte?)null : r.GetByte(1),
                            DuzinaM = r.IsDBNull(2) ? (decimal?)null : r.GetDecimal(2),
                            TaraT = r.IsDBNull(3) ? (decimal?)null : decimal.Round(r.GetDecimal(3) / 1000m, 3, MidpointRounding.AwayFromZero)
                        };
            }
            return null;
        }

        // Podaci za štampu (vrsta ZTR); referent je korisnik koji štampa
        public static ZelTeretnicaIzvestaj Izvestaj(int id)
        {
            using (var con = ZelDb.Otvori())
            {
                var t = Citaj(con, null, id, false, true).SingleOrDefault();
                if (t == null) throw ZelTrainServis.Nestao();
                return ZelTeretnicePravila.Izvestaj(t, NaziviStanica(con, null), ZelDb.Korisnik);
            }
        }

        #endregion

        #region Upis

        // Nova (FO, datum servera) ili izmenjena FO teretnica sa stavkama; nove stavke dobijaju RB na kraju, postojeće zadržavaju RB
        public static ZelTeretnica Sacuvaj(ZelTeretnica model)
        {
            if (model == null) throw new ArgumentNullException("model");
            var kopija = model.Kopija();
            var stavke = kopija.Stavke;
            ZelTeretnicePravila.Pripremi(stavke);
            return ZelTrainServis.Upis((con, tx) =>
            {
                ZelTeretnica red, staro = null;
                if (kopija.Id > 0)
                {
                    staro = Zakljucaj(con, tx, kopija.Id, kopija.RowVersion);
                    red = staro.Kopija();
                }
                // Nova teretnica: status FO i datum servera; veza na Train nastaje samo prenosom iz TrainList-a.
                else red = new ZelTeretnica { Status = ZelTeretnicePravila.Fo, Datum = Sat(con, tx) };
                ZelTeretnicePravila.ProveriDuzinuBrojaKola(stavke, staro == null ? null : staro.Stavke.Select(x => x.BrojKola));
                ProveriStanice(con, tx, new[] { kopija.StanicaOdID, kopija.StanicaDoID, kopija.StanicaPopisaID },
                    staro == null ? new int?[3] : new[] { staro.StanicaOdID, staro.StanicaDoID, staro.StanicaPopisaID });
                red.BrojVoza = Prazno(kopija.BrojVoza); red.BrojLista = Prazno(kopija.BrojLista);
                red.StanicaOdID = kopija.StanicaOdID; red.StanicaDoID = kopija.StanicaDoID; red.StanicaPopisaID = kopija.StanicaPopisaID;
                red.VremeOd = kopija.VremeOd; red.VremeDo = kopija.VremeDo;
                red.Prijemna = kopija.Prijemna; red.Predajna = kopija.Predajna; red.Prevozna = kopija.Prevozna; red.Carinska = kopija.Carinska;
                red.Napomena = Prazno(kopija.Napomena);
                if (red.VremeOd.HasValue && red.VremeDo.HasValue && red.VremeDo.Value < red.VremeOd.Value) throw new ArgumentException(ZelTeretnicePravila.VremeDoPreOd);
                ZelTeretnicePravila.ProveriOpsege(red);
                foreach (var s in stavke)
                {
                    var pre = staro == null ? null : staro.Stavke.FirstOrDefault(x => x.Id == s.Id);
                    if (s.Id > 0 && pre == null) throw ZelTrainServis.Izmenjen();
                    ProveriStanice(con, tx, new[] { s.OtpravnaID, s.UputnaID, s.UvrstenaID, s.OtkacenaID, s.UvoznaID, s.IzvoznaID },
                        pre == null ? new int?[6] : new[] { pre.OtpravnaID, pre.UputnaID, pre.UvrstenaID, pre.OtkacenaID, pre.UvoznaID, pre.IzvoznaID });
                }
                int id = UpisiZaglavlje(con, tx, red);
                UpisiStavke(con, tx, id, stavke, staro == null ? new List<ZelTeretnicaStavka>() : staro.Stavke);
                return Citaj(con, tx, id, false, true).Single();
            });
        }

        // Briše FO teretnicu sa stavkama; istorija Train-a kad je teretnica vezana za Train
        public static void Obrisi(int id, byte[] rowVersion)
        {
            ZelTrainServis.Upis((con, tx) =>
            {
                var red = Zakljucaj(con, tx, id, rowVersion);
                foreach (var s in red.Stavke)
                    using (var cmd = Komanda(con, tx, "DELETE dbo.ZelTeretniceStavke WHERE ID=@id AND RowVersion=@v", Int("@id", s.Id), Verzija(s.RowVersion)))
                        if (cmd.ExecuteNonQuery() != 1) throw ZelTrainServis.Izmenjen();
                using (var cmd = Komanda(con, tx, "DELETE dbo.ZelTeretnice WHERE ID=@id AND RowVersion=@v", Int("@id", red.Id), Verzija(red.RowVersion)))
                    if (cmd.ExecuteNonQuery() != 1) throw ZelTrainServis.Izmenjen();
                if (red.TrainID.HasValue)
                    ZelTrainServis.Log(con, tx, red.TrainID.Value, ZelTrainPravila.Teretnica, string.Format(CultureInfo.InvariantCulture, "Teretnica {0} obrisana ({1} kola)", red.Id, red.Stavke.Count));
                return 0;
            });
        }

        // Zaključuje teretnicu (RE); posle toga se ne menja
        public static ZelTeretnica Zakljuci(int id, byte[] rowVersion)
        {
            return ZelTrainServis.Upis((con, tx) =>
            {
                var red = Zakljucaj(con, tx, id, rowVersion);
                if (red.Stavke.Count == 0) throw new InvalidOperationException(ZelTeretnicePravila.Prazna);
                using (var cmd = Komanda(con, tx, "UPDATE dbo.ZelTeretnice SET Status=@s,DatumZakljucenja=CAST(SYSDATETIME() AS datetime2(0)),ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE ID=@id AND RowVersion=@v",
                    Tekst("@s", 2, ZelTeretnicePravila.Re), Tekst("@a", 50, ZelDb.Korisnik), Int("@id", id), Verzija(red.RowVersion)))
                    if (cmd.ExecuteNonQuery() != 1) throw ZelTrainServis.Izmenjen();
                var z = ZelTeretnicePravila.Zbirovi(red.Stavke);
                if (red.TrainID.HasValue)
                    ZelTrainServis.Log(con, tx, red.TrainID.Value, ZelTrainPravila.Teretnica, string.Format(CultureInfo.InvariantCulture, "Teretnica {0} zaključena ({1} kola, bruto {2} t)",
                        red.Id, z.BrojKola, ZelTrainPravila.Broj(z.BrutoT)));
                return Citaj(con, tx, id, false, true).Single();
            });
        }

        // Pomera stavku gore (-1) ili dole (+1): zamena RB sa susednom stavkom u jednoj naredbi
        public static ZelTeretnica Pomeri(int id, int stavkaId, int smer, byte[] rowVersion)
        {
            return ZelTrainServis.Upis((con, tx) =>
            {
                var red = Zakljucaj(con, tx, id, rowVersion);
                var redom = red.Stavke.OrderBy(x => x.RB).ToList();
                int i = redom.FindIndex(x => x.Id == stavkaId);
                if (i < 0) throw ZelTrainServis.Nestao();
                int j = i + (smer < 0 ? -1 : 1);
                if (j >= 0 && j < redom.Count)
                {
                    var a = redom[i]; var b = redom[j];
                    // Jedna naredba: jedinstven (TeretnicaID,RB) se proverava na kraju naredbe (staro UpdateTeretnicaRBUpDown).
                    using (var cmd = Komanda(con, tx, "UPDATE dbo.ZelTeretniceStavke SET RB=CASE WHEN ID=@a THEN @rbB ELSE @rbA END,ModifiedBy=@k,ModifiedAt=SYSDATETIME() WHERE TeretnicaID=@t AND ID IN(@a,@b)",
                        Int("@a", a.Id), Int("@b", b.Id), Int("@rbA", a.RB), Int("@rbB", b.RB), Tekst("@k", 50, ZelDb.Korisnik), Int("@t", id)))
                        if (cmd.ExecuteNonQuery() != 2) throw ZelTrainServis.Izmenjen();
                    Dodirni(con, tx, id);
                }
                return Citaj(con, tx, id, false, true).Single();
            });
        }

        // Prenos iz TrainList-a u novu teretnicu (zaglavlje iz pravca) ili u postojeću FO teretnicu
        public static ZelTeretnicaPrenos IzTrainList(int trainListId, int? teretnicaId)
        {
            return ZelTrainServis.Upis((con, tx) =>
            {
                int pravacId, trainId, od, @do; DateTime? etd, polazak; string om;
                using (var cmd = Komanda(con, tx, @"SELECT l.TrainPravacID,p.TrainID,p.OdStaniceID,p.DoStaniceID,t.ETD,l.VremePolaska,p.OMBroj FROM dbo.ZelTrainListe l WITH(UPDLOCK,HOLDLOCK)
JOIN dbo.ZelTrainPravci p ON p.ID=l.TrainPravacID JOIN dbo.ZelTrain t ON t.ID=p.TrainID WHERE l.ID=@id", Int("@id", trainListId)))
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) throw ZelTrainServis.Nestao();
                    pravacId = r.GetInt32(0); trainId = r.GetInt32(1); od = r.GetInt32(2); @do = r.GetInt32(3);
                    etd = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4); polazak = r.IsDBNull(5) ? (DateTime?)null : r.GetDateTime(5);
                    om = r.IsDBNull(6) ? null : r.GetString(6).Trim();
                }
                var stavkeListe = ZelTrainListServis.CitajPrikaz(con, tx, pravacId, true).Stavke;
                if (stavkeListe.Count == 0) throw new InvalidOperationException("TrainList nema stavki.");
                ZelTeretnica cilj;
                if (teretnicaId.HasValue)
                {
                    cilj = Citaj(con, tx, teretnicaId.Value, true, true).SingleOrDefault();
                    if (cilj == null) throw ZelTrainServis.Nestao();
                    if (!ZelTeretnicePravila.Izmenljiva(cilj.Status)) throw new InvalidOperationException(ZelTeretnicePravila.Zakljucana);
                }
                else
                {
                    // Zaglavlje iz pravca (staro dugme „Ubaci“): stanice od–do i popisa, vreme od = polazak TrainList-a ili ETD, napomena sa OM brojem.
                    var glava = new ZelTeretnica
                    {
                        Status = ZelTeretnicePravila.Fo, Datum = Sat(con, tx), StanicaOdID = od, StanicaDoID = @do, StanicaPopisaID = od, VremeOd = polazak ?? etd,
                        TrainID = trainId, TrainPravacID = pravacId, TrainListID = trainListId, Napomena = om == null ? null : ZelNazivi.Skrati("OM: " + om, 300)
                    };
                    cilj = Citaj(con, tx, UpisiZaglavlje(con, tx, glava), true, true).Single();
                }
                var preskoceno = new List<string>();
                var nove = ZelTeretnicePravila.IzTrainList(stavkeListe, cilj.Stavke.Select(x => x.BrojKola), pravacId, od, @do,
                    cilj.Stavke.Count == 0 ? 0 : cilj.Stavke.Max(x => x.RB), preskoceno);
                foreach (var s in nove)
                {
                    s.TeretnicaID = cilj.Id;
                    ZelTeretnicePravila.ProveriOpsege(s);
                    UpisiStavku(con, tx, s);
                }
                // Teretnica dobija vezu na TrainList i Train ako je još nema (postojeća ručna teretnica).
                using (var cmd = Komanda(con, tx, @"UPDATE dbo.ZelTeretnice SET TrainListID=ISNULL(TrainListID,@l),TrainPravacID=ISNULL(TrainPravacID,@p),TrainID=ISNULL(TrainID,@t),
ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE ID=@id", Int("@l", trainListId), Int("@p", pravacId), Int("@t", trainId), Tekst("@a", 50, ZelDb.Korisnik), Int("@id", cilj.Id)))
                    cmd.ExecuteNonQuery();
                ZelTrainServis.Log(con, tx, trainId, ZelTrainPravila.Teretnica, string.Format(CultureInfo.InvariantCulture, "Teretnica {0}: preneto {1} kola iz TrainList-a ({2} preskočeno)",
                    cilj.Id, nove.Count, preskoceno.Count));
                return new ZelTeretnicaPrenos { Teretnica = Citaj(con, tx, cilj.Id, false, true).Single(), Dodato = nove.Count, Preskoceno = preskoceno };
            });
        }

        // Kopira izabrane stavke u drugu FO teretnicu; kola koja tamo već postoje se preskaču
        public static ZelTeretnicaPrenos KopirajStavke(int izvorId, IList<int> stavkaIds, int ciljId)
        {
            return ZelTrainServis.Upis((con, tx) =>
            {
                if (izvorId == ciljId) throw new ArgumentException(ZelTeretnicePravila.IstaTeretnica);
                var izvor = Citaj(con, tx, izvorId, false, true).SingleOrDefault();
                if (izvor == null) throw ZelTrainServis.Nestao();
                var cilj = Citaj(con, tx, ciljId, true, true).SingleOrDefault();
                if (cilj == null) throw ZelTrainServis.Nestao();
                if (!ZelTeretnicePravila.Izmenljiva(cilj.Status)) throw new InvalidOperationException(ZelTeretnicePravila.Zakljucana);
                var ids = stavkaIds ?? new int[0];
                var izabrane = izvor.Stavke.Where(s => ids.Contains(s.Id)).OrderBy(s => s.RB).ToList();
                if (izabrane.Count == 0) throw new ArgumentException(ZelTeretnicePravila.NistaIzabrano);
                var postoje = new HashSet<string>(cilj.Stavke.Select(x => x.BrojKola), StringComparer.OrdinalIgnoreCase);
                int rb = cilj.Stavke.Count == 0 ? 0 : cilj.Stavke.Max(x => x.RB);
                var rezultat = new ZelTeretnicaPrenos();
                foreach (var s in izabrane)
                {
                    if (!postoje.Add(s.BrojKola)) { rezultat.Preskoceno.Add("kola " + s.BrojKolaText + " su već u teretnici"); continue; }
                    var c = ZelTeretnicePravila.Kopija(s, ++rb);
                    c.TeretnicaID = ciljId;
                    ZelTeretnicePravila.ProveriOpsege(c);
                    UpisiStavku(con, tx, c);
                    rezultat.Dodato++;
                }
                if (rezultat.Dodato > 0) Dodirni(con, tx, ciljId);
                rezultat.Teretnica = Citaj(con, tx, ciljId, false, true).Single();
                return rezultat;
            });
        }

        #endregion

        #region Pomoćne

        static string Prazno(string s) { return string.IsNullOrWhiteSpace(s) ? null : s.Trim(); }

        static DateTime Sat(SqlConnection con, SqlTransaction tx)
        {
            using (var cmd = Komanda(con, tx, "SELECT CAST(SYSDATETIME() AS datetime2(0))"))
                return (DateTime)cmd.ExecuteScalar();
        }

        // Teretnica za upis: zaključana u transakciji, ista verzija, FO
        static ZelTeretnica Zakljucaj(SqlConnection con, SqlTransaction tx, int id, byte[] rowVersion)
        {
            var red = Citaj(con, tx, id, true, true).SingleOrDefault();
            if (red == null) throw ZelTrainServis.Nestao();
            if (!ZelTrainServis.Isti(red.RowVersion, rowVersion)) throw ZelTrainServis.Izmenjen();
            if (!ZelTeretnicePravila.Izmenljiva(red.Status)) throw new InvalidOperationException(ZelTeretnicePravila.Zakljucana);
            return red;
        }

        // Nov izbor stanice mora biti aktivna stanica; postojeći (i neaktivan) ostaje
        static void ProveriStanice(SqlConnection con, SqlTransaction tx, int?[] izbor, int?[] staro)
        {
            for (int i = 0; i < izbor.Length; i++)
            {
                if (!izbor[i].HasValue || izbor[i] == staro[i]) continue;
                if (ZelTrainServis.Broj(con, tx, "SELECT COUNT(*) FROM dbo.ZelStanice WHERE ID=@id AND isActive=1", Int("@id", izbor[i])) == 0)
                    throw new ArgumentException("Izabrana stanica ne postoji ili nije aktivna.");
            }
        }

        // Promena stavki menja i RowVersion zaglavlja (forma otvorena pre toga ne može da prepiše stavke)
        static void Dodirni(SqlConnection con, SqlTransaction tx, int id)
        {
            using (var cmd = Komanda(con, tx, "UPDATE dbo.ZelTeretnice SET ModifiedBy=@a,ModifiedAt=SYSDATETIME() WHERE ID=@id", Tekst("@a", 50, ZelDb.Korisnik), Int("@id", id)))
                cmd.ExecuteNonQuery();
        }

        static int UpisiZaglavlje(SqlConnection con, SqlTransaction tx, ZelTeretnica t)
        {
            var p = new List<SqlParameter>
            {
                Tekst("@Status", 2, t.Status), ZelDb.Param("@Datum", SqlDbType.DateTime2, t.Datum), Tekst("@BrojVoza", 50, t.BrojVoza), Tekst("@BrojLista", 20, t.BrojLista),
                Int("@StanicaOdID", t.StanicaOdID), Int("@StanicaDoID", t.StanicaDoID), Int("@StanicaPopisaID", t.StanicaPopisaID),
                ZelDb.Param("@VremeOd", SqlDbType.DateTime2, t.VremeOd.HasValue ? (object)t.VremeOd.Value : null),
                ZelDb.Param("@VremeDo", SqlDbType.DateTime2, t.VremeDo.HasValue ? (object)t.VremeDo.Value : null),
                ZelDb.Param("@Prijemna", SqlDbType.Bit, t.Prijemna), ZelDb.Param("@Predajna", SqlDbType.Bit, t.Predajna), ZelDb.Param("@Prevozna", SqlDbType.Bit, t.Prevozna),
                ZelDb.Param("@Carinska", SqlDbType.Bit, t.Carinska), Int("@TrainID", t.TrainID), Int("@TrainPravacID", t.TrainPravacID), Int("@TrainListID", t.TrainListID),
                Tekst("@Napomena", 300, t.Napomena), ZelDb.Param("@DatumZakljucenja", SqlDbType.DateTime2, t.DatumZakljucenja.HasValue ? (object)t.DatumZakljucenja.Value : null)
            };
            return Upisi(con, tx, "ZelTeretnice", t.Id, null, p);
        }

        static int UpisiStavku(SqlConnection con, SqlTransaction tx, ZelTeretnicaStavka s)
        {
            var p = new List<SqlParameter>
            {
                Int("@TeretnicaID", s.TeretnicaID), Int("@RB", s.RB), Int("@TrainPravacID", s.TrainPravacID), Tekst("@BrojKola", 20, s.BrojKola),
                ZelDb.Param("@BrojKolaIspravan", SqlDbType.Bit, s.BrojKolaIspravan), Tekst("@Serija", 20, s.Serija),
                ZelDb.Param("@BrojOsovina", SqlDbType.TinyInt, s.BrojOsovina.HasValue ? (object)s.BrojOsovina.Value : null),
                new SqlParameter("@DuzinaM", SqlDbType.Decimal) { Precision = 10, Scale = 2, Value = s.DuzinaM.HasValue ? (object)s.DuzinaM.Value : DBNull.Value },
                Dec("@TaraT", s.TaraT, 3), Dec("@NetoT", s.NetoT, 3), Dec("@KocnaG", s.KocnaG, 3), Dec("@KocnaP", s.KocnaP, 3), Dec("@KocnaR", s.KocnaR, 3),
                Dec("@KocnaRR", s.KocnaRR, 3), Dec("@RucnaKocnicaT", s.RucnaKocnicaT, 3), Tekst("@VRNP", 20, s.VRNP),
                Int("@UvrstenaID", s.UvrstenaID), Int("@OtkacenaID", s.OtkacenaID), Int("@OtpravnaID", s.OtpravnaID), Int("@UputnaID", s.UputnaID),
                Int("@UvoznaID", s.UvoznaID), Int("@IzvoznaID", s.IzvoznaID), Tekst("@Reon", 20, s.Reon), Tekst("@Primedba", 50, s.Primedba), Tekst("@RID", 30, s.RID),
                Tekst("@Dokument", 50, s.Dokument)
            };
            s.Id = Upisi(con, tx, "ZelTeretniceStavke", s.Id, s.RowVersion, p);
            return s.Id;
        }

        // INSERT (id 0) ili UPDATE; stavka se menja samo uz istu verziju
        static int Upisi(SqlConnection con, SqlTransaction tx, string tabela, int id, byte[] verzija, List<SqlParameter> p)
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
            if (verzija != null) p.Add(Verzija(verzija));
            using (var cmd = Komanda(con, tx, "UPDATE dbo." + tabela + " SET " + string.Join(",", kolone.Select(k => k + "=@" + k)) + ",ModifiedBy=@Korisnik,ModifiedAt=SYSDATETIME() WHERE ID=@ID"
                + (verzija != null ? " AND RowVersion=@v" : ""), p.ToArray()))
                if (cmd.ExecuteNonQuery() == 0) throw verzija != null ? ZelTrainServis.Izmenjen() : ZelTrainServis.Nestao();
            return id;
        }

        // Stavke kao skup: nestala se briše (prvo, zbog jedinstvenog broja kola), promenjena se menja uz RowVersion (RB ostaje), nova dobija RB na kraju
        static void UpisiStavke(SqlConnection con, SqlTransaction tx, int id, List<ZelTeretnicaStavka> stavke, List<ZelTeretnicaStavka> postojece)
        {
            foreach (var uklonjena in postojece.Where(x => stavke.All(s => s.Id != x.Id)))
                using (var cmd = Komanda(con, tx, "DELETE dbo.ZelTeretniceStavke WHERE ID=@id AND RowVersion=@v", Int("@id", uklonjena.Id), Verzija(uklonjena.RowVersion)))
                    if (cmd.ExecuteNonQuery() != 1) throw ZelTrainServis.Izmenjen();
            int rb = postojece.Count == 0 ? 0 : postojece.Max(x => x.RB);
            foreach (var s in stavke)
            {
                s.TeretnicaID = id;
                var pre = s.Id > 0 ? postojece.Single(x => x.Id == s.Id) : null;
                if (pre != null)
                {
                    if (!ZelTrainServis.Isti(pre.RowVersion, s.RowVersion)) throw ZelTrainServis.Izmenjen();
                    s.RB = pre.RB; s.TrainPravacID = pre.TrainPravacID;
                    if (!ZelTeretnicePravila.Promenjena(pre, s)) continue;
                }
                else { s.RB = ++rb; s.TrainPravacID = null; s.RowVersion = null; }
                ZelTeretnicePravila.ProveriOpsege(s);
                UpisiStavku(con, tx, s);
            }
        }

        static Dictionary<int, string> NaziviStanica(SqlConnection con, SqlTransaction tx)
        {
            var n = new Dictionary<int, string>();
            using (var cmd = Komanda(con, tx, "SELECT ID,Naziv FROM dbo.ZelStanice"))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) n[r.GetInt32(0)] = r.GetString(1).Trim();
            return n;
        }

        const string KoloneZaglavlja = "ID,Status,Datum,BrojVoza,BrojLista,StanicaOdID,StanicaDoID,StanicaPopisaID,VremeOd,VremeDo,Prijemna,Predajna,Prevozna,Carinska,TrainID,TrainPravacID,"
            + "TrainListID,Napomena,DatumZakljucenja,CreatedBy,CreatedAt,ModifiedBy,ModifiedAt,RowVersion";
        const string KoloneStavke = "ID,TeretnicaID,RB,TrainPravacID,BrojKola,BrojKolaIspravan,Serija,BrojOsovina,DuzinaM,TaraT,NetoT,KocnaG,KocnaP,KocnaR,KocnaRR,RucnaKocnicaT,VRNP,"
            + "UvrstenaID,OtkacenaID,OtpravnaID,UputnaID,UvoznaID,IzvoznaID,Reon,Primedba,RID,Dokument,CreatedBy,CreatedAt,ModifiedBy,ModifiedAt,RowVersion";

        static object V(IDataRecord r, string k) { object o = r[k]; return o == DBNull.Value ? null : o; }

        // Teretnice (samo jedna kad je dat ID) sa nazivima za prikaz; stavke samo uz „saStavkama“
        public static List<ZelTeretnica> Citaj(SqlConnection con, SqlTransaction tx, int? samo, bool zakljucaj, bool saStavkama)
        {
            string hint = zakljucaj ? " WITH(UPDLOCK,HOLDLOCK)" : "";
            var redovi = new List<ZelTeretnica>();
            using (var cmd = Komanda(con, tx, "SELECT " + KoloneZaglavlja + " FROM dbo.ZelTeretnice" + hint + " WHERE (@samo IS NULL OR ID=@samo) ORDER BY ID DESC", Int("@samo", samo)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    redovi.Add(new ZelTeretnica
                    {
                        Id = (int)r["ID"], Status = ((string)r["Status"]).Trim(), Datum = (DateTime)r["Datum"], BrojVoza = (string)V(r, "BrojVoza"), BrojLista = (string)V(r, "BrojLista"),
                        StanicaOdID = (int?)V(r, "StanicaOdID"), StanicaDoID = (int?)V(r, "StanicaDoID"), StanicaPopisaID = (int?)V(r, "StanicaPopisaID"),
                        VremeOd = (DateTime?)V(r, "VremeOd"), VremeDo = (DateTime?)V(r, "VremeDo"), Prijemna = (bool)r["Prijemna"], Predajna = (bool)r["Predajna"],
                        Prevozna = (bool)r["Prevozna"], Carinska = (bool)r["Carinska"], TrainID = (int?)V(r, "TrainID"), TrainPravacID = (int?)V(r, "TrainPravacID"),
                        TrainListID = (int?)V(r, "TrainListID"), Napomena = (string)V(r, "Napomena"), DatumZakljucenja = (DateTime?)V(r, "DatumZakljucenja"),
                        CreatedBy = (string)r["CreatedBy"], CreatedAt = (DateTime)r["CreatedAt"], ModifiedBy = (string)V(r, "ModifiedBy"), ModifiedAt = (DateTime?)V(r, "ModifiedAt"),
                        RowVersion = (byte[])r["RowVersion"]
                    });
            if (redovi.Count == 0) return redovi;
            var poId = redovi.ToDictionary(x => x.Id);
            var nazivi = NaziviStanica(con, tx);
            Func<int?, string> st = id => { string n; return id.HasValue && nazivi.TryGetValue(id.Value, out n) ? n : null; };
            if (saStavkama)
                using (var cmd = Komanda(con, tx, "SELECT " + KoloneStavke + " FROM dbo.ZelTeretniceStavke" + hint + " WHERE (@samo IS NULL OR TeretnicaID=@samo) ORDER BY TeretnicaID,RB", Int("@samo", samo)))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        var s = new ZelTeretnicaStavka
                        {
                            Id = (int)r["ID"], TeretnicaID = (int)r["TeretnicaID"], RB = (int)r["RB"], TrainPravacID = (int?)V(r, "TrainPravacID"), BrojKola = ((string)r["BrojKola"]).Trim(),
                            BrojKolaIspravan = (bool)r["BrojKolaIspravan"], Serija = (string)V(r, "Serija"), BrojOsovina = (byte?)V(r, "BrojOsovina"), DuzinaM = (decimal?)V(r, "DuzinaM"),
                            TaraT = (decimal?)V(r, "TaraT"), NetoT = (decimal?)V(r, "NetoT"), KocnaG = (decimal?)V(r, "KocnaG"), KocnaP = (decimal?)V(r, "KocnaP"),
                            KocnaR = (decimal?)V(r, "KocnaR"), KocnaRR = (decimal?)V(r, "KocnaRR"), RucnaKocnicaT = (decimal?)V(r, "RucnaKocnicaT"), VRNP = (string)V(r, "VRNP"),
                            UvrstenaID = (int?)V(r, "UvrstenaID"), OtkacenaID = (int?)V(r, "OtkacenaID"), OtpravnaID = (int?)V(r, "OtpravnaID"), UputnaID = (int?)V(r, "UputnaID"),
                            UvoznaID = (int?)V(r, "UvoznaID"), IzvoznaID = (int?)V(r, "IzvoznaID"), Reon = (string)V(r, "Reon"), Primedba = (string)V(r, "Primedba"),
                            RID = (string)V(r, "RID"), Dokument = (string)V(r, "Dokument"), CreatedBy = (string)r["CreatedBy"], CreatedAt = (DateTime)r["CreatedAt"],
                            ModifiedBy = (string)V(r, "ModifiedBy"), ModifiedAt = (DateTime?)V(r, "ModifiedAt"), RowVersion = (byte[])r["RowVersion"]
                        };
                        s.Otpravna = st(s.OtpravnaID); s.Uputna = st(s.UputnaID);
                        ZelTeretnica t;
                        if (poId.TryGetValue(s.TeretnicaID, out t)) t.Stavke.Add(s);
                    }
            using (var cmd = Komanda(con, tx, @"SELECT t.ID,tr.IzvorniID,p.Pravac,(SELECT COUNT(*) FROM dbo.ZelTeretniceStavke s WHERE s.TeretnicaID=t.ID),
(SELECT SUM(ISNULL(s.TaraT,0)+ISNULL(s.NetoT,0)) FROM dbo.ZelTeretniceStavke s WHERE s.TeretnicaID=t.ID) FROM dbo.ZelTeretnice t LEFT JOIN dbo.ZelTrain tr ON tr.ID=t.TrainID
LEFT JOIN dbo.ZelTrainPravci p ON p.ID=t.TrainPravacID WHERE (@samo IS NULL OR t.ID=@samo)", Int("@samo", samo)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    ZelTeretnica t;
                    if (!poId.TryGetValue(r.GetInt32(0), out t)) continue;
                    t.TrainBroj = t.TrainID.HasValue ? new ZelTrain { Id = t.TrainID.Value, IzvorniID = r.IsDBNull(1) ? (int?)null : r.GetInt32(1) }.BrojText : null;
                    t.Pravac = r.IsDBNull(2) ? (byte?)null : r.GetByte(2);
                    t.BrojKola = r.GetInt32(3);
                    t.BrutoT = r.IsDBNull(4) ? 0 : r.GetDecimal(4);
                }
            foreach (var t in redovi) { t.StanicaOd = st(t.StanicaOdID); t.StanicaDo = st(t.StanicaDoID); t.Korisnik = (t.CreatedBy ?? "").Trim(); }
            return redovi;
        }

        #endregion
    }
}
