using Saobracaj.Zeleznicki.Podaci;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Trase (red vožnje), prenos Amtegra ZelTraseModels.cs (099, 107). Pravila iz starog rešenja: čitanje reda vožnje iz Excel-a,
    // vreme, ključ trase, poređenje sa važećom verzijom, nalaženje stanice po nazivu, ad hoc tok. Čiste funkcije, bez baze.
    // Ista pravila i iste poruke kao u Amtegri; svaka promena pravila radi se na oba mesta.

    // Red iz Excel-a reda vožnje posle čitanja i poređenja (pregled pre potvrde; upisuje se kao ZelTrase)
    public class ZelTrasaUvezena
    {
        public int Red { get; set; }
        public string BrojVoza { get; set; }
        public string PocetnaNaziv { get; set; }
        public string KrajnjaNaziv { get; set; }
        public string Relacija { get; set; }
        public TimeSpan? VremePolaska { get; set; }
        public TimeSpan? VremeDolaska { get; set; }
        public byte DanPlus { get; set; }
        public int? TrajanjeMin { get; set; }
        public string DaniSaobracaja { get; set; }
        public decimal? MaxMasaT { get; set; }
        public decimal? MaxDuzinaM { get; set; }
        public decimal? ProcenatKocenja { get; set; }
        public decimal? Cena { get; set; }
        public string Lokomotive { get; set; }
        public string Napomena { get; set; }
        public int? PocetnaStanicaID { get; set; }
        public int? KrajnjaStanicaID { get; set; }
        public string Kljuc { get; set; }
        public string Stanje { get; set; }
        public string Greska { get; set; }
        public string OpisPromene { get; set; }
        // 107 (N-03): upozorenje probe (stanica bez veza u mreži); ne upisuje se
        public string Upozorenje { get; set; }
        public string StanjeText { get { return ZelTrasePravila.NazivStanja(Stanje); } }

        public ZelTrasaUvezena()
        {
            BrojVoza = PocetnaNaziv = KrajnjaNaziv = Relacija = Kljuc = "";
            Stanje = ZelTrasePravila.Nova;
        }
    }

    // Stanica za nalaženje po nazivu iz reda vožnje (naziv, drugi nazivi, naziv iz Registra; duplikat vodi na glavnu stanicu).
    // 107 (N-03): Povezana = stanica ima bar jednu aktivnu vezu u mreži (bez nje se ruta ne može izračunati).
    public class ZelStanicaZaTrasu
    {
        public int Id; public string Naziv, AltNazivi, NazivRegistar; public int? GlavnaStanicaID; public bool Aktivna, Povezana;

        public ZelStanicaZaTrasu(int id, string naziv, string altNazivi, string nazivRegistar, int? glavnaStanicaID, bool aktivna, bool povezana = true)
        {
            Id = id; Naziv = naziv ?? ""; AltNazivi = altNazivi; NazivRegistar = nazivRegistar; GlavnaStanicaID = glavnaStanicaID; Aktivna = aktivna; Povezana = povezana;
        }
    }

    // Trasa važeće verzije za poređenje
    public class ZelTrasaZaPoredjenje
    {
        public string BrojVoza, PocetnaNaziv, KrajnjaNaziv, Rang, DaniSaobracaja;
        public TimeSpan? VremePolaska, VremeDolaska;
        public decimal? MaxMasaT, MaxDuzinaM;
        public int? PocetnaStanicaID, KrajnjaStanicaID;
    }

    // Trasa važeće verzije koje nema u novom fajlu (ukinuta; prikazuje se u pregledu, ne upisuje se)
    public class ZelTrasaUkinuta
    {
        public string BrojVoza, PocetnaNaziv, KrajnjaNaziv;
        public ZelTrasaUkinuta(string brojVoza, string pocetnaNaziv, string krajnjaNaziv) { BrojVoza = brojVoza; PocetnaNaziv = pocetnaNaziv; KrajnjaNaziv = krajnjaNaziv; }
        public override string ToString() { return BrojVoza + " · " + PocetnaNaziv + " – " + KrajnjaNaziv; }
    }

    // Verzija reda vožnje (pregled; čuva se samo kroz ZelTraseServis)
    public class ZelTraseVerzija
    {
        public int Id, Godina, BrojTrasa;
        public string Naziv, OriginalniNaziv, Status, Napomena, Potvrdio;
        public DateTime VaziOd, VaziDo;
        public DateTime? Potvrdjeno;
        public string StatusText { get { return Status == ZelTrasePravila.Vazeca ? "Važeća" : Status == ZelTrasePravila.Arhiva ? "Arhiva" : Status ?? ""; } }
    }

    // Trasa (red ZelTrase). Upis samo kroz ZelTraseServis (uvoz, ispravka, ad hoc, ruta).
    public class ZelTrasa
    {
        public int Id;
        public int? VerzijaID;
        public string BrojVoza = ZelTrasePravila.AdHocBroj;
        public int? PocetnaStanicaID, KrajnjaStanicaID;
        public string PocetnaNaziv = "", KrajnjaNaziv = "", Relacija, Rang;
        public TimeSpan? VremePolaska, VremeDolaska;
        public byte DanPlus;
        public int? TrajanjeMin;
        public string DaniSaobracaja;
        public decimal? MaxMasaT, MaxDuzinaM, ProcenatKocenja, Cena;
        public string Lokomotive, Napomena;
        public bool AdHoc;
        public DateTime? AdHocVaziOd, AdHocVaziDo;
        public string AdHocStatus, Stanje, OpisPromene, Greska;
        public decimal? RastojanjeKm, KmMagistralno, KmRegionalno, KmLokalno, KmManipulativno, KmDizel, KmElektro;
        public int? NajmanjiVmax;
        public decimal? NajveciUspon;
        public DateTime? RutaIzracunata;
        public bool isActive = true;
        public string CreatedBy, ModifiedBy;
        public DateTime CreatedAt;
        public DateTime? ModifiedAt;
        public byte[] RowVersion;
        // Samo za prikaz (popunjava servis)
        public string PocetnaStanica, KrajnjaStanica;

        public string StanjeText { get { return ZelTrasePravila.NazivStanja(Stanje); } }
        public string AdHocStatusText { get { return ZelTrasePravila.NazivAdHoc(AdHocStatus); } }
        public string PolazakText { get { return ZelTrasePravila.Fmt(VremePolaska); } }
        public string DolazakText { get { return ZelTrasePravila.Fmt(VremeDolaska) + (DanPlus > 0 ? " +" + DanPlus.ToString(CultureInfo.InvariantCulture) : ""); } }

        public ZelTrasa Kopija() { return (ZelTrasa)MemberwiseClone(); }
    }

    // Stanica rute trase (ZelTrasaStanice)
    public class ZelTrasaStanicaRed
    {
        public int RB, StanicaID; public string Stanica, Pruga; public decimal Km;
    }

    // Uvoz reda vožnje: datoteka i period (godina i važenje; prazno = predlog iz naslova fajla)
    public class ZelTraseUvoz
    {
        public string NazivFajla; public byte[] Sadrzaj; public int? Godina; public DateTime? VaziOd, VaziDo; public string Napomena;
    }

    // Rezultat probe ili potvrde uvoza reda vožnje
    public class ZelTrasePregled
    {
        public int Godina; public DateTime VaziOd, VaziDo; public string PrethodnaVerzija;
        public int Nove, Izmenjene, Iste, Greske;
        public List<ZelTrasaUvezena> Redovi = new List<ZelTrasaUvezena>();
        public List<ZelTrasaUkinuta> Ukinute = new List<ZelTrasaUkinuta>();
        public bool IstiFajl; public int? VerzijaID;
        public int Ukupno { get { return Redovi.Count; } }
        // 107 (N-03): trase sa stanicom bez veza u mreži (ruta se ne može izračunati)
        public int BezRute { get { return Redovi.Count(x => x.Upozorenje != null); } }
    }

    public static class ZelTrasePravila
    {
        public const string Nova = "NOVA", Izmenjena = "IZMENJENA", Ista = "ISTA", Greska = "GRESKA", Ispravljena = "ISPRAVLJENA", Ukinuta = "UKINUTA";
        public const string Vazeca = "VAZECA", Arhiva = "ARHIVA";
        public const string Zahtev = "ZAHTEV", Odobrena = "ODOBRENA", Odbijena = "ODBIJENA";
        public const string AdHocBroj = "ADHOC";
        public const int PrviRedPodataka = 7;
        static readonly int B = ZelRegistarList.Kolona("B"), C = ZelRegistarList.Kolona("C"), D = ZelRegistarList.Kolona("D"), E = ZelRegistarList.Kolona("E"),
            F = ZelRegistarList.Kolona("F"), G = ZelRegistarList.Kolona("G"), H = ZelRegistarList.Kolona("H"), I = ZelRegistarList.Kolona("I"), J = ZelRegistarList.Kolona("J"),
            K = ZelRegistarList.Kolona("K"), L = ZelRegistarList.Kolona("L"), M = ZelRegistarList.Kolona("M"), N = ZelRegistarList.Kolona("N");

        public static string NazivStanja(string stanje)
        {
            switch (stanje)
            {
                case Nova: return "Nova";
                case Izmenjena: return "Izmenjena";
                case Ista: return "Ista";
                case Greska: return "Greška";
                case Ispravljena: return "Ispravljena";
                case Ukinuta: return "Ukinuta";
                default: return stanje ?? "";
            }
        }

        public static string NazivAdHoc(string status)
        {
            switch (status)
            {
                case Zahtev: return "Zahtev";
                case Odobrena: return "Odobrena";
                case Odbijena: return "Odbijena";
                default: return status ?? "";
            }
        }

        // Čita red vožnje: od 7. reda, C Od, D Do, E broj voza, F polazak, G dolazak, H dani, I težina, J lokomotive, K dužina, L kočenje, M cena, N napomena.
        // Red bez C, D ili E se preskače.
        public static List<ZelTrasaUvezena> Procitaj(ZelRegistarList list)
        {
            var redovi = new List<ZelTrasaUvezena>();
            for (int r = PrviRedPodataka; r <= list.PoslednjiRed; r++)
            {
                int red = r;
                Func<int, string> celija = k => list.Celija(red, k).Trim();
                Func<int, string> opt = k => { string v = celija(k); return v.Length > 0 ? v : null; };
                string od = celija(C), @do = celija(D), broj = celija(E);
                if (od.Length == 0 || @do.Length == 0 || broj.Length == 0) continue;
                var t = new ZelTrasaUvezena
                {
                    Red = r,
                    BrojVoza = ZelNazivi.Skrati(broj, 20),
                    PocetnaNaziv = ZelNazivi.Skrati(od, 100),
                    KrajnjaNaziv = ZelNazivi.Skrati(@do, 100),
                    Relacija = ZelNazivi.Skrati(od + " - " + @do, 300),
                    VremePolaska = Vreme(celija(F)),
                    VremeDolaska = Vreme(celija(G)),
                    DaniSaobracaja = ZelNazivi.Skrati(opt(H), 50),
                    MaxMasaT = Nenegativno(ZelNazivi.Dec(celija(I))),
                    Lokomotive = ZelNazivi.Skrati(opt(J), 50),
                    MaxDuzinaM = Nenegativno(ZelNazivi.Dec(celija(K))),
                    // Kolona ProcenatKocenja je decimal(6,2): veća vrednost se ne bi upisala, pa se tretira kao neispravna (prazna)
                    ProcenatKocenja = Nenegativno(ZelNazivi.Dec(celija(L)), 10000m),
                    Cena = Nenegativno(ZelNazivi.Dec(celija(M))),
                    Napomena = ZelNazivi.Skrati(opt(N), 1000)
                };
                byte danPlus; int? trajanje;
                Trajanje(t.VremePolaska, t.VremeDolaska, out danPlus, out trajanje);
                t.DanPlus = danPlus; t.TrajanjeMin = trajanje;
                t.Kljuc = Kljuc(t.BrojVoza, t.PocetnaNaziv, t.KrajnjaNaziv);
                redovi.Add(t);
            }
            return redovi;
        }

        static decimal? Nenegativno(decimal? v, decimal granica = 100000000m)
        {
            return v.HasValue && v.Value >= 0 && v.Value < granica ? decimal.Round(v.Value, 4) : (decimal?)null;
        }

        // Predlog perioda iz naslova („RED VOŽNJE OD 14.12.2025.“): godina reda vožnje je naredna ako počinje u oktobru–decembru, a važi godinu dana.
        public static bool PredlogPerioda(ZelRegistarList list, out int godina, out DateTime vaziOd, out DateTime vaziDo)
        {
            godina = 0; vaziOd = vaziDo = DateTime.MinValue;
            for (int r = 1; r < PrviRedPodataka; r++)
            {
                var m = Regex.Match(list.Celija(r, B) + " " + list.Celija(r, C), @"OD\s+(\d{1,2})\.\s*(\d{1,2})\.\s*(\d{4})", RegexOptions.IgnoreCase);
                if (!m.Success) continue;
                int g = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture), mes = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture),
                    dan = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                if (mes < 1 || mes > 12 || g < 1 || dan < 1 || dan > DateTime.DaysInMonth(g, mes)) continue;
                var od = new DateTime(g, mes, dan);
                godina = od.Month >= 10 ? od.Year + 1 : od.Year;
                vaziOd = od; vaziDo = od.AddYears(1).AddDays(-1);
                return true;
            }
            return false;
        }

        // Vreme: „22:30“, „22.30“ (sati.minuti) ili deo dana iz Excel-a (0,9375); prazno ili samo „0“ je bez vremena.
        public static TimeSpan? Vreme(string s)
        {
            string t = (s ?? "").Trim();
            if (t.Length == 0 || t == "0") return null;
            var hm = Regex.Match(t, @"^(\d{1,2})[:.](\d{2})(:\d{2})?$");
            if (hm.Success)
            {
                int h = int.Parse(hm.Groups[1].Value, CultureInfo.InvariantCulture), m = int.Parse(hm.Groups[2].Value, CultureInfo.InvariantCulture);
                return h < 24 && m < 60 ? new TimeSpan(h, m, 0) : (TimeSpan?)null;
            }
            if (t.Contains('.') || t.Contains(',') || t.Contains('E'))
            {
                double deo;
                if (double.TryParse(t.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out deo) && deo > 0 && deo < 1)
                {
                    int minuti = (int)Math.Round(deo * 24 * 60);
                    return minuti >= 24 * 60 ? (TimeSpan?)null : TimeSpan.FromMinutes(minuti);
                }
            }
            return null;
        }

        // Dolazak pre polaska znači sledeći dan (DanPlus 1); trajanje u minutima kad postoje oba vremena.
        public static void Trajanje(TimeSpan? polazak, TimeSpan? dolazak, out byte danPlus, out int? trajanjeMin)
        {
            danPlus = 0; trajanjeMin = null;
            if (!polazak.HasValue || !dolazak.HasValue) return;
            danPlus = dolazak.Value < polazak.Value ? (byte)1 : (byte)0;
            trajanjeMin = (int)(dolazak.Value - polazak.Value).TotalMinutes + danPlus * 24 * 60;
        }

        // Naziv bez susedne stanice u zagradi: „(Bar) - Bijelo Polje“ -> „Bijelo Polje“, „Šid (Tovarnik)“ -> „Šid“.
        public static string NazivBezSuseda(string naziv)
        {
            string s = Regex.Replace(naziv ?? "", @"\([^)]*\)", " ");
            s = s.Trim().Trim('-', '–', ' ');
            return Regex.Replace(s, @"\s+", " ").Trim();
        }

        // Ključ trase (staro pravilo 8.11): broj voza bez razmaka velikim slovima + normalizovane početna i krajnja stanica.
        public static string Kljuc(string brojVoza, string pocetna, string krajnja)
        {
            return string.Concat((brojVoza ?? "").Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant() + "|" + Cist(NazivBezSuseda(pocetna)) + "|" + Cist(NazivBezSuseda(krajnja));
        }

        // Stanica po nazivu: naziv, drugi nazivi i naziv iz Registra (normalizovani); duplikat vodi na glavnu stanicu, aktivna ima prednost.
        // Bez pogotka vraća predlog najsličnijeg naziva (ocena >= 0,6).
        public static int? NadjiStanicu(string naziv, IList<ZelStanicaZaTrasu> stanice, out string predlog)
        {
            predlog = null;
            string cilj = Cist(NazivBezSuseda(naziv));
            if (cilj.Length == 0) return null;
            Func<ZelStanicaZaTrasu, string, bool> isti = (s, c) => Cist(s.Naziv) == c || (s.AltNazivi ?? "").Split(';').Any(a => Cist(a) == c)
                || (!string.IsNullOrEmpty(s.NazivRegistar) && Cist(s.NazivRegistar) == c);
            Func<string, ZelStanicaZaTrasu> prvi = c => stanice.Where(s => isti(s, c)).OrderBy(s => s.GlavnaStanicaID == null ? 0 : 1).ThenBy(s => s.Aktivna ? 0 : 1).ThenBy(s => s.Id).FirstOrDefault();
            // Naziv bez oznake grupe vodi na grupu A (staro: „Beograd ranžirna“ = grupa A).
            var pogodak = prvi(cilj) ?? prvi(cilj + " a");
            if (pogodak != null) return pogodak.GlavnaStanicaID ?? pogodak.Id;
            // Stanica čiji naziv ima dodatak u zagradi („Požega (teretna)“) prihvata se samo kad je jedina takva.
            var bezZagrade = stanice.Where(s => Cist(NazivBezSuseda(s.Naziv)) == cilj).Select(s => s.GlavnaStanicaID ?? s.Id).Distinct().ToList();
            if (bezZagrade.Count == 1) return bezZagrade[0];
            // 107 (N-03): pri istoj oceni prednost ima povezana stanica; predlog stanice bez veza to i kaže (ruta kroz nju nije moguća).
            var najbliza = stanice.Where(s => s.Aktivna).Select(s => new { s.Naziv, s.Povezana, Ocena = ZelNazivi.Slicnost(cilj, s.Naziv) }).Where(x => x.Ocena >= 0.6)
                .OrderByDescending(x => x.Ocena).ThenByDescending(x => x.Povezana).ThenBy(x => x.Naziv).FirstOrDefault();
            if (najbliza != null) predlog = najbliza.Povezana ? najbliza.Naziv : najbliza.Naziv + " (stanica nema veza u mreži)";
            return null;
        }

        // Stanice, greške i stanje prema važećoj verziji; vraća ukinute (ključ iz važeće verzije kog nema u fajlu).
        public static List<ZelTrasaUkinuta> Uporedi(List<ZelTrasaUvezena> redovi, IList<ZelStanicaZaTrasu> stanice, IList<ZelTrasaZaPoredjenje> vazeca)
        {
            bool imaVremena = redovi.Any(x => x.VremePolaska != null || x.VremeDolaska != null);
            var ponovljeni = new HashSet<string>(redovi.GroupBy(x => x.Kljuc).Where(g => g.Count() > 1).Select(g => g.Key));
            var stare = new Dictionary<string, ZelTrasaZaPoredjenje>();
            foreach (var v in vazeca)
            {
                string k = Kljuc(v.BrojVoza, v.PocetnaNaziv, v.KrajnjaNaziv);
                if (!stare.ContainsKey(k)) stare.Add(k, v);
            }
            var nepovezane = stanice.Where(s => !s.Povezana).ToDictionary(s => s.Id, s => s.Naziv);
            foreach (var t in redovi)
            {
                var greske = new List<string>();
                t.Upozorenje = null;
                // Stanica ručno ispravljena u važećoj verziji (isti ključ) prenosi se, da ispravka ne nestane sa novom verzijom.
                ZelTrasaZaPoredjenje ranija;
                stare.TryGetValue(t.Kljuc, out ranija);
                string predlogOd, predlogDo;
                int? od = NadjiStanicu(t.PocetnaNaziv, stanice, out predlogOd);
                int? @do = NadjiStanicu(t.KrajnjaNaziv, stanice, out predlogDo);
                if (od == null && ranija != null) od = ranija.PocetnaStanicaID;
                if (@do == null && ranija != null) @do = ranija.KrajnjaStanicaID;
                t.PocetnaStanicaID = od; t.KrajnjaStanicaID = @do;
                // Stanica nađena, ali bez ijedne veze u mreži (npr. granična stanica): trasa se upisuje, a proba upozorava da ruta nije moguća.
                var bezVeza = new[] { od, @do }.Where(x => x.HasValue).Select(x => x.Value).Distinct().Where(nepovezane.ContainsKey).Select(id => nepovezane[id]).ToList();
                if (bezVeza.Count > 0)
                    t.Upozorenje = "stanica bez veza u mreži: " + string.Join(", ", bezVeza) + "; ruta se ne može izračunati dok se ne dodaju veze";
                if (od == null) greske.Add(predlogOd == null ? "stanica „" + t.PocetnaNaziv + "“ nije pronađena" : "stanica „" + t.PocetnaNaziv + "“ nije pronađena (predlog: " + predlogOd + ")");
                if (@do == null) greske.Add(predlogDo == null ? "stanica „" + t.KrajnjaNaziv + "“ nije pronađena" : "stanica „" + t.KrajnjaNaziv + "“ nije pronađena (predlog: " + predlogDo + ")");
                if (imaVremena && (t.VremePolaska == null || t.VremeDolaska == null)) greske.Add("nedostaje vreme polaska ili dolaska");
                if (t.VremePolaska == TimeSpan.Zero && t.VremeDolaska == TimeSpan.Zero) greske.Add("oba vremena su 00:00");
                if (ponovljeni.Contains(t.Kljuc)) greske.Add("ista trasa se ponavlja u fajlu");
                if (greske.Count > 0) { t.Stanje = Greska; t.Greska = ZelNazivi.Skrati(string.Join("; ", greske), 400); continue; }
                ZelTrasaZaPoredjenje s;
                if (!stare.TryGetValue(t.Kljuc, out s)) { t.Stanje = Nova; continue; }
                var d = new List<string>();
                if (s.VremePolaska != t.VremePolaska) d.Add("Polazak " + Fmt(s.VremePolaska) + " → " + Fmt(t.VremePolaska));
                if (s.VremeDolaska != t.VremeDolaska) d.Add("Dolazak " + Fmt(s.VremeDolaska) + " → " + Fmt(t.VremeDolaska));
                if (s.MaxMasaT != t.MaxMasaT) d.Add("Masa " + Broj(s.MaxMasaT) + " → " + Broj(t.MaxMasaT));
                if (s.MaxDuzinaM != t.MaxDuzinaM) d.Add("Dužina " + Broj(s.MaxDuzinaM) + " → " + Broj(t.MaxDuzinaM));
                // Rang se iz fajla ne čita (ni u starom rešenju), pa je rang iz važeće verzije promena ka praznom.
                if (!string.IsNullOrEmpty(s.Rang)) d.Add("Rang " + s.Rang + " → ");
                if ((s.DaniSaobracaja ?? "") != (t.DaniSaobracaja ?? "")) d.Add("Dani " + s.DaniSaobracaja + " → " + t.DaniSaobracaja);
                t.Stanje = d.Count == 0 ? Ista : Izmenjena;
                t.OpisPromene = d.Count == 0 ? null : ZelNazivi.Skrati(string.Join("; ", d), 400);
            }
            var nove = new HashSet<string>(redovi.Select(x => x.Kljuc));
            return stare.Where(x => !nove.Contains(x.Key)).Select(x => new ZelTrasaUkinuta(x.Value.BrojVoza, x.Value.PocetnaNaziv, x.Value.KrajnjaNaziv)).ToList();
        }

        // Broj u opisu promene: bez suvišnih nula (1200,00 i 1200 su isti broj)
        static string Broj(decimal? v)
        {
            return v.HasValue ? v.Value.ToString("0.####", CultureInfo.GetCultureInfo("sr-Latn-RS")) : "";
        }

        // Normalizovan naziv bez navodnika („Beograd ranžirna "A"“ = „Beograd ranžirna A“).
        static string Cist(string s)
        {
            return ZelNazivi.NormalizujStanicu(Regex.Replace(s ?? "", "[\"„“”']", " "));
        }

        public static string Fmt(TimeSpan? t)
        {
            return t.HasValue ? t.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture) : "";
        }

        // Greška ručno ispravljene trase nestaje kad postoje obe stanice, a vremena su oba ili nijedno i nisu oba 00:00.
        public static bool Ispravna(ZelTrasa t)
        {
            return t.PocetnaStanicaID != null && t.KrajnjaStanicaID != null && (t.VremePolaska == null) == (t.VremeDolaska == null)
                && !(t.VremePolaska == TimeSpan.Zero && t.VremeDolaska == TimeSpan.Zero);
        }
    }
}
