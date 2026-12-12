using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Pregled železničkog saobraćaja (Amtegra PregledZeleznickogHome + FleetDashboardView Kind=Rail, RailDashboardRules, 055/062). SAMO PREGLED.
    // Amtegra čita vozove i radne naloge Terminala; ovde je izvor sam modul: Train (ZelTrain, pravci), TrainList (ZelTrainListe i stavke),
    // teretnice (ZelTeretnice), istorija Train-a (ZelTrainLog) i lokomotive (ZelLokomotive, zauzetost, prijave). Radni nalozi Terminala nisu deo modula.
    // Zamene u odnosu na Amtegru (isti raspored ekrana, isti tabovi, iste kartice):
    //  - Datum voza = ETD Train-a; smer D/O (Terminal) ne postoji, umesto njega je tip prevoza.
    //  - Status FO/VE/AN -> status iz šifarnika Statusi vozova (redosled, oznaka Zatvoren); otkazan = zatvoren status čiji naziv počinje sa „Otkaz“.
    //  - RN realizovano/ukupno -> koraci Train-a: Train, TrainList, Teretnica, Teretnica zaključena, Završen (zatvoren status).
    //  - Tok vozova: kolona po statusu (umesto Najavljen/Potvrđen/U obradi/Završen); zatvoreni statusi samo poslednjih 7 dana.
    //  - Aktivnost službe: istorija Train-a danas (umesto loga kontejnera); KPI „Čeka potvrdu uvoza“ -> „Čeka TrainList“, peti KPI su lokomotive.
    // Čiste funkcije, bez baze; „sada“ je vreme servera baze.

    public class ZelPregledVoz
    {
        public int Id;
        public int? IzvorniID;
        public int StatusID;
        public string Status, TipPrevoza, Platilac, Relacija;
        public bool Zatvoren, Otkazan;
        public DateTime? ETD;
        public DateTime CreatedAt;
        public DateTime? ModifiedAt;
        public int Stanica1ID, Stanica3ID;
        public int? Stanica2ID;
        public int Kola, Kontejneri, Liste, Teretnice, TeretniceZakljucene;
        public decimal? BrutoT;
        public DateTime? ListaUvezena, TeretnicaOd, TeretnicaDo, Zakljuceno;

        public string Broj
        {
            get { return Id.ToString(CultureInfo.InvariantCulture) + (IzvorniID.HasValue ? " (" + IzvorniID.Value.ToString(CultureInfo.InvariantCulture) + ")" : ""); }
        }

        public IEnumerable<int> Stanice
        {
            get
            {
                yield return Stanica1ID;
                if (Stanica2ID.HasValue) yield return Stanica2ID.Value;
                yield return Stanica3ID;
            }
        }
    }

    public class ZelPregledStatus
    {
        public int Id;
        public string Naziv;
        public int? Redosled;
        public bool Zatvoren, Aktivan;
    }

    public class ZelPregledStanica
    {
        public int Id;
        public string Naziv;
        public double? Lat, Lon;
    }

    public class ZelPregledLog
    {
        public DateTime Vreme;
        public int TrainID;
        public string Akcija, Opis, Korisnik;
    }

    public class ZelPregledLokomotive
    {
        public int Aktivne, URadu, Zauzete;
    }

    // Sve što servis pročita za jedan tab
    public class ZelPregledPodaci
    {
        public DateTime Sada;
        public List<ZelPregledVoz> Vozovi = new List<ZelPregledVoz>();
        public List<ZelPregledStatus> Statusi = new List<ZelPregledStatus>();
        public Dictionary<int, ZelPregledStanica> Stanice = new Dictionary<int, ZelPregledStanica>();
        public List<ZelPregledLog> Log = new List<ZelPregledLog>();
        public ZelPregledLokomotive Lokomotive = new ZelPregledLokomotive();
    }

    public class ZelPregledKpi
    {
        public string Kljuc, Naslov, Pod;
        public int Vrednost;
    }

    // Red liste na kartici (U prevozu, Sledeći polasci, Stanje vozova, Aktivnost službe)
    public class ZelPregledStavka
    {
        public int TrainID;
        public DateTime? Vreme;
        public string Levo, Naslov, Pod, Stanje, StanjeText;
        public double? Procenat;
    }

    public class ZelPregledBroj
    {
        public string Kljuc, Naziv;
        public int Broj;
        public bool Zatvoren;
    }

    public class ZelPregledStanje
    {
        public DateTime Danas, Sada;
        public int UPrevozu, Uskoro, ZavrsenoDanas;
        public string Naslov;
        public List<ZelPregledKpi> Kpi = new List<ZelPregledKpi>();
        public List<ZelPregledStavka> Transit = new List<ZelPregledStavka>();
        public List<ZelPregledStavka> Sledeci = new List<ZelPregledStavka>();
        public List<ZelPregledBroj> Spremnost = new List<ZelPregledBroj>();
        public List<ZelPregledStavka> SpremnostStavke = new List<ZelPregledStavka>();
        public List<ZelPregledStavka> Aktivnost = new List<ZelPregledStavka>();
    }

    // Red taba Polasci (lista)
    public class ZelPregledPolazak
    {
        public int TrainID;
        public string Train, Tip, Relacija, TrainList, Teretnice, Status, Stanje, StanjeText, Za;
        public DateTime? ETD;
        public bool TacnoVreme;
        public int Kola, Kontejneri;
    }

    public class ZelOsaStavka
    {
        public int TrainID;
        public string Vrsta;      // voz, lista, teretnica
        public DateTime Od;
        public DateTime? Do;
        public string Stanje;     // planirano, ceka, u-toku, zavrseno
        public string Oznaka, Opis;
        public bool TacnoVreme = true;
    }

    public class ZelOsaRed
    {
        public int TrainID;
        public string Naslov, Pod;
        public List<ZelOsaStavka> Stavke = new List<ZelOsaStavka>();
    }

    public class ZelPregledOsa
    {
        public DateTime Od, Sada, Danas;
        public int Dana;
        public List<ZelOsaRed> Redovi = new List<ZelOsaRed>();
        public List<ZelOsaStavka> BezVremena = new List<ZelOsaStavka>();
        public List<ZelOsaStavka> Spisak = new List<ZelOsaStavka>();
        public DateTime Do { get { return Od.AddDays(Dana); } }
    }

    public class ZelTokKolona
    {
        public int StatusID;
        public string Naziv;
        public bool Zatvoren;
        public int Ukupno;
        public List<ZelPregledVoz> Kartice = new List<ZelPregledVoz>();
    }

    public class ZelPregledTok
    {
        public List<ZelTokKolona> Kolone = new List<ZelTokKolona>();
        public int NijeKrenulo, UToku;
        public string Naslov;
    }

    public class ZelNedelja
    {
        public DateTime Ponedeljak;
        public double Vrednost;
        public double? Sekundarno;
    }

    public class ZelPregledIzvestaj
    {
        public string Kljuc, Naslov, Sekundarno;
        public int Nedelja;
        public List<ZelNedelja> Nedelje = new List<ZelNedelja>();
        public List<KeyValuePair<string, string>> Statistika = new List<KeyValuePair<string, string>>();
        public List<ZelPregledVoz> Vozovi = new List<ZelPregledVoz>();
    }

    public class ZelPregledKorak
    {
        public string Naziv;
        public int Stanje;   // 0 urađeno, 1 trenutni, 2 predstoji
    }

    public class ZelPregledDetalj
    {
        public int TrainID;
        public string Naslov, Podnaslov;
        public List<ZelPregledKorak> Koraci = new List<ZelPregledKorak>();
        public List<KeyValuePair<string, string>> Podaci = new List<KeyValuePair<string, string>>();
        public List<ZelPregledLog> Istorija = new List<ZelPregledLog>();
    }

    public static class ZelPregledPravila
    {
        public const int AktivnostMax = 8, SledeciMax = 5, SpremnostMax = 10, TokMax = 50, ZavrsenoDana = 7, Uskoro = 3, PolaziSati = 24;
        public const string Planirano = "planirano", Ceka = "ceka", UToku = "u-toku", Zavrseno = "zavrseno", Polazi = "polazi", UskoroK = "uskoro";
        public static readonly string[] NaziviKoraka = { "Train", "TrainList", "Teretnica", "Teretnica zaključena", "Završen" };
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");

        // ---------------------------------------------------------------- osnovno

        public static bool JeOtkazan(string nazivStatusa, bool zatvoren)
        {
            return zatvoren && (nazivStatusa ?? "").Trim().StartsWith("Otkaz", StringComparison.OrdinalIgnoreCase);
        }

        public static bool Ziv(ZelPregledVoz v) { return !v.Otkazan; }
        public static bool Zavrsen(ZelPregledVoz v) { return v.Zatvoren && !v.Otkazan; }
        public static bool UTokuJe(ZelPregledVoz v, DateTime sada) { return !v.Zatvoren && v.ETD.HasValue && v.ETD.Value <= sada; }
        public static bool UskoroJe(ZelPregledVoz v, DateTime sada) { return !v.Zatvoren && v.ETD.HasValue && v.ETD.Value >= sada && v.ETD.Value <= sada.AddHours(Uskoro); }
        public static bool TacnoVreme(DateTime d) { return d.TimeOfDay != TimeSpan.Zero; }

        // Vreme poslednje promene (zatvoren Train: kad je zatvoren)
        public static DateTime Promena(ZelPregledVoz v) { return v.ModifiedAt ?? v.CreatedAt; }

        public static DateTime Ponedeljak(DateTime d)
        {
            d = d.Date;
            int pomak = ((int)d.DayOfWeek + 6) % 7;
            return d.AddDays(-pomak);
        }

        public static string Pozdrav(int sat) { return sat < 12 ? "Dobro jutro" : sat < 18 ? "Dobar dan" : "Dobro veče"; }

        // Trajanje „4 h 30 min“ (Amtegra FleetRules.Duration)
        public static string Trajanje(TimeSpan t)
        {
            int minuta = (int)Math.Round(Math.Max(0, t.TotalMinutes));
            int h = minuta / 60, m = minuta % 60;
            return h == 0 ? m + " min" : m == 0 ? h + " h" : h + " h " + m + " min";
        }

        public static string Vreme(DateTime? d, bool saDatumom)
        {
            if (!d.HasValue) return "—";
            if (!TacnoVreme(d.Value)) return d.Value.ToString("dd.MM.", CultureInfo.InvariantCulture) + " bez vremena";
            return d.Value.ToString(saDatumom ? "dd.MM. HH:mm" : "HH:mm", CultureInfo.InvariantCulture);
        }

        public static string Broj(int n) { return n.ToString("#,##0", Sr); }
        public static string Broj(double n) { return n.ToString("#,##0.#", Sr); }

        // Koraci Train-a (umesto RN realizovano/ukupno): Train, TrainList, Teretnica, Teretnica zaključena, Završen
        public static bool[] Uradjeno(ZelPregledVoz v)
        {
            return new[] { true, v.Liste > 0, v.Teretnice > 0, v.Teretnice > 0 && v.TeretniceZakljucene >= v.Teretnice, Zavrsen(v) };
        }

        public static int UradjenoKoraka(ZelPregledVoz v) { return Uradjeno(v).Count(x => x); }

        public static double Procenat(ZelPregledVoz v) { return Math.Round(100.0 * UradjenoKoraka(v) / NaziviKoraka.Length, 1); }

        public static List<ZelPregledKorak> Koraci(ZelPregledVoz v)
        {
            var u = Uradjeno(v);
            var lista = new List<ZelPregledKorak>();
            bool trenutni = false;
            for (int i = 0; i < u.Length; i++)
            {
                int stanje = u[i] ? 0 : trenutni ? 2 : 1;
                if (stanje == 1) trenutni = true;
                lista.Add(new ZelPregledKorak { Naziv = NaziviKoraka[i], Stanje = stanje });
            }
            return lista;
        }

        public static string TrainListText(ZelPregledVoz v)
        {
            if (v.Liste == 0) return "nema";
            return v.ListaUvezena.HasValue ? "uvezen " + v.ListaUvezena.Value.ToString("dd.MM. HH:mm", CultureInfo.InvariantCulture) : "uneta";
        }

        public static string TeretniceText(ZelPregledVoz v)
        {
            return v.Teretnice == 0 ? "nema" : v.TeretniceZakljucene.ToString(CultureInfo.InvariantCulture) + "/" + v.Teretnice.ToString(CultureInfo.InvariantCulture) + " zaključeno";
        }

        // Stanje polaska (Amtegra DepartureState): završeno, u toku, uskoro (3 h), planirano
        public static string StanjePolaska(ZelPregledVoz v, DateTime sada)
        {
            return Zavrsen(v) ? Zavrseno : UTokuJe(v, sada) ? UToku : UskoroJe(v, sada) ? UskoroK : Planirano;
        }

        public static string StanjeText(string kljuc)
        {
            switch (kljuc)
            {
                case Zavrseno: return "Završeno";
                case UToku: return "U toku";
                case UskoroK: return "Uskoro";
                case Ceka: return "Čeka TrainList";
                case Polazi: return "Polazi";
                default: return "Planirano";
            }
        }

        // Kolona toka (status) ili null: otkazan ne ulazi; zatvoren samo ako je zatvoren u poslednjih 7 dana
        public static bool NaTabli(ZelPregledVoz v, DateTime danas)
        {
            if (v.Otkazan) return false;
            if (!v.Zatvoren) return true;
            return Promena(v).Date > danas.Date.AddDays(-ZavrsenoDana);
        }

        // Statusi za kolone: redom (Redosled, ID), bez otkazanih; neaktivni samo ako imaju Train na tabli
        public static List<ZelPregledStatus> Kolone(IList<ZelPregledStatus> statusi, IEnumerable<ZelPregledVoz> naTabli)
        {
            var koriste = new HashSet<int>(naTabli.Select(v => v.StatusID));
            return statusi.Where(s => !JeOtkazan(s.Naziv, s.Zatvoren) && (s.Aktivan || koriste.Contains(s.Id)))
                .OrderBy(s => s.Redosled ?? int.MaxValue).ThenBy(s => s.Id).ToList();
        }

        public static bool Pretraga(ZelPregledVoz v, string upit)
        {
            if (string.IsNullOrWhiteSpace(upit)) return true;
            string u = upit.Trim();
            foreach (var t in new[] { v.Broj, v.Relacija, v.Platilac, v.TipPrevoza, v.Status })
                if (t != null && t.IndexOf(u, StringComparison.CurrentCultureIgnoreCase) >= 0) return true;
            return false;
        }

        // ---------------------------------------------------------------- pregled

        // U prevozu: Train-ovi u toku (ETD prošao, status nije zatvoren) i oni koji polaze u naredna 24 h
        public static List<ZelPregledVoz> UPrevozu(IEnumerable<ZelPregledVoz> vozovi, DateTime sada)
        {
            return vozovi.Where(Ziv).Where(v => UTokuJe(v, sada) || (!v.Zatvoren && v.ETD.HasValue && v.ETD.Value > sada && v.ETD.Value <= sada.AddHours(PolaziSati)))
                .OrderBy(v => UTokuJe(v, sada) ? 0 : 1).ThenBy(v => v.ETD).ThenBy(v => v.Id).ToList();
        }

        public static ZelPregledStanje Pregled(ZelPregledPodaci p)
        {
            DateTime sada = p.Sada, danas = sada.Date;
            var zivi = p.Vozovi.Where(Ziv).ToList();
            DateTime pon = Ponedeljak(danas);
            var nedelja = zivi.Where(v => v.ETD.HasValue && v.ETD.Value >= pon && v.ETD.Value < pon.AddDays(7)).ToList();
            var transit = UPrevozu(zivi, sada);
            var s = new ZelPregledStanje
            {
                Danas = danas, Sada = sada,
                UPrevozu = transit.Count,
                Uskoro = zivi.Count(v => UskoroJe(v, sada)),
                ZavrsenoDanas = zivi.Count(v => Zavrsen(v) && Promena(v).Date == danas)
            };
            s.Naslov = Broj(s.UPrevozu) + " vozova u prevozu · " + Broj(s.Uskoro) + " u naredna tri sata · " + Broj(s.ZavrsenoDanas) + " završeno danas";

            s.Kpi.Add(new ZelPregledKpi
            {
                Kljuc = "vozovi-nedelja", Naslov = "Vozova ove nedelje", Vrednost = nedelja.Count,
                Pod = "otvoreno " + Broj(nedelja.Count(v => !v.Zatvoren)) + " · završeno " + Broj(nedelja.Count(Zavrsen))
            });
            s.Kpi.Add(new ZelPregledKpi { Kljuc = "kola-nedelja", Naslov = "Kola ove nedelje", Vrednost = nedelja.Sum(v => v.Kola), Pod = "pravci i TrainList" });
            s.Kpi.Add(new ZelPregledKpi { Kljuc = "kontejneri-nedelja", Naslov = "Kontejnera ove nedelje", Vrednost = nedelja.Sum(v => v.Kontejneri), Pod = "prema TrainList-u" });
            var bezListe = zivi.Where(v => !v.Zatvoren && v.Liste == 0).ToList();
            s.Kpi.Add(new ZelPregledKpi
            {
                Kljuc = "ceka-trainlist", Naslov = "Čeka TrainList", Vrednost = bezListe.Count,
                Pod = "polazi danas " + Broj(bezListe.Count(v => v.ETD.HasValue && v.ETD.Value.Date == danas))
            });
            var l = p.Lokomotive ?? new ZelPregledLokomotive();
            s.Kpi.Add(new ZelPregledKpi
            {
                Kljuc = "lokomotive", Naslov = "Lokomotive u radu", Vrednost = l.URadu,
                Pod = "od " + Broj(l.Aktivne) + " · zauzeto " + Broj(l.Zauzete)
            });

            foreach (var v in transit) s.Transit.Add(TransitStavka(v, sada));
            foreach (var v in zivi.Where(v => v.ETD.HasValue && v.ETD.Value >= sada).OrderBy(v => v.ETD).ThenBy(v => v.Id).Take(SledeciMax))
                s.Sledeci.Add(new ZelPregledStavka
                {
                    TrainID = v.Id, Vreme = v.ETD, Levo = Vreme(v.ETD, v.ETD.Value.Date != danas), Naslov = v.Relacija,
                    Pod = "Train " + v.Broj + (string.IsNullOrEmpty(v.TipPrevoza) ? "" : " · " + v.TipPrevoza)
                });

            var tabla = zivi.Where(v => NaTabli(v, danas)).ToList();
            var kolone = Kolone(p.Statusi, tabla);
            var red = kolone.Select((k, i) => new { k.Id, i }).ToDictionary(x => x.Id, x => x.i);
            foreach (var k in kolone)
                s.Spremnost.Add(new ZelPregledBroj { Kljuc = k.Id.ToString(CultureInfo.InvariantCulture), Naziv = k.Naziv, Broj = tabla.Count(v => v.StatusID == k.Id), Zatvoren = k.Zatvoren });
            foreach (var v in tabla.Where(v => red.ContainsKey(v.StatusID)).OrderBy(v => red[v.StatusID]).ThenBy(v => v.ETD ?? DateTime.MaxValue).ThenBy(v => v.Id).Take(SpremnostMax))
                s.SpremnostStavke.Add(new ZelPregledStavka { TrainID = v.Id, Levo = v.Status, Naslov = "Train " + v.Broj, Pod = v.Relacija, Stanje = v.Zatvoren ? Zavrseno : Planirano });

            foreach (var e in p.Log.Where(e => e.Vreme.Date == danas).OrderByDescending(e => e.Vreme).Take(AktivnostMax))
                s.Aktivnost.Add(new ZelPregledStavka
                {
                    TrainID = e.TrainID, Vreme = e.Vreme, Levo = e.Vreme.ToString("HH:mm", CultureInfo.InvariantCulture), Naslov = AkcijaText(e.Akcija),
                    Pod = "Train " + e.TrainID.ToString(CultureInfo.InvariantCulture) + (string.IsNullOrWhiteSpace(e.Opis) ? "" : " · " + Skrati(e.Opis, 90))
                        + (string.IsNullOrWhiteSpace(e.Korisnik) ? "" : " · " + e.Korisnik)
                });
            return s;
        }

        public static ZelPregledStavka TransitStavka(ZelPregledVoz v, DateTime sada)
        {
            bool uToku = UTokuJe(v, sada);
            return new ZelPregledStavka
            {
                TrainID = v.Id, Vreme = v.ETD, Naslov = "Train " + v.Broj, Pod = v.Relacija, Stanje = uToku ? UToku : Polazi, Procenat = Procenat(v),
                StanjeText = uToku
                    ? "u toku, korak " + UradjenoKoraka(v).ToString(CultureInfo.InvariantCulture) + " od " + NaziviKoraka.Length.ToString(CultureInfo.InvariantCulture)
                    : "polazi za " + Trajanje(v.ETD.Value - sada)
            };
        }

        public static string AkcijaText(string akcija)
        {
            switch (akcija)
            {
                case ZelTrainPravila.Nov: return "Nov Train";
                case ZelTrainPravila.Izmena: return "Izmena Train-a";
                case ZelTrainPravila.Brisanje: return "Train obrisan";
                case ZelTrainPravila.Prenos: return "Prenos";
                case ZelTrainPravila.TrainList: return "TrainList";
                case ZelTrainPravila.Teretnica: return "Teretnica";
                default: return akcija ?? "";
            }
        }

        public static string Skrati(string t, int n)
        {
            t = (t ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            return t.Length <= n ? t : t.Substring(0, n - 1) + "…";
        }

        // Karta: Svi (od juče do za tri dana i u toku), Danas, Na putu (U prevozu)
        public static List<ZelPregledVoz> ZaKartu(IEnumerable<ZelPregledVoz> vozovi, string filter, DateTime sada)
        {
            DateTime danas = sada.Date;
            var zivi = vozovi.Where(Ziv).ToList();
            if (filter == "danas") return zivi.Where(v => (v.ETD.HasValue && v.ETD.Value.Date == danas) || UTokuJe(v, sada)).ToList();
            if (filter == "na-putu") return UPrevozu(zivi, sada);
            return zivi.Where(v => (v.ETD.HasValue && v.ETD.Value.Date >= danas.AddDays(-1) && v.ETD.Value.Date < danas.AddDays(3)) || UTokuJe(v, sada)).ToList();
        }

        // ---------------------------------------------------------------- polasci i osa

        public static List<ZelPregledPolazak> Polasci(IEnumerable<ZelPregledVoz> vozovi, DateTime od, int dana, DateTime sada)
        {
            DateTime pocetak = od.Date, kraj = od.Date.AddDays(Math.Max(1, dana));
            return vozovi.Where(Ziv).Where(v => v.ETD.HasValue && v.ETD.Value >= pocetak && v.ETD.Value < kraj).OrderBy(v => v.ETD).ThenBy(v => v.Id)
                .Select(v =>
                {
                    string st = StanjePolaska(v, sada);
                    return new ZelPregledPolazak
                    {
                        TrainID = v.Id, Train = v.Broj, Tip = v.TipPrevoza, ETD = v.ETD, TacnoVreme = TacnoVreme(v.ETD.Value), Relacija = v.Relacija, Kola = v.Kola,
                        Kontejneri = v.Kontejneri, TrainList = TrainListText(v), Teretnice = TeretniceText(v), Status = v.Status, Stanje = st, StanjeText = StanjeText(st),
                        Za = v.ETD.Value > sada ? "za " + Trajanje(v.ETD.Value - sada) : st == UToku ? "krenuo pre " + Trajanje(sada - v.ETD.Value) : ""
                    };
                }).ToList();
        }

        public static bool FilterPolaska(ZelPregledPolazak p, string filter)
        {
            switch (filter)
            {
                case "na-putu": return p.Stanje == UToku;
                case "uskoro": return p.Stanje == UskoroK;
                case "zavrseno": return p.Stanje == Zavrseno;
                default: return true;
            }
        }

        public static string StanjeVoza(ZelPregledVoz v, DateTime sada)
        {
            if (Zavrsen(v)) return Zavrseno;
            if (!v.Zatvoren && v.Liste == 0) return Ceka;
            return UTokuJe(v, sada) ? UToku : Planirano;
        }

        // Osa: red = Train; pilula u ETD, oznaka uvoza TrainList-a, traka teretnica (od prvog do poslednjeg vremena teretnice)
        public static ZelPregledOsa Osa(IEnumerable<ZelPregledVoz> vozovi, DateTime od, int dana, DateTime sada)
        {
            var osa = new ZelPregledOsa { Od = od.Date, Dana = dana == 3 || dana == 7 ? dana : 1, Sada = sada, Danas = sada.Date };
            DateTime pocetak = osa.Od, kraj = osa.Do;
            foreach (var v in vozovi.Where(Ziv).OrderBy(v => v.ETD ?? DateTime.MaxValue).ThenBy(v => v.Id))
            {
                var red = new ZelOsaRed { TrainID = v.Id, Naslov = "Train " + v.Broj, Pod = v.Relacija };
                bool bezVremena = false;
                if (v.ETD.HasValue && v.ETD.Value >= pocetak && v.ETD.Value < kraj)
                {
                    var st = new ZelOsaStavka
                    {
                        TrainID = v.Id, Vrsta = "voz", Od = v.ETD.Value, Stanje = StanjeVoza(v, sada), Oznaka = v.Broj, TacnoVreme = TacnoVreme(v.ETD.Value),
                        Opis = Vreme(v.ETD, true) + ", Train " + v.Broj + ", " + v.Relacija + ", " + v.Status + ", kola " + Broj(v.Kola) + " / kontejnera " + Broj(v.Kontejneri)
                    };
                    if (st.TacnoVreme) red.Stavke.Add(st); else { osa.BezVremena.Add(st); bezVremena = true; }
                    osa.Spisak.Add(st);
                }
                if (v.ListaUvezena.HasValue && v.ListaUvezena.Value >= pocetak && v.ListaUvezena.Value < kraj)
                {
                    var st = new ZelOsaStavka
                    {
                        TrainID = v.Id, Vrsta = "lista", Od = v.ListaUvezena.Value, Stanje = Zavrseno, Oznaka = "TrainList",
                        Opis = v.ListaUvezena.Value.ToString("dd.MM. HH:mm", CultureInfo.InvariantCulture) + ", TrainList uvezen, Train " + v.Broj
                    };
                    red.Stavke.Add(st);
                    osa.Spisak.Add(st);
                }
                if (v.TeretnicaOd.HasValue)
                {
                    DateTime a = v.TeretnicaOd.Value;
                    // Dok neka teretnica nije zaključena, traka ide do sada
                    DateTime b = v.TeretnicaDo ?? a;
                    if (v.TeretniceZakljucene < v.Teretnice && sada > b) b = sada;
                    if (b >= pocetak && a < kraj)
                    {
                        var st = new ZelOsaStavka
                        {
                            TrainID = v.Id, Vrsta = "teretnica", Od = a < pocetak ? pocetak : a, Do = b > a ? (b >= kraj ? kraj.AddMinutes(-1) : b) : (DateTime?)null,
                            Stanje = v.Teretnice > 0 && v.TeretniceZakljucene >= v.Teretnice ? Zavrseno : UToku, Oznaka = "Teretnica",
                            Opis = "Train " + v.Broj + ": teretnice " + TeretniceText(v) + ", " + a.ToString("dd.MM. HH:mm", CultureInfo.InvariantCulture)
                                + (b > a ? " – " + b.ToString("dd.MM. HH:mm", CultureInfo.InvariantCulture) : "")
                        };
                        red.Stavke.Add(st);
                        osa.Spisak.Add(st);
                    }
                }
                if (red.Stavke.Count > 0 || bezVremena)
                {
                    red.Stavke = red.Stavke.OrderBy(x => x.Od).ToList();
                    osa.Redovi.Add(red);
                }
            }
            osa.Spisak = osa.Spisak.OrderBy(x => x.TacnoVreme ? 1 : 0).ThenBy(x => x.Od).ThenBy(x => x.TrainID).ToList();
            return osa;
        }

        public static string VrstaText(string vrsta)
        {
            return vrsta == "lista" ? "TrainList uvezen" : vrsta == "teretnica" ? "Teretnice" : "Polazak (ETD)";
        }

        // ---------------------------------------------------------------- tok i izveštaji

        public static ZelPregledTok Tok(ZelPregledPodaci p, string pretraga)
        {
            DateTime sada = p.Sada, danas = sada.Date;
            var tabla = p.Vozovi.Where(v => NaTabli(v, danas)).ToList();
            var tok = new ZelPregledTok
            {
                NijeKrenulo = tabla.Count(v => !v.Zatvoren && (!v.ETD.HasValue || v.ETD.Value > sada)),
                UToku = tabla.Count(v => UTokuJe(v, sada))
            };
            tok.Naslov = Broj(tok.NijeKrenulo) + " vozova još nije krenulo, " + Broj(tok.UToku) + " je u toku.";
            foreach (var k in Kolone(p.Statusi, tabla))
            {
                var u = tabla.Where(v => v.StatusID == k.Id && Pretraga(v, pretraga)).ToList();
                var redom = k.Zatvoren ? u.OrderByDescending(Promena).ThenByDescending(v => v.Id) : u.OrderBy(v => v.ETD ?? DateTime.MaxValue).ThenBy(v => v.Id);
                tok.Kolone.Add(new ZelTokKolona { StatusID = k.Id, Naziv = k.Naziv, Zatvoren = k.Zatvoren, Ukupno = u.Count, Kartice = redom.Take(TokMax).ToList() });
            }
            return tok;
        }

        public static List<DateTime> Ponedeljci(DateTime danas, int nedelja)
        {
            var poslednji = Ponedeljak(danas);
            return Enumerable.Range(0, nedelja).Select(i => poslednji.AddDays(-7 * (nedelja - 1 - i))).ToList();
        }

        // Izveštaj po nedeljama (Amtegra BuildReport): Vozovi (Train-ova po ETD, od toga završeno) ili Kontejneri (i kola)
        public static ZelPregledIzvestaj Izvestaj(IEnumerable<ZelPregledVoz> vozovi, DateTime danas, int nedelja, string kljuc)
        {
            nedelja = nedelja == 4 ? 4 : 12;
            var pon = Ponedeljci(danas, nedelja);
            var zivi = vozovi.Where(Ziv).Where(v => v.ETD.HasValue).ToList();
            Func<ZelPregledVoz, DateTime, bool> u = (v, m) => v.ETD.Value >= m && v.ETD.Value < m.AddDays(7);
            var iz = new ZelPregledIzvestaj { Kljuc = kljuc == "kontejneri" ? "kontejneri" : "vozovi", Nedelja = nedelja };
            if (iz.Kljuc == "vozovi")
            {
                iz.Naslov = "Train-ova"; iz.Sekundarno = "od toga završeno";
                iz.Nedelje = pon.Select(m => new ZelNedelja { Ponedeljak = m, Vrednost = zivi.Count(v => u(v, m)), Sekundarno = zivi.Count(v => u(v, m) && Zavrsen(v)) }).ToList();
            }
            else
            {
                iz.Naslov = "Kontejnera"; iz.Sekundarno = "Kola";
                iz.Nedelje = pon.Select(m => new ZelNedelja { Ponedeljak = m, Vrednost = zivi.Where(v => u(v, m)).Sum(v => v.Kontejneri), Sekundarno = zivi.Where(v => u(v, m)).Sum(v => v.Kola) }).ToList();
            }
            var w = iz.Nedelje;
            iz.Statistika.Add(new KeyValuePair<string, string>("Ukupno", Broj(w.Sum(x => x.Vrednost))));
            iz.Statistika.Add(new KeyValuePair<string, string>("Najbolja nedelja", w.Count == 0 ? "—" : Broj(w.Max(x => x.Vrednost))));
            iz.Statistika.Add(new KeyValuePair<string, string>("Poslednja nedelja", w.Count == 0 ? "—" : Broj(w[w.Count - 1].Vrednost)));
            iz.Statistika.Add(new KeyValuePair<string, string>("Prosek po nedelji", w.Count == 0 ? "—" : Broj(Math.Round(w.Average(x => x.Vrednost), 1))));
            DateTime pocetak = pon[0], kraj = pon[pon.Count - 1].AddDays(7);
            iz.Vozovi = zivi.Where(v => v.ETD.Value >= pocetak && v.ETD.Value < kraj).OrderByDescending(v => v.ETD).ThenByDescending(v => v.Id).ToList();
            return iz;
        }

        // Panel Train-a: koraci, podaci i poslednjih 10 događaja istorije
        public static ZelPregledDetalj Detalj(ZelPregledVoz v, IEnumerable<ZelPregledLog> istorija)
        {
            var d = new ZelPregledDetalj { TrainID = v.Id, Naslov = "Train " + v.Broj, Podnaslov = v.Relacija, Koraci = Koraci(v) };
            Action<string, string> dodaj = (k, x) => d.Podaci.Add(new KeyValuePair<string, string>(k, string.IsNullOrWhiteSpace(x) ? "—" : x));
            dodaj("Status", v.Status);
            dodaj("Tip prevoza", v.TipPrevoza);
            dodaj("Platilac", v.Platilac);
            dodaj("ETD", v.ETD.HasValue ? v.ETD.Value.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) : null);
            dodaj("Kola", Broj(v.Kola));
            dodaj("Kontejneri", Broj(v.Kontejneri));
            dodaj("Bruto t", v.BrutoT.HasValue ? v.BrutoT.Value.ToString("#,##0.###", Sr) : null);
            dodaj("TrainList", TrainListText(v));
            dodaj("Teretnice", TeretniceText(v));
            d.Istorija = (istorija ?? Enumerable.Empty<ZelPregledLog>()).Where(e => e.TrainID == v.Id).OrderByDescending(e => e.Vreme).Take(10).ToList();
            return d;
        }
    }
}
