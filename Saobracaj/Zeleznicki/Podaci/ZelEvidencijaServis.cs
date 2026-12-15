using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Podaci
{
    // Smene terenaca (Prijave terenaca) i cene rada za prikaz; prenos Amtegra SqlZelEvidencijaService (105).
    // Jedna otvorena smena po zaposlenom (servis i UX_ZelSmene_Otvorena), smene istog zaposlenog se ne preklapaju (F-03),
    // vreme najviše 15 minuta posle sata servera. Svaki upis: serijalizovana transakcija i RowVersion. Zaposleni su Leget Delavci.
    // Vrste aktivnosti, grupe i cene rada se unose u šifarnicima (ZelSifarnici).
    public static class ZelEvidencijaServis
    {
        // Naziv zaposlenog za prikaz i zbir (šifra u zagradi: dva zaposlena istog imena ostaju odvojena)
        const string NazivZaposlenog = "RTRIM(ISNULL(DePriimek,N'')) + N' ' + RTRIM(ISNULL(DeIme,N'')) + N' (' + CAST(DeSifra AS nvarchar(12)) + N')'";

        const string Kolone = "ID,ZaposleniID,Prijava,Odjava,TrainID,Napomena,Izvor,KlijentGuid,VremeUredjaja,LatPrijave,LonPrijave,LatOdjave,LonOdjave,"
            + "CreatedBy,CreatedAt,ModifiedBy,ModifiedAt,RowVersion";

        static readonly string[][] PorukeOgranicenja =
        {
            new[] { "CK_ZelSmene_Odjava", ZelEvidencijaPravila.PorukaOdjavaPrePrijave },
            new[] { "CK_ZelSmene_Izvor", "Izvor je WEB ili MOBILNI." },
            new[] { "CK_ZelSmene_Gps", "GPS koordinate nisu ispravne." },
            new[] { "UX_ZelSmene_Otvorena", "Zaposleni već ima otvorenu smenu." },
            new[] { "UX_ZelSmene_KlijentGuid", "Ovaj zapis sa uređaja je već primljen." },
            new[] { "FK_ZelSmene_Zaposleni", ZelEvidencijaPravila.PorukaZaposleniNePostoji },
            new[] { "FK_ZelSmene_Train", "Zapis više ne postoji. Osvežite spisak." }
        };

        // Tekst greške za korisnika (ograničenja ZelSmene prevedena, ostalo kao Train)
        public static string Poruka(Exception ex)
        {
            var sql = ex as SqlException;
            if (sql != null)
                foreach (var par in PorukeOgranicenja)
                    if (sql.Message.IndexOf(par[0], StringComparison.OrdinalIgnoreCase) >= 0) return par[1];
            return ZelTrainServis.Poruka(ex);
        }

        static SqlParameter Int(string ime, int? v) { return ZelTrainServis.Int(ime, v); }

        #region Izbor

        // Zaposleni za izbor (Leget Delavci): ID, Naziv
        public static DataTable Zaposleni()
        {
            return ZelDb.Tabela("SELECT DeSifra AS ID, " + NazivZaposlenog + " AS Naziv FROM dbo.Delavci ORDER BY DePriimek, DeIme, DeSifra");
        }

        // Cene rada (sve; važeću za dan daje ZelEvidencijaPravila.CenaZa)
        public static List<ZelCenaRada> Cene(int? zaposleni = null)
        {
            var lista = new List<ZelCenaRada>();
            foreach (DataRow r in ZelDb.Tabela("SELECT c.ID,c.ZaposleniID,c.ObracunPoSatu,c.Cena,c.VaziOd,c.VaziDo,c.Napomena,c.isActive," + NazivZaposlenog.Replace("De", "d.De")
                + " AS Zaposleni FROM dbo.ZelCeneRada c LEFT JOIN dbo.Delavci d ON d.DeSifra=c.ZaposleniID WHERE (@z IS NULL OR c.ZaposleniID=@z) ORDER BY c.ID DESC", Int("@z", zaposleni)).Rows)
                lista.Add(new ZelCenaRada
                {
                    Id = (int)r["ID"], ZaposleniID = (int)r["ZaposleniID"], ObracunPoSatu = (bool)r["ObracunPoSatu"], Cena = (decimal)r["Cena"], VaziOd = (DateTime)r["VaziOd"],
                    VaziDo = r["VaziDo"] == DBNull.Value ? (DateTime?)null : (DateTime)r["VaziDo"], Napomena = r["Napomena"] as string, Aktivan = (bool)r["isActive"],
                    Zaposleni = r["Zaposleni"] as string
                });
            return lista;
        }

        #endregion

        #region Smene

        // Smene (najnovije prve): samo otvorene, period po prijavi (otvorene uvek) ili poslednjih 500
        public static List<ZelSmena> Smene(bool samoOtvorene, DateTime? od, DateTime? @do)
        {
            using (var con = ZelDb.Otvori())
                return Citaj(con, null, null, null, samoOtvorene, od, @do, false, null);
        }

        public static ZelSmena Smena(int id)
        {
            using (var con = ZelDb.Otvori())
            {
                var red = Citaj(con, null, id, null, false, null, null, false, null).SingleOrDefault();
                if (red == null) throw ZelTrainServis.Nestao();
                return red;
            }
        }

        // Nova smena (zaposleni bez otvorene smene), izmena ili odjava; smene istog zaposlenog se ne preklapaju
        public static ZelSmena Sacuvaj(ZelSmena model)
        {
            if (model == null) throw new ArgumentNullException("model");
            var kopija = model.Kopija();
            return ZelTrainServis.Upis((con, tx) =>
            {
                DateTime sada;
                using (var cmd = ZelTrainServis.Komanda(con, tx, "SELECT CAST(SYSDATETIME() AS datetime2(0))"))
                    sada = (DateTime)cmd.ExecuteScalar();
                kopija.Prijava = ZelEvidencijaPravila.Vreme(kopija.Prijava, sada);
                if (kopija.Odjava.HasValue)
                {
                    kopija.Odjava = ZelEvidencijaPravila.Vreme(kopija.Odjava.Value, sada);
                    if (kopija.Odjava < kopija.Prijava) throw new ArgumentException(ZelEvidencijaPravila.PorukaOdjavaPrePrijave);
                }
                ZelSmena red, staro = null;
                if (kopija.Id > 0)
                {
                    staro = Citaj(con, tx, kopija.Id, null, false, null, null, true, null).SingleOrDefault();
                    if (staro == null) throw ZelTrainServis.Nestao();
                    if (!ZelTrainServis.Isti(staro.RowVersion, kopija.RowVersion)) throw ZelTrainServis.Izmenjen();
                    red = staro.Kopija();
                    // GPS odjave šalje uređaj pri odjavi; forma ga ne menja.
                    if (!staro.Odjava.HasValue && kopija.Odjava.HasValue) { red.LatOdjave = kopija.LatOdjave; red.LonOdjave = kopija.LonOdjave; }
                }
                else
                {
                    // Ponovno slanje sa uređaja (isti KlijentGuid) vraća već upisan red, bez duplikata.
                    if (kopija.KlijentGuid.HasValue)
                    {
                        var postoji = Citaj(con, tx, null, kopija.KlijentGuid, false, null, null, false, null).SingleOrDefault();
                        if (postoji != null) return postoji;
                    }
                    red = new ZelSmena
                    {
                        Izvor = kopija.Izvor == ZelEvidencijaPravila.Mobilni ? ZelEvidencijaPravila.Mobilni : ZelEvidencijaPravila.Web, KlijentGuid = kopija.KlijentGuid,
                        VremeUredjaja = kopija.VremeUredjaja, LatPrijave = kopija.LatPrijave, LonPrijave = kopija.LonPrijave, LatOdjave = kopija.LatOdjave, LonOdjave = kopija.LonOdjave
                    };
                }
                red.ZaposleniID = kopija.ZaposleniID; red.Prijava = kopija.Prijava; red.Odjava = kopija.Odjava; red.TrainID = kopija.TrainID;
                red.Napomena = string.IsNullOrWhiteSpace(kopija.Napomena) ? null : kopija.Napomena.Trim();
                if (red.ZaposleniID <= 0) throw new ArgumentException(ZelEvidencijaPravila.Obavezno(ZelEvidencijaPravila.Zaposleni));
                if (red.ZaposleniID != (staro == null ? (int?)null : staro.ZaposleniID)
                    && ZelTrainServis.Broj(con, tx, "SELECT COUNT(*) FROM dbo.Delavci WHERE DeSifra=@id", Int("@id", red.ZaposleniID)) == 0)
                    throw new ArgumentException(ZelEvidencijaPravila.PorukaZaposleniNePostoji);
                if (red.TrainID.HasValue && red.TrainID != (staro == null ? null : staro.TrainID)
                    && ZelTrainServis.Broj(con, tx, "SELECT COUNT(*) FROM dbo.ZelTrain WHERE ID=@id", Int("@id", red.TrainID)) == 0)
                    throw ZelTrainServis.Nestao();
                // Jedna otvorena smena po zaposlenom i bez preklapanja sa drugim smenama istog zaposlenog (F-03).
                foreach (var drugi in Citaj(con, tx, null, null, false, null, null, true, red.ZaposleniID))
                {
                    if (drugi.Id == red.Id) continue;
                    if (!red.Odjava.HasValue && !drugi.Odjava.HasValue)
                        throw new InvalidOperationException(string.Format(ZelEvidencijaPravila.PorukaOtvorena, drugi.Prijava.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)));
                    if (ZelEvidencijaPravila.SmenePreklapaju(red.Prijava, red.Odjava, drugi.Prijava, drugi.Odjava, sada))
                        throw new ArgumentException(string.Format(ZelEvidencijaPravila.PorukaPreklapanje, drugi.Prijava.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),
                            drugi.Odjava.HasValue ? drugi.Odjava.Value.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) : "…"));
                }
                Proveri(red);
                int id = Upisi(con, tx, red);
                return Citaj(con, tx, id, null, false, null, null, false, null).Single();
            });
        }

        // Brisanje smene (uz potvrdu u formi); proverava RowVersion
        public static void Obrisi(int id, byte[] rowVersion)
        {
            ZelTrainServis.Upis((con, tx) =>
            {
                var red = Citaj(con, tx, id, null, false, null, null, true, null).SingleOrDefault();
                if (red == null) throw ZelTrainServis.Nestao();
                if (!ZelTrainServis.Isti(red.RowVersion, rowVersion ?? new byte[0])) throw ZelTrainServis.Izmenjen();
                using (var cmd = ZelTrainServis.Komanda(con, tx, "DELETE dbo.ZelSmene WHERE ID=@id AND RowVersion=@v", Int("@id", id),
                    new SqlParameter("@v", SqlDbType.Binary, 8) { Value = red.RowVersion }))
                    if (cmd.ExecuteNonQuery() != 1) throw ZelTrainServis.Izmenjen();
                return 0;
            });
        }

        // Provera dužine i opsega pre upisa (Amtegra Validate: StringLength 200, Range za GPS)
        static void Proveri(ZelSmena s)
        {
            if (s.Napomena != null && s.Napomena.Length > 200) throw new ArgumentException(ZelEvidencijaPravila.NajviseZnakova(ZelEvidencijaPravila.Napomena, 200));
            Action<decimal?, string, decimal> opseg = (v, ime, granica) =>
            {
                if (v.HasValue && (v.Value < -granica || v.Value > granica))
                    throw new ArgumentException("Polje " + ime + " mora biti između " + (-granica).ToString(CultureInfo.InvariantCulture) + " i " + granica.ToString(CultureInfo.InvariantCulture) + ".");
            };
            opseg(s.LatPrijave, "LatPrijave", 90); opseg(s.LonPrijave, "LonPrijave", 180); opseg(s.LatOdjave, "LatOdjave", 90); opseg(s.LonOdjave, "LonOdjave", 180);
        }

        static int Upisi(SqlConnection con, SqlTransaction tx, ZelSmena s)
        {
            Func<decimal?, string, SqlParameter> gps = (v, ime) => new SqlParameter(ime, SqlDbType.Decimal) { Precision = 9, Scale = 6, Value = v.HasValue ? (object)v.Value : DBNull.Value };
            var p = new List<SqlParameter>
            {
                Int("@ZaposleniID", s.ZaposleniID), ZelDb.Param("@Prijava", SqlDbType.DateTime2, s.Prijava),
                ZelDb.Param("@Odjava", SqlDbType.DateTime2, s.Odjava.HasValue ? (object)s.Odjava.Value : null), Int("@TrainID", s.TrainID),
                ZelTrainServis.Tekst("@Napomena", 200, s.Napomena), ZelTrainServis.Tekst("@Izvor", 10, s.Izvor),
                ZelDb.Param("@KlijentGuid", SqlDbType.UniqueIdentifier, s.KlijentGuid.HasValue ? (object)s.KlijentGuid.Value : null),
                ZelDb.Param("@VremeUredjaja", SqlDbType.DateTime2, s.VremeUredjaja.HasValue ? (object)s.VremeUredjaja.Value : null),
                gps(s.LatPrijave, "@LatPrijave"), gps(s.LonPrijave, "@LonPrijave"), gps(s.LatOdjave, "@LatOdjave"), gps(s.LonOdjave, "@LonOdjave")
            };
            var kolone = p.Select(x => x.ParameterName.Substring(1)).ToList();
            p.Add(ZelTrainServis.Tekst("@Korisnik", 50, ZelDb.Korisnik));
            if (s.Id == 0)
            {
                using (var cmd = ZelTrainServis.Komanda(con, tx, "INSERT dbo.ZelSmene(" + string.Join(",", kolone) + ",CreatedBy) VALUES(" + string.Join(",", kolone.Select(k => "@" + k))
                    + ",@Korisnik); SELECT CAST(SCOPE_IDENTITY() AS int);", p.ToArray()))
                    return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
            p.Add(Int("@ID", s.Id));
            p.Add(new SqlParameter("@RV", SqlDbType.Binary, 8) { Value = s.RowVersion });
            using (var cmd = ZelTrainServis.Komanda(con, tx, "UPDATE dbo.ZelSmene SET " + string.Join(",", kolone.Select(k => k + "=@" + k))
                + ",ModifiedBy=@Korisnik,ModifiedAt=SYSDATETIME() WHERE ID=@ID AND RowVersion=@RV", p.ToArray()))
                if (cmd.ExecuteNonQuery() != 1) throw ZelTrainServis.Izmenjen();
            return s.Id;
        }

        static object V(IDataRecord r, string k) { object o = r[k]; return o == DBNull.Value ? null : o; }

        // Čitanje smena; spisak bez perioda: poslednjih 500, sa periodom: smene čija je prijava u periodu i sve otvorene
        static List<ZelSmena> Citaj(SqlConnection con, SqlTransaction tx, int? samo, Guid? guid, bool samoOtvorene, DateTime? od, DateTime? @do, bool zakljucaj, int? zaposleni)
        {
            bool svi = !samo.HasValue && !guid.HasValue && !zaposleni.HasValue && !samoOtvorene && !od.HasValue && !@do.HasValue;
            var redovi = new List<ZelSmena>();
            using (var cmd = ZelTrainServis.Komanda(con, tx, "SELECT " + (svi ? "TOP (500) " : "") + Kolone + " FROM dbo.ZelSmene" + (zakljucaj ? " WITH(UPDLOCK,HOLDLOCK)" : "")
                + " WHERE (@samo IS NULL OR ID=@samo) AND (@g IS NULL OR KlijentGuid=@g) AND (@z IS NULL OR ZaposleniID=@z) AND (@otv=0 OR Odjava IS NULL)"
                + " AND (Odjava IS NULL OR ((@od IS NULL OR Prijava>=@od) AND (@do IS NULL OR Prijava<@do))) ORDER BY Prijava DESC,ID DESC",
                Int("@samo", samo), ZelDb.Param("@g", SqlDbType.UniqueIdentifier, guid.HasValue ? (object)guid.Value : null), Int("@z", zaposleni),
                ZelDb.Param("@otv", SqlDbType.Bit, samoOtvorene), ZelDb.Param("@od", SqlDbType.DateTime2, od.HasValue ? (object)od.Value : null),
                ZelDb.Param("@do", SqlDbType.DateTime2, @do.HasValue ? (object)@do.Value : null)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    redovi.Add(new ZelSmena
                    {
                        Id = (int)r["ID"], ZaposleniID = (int)r["ZaposleniID"], Prijava = (DateTime)r["Prijava"], Odjava = (DateTime?)V(r, "Odjava"), TrainID = (int?)V(r, "TrainID"),
                        Napomena = (string)V(r, "Napomena"), Izvor = ((string)r["Izvor"]).Trim(), KlijentGuid = (Guid?)V(r, "KlijentGuid"), VremeUredjaja = (DateTime?)V(r, "VremeUredjaja"),
                        LatPrijave = (decimal?)V(r, "LatPrijave"), LonPrijave = (decimal?)V(r, "LonPrijave"), LatOdjave = (decimal?)V(r, "LatOdjave"), LonOdjave = (decimal?)V(r, "LonOdjave"),
                        CreatedBy = (string)r["CreatedBy"], CreatedAt = (DateTime)r["CreatedAt"], ModifiedBy = (string)V(r, "ModifiedBy"), ModifiedAt = (DateTime?)V(r, "ModifiedAt"),
                        RowVersion = (byte[])r["RowVersion"]
                    });
            if (redovi.Count == 0) return redovi;
            var nazivi = new Dictionary<int, string>();
            var ids = redovi.Select(x => x.ZaposleniID).Distinct().ToList();
            using (var cmd = ZelTrainServis.Komanda(con, tx, "SELECT DeSifra, " + NazivZaposlenog + " FROM dbo.Delavci WHERE DeSifra IN (" + string.Join(",", ids.Select(x => x.ToString(CultureInfo.InvariantCulture))) + ")"))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) nazivi[Convert.ToInt32(r.GetValue(0), CultureInfo.InvariantCulture)] = r.GetString(1).Trim();
            foreach (var s in redovi)
            {
                string n;
                s.Zaposleni = nazivi.TryGetValue(s.ZaposleniID, out n) ? n : null;
            }
            return redovi;
        }

        #endregion
    }
}
