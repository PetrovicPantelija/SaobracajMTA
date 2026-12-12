using Saobracaj.Zeleznicki.Podaci;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Prenos Amtegra ZelTelegramiModels.cs (Patch 100): telegrami, zatvori u ruti, alternative (Yen) i zatvori na karti.
    // Ista pravila i iste poruke kao u Amtegri; svaka promena pravila radi se na oba mesta.

    public class ZelTelegramZaRutu
    {
        public int Id; public string Broj, Vrsta, PrugaOznaka, Kolosek, Napomena; public int? OdID, DoID;
        public DateTime VaziOd; public DateTime? VaziDo; public TimeSpan? TrajeOd, TrajeDo; public bool Neprekidno;
    }

    // Telegrami i redosled mesta na prugama važećih verzija Registra (oznaka pruge + stanica → RB)
    public class ZelTelegramiPodaci
    {
        public List<ZelTelegramZaRutu> Telegrami = new List<ZelTelegramZaRutu>();
        public Dictionary<string, int> Pozicije = new Dictionary<string, int>();

        public static string Kljuc(string oznaka, int stanica) { return oznaka.Trim().ToUpperInvariant() + "|" + stanica.ToString(CultureInfo.InvariantCulture); }
        public int? RB(string oznaka, int stanica) { int rb; return Pozicije.TryGetValue(Kljuc(oznaka, stanica), out rb) ? rb : (int?)null; }

        // Aktivni telegrami čije se važenje preklapa sa [od, do]; duplikat stanice vodi na glavnu stanicu (Amtegra ReadForRouteAsync)
        public static ZelTelegramiPodaci Ucitaj(DateTime od, DateTime @do)
        {
            var p = new ZelTelegramiPodaci();
            foreach (DataRow r in ZelDb.Tabela(
                "SELECT t.ID, t.Broj, t.Vrsta, t.PrugaOznaka, ISNULL(so.GlavnaStanicaID, t.OdStaniceID) AS OdID, ISNULL(sd.GlavnaStanicaID, t.DoStaniceID) AS DoID, "
                + "t.Kolosek, t.VaziOd, t.VaziDo, t.TrajeOd, t.TrajeDo, t.Neprekidno, t.Napomena FROM dbo.ZelTelegrami t "
                + "LEFT JOIN dbo.ZelStanice so ON so.ID = t.OdStaniceID LEFT JOIN dbo.ZelStanice sd ON sd.ID = t.DoStaniceID "
                + "WHERE t.isActive = 1 AND t.VaziOd <= @Do AND (t.VaziDo IS NULL OR t.VaziDo >= @Od) ORDER BY t.ID",
                ZelDb.Param("@Od", SqlDbType.DateTime2, od), ZelDb.Param("@Do", SqlDbType.DateTime2, @do)).Rows)
                p.Telegrami.Add(new ZelTelegramZaRutu
                {
                    Id = (int)r["ID"], Broj = Convert.ToString(r["Broj"]).Trim(), Vrsta = Convert.ToString(r["Vrsta"]).Trim(),
                    PrugaOznaka = r["PrugaOznaka"] == DBNull.Value ? null : Convert.ToString(r["PrugaOznaka"]).Trim(),
                    OdID = r["OdID"] == DBNull.Value ? (int?)null : (int)r["OdID"], DoID = r["DoID"] == DBNull.Value ? (int?)null : (int)r["DoID"],
                    Kolosek = r["Kolosek"] == DBNull.Value ? null : Convert.ToString(r["Kolosek"]).Trim(),
                    VaziOd = (DateTime)r["VaziOd"], VaziDo = r["VaziDo"] == DBNull.Value ? (DateTime?)null : (DateTime)r["VaziDo"],
                    TrajeOd = r["TrajeOd"] == DBNull.Value ? (TimeSpan?)null : (TimeSpan)r["TrajeOd"], TrajeDo = r["TrajeDo"] == DBNull.Value ? (TimeSpan?)null : (TimeSpan)r["TrajeDo"],
                    Neprekidno = (bool)r["Neprekidno"], Napomena = r["Napomena"] == DBNull.Value ? null : Convert.ToString(r["Napomena"])
                });
            if (p.Telegrami.Count > 0)
                foreach (DataRow r in ZelDb.Tabela(
                    "SELECT p.Oznaka, m.StanicaID, MIN(m.RB) AS RB FROM dbo.ZelPrugaMesta m JOIN dbo.ZelPruge p ON p.ID = m.PrugaID "
                    + "JOIN dbo.ZelRegistarVerzije v ON v.ID = p.RegistarVerzijaID WHERE v.Status = N'VAZECA' AND p.Oznaka IS NOT NULL AND m.StanicaID IS NOT NULL "
                    + "GROUP BY p.Oznaka, m.StanicaID").Rows)
                    p.Pozicije[Kljuc(Convert.ToString(r["Oznaka"]), (int)r["StanicaID"])] = (int)r["RB"];
            return p;
        }
    }

    // Deo rute koji voz po uslovima ne bi smeo da prođe (samo obaveštenje): KiM bez zahteva ili zatvor iz telegrama
    public class ZelZastoj { public string Razlog, Telegram; public int OdID, DoID; public decimal Km; }

    // Telegram-upozorenje na ruti; levi ili desni kolosek na dvokolosečnoj vezi je smanjen kapacitet
    public class ZelTelegramNaRuti { public string Broj, Napomena; public bool SmanjenKapacitet; }

    // Prva ruta je predlog, ostale su alternative (razlika veća od 20 km). KrozZatvor: najkraći put da telegrama nema (kad je predložen obilazak).
    public class ZelRuteRezultat
    {
        public List<ZelRuta> Rute = new List<ZelRuta>();
        public ZelRuta KrozZatvor; public bool NemaObilaska; public DateTime? ProzorOd, ProzorDo;
        public List<string> Upozorenja = new List<string>();
        public static ZelRuteRezultat Nema(params string[] upozorenja) { return new ZelRuteRezultat { Upozorenja = upozorenja.ToList() }; }
    }

    // Veza ili stanica pod telegramom za kartu: najhitniji nivo (0 sada, 1 kasnije danas, 2 naredna 3 dana), zatvor, brojevi telegrama
    public class ZelZatvorNaMapi { public int? VezaID, StanicaID; public int Nivo; public bool Zatvor; public List<string> Telegrami = new List<string>(); }

    public static class ZelTelegramiPravila
    {
        public const string Zatvor = "ZATVOR", Upozorenje = "UPOZORENJE";
        public static readonly string[] Vrste = { Zatvor, Upozorenje };
        public const int USada = 0, Danas = 1, Uskoro = 2, DanaUnapred = 3;
        public const int SatiVoznje = 6;              // okvir zatvora za rutu: od polaska narednih 6 h
        public const decimal RazlikaKm = 20m;
        public const int NajviseRuta = 5, K = 3;
        public const string RazlogKiM = "KIM", RazlogZatvor = "ZATVOR";
        static readonly TimeSpan KrajDana = new TimeSpan(23, 59, 0);

        public static string NazivVrste(string vrsta) { return vrsta == Zatvor ? "Zatvor" : vrsta == Upozorenje ? "Upozorenje" : ""; }
        public static string NazivNivoa(int nivo) { return nivo == 0 ? "U toku" : nivo == 1 ? "Kasnije danas" : "Naredna 3 dana"; }

        // Predlog vrste: ZATVOR kad kolosek sadrži „pruga“ ili počinje sa „svi“; inače UPOZORENJE
        public static string VrstaIzKoloseka(string kolosek)
        {
            string k = (kolosek ?? "").Trim().TrimEnd('.').ToLowerInvariant();
            return k.Contains("pruga") || k.StartsWith("svi") ? Zatvor : Upozorenje;
        }

        public static bool JedanKolosek(string kolosek) { string k = (kolosek ?? "").Trim().ToLowerInvariant(); return k == "levi" || k == "desni"; }

        // Okvir za zatvore: dan polaska od vremena polaska narednih 6 h; bez vremena ceo dan
        public static void Prozor(DateTime datum, TimeSpan? polazak, out DateTime od, out DateTime @do)
        {
            if (polazak.HasValue) { od = datum.Date + polazak.Value; @do = od.AddHours(SatiVoznje); }
            else { od = datum.Date; @do = datum.Date.AddDays(1); }
        }

        static TimeSpan BezSekundi(TimeSpan v) { return TimeSpan.FromMinutes(Math.Floor(v.TotalMinutes)); }
        static bool CeoDan(TimeSpan a, TimeSpan b) { return a == TimeSpan.Zero && (b == TimeSpan.Zero || b >= KrajDana); }

        // Dnevni prozor: TrajeOd–TrajeDo kad nisu ceo dan; inače vreme iz VaziOd/VaziDo, osim kad je neprekidan. False = neprekidno.
        public static bool DnevniProzor(ZelTelegramZaRutu t, out TimeSpan od, out TimeSpan @do)
        {
            od = @do = TimeSpan.Zero;
            if (t.TrajeOd.HasValue && t.TrajeDo.HasValue && !CeoDan(BezSekundi(t.TrajeOd.Value), BezSekundi(t.TrajeDo.Value)))
            {
                od = t.TrajeOd.Value; @do = t.TrajeDo.Value;
                return true;
            }
            if (!t.VaziDo.HasValue || t.Neprekidno) return false;
            TimeSpan a = BezSekundi(t.VaziOd.TimeOfDay), b = BezSekundi(t.VaziDo.Value.TimeOfDay);
            if (CeoDan(a, b) || a == b) return false;
            od = a; @do = b;
            return true;
        }

        // Telegram važi u [od, do], a dnevni prozor se preklapa sa vremenom; upit od 24 h ili više ignoriše dnevni prozor
        public static bool JeAktivan(ZelTelegramZaRutu t, DateTime od, DateTime @do)
        {
            if (t.VaziOd > @do || (t.VaziDo.HasValue && t.VaziDo.Value < od)) return false;
            TimeSpan x, y;
            if (!DnevniProzor(t, out x, out y) || (@do - od).TotalHours >= 24) return true;
            TimeSpan a = od.TimeOfDay, b = @do.TimeOfDay;
            var delovi = b >= a ? new[] { Tuple.Create(a, b) } : new[] { Tuple.Create(a, TimeSpan.FromHours(24)), Tuple.Create(TimeSpan.Zero, b) };
            return y >= x ? delovi.Any(p => p.Item1 < y && p.Item2 > x) : delovi.Any(p => p.Item2 > x || p.Item1 < y);
        }

        static string Oznaka(string s) { return string.IsNullOrWhiteSpace(s) ? null : s.Trim().ToUpperInvariant(); }

        // Pokrivanje veze: druga pruga ne pokriva; bez stanica pokriva celu prugu; isti par stanica u oba smera;
        // inače obe stanice veze između stanica telegrama po redosledu na pruzi. Telegram samo za stanicu ne zatvara vezu.
        public static bool Pokriva(ZelTelegramZaRutu t, ZelMrezaGrana v, ZelTelegramiPodaci podaci)
        {
            string tp = Oznaka(t.PrugaOznaka), vp = Oznaka(v.PrugaOznaka);
            if (tp != null && vp != null && tp != vp) return false;
            if (!t.OdID.HasValue || !t.DoID.HasValue) return tp != null && tp == vp;
            int a = t.OdID.Value, b = t.DoID.Value;
            if ((a == v.A && b == v.B) || (a == v.B && b == v.A)) return true;
            if (a == b || vp == null) return false;
            int? ra = podaci.RB(vp, a), rb = podaci.RB(vp, b), x = podaci.RB(vp, v.A), y = podaci.RB(vp, v.B);
            if (!ra.HasValue || !rb.HasValue || !x.HasValue || !y.HasValue) return false;
            return Math.Min(x.Value, y.Value) >= Math.Min(ra.Value, rb.Value) && Math.Max(x.Value, y.Value) <= Math.Max(ra.Value, rb.Value);
        }

        // Hitnost za kartu: u toku sada, pa kasnije danas, pa u naredna 3 dana; null = ne prikazuje se
        public static int? Nivo(ZelTelegramZaRutu t, DateTime sada)
        {
            if (JeAktivan(t, sada, sada)) return USada;
            if (JeAktivan(t, sada, sada.Date.AddDays(1).AddSeconds(-1))) return Danas;
            if (JeAktivan(t, sada.Date.AddDays(1), sada.Date.AddDays(1 + DanaUnapred).AddSeconds(-1))) return Uskoro;
            return null;
        }

        static void Spoji(Dictionary<int, ZelZatvorNaMapi> d, int kljuc, int? veza, int? stanica, int nivo, bool zatvor, string broj)
        {
            ZelZatvorNaMapi z;
            if (!d.TryGetValue(kljuc, out z)) { d[kljuc] = new ZelZatvorNaMapi { VezaID = veza, StanicaID = stanica, Nivo = nivo, Zatvor = zatvor, Telegrami = { broj } }; return; }
            z.Zatvor = nivo < z.Nivo ? zatvor : nivo == z.Nivo ? z.Zatvor || zatvor : z.Zatvor;
            z.Nivo = Math.Min(z.Nivo, nivo);
            if (!z.Telegrami.Contains(broj)) z.Telegrami.Add(broj);
        }

        // Zatvori i upozorenja na karti: veza uzima najhitniji nivo; telegram koji ne pokriva nijednu vezu je tačka na svojim stanicama
        public static List<ZelZatvorNaMapi> NaMapi(ZelMrezaPodaci mreza, ZelTelegramiPodaci podaci, DateTime sada)
        {
            var poVezi = new Dictionary<int, ZelZatvorNaMapi>(); var poStanici = new Dictionary<int, ZelZatvorNaMapi>();
            foreach (var t in podaci.Telegrami)
            {
                int? nivo = Nivo(t, sada);
                if (!nivo.HasValue) continue;
                bool zatvor = t.Vrsta == Zatvor, naVezi = false;
                foreach (var v in mreza.Veze.Where(v => v.Aktivna && Pokriva(t, v, podaci)))
                {
                    naVezi = true;
                    Spoji(poVezi, v.Id, v.Id, null, nivo.Value, zatvor, t.Broj);
                }
                if (naVezi) continue;
                foreach (int s in new[] { t.OdID, t.DoID }.Where(x => x.HasValue).Select(x => x.Value).Distinct())
                    Spoji(poStanici, s, null, s, nivo.Value, zatvor, t.Broj);
            }
            return poVezi.Values.OrderBy(x => x.VezaID).Concat(poStanici.Values.OrderBy(x => x.StanicaID)).ToList();
        }

        // Unos: broj, vrsta, mesto (pruga ili stanica), važenje i dnevni prozor; od bez do = samo stanica. Vraća poruku ili null.
        public static string Proveri(IDictionary<string, object> t)
        {
            string broj = Convert.ToString(t["Broj"]).Trim();
            if (broj.Length == 0) return "Unesite broj telegrama.";
            t["Broj"] = broj;
            if (!Vrste.Contains(Convert.ToString(t["Vrsta"]))) return "Vrsta telegrama je zatvor ili upozorenje.";
            string oznaka = Oznaka(t["PrugaOznaka"] as string);
            if (oznaka != null && (oznaka.Length > 6 || !Regex.IsMatch(oznaka, "^[A-Z]{1,2}[0-9]{1,3}$"))) return "Oznaka pruge je slovo ili dva slova i broj (M1, R5, L18, MP3).";
            t["PrugaOznaka"] = (object)oznaka ?? DBNull.Value;
            if (t["OdStaniceID"] == DBNull.Value && t["DoStaniceID"] != DBNull.Value) t["OdStaniceID"] = t["DoStaniceID"];
            if (t["OdStaniceID"] != DBNull.Value && t["DoStaniceID"] == DBNull.Value) t["DoStaniceID"] = t["OdStaniceID"];
            if (oznaka == null && t["OdStaniceID"] == DBNull.Value) return "Unesite prugu ili stanicu telegrama.";
            if (t["VaziDo"] != DBNull.Value && Convert.ToDateTime(t["VaziDo"]) <= Convert.ToDateTime(t["VaziOd"])) return "Kraj važenja mora biti posle početka.";
            if ((t["TrajeOd"] == DBNull.Value) != (t["TrajeDo"] == DBNull.Value)) return "Dnevni prozor ima oba vremena (od i do) ili nijedno.";
            return null;
        }
    }

    // Ruta sa telegramima: redosled pokušaja — traženi KiM sa zatvorima, sa KiM sa zatvorima, traženi KiM kroz zatvore, sa KiM kroz zatvore
    public static class ZelRutiranjeZastoji
    {
        public const string KrozZatvorUpozorenje = "Nema obilaska zatvora: svi putevi do odredišta prolaze kroz zatvor iz telegrama, pa je prikazana najkraća ruta kroz zatvor.";

        class Put { public List<int> Stanice; public List<ZelMrezaGrana> Veze; }

        static Put Najkraci(IEnumerable<ZelMrezaGrana> g, int od, int @do, ISet<int> bezVeza = null, ISet<int> bezStanica = null)
        {
            List<int> s; List<ZelMrezaGrana> v;
            return ZelRutiranje.Najkraci(g, od, @do, bezVeza, bezStanica, out s, out v) ? new Put { Stanice = s, Veze = v } : null;
        }

        static string Kljuc(List<ZelMrezaGrana> v) { return string.Join(",", v.Select(x => x.Id)); }

        public static ZelRuteRezultat Izracunaj(ZelMrezaPodaci mreza, ZelTelegramiPodaci podaci, ZelRutaZahtev z)
        {
            var stanice = mreza.Stanice.Where(s => s.Aktivna).ToDictionary(s => s.Id);
            if (!stanice.ContainsKey(z.OdID) || !stanice.ContainsKey(z.DoID)) return ZelRuteRezultat.Nema(ZelRutiranje.NemaStanice);
            if (z.OdID == z.DoID) return ZelRuteRezultat.Nema(ZelRutiranje.IstaStanica);
            DateTime? od = null, @do = null;
            var zatvori = new List<ZelTelegramZaRutu>(); var upozorenja = new List<ZelTelegramZaRutu>();
            if (!z.BezTelegrama && z.Datum.HasValue)
            {
                DateTime a, b;
                ZelTelegramiPravila.Prozor(z.Datum.Value, z.Polazak, out a, out b); od = a; @do = b;
                foreach (var t in podaci.Telegrami.Where(t => ZelTelegramiPravila.JeAktivan(t, a, b)))
                    (t.Vrsta == ZelTelegramiPravila.Zatvor ? zatvori : upozorenja).Add(t);
            }
            var veze = mreza.Veze.Where(v => stanice.ContainsKey(v.A) && stanice.ContainsKey(v.B)).ToList();
            var zatvorene = new HashSet<int>(veze.Where(v => zatvori.Any(t => ZelTelegramiPravila.Pokriva(t, v, podaci))).Select(v => v.Id));
            Func<bool, bool, List<ZelMrezaGrana>> graf = (kim, poZatvorima) => veze.Where(v => ZelRutiranje.Dozvoljena(v, z, kim) && !(poZatvorima && zatvorene.Contains(v.Id))).ToList();

            var pokusaji = new List<Tuple<bool, bool>> { Tuple.Create(z.SaKiM, true) };
            if (!z.SaKiM) pokusaji.Add(Tuple.Create(true, true));
            if (zatvorene.Count > 0) { pokusaji.Add(Tuple.Create(z.SaKiM, false)); if (!z.SaKiM) pokusaji.Add(Tuple.Create(true, false)); }
            Tuple<bool, bool> izabran = null; List<ZelMrezaGrana> izabraniGraf = null; Put prviPut = null;
            foreach (var p in pokusaji)
            {
                var g = graf(p.Item1, p.Item2);
                prviPut = Najkraci(g, z.OdID, z.DoID);
                if (prviPut != null) { izabran = p; izabraniGraf = g; break; }
            }
            if (prviPut == null) { var n = ZelRuteRezultat.Nema(ZelRutiranje.NemaPuta); n.ProzorOd = od; n.ProzorDo = @do; return n; }

            Func<Put, ZelRuta> ruta = put =>
            {
                var r = ZelRutiranje.Sazmi(stanice, z, put.Stanice, put.Veze);
                r.Zastoji = Zastoji(put.Veze, put.Stanice, z, zatvori, podaci);
                r.Telegrami = NaRuti(put.Veze, upozorenja, podaci);
                return r;
            };
            var prva = ruta(prviPut);
            if (izabran.Item1 && !z.SaKiM) prva.Upozorenja.Add(ZelRutiranje.PrekoKiMUpozorenje);
            ZelRuta krozZatvor = null;
            if (izabran.Item2 && zatvorene.Count > 0)
            {
                var najkraci = Najkraci(graf(izabran.Item1, false), z.OdID, z.DoID);
                if (najkraci != null && Kljuc(najkraci.Veze) != Kljuc(prviPut.Veze))
                {
                    var r = ruta(najkraci);
                    if (r.Zastoji.Any(x => x.Razlog == ZelTelegramiPravila.RazlogZatvor)) krozZatvor = r;
                }
            }
            bool nemaObilaska = !izabran.Item2 && prva.Zastoji.Any(x => x.Razlog == ZelTelegramiPravila.RazlogZatvor);
            var rute = new List<ZelRuta> { prva };
            if (z.Alternative)
                foreach (var kandidat in Kandidati(izabraniGraf, z.OdID, z.DoID, prviPut.Veze).Skip(1))
                {
                    if (rute.Count >= ZelTelegramiPravila.NajviseRuta) break;
                    decimal km = kandidat.Veze.Sum(v => v.Km);
                    if (rute.All(r => Math.Abs(r.UkupnoKm - km) > ZelTelegramiPravila.RazlikaKm)) rute.Add(ruta(kandidat));
                }
            var rez = new ZelRuteRezultat { Rute = rute, KrozZatvor = krozZatvor, NemaObilaska = nemaObilaska, ProzorOd = od, ProzorDo = @do };
            if (nemaObilaska) rez.Upozorenja.Add(KrozZatvorUpozorenje);
            return rez;
        }

        // Kandidati za alternative: K najkraćih puteva (Yen, K = 3, bez ponavljanja stanica), pa najbolji put bez svake veze prve rute
        static List<Put> Kandidati(List<ZelMrezaGrana> graf, int od, int @do, List<ZelMrezaGrana> prva)
        {
            var rezultat = new List<Put>();
            var p0 = Najkraci(graf, od, @do);
            if (p0 == null) return rezultat;
            rezultat.Add(p0);
            var kandidati = new List<Put>();
            while (rezultat.Count < ZelTelegramiPravila.K)
            {
                var poslednja = rezultat[rezultat.Count - 1];
                for (int i = 0; i < poslednja.Veze.Count; i++)
                {
                    var korenVeze = poslednja.Veze.Take(i).ToList(); var korenStanice = poslednja.Stanice.Take(i + 1).ToList();
                    var bezVeza = new HashSet<int>();
                    foreach (var r in rezultat)
                        if (r.Veze.Count > i && r.Veze.Take(i).Select(v => v.Id).SequenceEqual(korenVeze.Select(v => v.Id))) bezVeza.Add(r.Veze[i].Id);
                    var bezStanica = new HashSet<int>(korenStanice.Take(i));
                    var nastavak = Najkraci(graf, korenStanice[korenStanice.Count - 1], @do, bezVeza, bezStanica);
                    if (nastavak == null) continue;
                    var cela = new Put { Stanice = korenStanice.Concat(nastavak.Stanice.Skip(1)).ToList(), Veze = korenVeze.Concat(nastavak.Veze).ToList() };
                    string kljuc = Kljuc(cela.Veze);
                    if (!rezultat.Concat(kandidati).Any(r => Kljuc(r.Veze) == kljuc)) kandidati.Add(cela);
                }
                if (kandidati.Count == 0) break;
                var sledeca = kandidati.OrderBy(r => r.Veze.Sum(v => v.Km)).ThenBy(r => Kljuc(r.Veze), StringComparer.Ordinal).First();
                kandidati.Remove(sledeca);
                rezultat.Add(sledeca);
            }
            var vidjeno = new HashSet<string>(rezultat.Select(r => Kljuc(r.Veze)));
            var obilasci = new List<Put>();
            foreach (int veza in prva.Select(v => v.Id).Distinct())
            {
                var r = Najkraci(graf, od, @do, new HashSet<int> { veza });
                if (r != null && vidjeno.Add(Kljuc(r.Veze))) obilasci.Add(r);
            }
            rezultat.AddRange(obilasci.OrderBy(o => o.Veze.Sum(v => v.Km)));
            return rezultat;
        }

        // Zastoji spojeni u uzastopne deonice istog razloga: KiM bez zahteva i zatvor po telegramu
        public static List<ZelZastoj> Zastoji(List<ZelMrezaGrana> veze, List<int> stanice, ZelRutaZahtev z, List<ZelTelegramZaRutu> zatvori, ZelTelegramiPodaci podaci)
        {
            var otvoreni = new Dictionary<Tuple<string, string>, int[]>();   // razlog/telegram -> [od, do] indeksi veza
            var kmPo = new Dictionary<Tuple<string, string>, decimal>();
            var gotovi = new List<Tuple<int, ZelZastoj>>();
            Action<Tuple<string, string>> zatvori_ = k =>
            {
                var g = otvoreni[k];
                gotovi.Add(Tuple.Create(g[0], new ZelZastoj { Razlog = k.Item1, Telegram = k.Item2, OdID = stanice[g[0]], DoID = stanice[g[1] + 1], Km = kmPo[k] }));
                otvoreni.Remove(k); kmPo.Remove(k);
            };
            for (int i = 0; i < veze.Count; i++)
            {
                var v = veze[i];
                var razlozi = new List<Tuple<string, string>>();
                if (v.KiM && !z.SaKiM) razlozi.Add(Tuple.Create(ZelTelegramiPravila.RazlogKiM, (string)null));
                foreach (var t in zatvori.Where(t => ZelTelegramiPravila.Pokriva(t, v, podaci))) razlozi.Add(Tuple.Create(ZelTelegramiPravila.RazlogZatvor, t.Broj));
                foreach (var staro in otvoreni.Keys.Where(k => !razlozi.Contains(k)).ToList()) zatvori_(staro);
                foreach (var k in razlozi.Distinct())
                {
                    int[] g;
                    if (otvoreni.TryGetValue(k, out g)) { g[1] = i; kmPo[k] += v.Km; }
                    else { otvoreni[k] = new[] { i, i }; kmPo[k] = v.Km; }
                }
            }
            foreach (var staro in otvoreni.Keys.ToList()) zatvori_(staro);
            return gotovi.OrderBy(g => g.Item1).Select(g => g.Item2).ToList();
        }

        // Telegrami-upozorenja koji pokrivaju bar jednu vezu rute
        public static List<ZelTelegramNaRuti> NaRuti(List<ZelMrezaGrana> veze, List<ZelTelegramZaRutu> upozorenja, ZelTelegramiPodaci podaci)
        {
            var lista = new List<ZelTelegramNaRuti>();
            foreach (var t in upozorenja)
            {
                var pogodjena = veze.FirstOrDefault(v => ZelTelegramiPravila.Pokriva(t, v, podaci));
                if (pogodjena != null)
                    lista.Add(new ZelTelegramNaRuti { Broj = t.Broj, Napomena = t.Napomena, SmanjenKapacitet = pogodjena.Dvokolosecna == true && ZelTelegramiPravila.JedanKolosek(t.Kolosek) });
            }
            return lista;
        }
    }
}
