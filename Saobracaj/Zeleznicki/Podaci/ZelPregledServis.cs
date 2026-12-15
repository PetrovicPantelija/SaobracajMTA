using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Podaci
{
    // Pregled železničkog saobraćaja (Amtegra SqlRailDashboard, 055), SAMO ČITANJE: nema upisa, zaključavanja ni istorije.
    // Jedan upit po tabu: Train-ovi u prozoru od datuma (ETD, nastanak ili izmena) i svi koji nisu zatvoreni, sa zbirovima pravaca, TrainList-a i teretnica;
    // statusi, stanice (nazivi i koordinate), istorija Train-a od datuma i lokomotive. „Sada“ je vreme servera baze (SYSDATETIME()).
    public static class ZelPregledServis
    {
        const string UpitVozova = @"SELECT t.ID,t.IzvorniID,t.StatusID,s.Naziv AS Status,s.Zatvoren,tp.Naziv AS TipPrevoza,RTRIM(p.PaNaziv) AS Platilac,t.ETD,t.CreatedAt,t.ModifiedAt,
 t.Stanica1ID,t.Stanica2ID,t.Stanica3ID,ISNULL(pr.Kola,0) AS KolaPravaca,pr.BrutoT,ISNULL(tl.Liste,0) AS Liste,tl.Uvezeno,ISNULL(tl.Kontejneri,0) AS Kontejneri,ISNULL(tl.KolaListe,0) AS KolaListe,
 ISNULL(te.Teretnice,0) AS Teretnice,ISNULL(te.Zakljucene,0) AS Zakljucene,te.Od,te.Do,te.Zakljuceno
FROM dbo.ZelTrain t
JOIN dbo.ZelStatusiVozova s ON s.ID=t.StatusID
LEFT JOIN dbo.ZelTipoviPrevoza tp ON tp.ID=t.TipPrevozaID
LEFT JOIN dbo.Partnerji p ON p.PaSifra=t.PlatilacID
OUTER APPLY (SELECT MAX(ISNULL(x.BrojKola,0)) AS Kola,MAX(x.BrutoT) AS BrutoT FROM dbo.ZelTrainPravci x WHERE x.TrainID=t.ID) pr
OUTER APPLY (SELECT COUNT(*) AS Liste,MIN(COALESCE(l.Uvezeno,l.CreatedAt)) AS Uvezeno,MAX(st.Kontejneri) AS Kontejneri,MAX(st.Kola) AS KolaListe
 FROM dbo.ZelTrainListe l JOIN dbo.ZelTrainPravci pp ON pp.ID=l.TrainPravacID
 OUTER APPLY (SELECT SUM(CASE WHEN LEN(LTRIM(RTRIM(ISNULL(z.BrojKontejnera,N''))))>0 THEN 1 ELSE 0 END) AS Kontejneri,COUNT(DISTINCT z.PozicijaKola) AS Kola
  FROM dbo.ZelTrainListeStavke z WHERE z.TrainListID=l.ID) st
 WHERE pp.TrainID=t.ID) tl
OUTER APPLY (SELECT COUNT(*) AS Teretnice,SUM(CASE WHEN r.Status=N'RE' THEN 1 ELSE 0 END) AS Zakljucene,MIN(COALESCE(r.VremeOd,r.Datum)) AS Od,
 MAX(COALESCE(r.VremeDo,r.DatumZakljucenja)) AS Do,MAX(r.DatumZakljucenja) AS Zakljuceno FROM dbo.ZelTeretnice r WHERE r.TrainID=t.ID) te";

        // Train-ovi u prozoru od datuma i svi koji nisu zatvoreni (Amtegra Window)
        const string Prozor = " WHERE t.ETD>=@od OR t.CreatedAt>=@od OR t.ModifiedAt>=@od OR s.Zatvoren=0";

        static object V(IDataRecord r, string k) { object o = r[k]; return o == DBNull.Value ? null : o; }

        static SqlCommand Komanda(SqlConnection con, string upit, params SqlParameter[] p)
        {
            var cmd = new SqlCommand(upit, con) { CommandTimeout = 120 };
            cmd.Parameters.AddRange(p);
            return cmd;
        }

        // Sve za jedan tab: Train-ovi od datuma (od = null: svi), statusi, stanice, istorija od datuma istorije i lokomotive
        public static ZelPregledPodaci Ucitaj(DateTime? od, DateTime? istorijaOd)
        {
            var p = new ZelPregledPodaci();
            using (var con = ZelDb.Otvori())
            {
                using (var cmd = Komanda(con, "SELECT SYSDATETIME()"))
                    p.Sada = (DateTime)cmd.ExecuteScalar();

                using (var cmd = Komanda(con, "SELECT ID,Naziv,Redosled,Zatvoren,isActive FROM dbo.ZelStatusiVozova"))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        p.Statusi.Add(new ZelPregledStatus
                        {
                            Id = r.GetInt32(0), Naziv = r.GetString(1).Trim(), Redosled = r.IsDBNull(2) ? (int?)null : r.GetInt32(2), Zatvoren = r.GetBoolean(3), Aktivan = r.GetBoolean(4)
                        });

                using (var cmd = Komanda(con, "SELECT ID,Naziv,Latitude,Longitude FROM dbo.ZelStanice"))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        p.Stanice[r.GetInt32(0)] = new ZelPregledStanica
                        {
                            Id = r.GetInt32(0), Naziv = r.GetString(1).Trim(), Lat = r.IsDBNull(2) ? (double?)null : r.GetDouble(2), Lon = r.IsDBNull(3) ? (double?)null : r.GetDouble(3)
                        };

                p.Vozovi = CitajVozove(con, od.HasValue ? Prozor : "", od.HasValue ? new[] { ZelDb.Param("@od", SqlDbType.DateTime2, od.Value) } : new SqlParameter[0], p.Stanice);

                if (istorijaOd.HasValue)
                    p.Log = CitajLog(con, "SELECT TOP 200 Vreme,TrainID,Akcija,Opis,KorisnikID FROM dbo.ZelTrainLog WHERE Vreme>=@od ORDER BY Vreme DESC,ID DESC",
                        ZelDb.Param("@od", SqlDbType.DateTime2, istorijaOd.Value));

                p.Lokomotive = Lokomotive(con, p.Sada);
            }
            return p;
        }

        // Train za panel (i kad je van prozora taba) i poslednji događaji istorije; null kad Train više ne postoji
        public static ZelPregledDetalj Detalj(int trainId)
        {
            using (var con = ZelDb.Otvori())
            {
                var stanice = new Dictionary<int, ZelPregledStanica>();
                using (var cmd = Komanda(con, "SELECT ID,Naziv FROM dbo.ZelStanice"))
                using (var r = cmd.ExecuteReader())
                    while (r.Read()) stanice[r.GetInt32(0)] = new ZelPregledStanica { Id = r.GetInt32(0), Naziv = r.GetString(1).Trim() };
                var v = CitajVozove(con, " WHERE t.ID=@id", new[] { ZelDb.Param("@id", SqlDbType.Int, trainId) }, stanice).SingleOrDefault();
                if (v == null) return null;
                var log = CitajLog(con, "SELECT TOP 10 Vreme,TrainID,Akcija,Opis,KorisnikID FROM dbo.ZelTrainLog WHERE TrainID=@id ORDER BY Vreme DESC,ID DESC",
                    ZelDb.Param("@id", SqlDbType.Int, trainId));
                return ZelPregledPravila.Detalj(v, log);
            }
        }

        static List<ZelPregledVoz> CitajVozove(SqlConnection con, string uslov, SqlParameter[] parametri, Dictionary<int, ZelPregledStanica> stanice)
        {
            var lista = new List<ZelPregledVoz>();
            using (var cmd = Komanda(con, UpitVozova + uslov, parametri))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                {
                    var v = new ZelPregledVoz
                    {
                        Id = (int)r["ID"], IzvorniID = (int?)V(r, "IzvorniID"), StatusID = (int)r["StatusID"], Status = ((string)r["Status"]).Trim(), Zatvoren = (bool)r["Zatvoren"],
                        TipPrevoza = (string)V(r, "TipPrevoza"), Platilac = (string)V(r, "Platilac"), ETD = (DateTime?)V(r, "ETD"), CreatedAt = (DateTime)r["CreatedAt"],
                        ModifiedAt = (DateTime?)V(r, "ModifiedAt"), Stanica1ID = (int)r["Stanica1ID"], Stanica2ID = (int?)V(r, "Stanica2ID"), Stanica3ID = (int)r["Stanica3ID"],
                        BrutoT = (decimal?)V(r, "BrutoT"), Liste = (int)r["Liste"], ListaUvezena = (DateTime?)V(r, "Uvezeno"), Kontejneri = (int)r["Kontejneri"],
                        Teretnice = (int)r["Teretnice"], TeretniceZakljucene = (int)r["Zakljucene"], TeretnicaOd = (DateTime?)V(r, "Od"), TeretnicaDo = (DateTime?)V(r, "Do"),
                        Zakljuceno = (DateTime?)V(r, "Zakljuceno")
                    };
                    // Kola: najveći broj kola među pravcima (isti vagoni idu kroz oba pravca); bez unetog broja, broj kola iz TrainList-a
                    int kolaPravaca = (int)r["KolaPravaca"], kolaListe = (int)r["KolaListe"];
                    v.Kola = kolaPravaca > 0 ? kolaPravaca : kolaListe;
                    v.Otkazan = ZelPregledPravila.JeOtkazan(v.Status, v.Zatvoren);
                    v.Relacija = string.Join(" → ", v.Stanice.Select(id =>
                    {
                        ZelPregledStanica s;
                        return stanice.TryGetValue(id, out s) ? s.Naziv : id.ToString(CultureInfo.InvariantCulture);
                    }));
                    lista.Add(v);
                }
            return lista;
        }

        static List<ZelPregledLog> CitajLog(SqlConnection con, string upit, params SqlParameter[] p)
        {
            var lista = new List<ZelPregledLog>();
            using (var cmd = Komanda(con, upit, p))
            using (var r = cmd.ExecuteReader())
                while (r.Read())
                    lista.Add(new ZelPregledLog
                    {
                        Vreme = r.GetDateTime(0), TrainID = r.GetInt32(1), Akcija = r.GetString(2).Trim(), Opis = r.IsDBNull(3) ? null : r.GetString(3), Korisnik = r.GetString(4).Trim()
                    });
            return lista;
        }

        // Lokomotive: aktivne (kolona isActive postoji posle Zeleznicki_Lokomotive_2026_12.sql), u radu = otvorena prijava mašinovođe (P bez odjave),
        // zauzete = zauzetost (namenska, projekat, ostalo) koja traje sada
        static ZelPregledLokomotive Lokomotive(SqlConnection con, DateTime sada)
        {
            bool aktivnost;
            using (var cmd = Komanda(con, "SELECT CASE WHEN COL_LENGTH(N'dbo.ZelLokomotive',N'isActive') IS NULL THEN 0 ELSE 1 END"))
                aktivnost = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
            bool prijave;
            using (var cmd = Komanda(con, "SELECT CASE WHEN OBJECT_ID(N'dbo.ZelPrijaveLokomotiva',N'U') IS NULL THEN 0 ELSE 1 END"))
                prijave = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
            // Podupit ne sme biti u agregatu: prvo oznake po lokomotivi, pa zbir
            string upit = "SELECT COUNT(*),SUM(x.URadu),SUM(x.Zauzeta) FROM (SELECT "
                + (prijave ? "CASE WHEN EXISTS(SELECT 1 FROM dbo.ZelPrijaveLokomotiva pr WHERE pr.LokomotivaID=l.ID AND pr.Vrsta=N'P' AND pr.Vreme<=@sada"
                    + " AND NOT EXISTS(SELECT 1 FROM dbo.ZelPrijaveLokomotiva o WHERE o.PrijavaID=pr.ID)) THEN 1 ELSE 0 END" : "0")
                + " AS URadu,CASE WHEN EXISTS(SELECT 1 FROM dbo.ZelLokomotivaZauzetost z WHERE z.LokomotivaID=l.ID AND z.isActive=1 AND z.Od<=@sada AND z.Do>@sada) THEN 1 ELSE 0 END AS Zauzeta"
                + " FROM dbo.ZelLokomotive l" + (aktivnost ? " WHERE l.isActive=1" : "") + ") x";
            using (var cmd = Komanda(con, upit, ZelDb.Param("@sada", SqlDbType.DateTime2, sada)))
            using (var r = cmd.ExecuteReader())
            {
                r.Read();
                return new ZelPregledLokomotive
                {
                    Aktivne = r.GetInt32(0), URadu = r.IsDBNull(1) ? 0 : Convert.ToInt32(r.GetValue(1), CultureInfo.InvariantCulture),
                    Zauzete = r.IsDBNull(2) ? 0 : Convert.ToInt32(r.GetValue(2), CultureInfo.InvariantCulture)
                };
            }
        }
    }
}
