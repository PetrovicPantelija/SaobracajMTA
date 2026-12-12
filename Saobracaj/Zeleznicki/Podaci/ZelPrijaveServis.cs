using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Podaci
{
    // Prijava i odjava mašinovođe na lokomotivu, prenos Amtegra SqlZelPrijaveService (104, 108 N-12). Zaposleni ima najviše jednu otvorenu prijavu;
    // odjava zatvara tu prijavu (lokomotiva iz prijave, vreme posle prijave); smena ne sme da se preklapa sa zatvorenom smenom istog zaposlenog.
    // Upis u serijalizovanoj transakciji sa RowVersion. Unos iz programa ima Izvor WEB; KlijentGuid sprečava duplikat sa uređaja.
    // Zaposleni su Delavci (DeSifra), lokomotive ZelLokomotive (Broj, Naziv, isActive). Bez audit loga (LogPromena) i prava po modulu.
    public static class ZelPrijaveServis
    {
        static SqlParameter Int(string ime, int? v) { return ZelTrainServis.Int(ime, v); }
        static SqlParameter Vreme(string ime, DateTime? v) { return ZelDb.Param(ime, SqlDbType.DateTime2, v.HasValue ? (object)v.Value : null); }
        static SqlParameter Verzija(byte[] v) { return new SqlParameter("@version", SqlDbType.Binary, 8) { Value = (object)v ?? DBNull.Value }; }

        // Poruke za ograničenja tabele (ostalo kao u Train-u)
        static readonly string[][] PorukeOgranicenja =
        {
            new[] { "UX_ZelPrijaveLokomotiva_Prijava", "Prijava već ima odjavu. Osvežite spisak." },
            new[] { "UX_ZelPrijaveLokomotiva_KlijentGuid", "Zapis sa uređaja je već upisan." },
            new[] { "CK_ZelPrijaveLokomotiva_Mesto", ZelPrijavePravila.Obavezno(ZelPrijavePravila.OznakaStanica) },
            new[] { "CK_ZelPrijaveLokomotiva_Gps", "GPS koordinate nisu u dozvoljenom opsegu." },
            new[] { "CK_ZelPrijaveLokomotiva_Vrsta", "Prijava nema vezu na prijavu, a odjava je mora imati." },
            new[] { "CK_ZelPrijaveLokomotiva_Izvor", "Izvor je Web ili Mobilni." },
            new[] { "FK_ZelPrijaveLokomotiva_Prijava", "Prijava ima odjavu; prvo obrišite odjavu." }
        };

        public static string Poruka(Exception ex)
        {
            var sql = ex as SqlException;
            if (sql != null)
                foreach (var par in PorukeOgranicenja)
                    if (sql.Message.IndexOf(par[0], StringComparison.OrdinalIgnoreCase) >= 0) return par[1];
            return ZelTrainServis.Poruka(ex);
        }

        #region Pregled

        /// <summary>Prijave i odjave (najnovije prve); uz „samo otvorene“ samo prijave bez odjave. Period po vremenu prijave/odjave (prazno = poslednjih 500).</summary>
        public static List<ZelPrijava> Prijave(bool samoOtvorene, DateTime? od, DateTime? @do)
        {
            using (var con = ZelDb.Otvori())
                return Citaj(con, null, null, samoOtvorene, od, @do, false, false);
        }

        public static ZelPrijava Prijava(int id)
        {
            using (var con = ZelDb.Otvori())
            {
                var red = Citaj(con, null, id, false, null, null, false, false).SingleOrDefault();
                if (red == null) throw ZelTrainServis.Nestao();
                return red;
            }
        }

        /// <summary>Lokomotive za izbor (aktivne se nude; neaktivna postojeća ostaje).</summary>
        public static List<ZelLokomotivaIzbor> Lokomotive()
        {
            var lista = new List<ZelLokomotivaIzbor>();
            foreach (DataRow r in ZelDb.Tabela("SELECT ID, ISNULL(Broj, N'#' + CAST(ID AS nvarchar(10))) AS Broj, ISNULL(Naziv, N'') AS Naziv, isActive FROM dbo.ZelLokomotive ORDER BY Broj").Rows)
                lista.Add(new ZelLokomotivaIzbor { Id = (int)r["ID"], Broj = Convert.ToString(r["Broj"]).Trim(), Naziv = Convert.ToString(r["Naziv"]).Trim(), Aktivna = Convert.ToBoolean(r["isActive"]) });
            return lista;
        }

        /// <summary>Zaposleni firme za izbor: ID, Naziv („šifra · prezime ime“), Aktivan.</summary>
        public static DataTable Zaposleni()
        {
            return ZelDb.Tabela("SELECT DeSifra AS ID, CAST(DeSifra AS nvarchar(10)) + N' · ' + RTRIM(ISNULL(DePriimek, N'')) + N' ' + RTRIM(ISNULL(DeIme, N'')) AS Naziv, CAST(1 AS bit) AS Aktivan "
                                + "FROM dbo.Delavci ORDER BY DePriimek, DeIme");
        }

        /// <summary>Parovi prijava–odjava u periodu i otvorene prijave (analiza).</summary>
        public static List<ZelPrijavaPar> Parovi(DateTime? od, DateTime? @do)
        {
            // Prijave pre kraja perioda, sa svojim odjavama; otvorene prijave su uvek u spisku (staro: zelene).
            using (var con = ZelDb.Otvori())
                return ZelPrijavePravila.Parovi(Citaj(con, null, null, false, null, @do, false, true), od, @do);
        }

        #endregion

        #region Upis

        /// <summary>Nova prijava (zaposleni bez otvorene prijave) ili nova odjava (zatvara otvorenu prijavu zaposlenog, lokomotiva iz prijave), ili izmena.</summary>
        public static ZelPrijava Sacuvaj(ZelPrijava model)
        {
            if (model == null) throw new ArgumentNullException("model");
            var kopija = model.Kopija();
            return ZelTrainServis.Upis((con, tx) =>
            {
                DateTime sada;
                using (var cmd = ZelTrainServis.Komanda(con, tx, "SELECT CAST(SYSDATETIME() AS datetime2(0))"))
                    sada = (DateTime)cmd.ExecuteScalar();
                kopija.Vreme = ZelPrijavePravila.Vreme(kopija.Vreme, sada);
                ZelPrijava red;
                ZelPrijava staro = null;
                if (kopija.Id > 0)
                {
                    staro = Citaj(con, tx, kopija.Id, false, null, null, true, false).SingleOrDefault();
                    if (staro == null) throw ZelTrainServis.Nestao();
                    if (!ZelTrainServis.Isti(staro.RowVersion, kopija.RowVersion)) throw ZelTrainServis.Izmenjen();
                    red = staro.Kopija();
                    // Zaposleni i lokomotiva prijave menjaju se samo dok nema odjave; odjava ih uvek nasleđuje od prijave.
                    if (staro.Vrsta == ZelPrijavePravila.Prijava && !staro.OdjavaID.HasValue) { red.ZaposleniID = kopija.ZaposleniID; red.LokomotivaID = kopija.LokomotivaID; }
                    else if (kopija.ZaposleniID != staro.ZaposleniID || kopija.LokomotivaID != staro.LokomotivaID)
                        throw new InvalidOperationException("Zaposleni i lokomotiva se ne menjaju posle odjave.");
                }
                else
                {
                    // Ponovno slanje sa uređaja (isti KlijentGuid) vraća već upisan red, bez duplikata.
                    if (kopija.KlijentGuid.HasValue)
                    {
                        object postoji;
                        using (var cmd = ZelTrainServis.Komanda(con, tx, "SELECT ID FROM dbo.ZelPrijaveLokomotiva WHERE KlijentGuid=@g",
                            new SqlParameter("@g", SqlDbType.UniqueIdentifier) { Value = kopija.KlijentGuid.Value }))
                            postoji = cmd.ExecuteScalar();
                        if (postoji is int) return Citaj(con, tx, (int)postoji, false, null, null, false, false).Single();
                    }
                    red = new ZelPrijava
                    {
                        Vrsta = kopija.Vrsta == ZelPrijavePravila.Odjava ? ZelPrijavePravila.Odjava : ZelPrijavePravila.Prijava, ZaposleniID = kopija.ZaposleniID, LokomotivaID = kopija.LokomotivaID,
                        Izvor = kopija.Izvor == ZelPrijavePravila.Mobilni ? ZelPrijavePravila.Mobilni : ZelPrijavePravila.Web, KlijentGuid = kopija.KlijentGuid, VremeUredjaja = kopija.VremeUredjaja,
                        GpsLat = kopija.GpsLat, GpsLon = kopija.GpsLon
                    };
                }
                red.Vreme = kopija.Vreme; red.StanicaID = kopija.StanicaID; red.TrainID = kopija.TrainID;
                red.Napomena = string.IsNullOrWhiteSpace(kopija.Napomena) ? null : kopija.Napomena.Trim();
                if (red.ZaposleniID <= 0) throw new ArgumentException(ZelPrijavePravila.Obavezno(ZelPrijavePravila.OznakaZaposleni));
                if (red.Izvor == ZelPrijavePravila.Web && !red.StanicaID.HasValue) throw new ArgumentException(ZelPrijavePravila.Obavezno(ZelPrijavePravila.OznakaStanica));
                ProveriIzbore(con, tx, red, staro);

                // Zaposleni ima najviše jednu otvorenu prijavu (staro: više prijava nego odjava).
                var otvorena = OtvorenaPrijava(con, tx, red.ZaposleniID);
                int sopstvena = red.Id;
                DateTime pocetak = red.Vreme;
                DateTime? kraj = staro == null ? null : staro.VremeOdjave;
                if (red.Vrsta == ZelPrijavePravila.Prijava)
                {
                    if ((staro == null || red.ZaposleniID != staro.ZaposleniID) && otvorena != null)
                        throw new InvalidOperationException("Zaposleni već ima otvorenu prijavu na lokomotivi " + (otvorena.Lokomotiva ?? "") + " od " + ZelPrijavePravila.Datum(otvorena.Vreme) + "; prvo ga odjavite.");
                    if (staro != null && staro.VremeOdjave.HasValue && red.Vreme > staro.VremeOdjave.Value)
                        throw new ArgumentException("Prijava ne može biti posle odjave (" + ZelPrijavePravila.Datum(staro.VremeOdjave.Value) + ").");
                    if (staro == null && red.LokomotivaID <= 0) throw new ArgumentException(ZelPrijavePravila.Obavezno(ZelPrijavePravila.OznakaLokomotiva));
                }
                else
                {
                    ZelPrijava prijava = staro != null ? Citaj(con, tx, staro.PrijavaID.Value, false, null, null, true, false).Single() : otvorena;
                    if (prijava == null) throw new InvalidOperationException("Zaposleni nema otvorenu prijavu.");
                    red.PrijavaID = prijava.Id; red.LokomotivaID = prijava.LokomotivaID; red.ZaposleniID = prijava.ZaposleniID;
                    sopstvena = prijava.Id; pocetak = prijava.Vreme; kraj = red.Vreme;
                    if (red.Vreme < prijava.Vreme) throw new ArgumentException("Odjava ne može biti pre prijave (" + ZelPrijavePravila.Datum(prijava.Vreme) + ").");
                }
                // 108 (N-12): smena (prijava–odjava, otvorena do daljnjeg) ne sme da se preklapa sa zatvorenom smenom istog zaposlenog. Lokomotiva se ne proverava (dvojna posada).
                string preklapanje = Preklapanje(con, tx, red.ZaposleniID, sopstvena, pocetak, kraj);
                if (preklapanje != null) throw new InvalidOperationException(preklapanje);
                ZelPrijavePravila.ProveriOpsege(red);
                int id = Upisi(con, tx, red);
                return Citaj(con, tx, id, false, null, null, false, false).Single();
            });
        }

        /// <summary>Brisanje; prijava sa odjavom se ne briše.</summary>
        public static void Obrisi(int id, byte[] rowVersion)
        {
            ZelTrainServis.Upis((con, tx) =>
            {
                var red = Citaj(con, tx, id, false, null, null, true, false).SingleOrDefault();
                if (red == null) throw ZelTrainServis.Nestao();
                if (!ZelTrainServis.Isti(red.RowVersion, rowVersion ?? new byte[0])) throw ZelTrainServis.Izmenjen();
                if (red.OdjavaID.HasValue) throw new InvalidOperationException("Prijava ima odjavu; prvo obrišite odjavu.");
                // Brisanje odjave ponovo otvara prijavu: nije dozvoljeno ako zaposleni u međuvremenu ima drugu otvorenu prijavu.
                if (red.Vrsta == ZelPrijavePravila.Odjava)
                {
                    var druga = OtvorenaPrijava(con, tx, red.ZaposleniID);
                    if (druga != null)
                        throw new InvalidOperationException("Odjava se ne briše: zaposleni već ima otvorenu prijavu na lokomotivi " + (druga.Lokomotiva ?? "") + " od " + ZelPrijavePravila.Datum(druga.Vreme) + ".");
                }
                using (var cmd = ZelTrainServis.Komanda(con, tx, "DELETE dbo.ZelPrijaveLokomotiva WHERE ID=@id AND RowVersion=@version", Int("@id", red.Id), Verzija(red.RowVersion)))
                    if (cmd.ExecuteNonQuery() != 1) throw ZelTrainServis.Izmenjen();
                return 0;
            });
        }

        #endregion

        #region Pomoćne

        static ZelPrijava OtvorenaPrijava(SqlConnection con, SqlTransaction tx, int zaposleni)
        {
            object id;
            using (var cmd = ZelTrainServis.Komanda(con, tx, @"SELECT TOP 1 p.ID FROM dbo.ZelPrijaveLokomotiva p WITH(UPDLOCK,HOLDLOCK) WHERE p.ZaposleniID=@z AND p.Vrsta=N'P'
AND NOT EXISTS(SELECT 1 FROM dbo.ZelPrijaveLokomotiva o WHERE o.PrijavaID=p.ID) ORDER BY p.Vreme DESC,p.ID DESC", Int("@z", zaposleni)))
                id = cmd.ExecuteScalar();
            return id is int ? Citaj(con, tx, (int)id, false, null, null, false, false).Single() : null;
        }

        // Zatvorena smena istog zaposlenog (osim sopstvene) koja se preklapa sa [pocetak, kraj); kraj null = smena je otvorena. Dodir granica je dozvoljen.
        static string Preklapanje(SqlConnection con, SqlTransaction tx, int zaposleni, int sopstvena, DateTime pocetak, DateTime? kraj)
        {
            using (var cmd = ZelTrainServis.Komanda(con, tx, @"SELECT TOP 1 ISNULL(l.Broj, N'#' + CAST(l.ID AS nvarchar(10))),p.Vreme,o.Vreme FROM dbo.ZelPrijaveLokomotiva p WITH(UPDLOCK,HOLDLOCK)
JOIN dbo.ZelPrijaveLokomotiva o ON o.PrijavaID=p.ID JOIN dbo.ZelLokomotive l ON l.ID=p.LokomotivaID
WHERE p.ZaposleniID=@z AND p.Vrsta=N'P' AND p.ID<>@self AND o.Vreme>@start AND (@end IS NULL OR p.Vreme<@end) ORDER BY p.Vreme",
                Int("@z", zaposleni), Int("@self", sopstvena), Vreme("@start", pocetak), Vreme("@end", kraj)))
            using (var r = cmd.ExecuteReader())
                return r.Read()
                    ? "Zaposleni već ima smenu u tom periodu (lokomotiva " + r.GetString(0).Trim() + ", " + ZelPrijavePravila.Datum(r.GetDateTime(1)) + " – " + ZelPrijavePravila.Datum(r.GetDateTime(2)) + ")."
                    : null;
        }

        // Nov izbor mora biti aktivan (lokomotiva, stanica) ili postojati (zaposleni, Train); postojeći ostaje.
        static void ProveriIzbore(SqlConnection con, SqlTransaction tx, ZelPrijava red, ZelPrijava staro)
        {
            Action<int?, int?, string, string> trazi = (v, pre, upit, poruka) =>
            {
                if (!v.HasValue || v == pre) return;
                if (ZelTrainServis.Broj(con, tx, upit, Int("@id", v)) == 0) throw new ArgumentException(poruka);
            };
            if (red.Vrsta == ZelPrijavePravila.Prijava)
                trazi(red.LokomotivaID, staro == null ? (int?)null : staro.LokomotivaID, "SELECT COUNT(*) FROM dbo.ZelLokomotive WHERE ID=@id AND isActive=1", "Izaberite aktivnu lokomotivu.");
            trazi(red.ZaposleniID, staro == null ? (int?)null : staro.ZaposleniID, "SELECT COUNT(*) FROM dbo.Delavci WHERE DeSifra=@id", "Zaposleni ne postoji u firmi.");
            trazi(red.StanicaID, staro == null ? null : staro.StanicaID, "SELECT COUNT(*) FROM dbo.ZelStanice WHERE ID=@id AND isActive=1", "Izabrana stanica ne postoji ili nije aktivna.");
            trazi(red.TrainID, staro == null ? null : staro.TrainID, "SELECT COUNT(*) FROM dbo.ZelTrain WHERE ID=@id", "Zapis više ne postoji. Osvežite spisak.");
        }

        // Nov red (INSERT) ili izmena (UPDATE uz RowVersion); vraća ID
        static int Upisi(SqlConnection con, SqlTransaction tx, ZelPrijava r)
        {
            var p = new List<SqlParameter>
            {
                ZelTrainServis.Tekst("@Vrsta", 1, r.Vrsta), Int("@LokomotivaID", r.LokomotivaID), Int("@ZaposleniID", r.ZaposleniID), Vreme("@Vreme", r.Vreme),
                Int("@StanicaID", r.StanicaID), Int("@TrainID", r.TrainID), Int("@PrijavaID", r.PrijavaID), ZelTrainServis.Tekst("@Napomena", 200, r.Napomena),
                ZelTrainServis.Tekst("@Izvor", 10, r.Izvor), new SqlParameter("@KlijentGuid", SqlDbType.UniqueIdentifier) { Value = r.KlijentGuid.HasValue ? (object)r.KlijentGuid.Value : DBNull.Value },
                Vreme("@VremeUredjaja", r.VremeUredjaja), ZelTrainServis.Dec("@GpsLat", r.GpsLat, 6), ZelTrainServis.Dec("@GpsLon", r.GpsLon, 6)
            };
            var kolone = p.Select(x => x.ParameterName.Substring(1)).ToList();
            p.Add(ZelTrainServis.Tekst("@Korisnik", 50, ZelDb.Korisnik));
            if (r.Id == 0)
            {
                using (var cmd = ZelTrainServis.Komanda(con, tx, "INSERT dbo.ZelPrijaveLokomotiva(" + string.Join(",", kolone) + ",CreatedBy) VALUES(" + string.Join(",", kolone.Select(k => "@" + k))
                    + ",@Korisnik); SELECT CAST(SCOPE_IDENTITY() AS int);", p.ToArray()))
                    return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
            p.Add(Int("@ID", r.Id));
            p.Add(Verzija(r.RowVersion));
            using (var cmd = ZelTrainServis.Komanda(con, tx, "UPDATE dbo.ZelPrijaveLokomotiva SET " + string.Join(",", kolone.Select(k => k + "=@" + k))
                + ",ModifiedBy=@Korisnik,ModifiedAt=SYSDATETIME() WHERE ID=@ID AND RowVersion=@version", p.ToArray()))
                if (cmd.ExecuteNonQuery() != 1) throw ZelTrainServis.Izmenjen();
            return r.Id;
        }

        static object V(IDataRecord r, int i) { return r.IsDBNull(i) ? null : r.GetValue(i); }

        static List<ZelPrijava> Citaj(SqlConnection con, SqlTransaction tx, int? samo, bool samoOtvorene, DateTime? od, DateTime? @do, bool zakljucaj, bool parovi)
        {
            // Spisak bez perioda: poslednjih 500 (staro: top 200); za parove: sve prijave pre kraja perioda i njihove odjave.
            string uslov = samo.HasValue ? " WHERE p.ID=@only"
                : samoOtvorene ? " WHERE p.Vrsta=N'P' AND NOT EXISTS(SELECT 1 FROM dbo.ZelPrijaveLokomotiva x WHERE x.PrijavaID=p.ID)"
                : parovi ? " WHERE (p.Vrsta=N'P' AND (@do IS NULL OR p.Vreme<@do)) OR (p.Vrsta=N'O' AND EXISTS(SELECT 1 FROM dbo.ZelPrijaveLokomotiva x WHERE x.ID=p.PrijavaID AND (@do IS NULL OR x.Vreme<@do)))"
                : " WHERE (@od IS NULL OR p.Vreme>=@od) AND (@do IS NULL OR p.Vreme<@do)";
            int top = !samo.HasValue && !samoOtvorene && !parovi && !od.HasValue && !@do.HasValue ? 500 : int.MaxValue;
            var redovi = new List<ZelPrijava>();
            using (var cmd = ZelTrainServis.Komanda(con, tx, @"SELECT TOP (@top) p.ID,p.Vrsta,p.LokomotivaID,p.ZaposleniID,p.Vreme,p.StanicaID,p.TrainID,p.PrijavaID,p.Napomena,p.Izvor,p.KlijentGuid,p.VremeUredjaja,p.GpsLat,p.GpsLon,
p.CreatedBy,p.CreatedAt,p.ModifiedBy,p.ModifiedAt,p.RowVersion,ISNULL(l.Broj,N'#'+CAST(l.ID AS nvarchar(10))),
CAST(z.DeSifra AS nvarchar(10))+N' · '+RTRIM(ISNULL(z.DePriimek,N''))+N' '+RTRIM(ISNULL(z.DeIme,N'')),st.Naziv,o.ID,o.Vreme
FROM dbo.ZelPrijaveLokomotiva p" + (zakljucaj ? " WITH(UPDLOCK,HOLDLOCK)" : "") + @" JOIN dbo.ZelLokomotive l ON l.ID=p.LokomotivaID
JOIN dbo.Delavci z ON z.DeSifra=p.ZaposleniID LEFT JOIN dbo.ZelStanice st ON st.ID=p.StanicaID LEFT JOIN dbo.ZelPrijaveLokomotiva o ON o.PrijavaID=p.ID" + uslov + " ORDER BY p.Vreme DESC,p.ID DESC",
                Int("@only", samo), Int("@top", top), Vreme("@od", od), Vreme("@do", @do)))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    redovi.Add(new ZelPrijava
                    {
                        Id = r.GetInt32(0), Vrsta = r.GetString(1).Trim(), LokomotivaID = r.GetInt32(2), ZaposleniID = r.GetInt32(3), Vreme = r.GetDateTime(4),
                        StanicaID = (int?)V(r, 5), TrainID = (int?)V(r, 6), PrijavaID = (int?)V(r, 7), Napomena = (string)V(r, 8), Izvor = r.GetString(9).Trim(),
                        KlijentGuid = (Guid?)V(r, 10), VremeUredjaja = (DateTime?)V(r, 11), GpsLat = (decimal?)V(r, 12), GpsLon = (decimal?)V(r, 13),
                        CreatedBy = (string)V(r, 14), CreatedAt = r.GetDateTime(15), ModifiedBy = (string)V(r, 16), ModifiedAt = (DateTime?)V(r, 17), RowVersion = (byte[])r[18],
                        Lokomotiva = r.GetString(19).Trim(), Zaposleni = r.GetString(20).Trim(), Stanica = r.IsDBNull(21) ? null : r.GetString(21).Trim(),
                        OdjavaID = (int?)V(r, 22), VremeOdjave = (DateTime?)V(r, 23)
                    });
            return redovi;
        }

        #endregion
    }
}
