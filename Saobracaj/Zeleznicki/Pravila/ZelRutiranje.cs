using Saobracaj.Zeleznicki.Podaci;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Prenos Amtegra ZelMrezaModels.cs (093/085): mreža za mapu i rutiranje i najkraći put (Dijkstra, neusmeren graf).
    // Ista pravila i iste poruke kao u Amtegri; svaka promena pravila radi se na oba mesta.

    public class ZelMrezaStanica
    {
        public int Id; public string Naziv, UIC, DrzavaSifra; public double? Lat, Lon; public bool Granicna, KiM, Aktivna;
    }

    // Veza važi u oba smera. Elektrificirana i osovinsko mogu biti nepoznati (null).
    public class ZelMrezaGrana
    {
        public int Id, A, B; public decimal Km; public bool? Elektrificirana, Dvokolosecna; public decimal? OsovinskoT, Uspon;
        public int? Vmax; public bool KiM, Aktivna; public char? Kategorija; public string PrugaOznaka;
    }

    public class ZelMrezaPodaci
    {
        public List<ZelMrezaStanica> Stanice = new List<ZelMrezaStanica>();
        public List<ZelMrezaGrana> Veze = new List<ZelMrezaGrana>();

        // Mreža iz baze firme (Amtegra SqlZelMrezaService.ReadNetworkAsync). Granična = granična stanica ili granični prelaz.
        public static ZelMrezaPodaci Ucitaj()
        {
            var m = new ZelMrezaPodaci();
            foreach (DataRow r in ZelDb.Tabela(
                "SELECT s.ID, s.Naziv, s.UIC, s.Latitude, s.Longitude, CAST(CASE WHEN s.Granicna = 1 OR s.GranicniPrelaz = 1 THEN 1 ELSE 0 END AS bit) AS Granicna, "
                + "s.KiM, RTRIM(s.Drzava) AS Drzava, s.isActive FROM dbo.ZelStanice s ORDER BY s.ID").Rows)
                m.Stanice.Add(new ZelMrezaStanica
                {
                    Id = (int)r["ID"], Naziv = Convert.ToString(r["Naziv"]).Trim(), UIC = r["UIC"] == DBNull.Value ? null : Convert.ToString(r["UIC"]).Trim(),
                    Lat = r["Latitude"] == DBNull.Value ? (double?)null : Convert.ToDouble(r["Latitude"]),
                    Lon = r["Longitude"] == DBNull.Value ? (double?)null : Convert.ToDouble(r["Longitude"]),
                    Granicna = (bool)r["Granicna"], KiM = (bool)r["KiM"], DrzavaSifra = r["Drzava"] == DBNull.Value ? null : (string)r["Drzava"], Aktivna = (bool)r["isActive"]
                });
            foreach (DataRow r in ZelDb.Tabela(
                "SELECT v.ID, v.StanicaAID, v.StanicaBID, v.DuzinaKm, v.Elektrificirana, v.OsovinskoT, v.Vmax, v.MerodavniUspon, v.KiM, v.isActive, "
                + "p.Kategorija, p.Oznaka, v.Dvokolosecna FROM dbo.ZelMrezaVeze v LEFT JOIN dbo.ZelPruge p ON p.ID = v.PrugaID ORDER BY v.ID").Rows)
                m.Veze.Add(new ZelMrezaGrana
                {
                    Id = (int)r["ID"], A = (int)r["StanicaAID"], B = (int)r["StanicaBID"], Km = (decimal)r["DuzinaKm"],
                    Elektrificirana = r["Elektrificirana"] == DBNull.Value ? (bool?)null : (bool)r["Elektrificirana"],
                    OsovinskoT = r["OsovinskoT"] == DBNull.Value ? (decimal?)null : (decimal)r["OsovinskoT"],
                    Vmax = r["Vmax"] == DBNull.Value ? (int?)null : (int)r["Vmax"],
                    Uspon = r["MerodavniUspon"] == DBNull.Value ? (decimal?)null : (decimal)r["MerodavniUspon"],
                    KiM = (bool)r["KiM"], Aktivna = (bool)r["isActive"],
                    Kategorija = r["Kategorija"] == DBNull.Value ? (char?)null : Convert.ToString(r["Kategorija"])[0],
                    PrugaOznaka = r["Oznaka"] == DBNull.Value ? null : Convert.ToString(r["Oznaka"]).Trim(),
                    Dvokolosecna = r["Dvokolosecna"] == DBNull.Value ? (bool?)null : (bool)r["Dvokolosecna"]
                });
            return m;
        }
    }

    // Zahtev za rutu: električna vuča isključuje neelektrificirane veze; osovinsko isključuje slabije veze; KiM samo na zahtev
    public class ZelRutaZahtev
    {
        public int OdID, DoID; public bool ElektricnaVuca, SaKiM; public decimal? OsovinskoT;
        // Telegrami (Patch 100): dan i vreme polaska određuju okvir zatvora; bez telegrama zatvori se ne gledaju; alternative > 20 km
        public DateTime? Datum; public TimeSpan? Polazak; public bool BezTelegrama, Alternative;
    }

    public class ZelRuta
    {
        public bool Pronadjena;
        public List<int> Stanice = new List<int>(), Veze = new List<int>(), GranicneStanice = new List<int>();
        public decimal UkupnoKm, KmElektro, KmNeelektro;
        public int? NajmanjiVmax; public decimal? NajveciUspon; public bool PrekoKiM;
        public List<string> Upozorenja = new List<string>();
        public Dictionary<char, decimal> KmPoKategoriji = new Dictionary<char, decimal>();
        public List<ZelZastoj> Zastoji = new List<ZelZastoj>();
        public List<ZelTelegramNaRuti> Telegrami = new List<ZelTelegramNaRuti>();

        public static ZelRuta Nema(params string[] upozorenja) { return new ZelRuta { Upozorenja = upozorenja.ToList() }; }
    }

    public static class ZelRutiranje
    {
        public const string NemaStanice = "Izabrana stanica ne postoji ili nije aktivna.";
        public const string IstaStanica = "Polazna i odredišna stanica su iste.";
        public const string NemaPuta = "Između izabranih stanica nema puta po aktivnim vezama koje ispunjavaju uslove.";
        public const string BezPodatkaElektro = "Za neke veze na ruti nije poznato da li su elektrificirane; proverite pre električne vuče.";
        public const string BezPodatkaOsovinsko = "Za neke veze na ruti nije poznato dozvoljeno osovinsko opterećenje.";
        public const string PrekoKiMUpozorenje = "Ruta prolazi preko KiM jer drugog puta nema.";

        // Ako strogi put ne postoji, a KiM nije tražen, pokušava se sa KiM i to se javlja upozorenjem
        public static ZelRuta Izracunaj(ZelMrezaPodaci mreza, ZelRutaZahtev zahtev)
        {
            var stanice = mreza.Stanice.Where(s => s.Aktivna).ToDictionary(s => s.Id);
            if (!stanice.ContainsKey(zahtev.OdID) || !stanice.ContainsKey(zahtev.DoID)) return ZelRuta.Nema(NemaStanice);
            if (zahtev.OdID == zahtev.DoID) return ZelRuta.Nema(IstaStanica);
            var ruta = Put(mreza, stanice, zahtev, zahtev.SaKiM);
            if (ruta == null && !zahtev.SaKiM)
            {
                ruta = Put(mreza, stanice, zahtev, true);
                if (ruta != null) { ruta.Upozorenja.Add(PrekoKiMUpozorenje); return ruta; }
            }
            return ruta ?? ZelRuta.Nema(NemaPuta);
        }

        // Da li veza sme da se koristi (nepoznata vrednost ne blokira)
        public static bool Dozvoljena(ZelMrezaGrana veza, ZelRutaZahtev zahtev, bool saKiM)
        {
            return veza.Aktivna && (saKiM || !veza.KiM)
                && !(zahtev.ElektricnaVuca && veza.Elektrificirana == false)
                && !(zahtev.OsovinskoT.HasValue && veza.OsovinskoT.HasValue && veza.OsovinskoT.Value < zahtev.OsovinskoT.Value);
        }

        static ZelRuta Put(ZelMrezaPodaci mreza, Dictionary<int, ZelMrezaStanica> stanice, ZelRutaZahtev zahtev, bool saKiM)
        {
            List<int> putStanice; List<ZelMrezaGrana> putVeze;
            if (!Najkraci(mreza.Veze.Where(v => stanice.ContainsKey(v.A) && stanice.ContainsKey(v.B) && Dozvoljena(v, zahtev, saKiM)), zahtev.OdID, zahtev.DoID, null, null, out putStanice, out putVeze))
                return null;
            return Sazmi(stanice, zahtev, putStanice, putVeze);
        }

        // Dijkstra nad datim vezama; bezVeza i bezStanica isključuju veze i stanice (za obilaske). False kad puta nema.
        public static bool Najkraci(IEnumerable<ZelMrezaGrana> dozvoljene, int od, int @do, ISet<int> bezVeza, ISet<int> bezStanica,
            out List<int> putStanice, out List<ZelMrezaGrana> putVeze)
        {
            putStanice = null; putVeze = null;
            var susedi = new Dictionary<int, List<ZelMrezaGrana>>();
            foreach (var veza in dozvoljene)
            {
                if ((bezVeza != null && bezVeza.Contains(veza.Id)) || (bezStanica != null && (bezStanica.Contains(veza.A) || bezStanica.Contains(veza.B)))) continue;
                List<ZelMrezaGrana> l;
                if (!susedi.TryGetValue(veza.A, out l)) susedi[veza.A] = l = new List<ZelMrezaGrana>();
                l.Add(veza);
                if (!susedi.TryGetValue(veza.B, out l)) susedi[veza.B] = l = new List<ZelMrezaGrana>();
                l.Add(veza);
            }
            var udaljenost = new Dictionary<int, decimal> { { od, 0 } };
            var prethodna = new Dictionary<int, ZelMrezaGrana>();
            // red prioriteta: (km, redni broj ubacivanja, stanica) — isti zahtev uvek daje istu rutu
            var red = new SortedSet<Tuple<decimal, long, int>>();
            long brojac = 0;
            red.Add(Tuple.Create(0m, brojac++, od));
            var obradjene = new HashSet<int>();
            while (red.Count > 0)
            {
                var min = red.Min; red.Remove(min);
                int stanica = min.Item3; decimal km = min.Item1;
                if (!obradjene.Add(stanica)) continue;
                if (stanica == @do) break;
                List<ZelMrezaGrana> veze;
                if (!susedi.TryGetValue(stanica, out veze)) continue;
                foreach (var veza in veze.OrderBy(v => v.Id))
                {
                    int sused = veza.A == stanica ? veza.B : veza.A;
                    decimal nova = km + veza.Km, stara;
                    if (obradjene.Contains(sused) || (udaljenost.TryGetValue(sused, out stara) && stara <= nova)) continue;
                    udaljenost[sused] = nova;
                    prethodna[sused] = veza;
                    red.Add(Tuple.Create(nova, brojac++, sused));
                }
            }
            if (od == @do || !udaljenost.ContainsKey(@do)) return false;
            putStanice = new List<int> { @do };
            putVeze = new List<ZelMrezaGrana>();
            for (int tekuca = @do; tekuca != od;)
            {
                var veza = prethodna[tekuca];
                putVeze.Add(veza);
                tekuca = veza.A == tekuca ? veza.B : veza.A;
                putStanice.Add(tekuca);
            }
            putStanice.Reverse(); putVeze.Reverse();
            return true;
        }

        // Rezultat iz puta: km (ukupno, elektro, po kategoriji), Vmax, uspon, granične stanice, KiM i upozorenja
        public static ZelRuta Sazmi(IDictionary<int, ZelMrezaStanica> stanice, ZelRutaZahtev zahtev, List<int> putStanice, List<ZelMrezaGrana> putVeze)
        {
            var r = new ZelRuta { Pronadjena = true, Stanice = putStanice, Veze = putVeze.Select(v => v.Id).ToList() };
            if (zahtev.ElektricnaVuca && putVeze.Any(v => v.Elektrificirana == null)) r.Upozorenja.Add(BezPodatkaElektro);
            if (zahtev.OsovinskoT.HasValue && putVeze.Any(v => v.OsovinskoT == null)) r.Upozorenja.Add(BezPodatkaOsovinsko);
            r.UkupnoKm = putVeze.Sum(v => v.Km);
            r.KmElektro = putVeze.Where(v => v.Elektrificirana == true).Sum(v => v.Km);
            r.KmNeelektro = putVeze.Where(v => v.Elektrificirana != true).Sum(v => v.Km);
            r.NajmanjiVmax = putVeze.Any(v => v.Vmax.HasValue) ? putVeze.Where(v => v.Vmax.HasValue).Min(v => v.Vmax.Value) : (int?)null;
            r.NajveciUspon = putVeze.Any(v => v.Uspon.HasValue) ? putVeze.Where(v => v.Uspon.HasValue).Max(v => v.Uspon.Value) : (decimal?)null;
            r.GranicneStanice = putStanice.Where(id => stanice[id].Granicna).ToList();
            r.PrekoKiM = putVeze.Any(v => v.KiM) || putStanice.Any(id => stanice[id].KiM);
            // 085: km po kategoriji pruge (M, R, L, P); veza bez pruge je pod oznakom '-'
            r.KmPoKategoriji = putVeze.GroupBy(v => v.Kategorija ?? '-').ToDictionary(g => g.Key, g => g.Sum(v => v.Km));
            return r;
        }

        // Opis rute: početna, granične i krajnja stanica odvojene strelicom
        public static string Opis(ZelRuta ruta, ZelMrezaPodaci mreza)
        {
            if (!ruta.Pronadjena) return "";
            var nazivi = mreza.Stanice.ToDictionary(s => s.Id, s => s.Naziv);
            var kljucne = ruta.Stanice.Where((id, i) => i == 0 || i == ruta.Stanice.Count - 1 || ruta.GranicneStanice.Contains(id)).Distinct();
            return string.Join(" → ", kljucne.Select(id => nazivi.ContainsKey(id) ? nazivi[id] : id.ToString(CultureInfo.InvariantCulture)));
        }

        public static string NazivKategorije(char k)
        {
            switch (k) { case 'M': return "Magistralna"; case 'R': return "Regionalna"; case 'L': return "Lokalna"; case 'P': return "Manipulativna"; default: return "bez pruge"; }
        }
    }
}
