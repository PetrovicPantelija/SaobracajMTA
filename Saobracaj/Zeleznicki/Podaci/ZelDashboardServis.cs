using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace Saobracaj.Zeleznicki.Podaci
{
    // Dashboard železničkog transporta, SAMO ČITANJE. Jedno učitavanje za tekući i prethodni period: Train-ovi po ETD sa zbirovima pravaca
    // i TrainList-a, nalozi za prevoz sa trasama (kilometri), zatvorene prijave mašinovođa i smene terenaca, broj aktivnih lokomotiva.
    // „Danas“ je datum servera baze (SYSDATETIME()), kao u Pregledu. Tabele i kolone dodate kasnijim skriptama se proveravaju pre upita.
    public static class ZelDashboardServis
    {
        // Kola i tone: najveća vrednost među pravcima (isti vagoni idu kroz oba pravca); kad nisu uneti, iz TrainList-a (kao Pregled).
        const string UpitVozova = @"SELECT t.ID,t.ETD,s.Naziv AS Status,s.Zatvoren,tp.Naziv AS TipPrevoza,{0} AS Smer,RTRIM(p.PaNaziv) AS Platilac,
 s1.Naziv AS Od,s3.Naziv AS Do,pr.NetoT,pr.BrutoT,ISNULL(pr.Kola,0) AS KolaPravaca,tl.NetoKg AS NetoListe,ISNULL(tl.Kontejneri,0) AS Kontejneri,ISNULL(tl.Kola,0) AS KolaListe
FROM dbo.ZelTrain t
JOIN dbo.ZelStatusiVozova s ON s.ID=t.StatusID
JOIN dbo.ZelStanice s1 ON s1.ID=t.Stanica1ID
JOIN dbo.ZelStanice s3 ON s3.ID=t.Stanica3ID
LEFT JOIN dbo.ZelTipoviPrevoza tp ON tp.ID=t.TipPrevozaID
LEFT JOIN dbo.Partnerji p ON p.PaSifra=t.PlatilacID
OUTER APPLY (SELECT MAX(x.NetoT) AS NetoT,MAX(x.BrutoT) AS BrutoT,MAX(ISNULL(x.BrojKola,0)) AS Kola FROM dbo.ZelTrainPravci x WHERE x.TrainID=t.ID) pr
OUTER APPLY (SELECT MAX(st.Kontejneri) AS Kontejneri,MAX(st.Kola) AS Kola,MAX(st.NetoKg) AS NetoKg
 FROM dbo.ZelTrainListe l JOIN dbo.ZelTrainPravci pp ON pp.ID=l.TrainPravacID
 OUTER APPLY (SELECT SUM(CASE WHEN LEN(LTRIM(RTRIM(ISNULL(z.BrojKontejnera,N''))))>0 THEN 1 ELSE 0 END) AS Kontejneri,COUNT(DISTINCT z.PozicijaKola) AS Kola,SUM(z.NetoKg) AS NetoKg
  FROM dbo.ZelTrainListeStavke z WHERE z.TrainListID=l.ID) st
 WHERE pp.TrainID=t.ID) tl
WHERE t.ETD>=@od AND t.ETD<@do";

        static SqlCommand Komanda(SqlConnection con, string upit, params SqlParameter[] p)
        {
            var cmd = new SqlCommand(upit, con) { CommandTimeout = 120 };
            cmd.Parameters.AddRange(p);
            return cmd;
        }

        static object Skalar(SqlConnection con, string upit, params SqlParameter[] p)
        {
            using (var cmd = Komanda(con, upit, p)) return cmd.ExecuteScalar();
        }

        static bool Ima(SqlConnection con, string uslov)
        {
            return Convert.ToInt32(Skalar(con, "SELECT CASE WHEN " + uslov + " THEN 1 ELSE 0 END"), CultureInfo.InvariantCulture) == 1;
        }

        static SqlParameter Vreme(string ime, DateTime d) { return ZelDb.Param(ime, SqlDbType.DateTime2, d); }

        static decimal Dec(IDataRecord r, string k) { object o = r[k]; return o == DBNull.Value ? 0m : Convert.ToDecimal(o, CultureInfo.InvariantCulture); }

        /// <summary>Period po izboru (ključ iz ZelDashboardPravila.Periodi ili Izabrano sa datumima) i svi podaci za tekući i prethodni period.</summary>
        public static ZelDashPodaci Ucitaj(string kljuc, DateTime izabranoOd, DateTime izabranoDo)
        {
            var d = new ZelDashPodaci();
            using (var con = ZelDb.Otvori())
            {
                d.Sada = (DateTime)Skalar(con, "SELECT SYSDATETIME()");
                var p = d.Period = ZelDashboardPravila.Period(kljuc, d.Sada, izabranoOd, izabranoDo);
                DateTime od = p.PrethodniOd < p.Od ? p.PrethodniOd : p.Od, @do = p.Do;

                bool smer = Ima(con, "COL_LENGTH(N'dbo.ZelTrain',N'Smer') IS NOT NULL");
                using (var cmd = Komanda(con, string.Format(CultureInfo.InvariantCulture, UpitVozova, smer ? "t.Smer" : "CAST(NULL AS nvarchar(10))"), Vreme("@od", od), Vreme("@do", @do)))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        string status = ((string)r["Status"]).Trim();
                        bool zatvoren = (bool)r["Zatvoren"];
                        int kolaPravaca = (int)r["KolaPravaca"], kolaListe = (int)r["KolaListe"];
                        decimal neto = r["NetoT"] != DBNull.Value ? Dec(r, "NetoT") : Math.Round(Dec(r, "NetoListe") / 1000m, 3);
                        d.Vozovi.Add(new ZelDashVoz
                        {
                            Id = (int)r["ID"], ETD = (DateTime)r["ETD"], Status = status, Zatvoren = zatvoren, Otkazan = ZelPregledPravila.JeOtkazan(status, zatvoren),
                            TipPrevoza = r["TipPrevoza"] as string, Smer = r["Smer"] as string, Platilac = r["Platilac"] as string,
                            Relacija = ((string)r["Od"]).Trim() + " → " + ((string)r["Do"]).Trim(),
                            NetoT = neto, BrutoT = Dec(r, "BrutoT"), Kola = kolaPravaca > 0 ? kolaPravaca : kolaListe, Kontejneri = (int)r["Kontejneri"]
                        });
                    }

                d.BezEtd = Convert.ToInt32(Skalar(con, "SELECT COUNT(*) FROM dbo.ZelTrain WHERE ETD IS NULL AND CreatedAt>=@od AND CreatedAt<@do",
                    Vreme("@od", p.Od), Vreme("@do", p.Do)), CultureInfo.InvariantCulture);

                // Nalozi za prevoz i trase (Zeleznicki_Nalog_2026_12.sql); nalog bez trasa je jedan red bez trase
                d.ImaNaloge = Ima(con, "OBJECT_ID(N'dbo.ZelNalozi',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.ZelNaloziTrase',N'U') IS NOT NULL");
                if (d.ImaNaloge)
                    using (var cmd = Komanda(con, @"SELECT n.ID,n.DatumOd,nt.ID AS NalogTrasaID,nt.Rezi,tr.RastojanjeKm FROM dbo.ZelNalozi n
LEFT JOIN dbo.ZelNaloziTrase nt ON nt.NalogID=n.ID LEFT JOIN dbo.ZelTrase tr ON tr.ID=nt.TrasaID WHERE n.DatumOd>=@od AND n.DatumOd<@do", Vreme("@od", od), Vreme("@do", @do)))
                    using (var r = cmd.ExecuteReader())
                        while (r.Read())
                            d.Trase.Add(new ZelDashTrasa
                            {
                                NalogID = (int)r["ID"], Datum = (DateTime)r["DatumOd"], ImaTrasu = r["NalogTrasaID"] != DBNull.Value,
                                Rezi = r["Rezi"] != DBNull.Value && (bool)r["Rezi"], Km = r["RastojanjeKm"] == DBNull.Value ? (decimal?)null : (decimal)r["RastojanjeKm"]
                            });

                // Zatvorene prijave mašinovođa (odjava pokazuje na prijavu) i smene terenaca koje seku oba perioda
                bool broj = Ima(con, "COL_LENGTH(N'dbo.ZelLokomotive',N'Broj') IS NOT NULL");
                if (Ima(con, "OBJECT_ID(N'dbo.ZelPrijaveLokomotiva',N'U') IS NOT NULL"))
                    using (var cmd = Komanda(con, "SELECT p.LokomotivaID," + (broj ? "ISNULL(l.Broj,N'#'+CAST(l.ID AS nvarchar(10)))" : "N'#'+CAST(l.ID AS nvarchar(10))")
                        + @" AS Lokomotiva,p.Vreme AS Od,o.Vreme AS Do FROM dbo.ZelPrijaveLokomotiva p
JOIN dbo.ZelPrijaveLokomotiva o ON o.PrijavaID=p.ID AND o.Vrsta=N'O' JOIN dbo.ZelLokomotive l ON l.ID=p.LokomotivaID
WHERE p.Vrsta=N'P' AND p.Vreme<@do AND o.Vreme>@od", Vreme("@od", od), Vreme("@do", @do)))
                    using (var r = cmd.ExecuteReader())
                        while (r.Read())
                            d.Smene.Add(new ZelDashSmena { Masinovodja = true, LokomotivaID = r.GetInt32(0), Lokomotiva = r.GetString(1).Trim(), Od = r.GetDateTime(2), Do = r.GetDateTime(3) });
                if (Ima(con, "OBJECT_ID(N'dbo.ZelSmene',N'U') IS NOT NULL"))
                    using (var cmd = Komanda(con, "SELECT Prijava,Odjava FROM dbo.ZelSmene WHERE Odjava IS NOT NULL AND Prijava<@do AND Odjava>@od", Vreme("@od", od), Vreme("@do", @do)))
                    using (var r = cmd.ExecuteReader())
                        while (r.Read())
                            d.Smene.Add(new ZelDashSmena { Masinovodja = false, Od = r.GetDateTime(0), Do = r.GetDateTime(1) });

                bool aktivnost = Ima(con, "COL_LENGTH(N'dbo.ZelLokomotive',N'isActive') IS NOT NULL");
                d.AktivneLokomotive = Convert.ToInt32(Skalar(con, "SELECT COUNT(*) FROM dbo.ZelLokomotive" + (aktivnost ? " WHERE isActive=1" : "")), CultureInfo.InvariantCulture);
            }
            return d;
        }
    }
}
