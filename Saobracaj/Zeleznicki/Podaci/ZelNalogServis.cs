using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Podaci
{
    // Nalog za prevoz: čitanje i upis (dbo.ZelNalozi i podtabele, SQL\Zeleznicki_Nalog_2026_12.sql). Zaglavlje i sve tri podtabele se čuvaju
    // u jednoj transakciji; podtabele se pri izmeni upisuju ponovo. Izmena i brisanje proveravaju RowVersion zaglavlja.
    public static class ZelNalogServis
    {
        static SqlParameter Int(string ime, int? v) { return ZelTrainServis.Int(ime, v); }
        static SqlCommand Komanda(SqlConnection con, SqlTransaction tx, string upit, params SqlParameter[] p) { return ZelTrainServis.Komanda(con, tx, upit, p); }

        static readonly string[][] PorukeOgranicenja =
        {
            new[] { "CK_ZelNalozi_Datumi", "Datum do ne može biti pre datuma od." },
            new[] { "UX_ZelNaloziLokomotive_Vucna", "Samo jedna lokomotiva može biti vučna." },
            new[] { "UQ_ZelNaloziLokomotive_Lokomotiva", "Lokomotiva je već na nalogu." },
            new[] { "FK_ZelNaloziTraseLokomotive_Lokomotiva", "Na trasi može da vozi samo lokomotiva sa istog naloga." },
            new[] { "FK_ZelNaloziLokomotive_Lokomotiva", "Izabrana lokomotiva više ne postoji." },
            new[] { "FK_ZelNaloziTrase_Trasa", "Izabrana trasa više ne postoji." },
            new[] { "FK_ZelNaloziOsoblje_Zaposleni", "Izabrani zaposleni više ne postoji." },
            new[] { "FK_ZelNalozi_Train", "Izabrani Train više ne postoji." }
        };

        public static string Poruka(Exception ex)
        {
            var sql = ex as SqlException;
            if (sql != null)
            {
                foreach (var par in PorukeOgranicenja)
                    if (sql.Message.IndexOf(par[0], StringComparison.OrdinalIgnoreCase) >= 0) return par[1];
                if (sql.Number == 208 && (sql.Message.IndexOf("ZelNalozi", StringComparison.OrdinalIgnoreCase) >= 0 || sql.Message.IndexOf("ZelRadnaMesta", StringComparison.OrdinalIgnoreCase) >= 0))
                    return "Tabele naloga za prevoz nisu napravljene u ovoj bazi (Zeleznicki\\SQL\\Zeleznicki_Nalog_2026_12.sql).";
            }
            return ZelTrainServis.Poruka(ex);
        }

        #region Izbori

        // Train-ovi za izbor: ID, InternaOznaka, Naziv („12 · oznaka · Šid → Niš · 23.12.2026. 08:00“), ETD, Stanica1ID, Stanica3ID, Zatvoren
        public static DataTable Trainovi()
        {
            var dt = ZelDb.Tabela(@"SELECT t.ID,t.IzvorniID,t.InternaOznaka,t.ETD,t.Stanica1ID,t.Stanica3ID,s.Zatvoren,s1.Naziv AS S1,s2.Naziv AS S2,s3.Naziv AS S3
FROM dbo.ZelTrain t JOIN dbo.ZelStatusiVozova s ON s.ID=t.StatusID JOIN dbo.ZelStanice s1 ON s1.ID=t.Stanica1ID
LEFT JOIN dbo.ZelStanice s2 ON s2.ID=t.Stanica2ID JOIN dbo.ZelStanice s3 ON s3.ID=t.Stanica3ID ORDER BY t.ID DESC");
            dt.Columns.Add("Naziv");
            foreach (DataRow r in dt.Rows)
                r["Naziv"] = BrojTraina((int)r["ID"], r["IzvorniID"]) + (r["InternaOznaka"] == DBNull.Value ? "" : " · " + r["InternaOznaka"]) + " · " + Relacija(r["S1"], r["S2"], r["S3"])
                    + (r["ETD"] == DBNull.Value ? "" : " · " + ZelNalogPravila.Datum((DateTime)r["ETD"]));
            return dt;
        }

        static string BrojTraina(int id, object izvorni)
        {
            return id.ToString(CultureInfo.InvariantCulture) + (izvorni == DBNull.Value ? "" : " (" + Convert.ToString(izvorni, CultureInfo.InvariantCulture) + ")");
        }

        static string Relacija(params object[] stanice)
        {
            return string.Join(" → ", stanice.Where(s => s != DBNull.Value).Select(s => Convert.ToString(s).Trim()));
        }

        // Radna mesta (aktivna), redom iz šifarnika
        public static DataTable RadnaMesta()
        {
            return ZelDb.Tabela("SELECT ID, Naziv, isActive AS Aktivan FROM dbo.ZelRadnaMesta ORDER BY ISNULL(Redosled,2147483647), Naziv");
        }

        // Trase za izbor: iz reda vožnje koji važi u periodu naloga i odobrene ad hoc trase
        public static List<ZelNalogTrasa> Trase(DateTime od, DateTime? @do)
        {
            var lista = new List<ZelNalogTrasa>();
            foreach (DataRow r in ZelDb.Tabela("SELECT " + KoloneTrase + @" FROM dbo.ZelTrase t LEFT JOIN dbo.ZelTraseVerzije v ON v.ID=t.VerzijaID
WHERE t.isActive=1 AND ((t.AdHoc=0 AND v.Status=N'VAZECA' AND v.VaziOd<=@do AND v.VaziDo>=@od)
 OR (t.AdHoc=1 AND t.AdHocStatus=N'ODOBRENA' AND (t.AdHocVaziOd IS NULL OR t.AdHocVaziOd<=@do) AND (t.AdHocVaziDo IS NULL OR t.AdHocVaziDo>=@od)))
ORDER BY t.BrojVoza,t.ID", ZelDb.Param("@od", SqlDbType.Date, od.Date), ZelDb.Param("@do", SqlDbType.Date, (@do ?? od).Date)).Rows)
                lista.Add(TrasaIzReda(r));
            return lista;
        }

        const string KoloneTrase = "t.ID AS TrasaID,t.BrojVoza,t.PocetnaNaziv,t.KrajnjaNaziv,t.VremePolaska,t.VremeDolaska,t.DanPlus";

        static ZelNalogTrasa TrasaIzReda(DataRow r)
        {
            byte plus = Convert.ToByte(r["DanPlus"]);
            return new ZelNalogTrasa
            {
                TrasaID = (int)r["TrasaID"], BrojVoza = Convert.ToString(r["BrojVoza"]).Trim(),
                Relacija = Convert.ToString(r["PocetnaNaziv"]).Trim() + " → " + Convert.ToString(r["KrajnjaNaziv"]).Trim(),
                Polazak = r["VremePolaska"] == DBNull.Value ? "" : ((TimeSpan)r["VremePolaska"]).ToString(@"hh\:mm"),
                Dolazak = r["VremeDolaska"] == DBNull.Value ? "" : ((TimeSpan)r["VremeDolaska"]).ToString(@"hh\:mm") + (plus > 0 ? " +" + plus.ToString(CultureInfo.InvariantCulture) : "")
            };
        }

        #endregion

        #region Pregled

        const string UpitZaglavlja = @"SELECT n.ID,n.TrainID,n.DatumOd,n.DatumDo,n.Napomena,n.CreatedBy,n.CreatedAt,n.ModifiedBy,n.ModifiedAt,n.RowVersion,
t.IzvorniID,t.InternaOznaka,s1.Naziv AS S1,s2.Naziv AS S2,s3.Naziv AS S3,
(SELECT l.Broj FROM dbo.ZelNaloziLokomotive nl JOIN dbo.ZelLokomotive l ON l.ID=nl.LokomotivaID WHERE nl.NalogID=n.ID AND nl.Vucna=1) AS Vucna
FROM dbo.ZelNalozi n JOIN dbo.ZelTrain t ON t.ID=n.TrainID JOIN dbo.ZelStanice s1 ON s1.ID=t.Stanica1ID
LEFT JOIN dbo.ZelStanice s2 ON s2.ID=t.Stanica2ID JOIN dbo.ZelStanice s3 ON s3.ID=t.Stanica3ID ";

        static ZelNalog Zaglavlje(DataRow r)
        {
            return new ZelNalog
            {
                Id = (int)r["ID"], TrainID = (int)r["TrainID"], DatumOd = (DateTime)r["DatumOd"], DatumDo = r["DatumDo"] as DateTime?, Napomena = r["Napomena"] as string,
                CreatedBy = (string)r["CreatedBy"], CreatedAt = (DateTime)r["CreatedAt"], ModifiedBy = r["ModifiedBy"] as string, ModifiedAt = r["ModifiedAt"] as DateTime?,
                RowVersion = (byte[])r["RowVersion"], Train = BrojTraina((int)r["TrainID"], r["IzvorniID"]), InternaOznaka = r["InternaOznaka"] as string ?? "", Relacija = Relacija(r["S1"], r["S2"], r["S3"]),
                VucnaLokomotiva = (r["Vucna"] as string ?? "").Trim()
            };
        }

        // Zaglavlja naloga (najnoviji prvi); uz dati Train samo njegovi nalozi
        public static List<ZelNalog> Nalozi(int? trainId)
        {
            return ZelDb.Tabela(UpitZaglavlja + "WHERE (@t IS NULL OR n.TrainID=@t) ORDER BY n.ID DESC", Int("@t", trainId)).Rows.Cast<DataRow>().Select(Zaglavlje).ToList();
        }

        // Nalog sa podtabelama
        public static ZelNalog Nalog(int id)
        {
            var red = ZelDb.Tabela(UpitZaglavlja + "WHERE n.ID=@id", Int("@id", id)).Rows.Cast<DataRow>().FirstOrDefault();
            if (red == null) throw ZelTrainServis.Nestao();
            var n = Zaglavlje(red);
            foreach (DataRow r in ZelDb.Tabela(@"SELECT nl.LokomotivaID,nl.Vucna,nl.StanicaOdID,nl.StanicaDoID,ISNULL(l.Broj,N'#'+CAST(l.ID AS nvarchar(10))) AS Lokomotiva,a.Naziv AS Od,b.Naziv AS Do
FROM dbo.ZelNaloziLokomotive nl JOIN dbo.ZelLokomotive l ON l.ID=nl.LokomotivaID JOIN dbo.ZelStanice a ON a.ID=nl.StanicaOdID JOIN dbo.ZelStanice b ON b.ID=nl.StanicaDoID
WHERE nl.NalogID=@id ORDER BY nl.RB", Int("@id", id)).Rows)
                n.Lokomotive.Add(new ZelNalogLokomotiva
                {
                    LokomotivaID = (int)r["LokomotivaID"], Vucna = (bool)r["Vucna"], StanicaOdID = (int)r["StanicaOdID"], StanicaDoID = (int)r["StanicaDoID"],
                    Lokomotiva = Convert.ToString(r["Lokomotiva"]).Trim(), StanicaOd = Convert.ToString(r["Od"]).Trim(), StanicaDo = Convert.ToString(r["Do"]).Trim()
                });
            var poId = new Dictionary<int, ZelNalogTrasa>();
            foreach (DataRow r in ZelDb.Tabela("SELECT nt.ID,nt.Rezi," + KoloneTrase + " FROM dbo.ZelNaloziTrase nt JOIN dbo.ZelTrase t ON t.ID=nt.TrasaID WHERE nt.NalogID=@id ORDER BY nt.RB", Int("@id", id)).Rows)
            {
                var t = TrasaIzReda(r);
                t.Rezi = (bool)r["Rezi"];
                poId[(int)r["ID"]] = t;
                n.Trase.Add(t);
            }
            foreach (DataRow r in ZelDb.Tabela("SELECT NalogTrasaID,LokomotivaID FROM dbo.ZelNaloziTraseLokomotive WHERE NalogID=@id", Int("@id", id)).Rows)
                poId[(int)r["NalogTrasaID"]].Lokomotive.Add((int)r["LokomotivaID"]);
            foreach (DataRow r in ZelDb.Tabela(@"SELECT o.RadnoMestoID,o.ZaposleniID,o.StanicaOdID,o.StanicaDoID,m.Naziv AS RadnoMesto,
RTRIM(ISNULL(d.DeIme,N''))+N' '+RTRIM(ISNULL(d.DePriimek,N'')) AS Zaposleni,a.Naziv AS Od,b.Naziv AS Do
FROM dbo.ZelNaloziOsoblje o JOIN dbo.ZelRadnaMesta m ON m.ID=o.RadnoMestoID LEFT JOIN dbo.Delavci d ON d.DeSifra=o.ZaposleniID
JOIN dbo.ZelStanice a ON a.ID=o.StanicaOdID JOIN dbo.ZelStanice b ON b.ID=o.StanicaDoID WHERE o.NalogID=@id ORDER BY o.RB", Int("@id", id)).Rows)
                n.Osoblje.Add(new ZelNalogOsoblje
                {
                    RadnoMestoID = (int)r["RadnoMestoID"], ZaposleniID = r["ZaposleniID"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["ZaposleniID"]),
                    StanicaOdID = (int)r["StanicaOdID"], StanicaDoID = (int)r["StanicaDoID"], RadnoMesto = Convert.ToString(r["RadnoMesto"]).Trim(),
                    Zaposleni = r["ZaposleniID"] == DBNull.Value ? "" : Convert.ToString(r["Zaposleni"]).Trim(),
                    StanicaOd = Convert.ToString(r["Od"]).Trim(), StanicaDo = Convert.ToString(r["Do"]).Trim()
                });
            return n;
        }

        #endregion

        #region Upis

        // Nov ili izmenjen nalog sa podtabelama; vraća ID
        public static int Sacuvaj(ZelNalog model)
        {
            var n = model.Kopija();
            ZelNalogPravila.Proveri(n);
            return ZelTrainServis.Upis((con, tx) =>
            {
                var p = new List<SqlParameter>
                {
                    Int("@TrainID", n.TrainID), ZelDb.Param("@DatumOd", SqlDbType.DateTime2, n.DatumOd),
                    ZelDb.Param("@DatumDo", SqlDbType.DateTime2, n.DatumDo.HasValue ? (object)n.DatumDo.Value : null),
                    ZelTrainServis.Tekst("@Napomena", 1000, n.Napomena), ZelTrainServis.Tekst("@Korisnik", 50, ZelDb.Korisnik)
                };
                int id = n.Id;
                if (id == 0)
                    id = ZelTrainServis.Broj(con, tx, @"INSERT dbo.ZelNalozi(TrainID,DatumOd,DatumDo,Napomena,CreatedBy) VALUES(@TrainID,@DatumOd,@DatumDo,@Napomena,@Korisnik);
SELECT CAST(SCOPE_IDENTITY() AS int);", p.ToArray());
                else
                {
                    ProveriVerziju(con, tx, id, n.RowVersion);
                    p.Add(Int("@ID", id));
                    using (var cmd = Komanda(con, tx, @"UPDATE dbo.ZelNalozi SET TrainID=@TrainID,DatumOd=@DatumOd,DatumDo=@DatumDo,Napomena=@Napomena,
ModifiedBy=@Korisnik,ModifiedAt=SYSDATETIME() WHERE ID=@ID", p.ToArray()))
                        cmd.ExecuteNonQuery();
                    ObrisiStavke(con, tx, id);
                }

                int rb = 0;
                foreach (var l in n.Lokomotive)
                    using (var cmd = Komanda(con, tx, "INSERT dbo.ZelNaloziLokomotive(NalogID,RB,LokomotivaID,Vucna,StanicaOdID,StanicaDoID) VALUES(@n,@rb,@l,@v,@od,@do)",
                        Int("@n", id), Int("@rb", ++rb), Int("@l", l.LokomotivaID), ZelDb.Param("@v", SqlDbType.Bit, l.Vucna), Int("@od", l.StanicaOdID), Int("@do", l.StanicaDoID)))
                        cmd.ExecuteNonQuery();
                rb = 0;
                foreach (var t in n.Trase)
                {
                    int trasa = ZelTrainServis.Broj(con, tx, "INSERT dbo.ZelNaloziTrase(NalogID,RB,TrasaID,Rezi) VALUES(@n,@rb,@t,@r); SELECT CAST(SCOPE_IDENTITY() AS int);",
                        Int("@n", id), Int("@rb", ++rb), Int("@t", t.TrasaID), ZelDb.Param("@r", SqlDbType.Bit, t.Rezi));
                    foreach (int lok in t.Lokomotive)
                        using (var cmd = Komanda(con, tx, "INSERT dbo.ZelNaloziTraseLokomotive(NalogTrasaID,NalogID,LokomotivaID) VALUES(@t,@n,@l)", Int("@t", trasa), Int("@n", id), Int("@l", lok)))
                            cmd.ExecuteNonQuery();
                }
                rb = 0;
                foreach (var o in n.Osoblje)
                    using (var cmd = Komanda(con, tx, "INSERT dbo.ZelNaloziOsoblje(NalogID,RB,RadnoMestoID,ZaposleniID,StanicaOdID,StanicaDoID) VALUES(@n,@rb,@m,@z,@od,@do)",
                        Int("@n", id), Int("@rb", ++rb), Int("@m", o.RadnoMestoID), Int("@z", o.ZaposleniID), Int("@od", o.StanicaOdID), Int("@do", o.StanicaDoID)))
                        cmd.ExecuteNonQuery();
                return id;
            });
        }

        // Brisanje naloga sa podtabelama
        public static void Obrisi(int id, byte[] rowVersion)
        {
            ZelTrainServis.Upis((con, tx) =>
            {
                ProveriVerziju(con, tx, id, rowVersion);
                ObrisiStavke(con, tx, id);
                using (var cmd = Komanda(con, tx, "DELETE dbo.ZelNalozi WHERE ID=@id", Int("@id", id))) cmd.ExecuteNonQuery();
                return 0;
            });
        }

        static void ProveriVerziju(SqlConnection con, SqlTransaction tx, int id, byte[] verzija)
        {
            using (var cmd = Komanda(con, tx, "SELECT RowVersion FROM dbo.ZelNalozi WITH(UPDLOCK,HOLDLOCK) WHERE ID=@id", Int("@id", id)))
            {
                var u = cmd.ExecuteScalar() as byte[];
                if (u == null) throw ZelTrainServis.Nestao();
                if (!ZelTrainServis.Isti(u, verzija)) throw ZelTrainServis.Izmenjen();
            }
        }

        static void ObrisiStavke(SqlConnection con, SqlTransaction tx, int id)
        {
            using (var cmd = Komanda(con, tx, @"DELETE dbo.ZelNaloziTraseLokomotive WHERE NalogID=@id; DELETE dbo.ZelNaloziTrase WHERE NalogID=@id;
DELETE dbo.ZelNaloziLokomotive WHERE NalogID=@id; DELETE dbo.ZelNaloziOsoblje WHERE NalogID=@id;", Int("@id", id)))
                cmd.ExecuteNonQuery();
        }

        #endregion
    }
}
