using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Dashboard železničkog transporta (Analize): pokazatelji za izabrani period i poređenje sa prethodnim periodom.
    // Vozovi se računaju po vremenu polaska (ETD); otkazani nisu u zbirovima. Tone, kola i kontejneri su kao u Pregledu:
    // najveća vrednost među pravcima Train-a (isti vagoni idu kroz oba pravca), bez unete vrednosti iz TrainList-a.
    // Kilometri su trase naloga za prevoz po datumu naloga, sati su zatvorene prijave mašinovođa i smene terenaca isečene granicama perioda.
    // Čiste funkcije, bez SQL-a; podatke čita ZelDashboardServis.

    /// <summary>Train u periodu (ETD) sa zbirovima pravaca i TrainList-a.</summary>
    public class ZelDashVoz
    {
        public int Id;
        public DateTime ETD;
        public string Status, TipPrevoza, Smer, Platilac, Relacija;
        public bool Zatvoren, Otkazan;
        public decimal NetoT, BrutoT;
        public int Kola, Kontejneri;
    }

    /// <summary>Zatvorena smena: mašinovođa na lokomotivi (prijava–odjava) ili terenac (prijava–odjava smene).</summary>
    public class ZelDashSmena
    {
        public bool Masinovodja;
        public int? LokomotivaID;
        public string Lokomotiva;
        public DateTime Od, Do;
    }

    /// <summary>Trasa naloga za prevoz (kilometri iz izračunate rute trase); nalog bez trasa je jedan red bez trase.</summary>
    public class ZelDashTrasa
    {
        public int NalogID;
        public DateTime Datum;
        public bool ImaTrasu, Rezi;
        public decimal? Km;
    }

    public class ZelDashPeriod
    {
        public string Kljuc;
        public DateTime Od, Do;                     // [Od, Do)
        public DateTime PrethodniOd, PrethodniDo;   // [PrethodniOd, PrethodniDo)
        public Func<DateTime, DateTime> Pomak;      // granica tekućeg perioda -> ista granica u prethodnom
        public string Jedinica;                     // dan, nedelja, mesec (stubići grafikona)
        public string Naziv, PrethodniNaziv;
    }

    public class ZelDashPodaci
    {
        public DateTime Sada;
        public ZelDashPeriod Period;
        public List<ZelDashVoz> Vozovi = new List<ZelDashVoz>();         // ETD u [PrethodniOd, Do)
        public List<ZelDashSmena> Smene = new List<ZelDashSmena>();      // seku [PrethodniOd, Do)
        public List<ZelDashTrasa> Trase = new List<ZelDashTrasa>();      // nalozi sa datumom u [PrethodniOd, Do)
        public bool ImaNaloge;                                           // tabele naloga postoje (Zeleznicki_Nalog_2026_12.sql)
        public int BezEtd;                                               // Train-ovi bez ETD nastali u tekućem periodu
        public int AktivneLokomotive;
    }

    /// <summary>Stubić grafikona: deo perioda i isti deo prethodnog perioda.</summary>
    public class ZelDashKanta
    {
        public DateTime Od, Do, PrethodniOd, PrethodniDo;
        public string Oznaka, Naziv, PrethodniNaziv;
        public double Vrednost, Prethodno;
    }

    /// <summary>Kartica pokazatelja: vrednost, promena prema prethodnom periodu i dodatni red.</summary>
    public class ZelDashKpi
    {
        public string Kljuc, Naslov, Vrednost, Promena, Pod, Opis;
        public int Smer;            // 1 rast, -1 pad, 0 isto ili bez poređenja
        public bool? RastJeDobar;   // null: promena bez ocene (npr. sati rada)
    }

    /// <summary>Red rang-liste (platilac, relacija, tip prevoza, lokomotiva) ili naslov grupe.</summary>
    public class ZelDashRed
    {
        public string Naziv, Tekst, Opis;
        public double Vrednost;
        public bool Ostali, Naslov;
    }

    public class ZelDashStanje
    {
        public List<ZelDashKpi> Kpi = new List<ZelDashKpi>();
        public List<ZelDashKanta> Trend = new List<ZelDashKanta>();
        public List<ZelDashRed> Platioci = new List<ZelDashRed>(), Relacije = new List<ZelDashRed>(), Struktura = new List<ZelDashRed>(), Lokomotive = new List<ZelDashRed>();
        public string NaslovTrenda, NapomenaLokomotiva, Napomena;
    }

    public static class ZelDashboardPravila
    {
        public const string Mesec = "mesec", ProsliMesec = "prosli-mesec", Godina = "godina", ProslaGodina = "prosla-godina", Meseci12 = "12-meseci", Izabrano = "izabrano";
        public const string Vozovi = "vozovi", Neto = "neto", Kola = "kola", Kontejneri = "kontejneri";
        public const string Dan = "dan", Nedelja = "nedelja", MesecJ = "mesec";
        public const int RangMax = 7;

        public static readonly string[] Periodi = { Mesec, ProsliMesec, Godina, ProslaGodina, Meseci12 };
        public static readonly string[] NaziviPerioda = { "Ovaj mesec", "Prošli mesec", "Ova godina", "Prošla godina", "12 meseci" };
        public static readonly string[] Mere = { Vozovi, Neto, Kola, Kontejneri };
        public static readonly string[] NaziviMera = { "Vozovi", "Neto t", "Kola", "Kontejneri" };

        public static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly string[] Meseci = { "januar", "februar", "mart", "april", "maj", "jun", "jul", "avgust", "septembar", "oktobar", "novembar", "decembar" };
        static readonly string[] MeseciKratko = { "jan", "feb", "mar", "apr", "maj", "jun", "jul", "avg", "sep", "okt", "nov", "dec" };
        static readonly string[] Dani = { "ned", "pon", "uto", "sre", "čet", "pet", "sub" };

        // ---------------------------------------------------------------- period

        /// <summary>Period po izboru i prethodni period sa kojim se poredi. Danas je datum servera baze.</summary>
        public static ZelDashPeriod Period(string kljuc, DateTime danas, DateTime izabranoOd, DateTime izabranoDo)
        {
            danas = danas.Date;
            DateTime sutra = danas.AddDays(1), prviUMesecu = new DateTime(danas.Year, danas.Month, 1), prviUGodini = new DateTime(danas.Year, 1, 1);
            var p = new ZelDashPeriod { Kljuc = kljuc };
            Func<DateTime, DateTime> godinuRanije = d => d.AddYears(-1);
            switch (kljuc)
            {
                case Mesec:
                    // Od prvog u mesecu do danas, prema istim danima prošlog meseca (najviše do kraja prošlog meseca)
                    p.Od = prviUMesecu; p.Do = sutra;
                    p.PrethodniOd = prviUMesecu.AddMonths(-1);
                    p.PrethodniDo = Min(p.PrethodniOd.AddDays((p.Do - p.Od).Days), prviUMesecu);
                    p.Pomak = DaniOd(p.Od, p.PrethodniOd);
                    break;
                case ProsliMesec:
                    p.Do = prviUMesecu; p.Od = prviUMesecu.AddMonths(-1);
                    p.PrethodniDo = p.Od; p.PrethodniOd = p.Od.AddMonths(-1);
                    p.Pomak = DaniOd(p.Od, p.PrethodniOd);
                    break;
                case Godina:
                    p.Od = prviUGodini; p.Do = sutra;
                    p.PrethodniOd = godinuRanije(p.Od); p.PrethodniDo = godinuRanije(p.Do);
                    p.Pomak = godinuRanije;
                    break;
                case ProslaGodina:
                    p.Do = prviUGodini; p.Od = prviUGodini.AddYears(-1);
                    p.PrethodniOd = godinuRanije(p.Od); p.PrethodniDo = p.Od;
                    p.Pomak = godinuRanije;
                    break;
                case Meseci12:
                    p.Od = prviUMesecu.AddMonths(-11); p.Do = sutra;
                    p.PrethodniOd = godinuRanije(p.Od); p.PrethodniDo = godinuRanije(p.Do);
                    p.Pomak = godinuRanije;
                    break;
                default:
                    // Izabrani datumi (oba uključena), prema periodu iste dužine neposredno pre njega
                    p.Kljuc = Izabrano;
                    p.Od = Min(izabranoOd.Date, izabranoDo.Date); p.Do = Max(izabranoOd.Date, izabranoDo.Date).AddDays(1);
                    int dana = (p.Do - p.Od).Days;
                    p.PrethodniOd = p.Od.AddDays(-dana); p.PrethodniDo = p.Od;
                    p.Pomak = d => d.AddDays(-dana);
                    break;
            }
            int duzina = (p.Do - p.Od).Days;
            p.Jedinica = duzina <= 31 ? Dan : duzina <= 92 ? Nedelja : MesecJ;
            p.Naziv = NazivPerioda(p.Od, p.Do);
            p.PrethodniNaziv = NazivPerioda(p.PrethodniOd, p.PrethodniDo);
            return p;
        }

        static Func<DateTime, DateTime> DaniOd(DateTime od, DateTime prethodniOd)
        {
            return d => prethodniOd.AddDays((d - od).Days);
        }

        static DateTime Min(DateTime a, DateTime b) { return a < b ? a : b; }
        static DateTime Max(DateTime a, DateTime b) { return a > b ? a : b; }

        /// <summary>Naziv perioda [od, do): „decembar 2026.“, „2025. godina“, „1.–23.12.2026.“, „24.12.2025.–23.12.2026.“</summary>
        public static string NazivPerioda(DateTime od, DateTime doIskljucivo)
        {
            if (doIskljucivo <= od) return "—";
            DateTime kraj = doIskljucivo.AddDays(-1);
            if (od.Day == 1 && od.Month == 1 && doIskljucivo == od.AddYears(1)) return od.Year.ToString(Inv) + ". godina";
            if (od.Day == 1 && doIskljucivo == od.AddMonths(1)) return Meseci[od.Month - 1] + " " + od.Year.ToString(Inv) + ".";
            if (od == kraj) return od.ToString("d.M.yyyy.", Inv);
            if (od.Year == kraj.Year && od.Month == kraj.Month) return od.Day.ToString(Inv) + ".–" + kraj.ToString("d.M.yyyy.", Inv);
            if (od.Year == kraj.Year) return od.ToString("d.M.", Inv) + "–" + kraj.ToString("d.M.yyyy.", Inv);
            return od.ToString("d.M.yyyy.", Inv) + "–" + kraj.ToString("d.M.yyyy.", Inv);
        }

        /// <summary>Stubići: dani (do 31 dan), nedelje od početka perioda (do 92 dana) ili meseci; isti deo prethodnog perioda je isečen njegovim granicama.</summary>
        public static List<ZelDashKanta> Kante(ZelDashPeriod p)
        {
            var lista = new List<ZelDashKanta>();
            DateTime a = p.Od;
            while (a < p.Do)
            {
                DateTime b = p.Jedinica == Dan ? a.AddDays(1) : p.Jedinica == Nedelja ? a.AddDays(7) : new DateTime(a.Year, a.Month, 1).AddMonths(1);
                if (b > p.Do) b = p.Do;
                var k = new ZelDashKanta { Od = a, Do = b };
                k.PrethodniOd = Max(p.PrethodniOd, Min(p.Pomak(a), p.PrethodniDo));
                k.PrethodniDo = Max(k.PrethodniOd, Min(p.Pomak(b), p.PrethodniDo));
                if (p.Jedinica == Dan)
                {
                    k.Oznaka = a.Day.ToString(Inv);
                    k.Naziv = Dani[(int)a.DayOfWeek] + " " + a.ToString("d.M.yyyy.", Inv);
                    k.PrethodniNaziv = k.PrethodniDo > k.PrethodniOd ? Dani[(int)k.PrethodniOd.DayOfWeek] + " " + k.PrethodniOd.ToString("d.M.yyyy.", Inv) : null;
                }
                else
                {
                    k.Oznaka = p.Jedinica == Nedelja ? a.ToString("d.M.", Inv)
                        : MeseciKratko[a.Month - 1] + (a.Month == 1 || lista.Count == 0 ? " " + a.ToString("yy", Inv) : "");
                    k.Naziv = NazivPerioda(a, b);
                    k.PrethodniNaziv = k.PrethodniDo > k.PrethodniOd ? NazivPerioda(k.PrethodniOd, k.PrethodniDo) : null;
                }
                lista.Add(k);
                a = b;
            }
            return lista;
        }

        // ---------------------------------------------------------------- mere

        public static string NazivMere(string mera)
        {
            int i = Array.IndexOf(Mere, mera);
            return i < 0 ? NaziviMera[0] : NaziviMera[i];
        }

        public static Func<ZelDashVoz, double> Mera(string mera)
        {
            switch (mera)
            {
                case Neto: return v => (double)v.NetoT;
                case Kola: return v => v.Kola;
                case Kontejneri: return v => v.Kontejneri;
                default: return v => 1;
            }
        }

        public static string Broj(double n) { return Math.Round(n, 1).ToString("#,##0.#", Sr); }
        public static string Ceo(double n) { return Math.Round(n).ToString("#,##0", Sr); }
        public static string Vrednost(string mera, double n) { return mera == Neto ? Broj(n) : Ceo(n); }

        static IEnumerable<ZelDashVoz> U(IEnumerable<ZelDashVoz> vozovi, DateTime od, DateTime @do) { return vozovi.Where(v => v.ETD >= od && v.ETD < @do); }

        /// <summary>Promena prema prethodnom periodu: „▲ 12 % · prethodno 1.234“, „▼ 3,5 % · …“, „isto · …“; kad je prethodno 0 samo strelica.</summary>
        public static string Promena(double tekuce, double prethodno, string prethodnoTekst, out int smer)
        {
            tekuce = Math.Round(tekuce, 2); prethodno = Math.Round(prethodno, 2);
            smer = tekuce > prethodno ? 1 : tekuce < prethodno ? -1 : 0;
            string pre = " · prethodno " + prethodnoTekst;
            if (smer == 0) return "isto" + pre;
            if (prethodno == 0) return "▲" + pre;
            double proc = Math.Abs(100.0 * (tekuce - prethodno) / prethodno);
            string tekst = proc < 10 ? proc.ToString("#,##0.#", Sr) : Math.Round(proc).ToString("#,##0", Sr);
            return (smer > 0 ? "▲ " : "▼ ") + tekst + " %" + pre;
        }

        static ZelDashKpi Kpi(string kljuc, string naslov, double tekuce, double prethodno, Func<double, string> format, string pod, string prethodniNaziv, bool? rastJeDobar)
        {
            int smer;
            string promena = Promena(tekuce, prethodno, format(prethodno), out smer);
            return new ZelDashKpi
            {
                Kljuc = kljuc, Naslov = naslov, Vrednost = format(tekuce), Pod = pod, Promena = promena, Smer = smer, RastJeDobar = rastJeDobar,
                Opis = naslov + ": " + format(tekuce) + "\n" + prethodniNaziv + ": " + format(prethodno)
            };
        }

        /// <summary>Sati smene unutar [od, do) (isto kao analiza prijava: sati se seku granicama perioda).</summary>
        public static double Sati(ZelDashSmena s, DateTime od, DateTime @do)
        {
            DateTime a = s.Od < od ? od : s.Od, b = s.Do > @do ? @do : s.Do;
            return b <= a ? 0 : (double)ZelPrijavePravila.Sati(a, b);
        }

        // ---------------------------------------------------------------- stanje ekrana

        public static ZelDashStanje Stanje(ZelDashPodaci d, string mera)
        {
            var p = d.Period;
            var s = new ZelDashStanje();
            var svi = d.Vozovi;
            var tek = U(svi, p.Od, p.Do).ToList();
            var pre = U(svi, p.PrethodniOd, p.PrethodniDo).ToList();
            var tekZ = tek.Where(v => !v.Otkazan).ToList();
            var preZ = pre.Where(v => !v.Otkazan).ToList();
            string pn = p.PrethodniNaziv;

            // Kartice
            int zavrseno = tekZ.Count(v => v.Zatvoren), otkazano = tek.Count(v => v.Otkazan);
            s.Kpi.Add(Kpi(Vozovi, "Vozovi", tekZ.Count, preZ.Count, Ceo,
                "završeno " + Ceo(zavrseno) + " · otkazano " + Ceo(otkazano), pn, true));
            double neto = tekZ.Sum(v => (double)v.NetoT), bruto = tekZ.Sum(v => (double)v.BrutoT);
            s.Kpi.Add(Kpi(Neto, "Neto t", neto, preZ.Sum(v => (double)v.NetoT), Broj, "bruto " + Broj(bruto) + " t", pn, true));
            double kola = tekZ.Sum(v => v.Kola);
            s.Kpi.Add(Kpi(Kola, "Kola", kola, preZ.Sum(v => v.Kola), Ceo,
                tekZ.Count == 0 ? "prosečno — po vozu" : "prosečno " + Broj(kola / tekZ.Count) + " po vozu", pn, true));
            double kont = tekZ.Sum(v => v.Kontejneri);
            int saKont = tekZ.Count(v => v.Kontejneri > 0);
            s.Kpi.Add(Kpi(Kontejneri, "Kontejneri", kont, preZ.Sum(v => v.Kontejneri), Ceo, "u " + Ceo(saKont) + " " + Vozova(saKont), pn, true));

            if (d.ImaNaloge)
            {
                var tr = d.Trase.Where(t => t.Datum >= p.Od && t.Datum < p.Do).ToList();
                var trP = d.Trase.Where(t => t.Datum >= p.PrethodniOd && t.Datum < p.PrethodniDo).ToList();
                double km = tr.Sum(t => (double)(t.Km ?? 0)), rezi = tr.Where(t => t.Rezi).Sum(t => (double)(t.Km ?? 0));
                int naloga = tr.Select(t => t.NalogID).Distinct().Count(), bezKm = tr.Count(t => t.ImaTrasu && t.Km == null);
                string pod = "režijski " + Ceo(rezi) + " · naloga " + Ceo(naloga) + (bezKm > 0 ? " · bez rute " + Ceo(bezKm) : "");
                s.Kpi.Add(Kpi("km", "Kilometri", km, trP.Sum(t => (double)(t.Km ?? 0)), Ceo, pod, pn, true));
            }
            else
                s.Kpi.Add(new ZelDashKpi { Kljuc = "km", Naslov = "Kilometri", Vrednost = "—", Promena = "nalozi za prevoz nisu u bazi", Pod = "Zeleznicki_Nalog_2026_12.sql" });

            double satiM = d.Smene.Where(x => x.Masinovodja).Sum(x => Sati(x, p.Od, p.Do)), satiT = d.Smene.Where(x => !x.Masinovodja).Sum(x => Sati(x, p.Od, p.Do));
            double satiP = d.Smene.Sum(x => Sati(x, p.PrethodniOd, p.PrethodniDo));
            s.Kpi.Add(Kpi("sati", "Sati rada", satiM + satiT, satiP, Ceo,
                "mašinovođe " + Ceo(satiM) + " · terenci " + Ceo(satiT), pn, null));

            // Grafikon po danima, nedeljama ili mesecima
            var meraF = Mera(mera);
            s.NaslovTrenda = NazivMere(mera) + " po " + (p.Jedinica == Dan ? "danima" : p.Jedinica == Nedelja ? "nedeljama" : "mesecima");
            s.Trend = Kante(p);
            foreach (var k in s.Trend)
            {
                k.Vrednost = U(tekZ, k.Od, k.Do).Sum(meraF);
                k.Prethodno = U(preZ, k.PrethodniOd, k.PrethodniDo).Sum(meraF);
            }

            // Rang-liste po izabranoj meri
            s.Platioci = Rang(tekZ, v => v.Platilac, meraF, mera, "Bez platioca", "platilaca");
            s.Relacije = Rang(tekZ, v => v.Relacija, meraF, mera, "Bez relacije", "relacija");
            s.Struktura.Add(new ZelDashRed { Naziv = "Tip prevoza", Naslov = true });
            s.Struktura.AddRange(Rang(tekZ, v => v.TipPrevoza, meraF, mera, "Bez tipa prevoza", "tipova", 5));
            s.Struktura.Add(new ZelDashRed { Naziv = "Smer", Naslov = true });
            s.Struktura.AddRange(Rang(tekZ, v => SmerText(v.Smer), meraF, mera, "Bez smera", "smerova", 3));

            // Lokomotive: sati sa prijavljenim mašinovođom i udeo u raspoloživom vremenu (do sada, za tekući period)
            DateTime kraj = p.Do < d.Sada ? p.Do : d.Sada;
            double raspolozivo = Math.Max(0, (kraj - p.Od).TotalHours);
            var lok = d.Smene.Where(x => x.Masinovodja).GroupBy(x => x.Lokomotiva ?? "")
                .Select(g => new { Naziv = g.Key, Sati = g.Sum(x => Sati(x, p.Od, p.Do)), Smena = g.Count(x => Sati(x, p.Od, p.Do) > 0) })
                .Where(x => x.Sati > 0).OrderByDescending(x => x.Sati).ThenBy(x => x.Naziv, StringComparer.CurrentCulture).ToList();
            foreach (var l in lok.Take(RangMax))
            {
                string udeo = raspolozivo > 0 ? Broj(100.0 * l.Sati / raspolozivo) + " %" : "—";
                s.Lokomotive.Add(new ZelDashRed
                {
                    Naziv = l.Naziv, Vrednost = l.Sati, Tekst = Ceo(l.Sati) + " · " + udeo,
                    Opis = "Lokomotiva " + l.Naziv + "\n" + Broj(l.Sati) + " h sa mašinovođom (" + udeo + " vremena)\nsmena: " + Ceo(l.Smena)
                });
            }
            if (lok.Count > RangMax)
            {
                var ostali = lok.Skip(RangMax).ToList();
                s.Lokomotive.Add(new ZelDashRed { Naziv = "Ostale (" + ostali.Count + ")", Vrednost = ostali.Sum(x => x.Sati), Tekst = Ceo(ostali.Sum(x => x.Sati)), Ostali = true,
                    Opis = string.Join(", ", ostali.Select(x => x.Naziv)) });
            }
            double ukupnoLok = lok.Sum(x => x.Sati);
            s.NapomenaLokomotiva = "aktivnih " + Ceo(d.AktivneLokomotive) + (d.AktivneLokomotive > 0 && raspolozivo > 0
                ? " · prosečno " + Broj(100.0 * ukupnoLok / (d.AktivneLokomotive * raspolozivo)) + " %" : "");

            s.Napomena = "Vozovi se računaju po vremenu polaska (ETD), otkazani nisu u zbirovima."
                + (d.BezEtd > 0 ? " Bez vremena polaska (nisu u pregledu): " + Ceo(d.BezEtd) + " " + Vozova(d.BezEtd) + " nastalih u periodu." : "");
            return s;
        }

        public static string SmerText(string smer)
        {
            if (string.IsNullOrWhiteSpace(smer)) return null;
            smer = smer.Trim().ToUpperInvariant();
            return smer == "DOLAZNI" ? "Dolazni" : smer == "ODLAZNI" ? "Odlazni" : smer;
        }

        static string Vozova(int n)
        {
            int d = n % 10, s = n % 100;
            return d == 1 && s != 11 ? "voz" : d >= 2 && d <= 4 && (s < 12 || s > 14) ? "voza" : "vozova";
        }

        /// <summary>Rang po meri: prvih n-1 i „Ostali“ kad grupa ima više od n; udeo u ukupnom u opisu.</summary>
        public static List<ZelDashRed> Rang(IEnumerable<ZelDashVoz> vozovi, Func<ZelDashVoz, string> kljuc, Func<ZelDashVoz, double> mera, string meraKljuc,
            string prazno, string mnozina, int n = RangMax)
        {
            var grupe = vozovi.GroupBy(v => string.IsNullOrWhiteSpace(kljuc(v)) ? prazno : kljuc(v).Trim())
                .Select(g => new { Naziv = g.Key, Vrednost = g.Sum(mera), Vozova = g.Count() })
                .Where(x => x.Vrednost > 0)
                .OrderByDescending(x => x.Vrednost).ThenBy(x => x.Naziv, StringComparer.CurrentCulture).ToList();
            double ukupno = grupe.Sum(x => x.Vrednost);
            Func<double, string> udeo = v => ukupno > 0 ? Broj(100.0 * v / ukupno) + " %" : "—";
            string jedinica = meraKljuc == Neto ? " t" : meraKljuc == Vozovi ? "" : " " + NazivMere(meraKljuc).ToLower(Sr);
            var lista = new List<ZelDashRed>();
            int prvih = grupe.Count > n ? n - 1 : grupe.Count;
            foreach (var g in grupe.Take(prvih))
                lista.Add(new ZelDashRed
                {
                    Naziv = g.Naziv, Vrednost = g.Vrednost, Tekst = Vrednost(meraKljuc, g.Vrednost),
                    Opis = g.Naziv + "\n" + (meraKljuc == Vozovi ? "" : Vrednost(meraKljuc, g.Vrednost) + jedinica + " · ") + Ceo(g.Vozova) + " " + Vozova(g.Vozova) + "\nudeo " + udeo(g.Vrednost)
                });
            if (grupe.Count > prvih)
            {
                var ostali = grupe.Skip(prvih).ToList();
                double v = ostali.Sum(x => x.Vrednost);
                lista.Add(new ZelDashRed
                {
                    Naziv = "Ostali (" + ostali.Count + ")", Vrednost = v, Tekst = Vrednost(meraKljuc, v), Ostali = true,
                    Opis = "Još " + ostali.Count + " " + mnozina + "\n" + Vrednost(meraKljuc, v) + jedinica + " · udeo " + udeo(v)
                });
            }
            return lista;
        }

        /// <summary>Lepe podele ose: 0, korak, 2·korak... do vrednosti ≥ max (korak 1, 2, 2,5 ili 5 ·10^n).</summary>
        public static List<double> Podele(double max, int okvirno = 4)
        {
            if (max <= 0) max = 1;
            double grubo = max / okvirno, red = Math.Pow(10, Math.Floor(Math.Log10(grubo))), korak = red;
            foreach (double m in new[] { 1, 2, 2.5, 5, 10 })
                if (m * red >= grubo) { korak = m * red; break; }
            if (korak < 1 && max >= 1) korak = 1;
            var lista = new List<double>();
            for (double v = 0; v < max + korak * 0.999; v += korak) lista.Add(Math.Round(v, 6));
            return lista;
        }
    }
}
