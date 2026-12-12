using Saobracaj.Zeleznicki.Podaci;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Registar pruga (Amtegra ZelRegistarModels, 085): čitanje lista Registra, povezivanje mesta sa stanicama, razlike prema važećoj
    // verziji i veze mreže iz susednih mesta. Čiste funkcije bez SQL-a; čitanje .xlsx je u Podaci\ZelXlsx.cs, upis u Podaci\ZelRegistarUvoz.cs.
    // Zajedničke pomoćne funkcije (Latinica, NormalizujStanicu, Slicnost, Dec, Ceo, Prazno, Skrati) su u ZelNazivi.

    public class ZelRegistarMesto
    {
        public int RB;
        public int Red;
        public string NazivOriginal = "";
        public string Naziv = "";
        public string UIC;
        public string VrstaMesta;
        public int? VrstaKod;
        public int? SifraIZS;
        public string Kljuc;
        public bool Inostranstvo;
        public bool Granicna;
        public bool KiM;
        public int? StacionazaM;
        public int? RastojanjeOdPrethodnogM;
        public int? RastojanjeDoSledecegM;
        public byte? Kolosecnost;
        public string Kategorija;
        public string Klasa;
        public int? VmaxDesni;
        public int? VmaxLevi;
        public int? MaxDuzinaVozaAB;
        public string KoloseciAB;
        public int? MaxDuzinaVozaBA;
        public string KoloseciBA;
        public string NacinRegulisanja;
        public string NacinOsiguranja;
        public string Vaga;
        public string Rampa;
        public string Posednutost;
        public string OtvorenoZa;
        public int? MinPoluprecnikM;
        public decimal? NagibStanice;
        public decimal? MerodavniUspon;
        public decimal? MerodavniPad;
        public decimal? MerodavniOtporUspon;
        public decimal? MerodavniOtporPad;
        public string TovarniProfil;
        public decimal? NadmorskaVisina;
        public bool Aktivno = true;
        public bool JeOznaka;
        public int? StanicaID;
        public string PovezanoPo;
        public string Promena;
        public string OpisPromene;
        // Granica države ili administrativna linija (vrsta 15)
        public bool JeGranica { get { return VrstaKod == 15; } }
    }

    public class ZelRegistarPruga
    {
        // Broj u programu: stotina po kategoriji + broj iz Registra (101, 205, 318, 413)
        public int RedniBroj;
        public int BrojRegistra;
        public string NazivCir = "";
        public string Naziv = "";
        // M, R, L ili P (magistralna, regionalna, lokalna, manipulativna)
        public char? Kategorija;
        public string Oznaka;
        public string IdentBroj;
        public bool? Elektrificirana;
        public int? IzvorniID;
        public bool KiM;
        public readonly List<ZelRegistarMesto> Mesta = new List<ZelRegistarMesto>();
        // Ključ pruge za poređenje verzija: kategorija i broj iz Registra
        public string Kljuc { get { return Kategorija + " " + BrojRegistra.ToString(CultureInfo.InvariantCulture); } }
    }

    public class ZelRegistarSadrzaj
    {
        public readonly List<ZelRegistarPruga> Pruge = new List<ZelRegistarPruga>();
        // Napomene uz čitanje i povezivanje (tekst za korisnika)
        public readonly List<string> Problemi = new List<string>();
        public int BrojRedova;
        public int BrojMesta { get { return Pruge.Sum(p => p.Mesta.Count); } }
    }

    // Stanica za povezivanje mesta (aktivna ili već usklađena sa Registrom, nije duplikat)
    public class ZelStanicaZaVezu
    {
        public int Id; public string Naziv; public string UIC; public int? SifraIZS; public string RegKljuc; public string NazivRegistar; public string AltNazivi;
        public ZelStanicaZaVezu(int id, string naziv, string uic, int? sifraIzs, string regKljuc, string nazivRegistar, string altNazivi)
        {
            Id = id; Naziv = naziv; UIC = uic; SifraIZS = sifraIzs; RegKljuc = regKljuc; NazivRegistar = nazivRegistar; AltNazivi = altNazivi;
        }
    }

    // Pruga prethodne verzije (za prenos identifikacionog broja i elektrifikacije)
    public class ZelPrugaZaVezu
    {
        public int? IzvorniID; public string Naziv; public string IdentBroj; public bool? Elektrificirana;
        public ZelPrugaZaVezu(int? izvorniId, string naziv, string identBroj, bool? elektrificirana)
        {
            IzvorniID = izvorniId; Naziv = naziv; IdentBroj = identBroj; Elektrificirana = elektrificirana;
        }
    }

    // Mesto važeće verzije za poređenje (ključ pruge je kao ZelRegistarPruga.Kljuc)
    public class ZelMestoZaPoredjenje
    {
        public string Pruga; public string Naziv; public bool Aktivno; public string Klasa;
        public int? VmaxDesni; public int? VmaxLevi; public int? MaxDuzinaVozaAB; public int? MaxDuzinaVozaBA;
        public ZelMestoZaPoredjenje(string pruga, string naziv, bool aktivno, string klasa, int? vmaxDesni, int? vmaxLevi, int? maxDuzinaVozaAB, int? maxDuzinaVozaBA)
        {
            Pruga = pruga; Naziv = naziv; Aktivno = aktivno; Klasa = klasa; VmaxDesni = vmaxDesni; VmaxLevi = vmaxLevi; MaxDuzinaVozaAB = maxDuzinaVozaAB; MaxDuzinaVozaBA = maxDuzinaVozaBA;
        }
    }

    // Razlika prema važećoj verziji: NOVO, IZMENJENO ili UKINUTO (mesto kog više nema u fajlu)
    public class ZelRegistarRazlika
    {
        public string Pruga { get; private set; }
        public string Mesto { get; private set; }
        public string Vrsta { get; private set; }
        public string Opis { get; private set; }
        public ZelRegistarRazlika(string pruga, string mesto, string vrsta, string opis) { Pruga = pruga; Mesto = mesto; Vrsta = vrsta; Opis = opis; }
    }

    // Veza mreže iz susednih mesta pruge (km 0 = dužina nepoznata: postojeća veza se ne menja po dužini, nova se ne pravi)
    public class ZelRegistarVeza
    {
        public int A; public int B; public decimal Km; public int PrugaIndex; public string Klasa; public decimal? OsovinskoT; public int? Vmax;
        public bool? Dvokolosecna; public decimal? Uspon; public decimal? Pad; public bool KiM;
        public ZelRegistarVeza(int a, int b, decimal km, int prugaIndex, string klasa, decimal? osovinskoT, int? vmax, bool? dvokolosecna, decimal? uspon, decimal? pad, bool kim)
        {
            A = a; B = b; Km = km; PrugaIndex = prugaIndex; Klasa = klasa; OsovinskoT = osovinskoT; Vmax = vmax; Dvokolosecna = dvokolosecna; Uspon = uspon; Pad = pad; KiM = kim;
        }
    }

    // Mesto bez stanice posle povezivanja (pri potvrdi dobija novu stanicu, osim ako se ručno izabere postojeća)
    public class ZelRegistarNepovezano
    {
        public string Kljuc { get; private set; }
        public string Pruga { get; private set; }
        public int RB { get; private set; }
        public string Naziv { get; private set; }
        public string UIC { get; private set; }
        public string VrstaMesta { get; private set; }
        public ZelRegistarNepovezano(string kljuc, string pruga, int rb, string naziv, string uic, string vrstaMesta)
        {
            Kljuc = kljuc; Pruga = pruga; RB = rb; Naziv = naziv; UIC = uic; VrstaMesta = vrstaMesta;
        }
    }

    // Rezultat provere (proba bez upisa) ili potvrde uvoza Registra
    public class ZelRegistarPregled
    {
        public int BrojRedova, BrojPruga, BrojMesta, PoRegistru, PoNazivu, PoUic, Rucno, NoveStanice, NoveVeze, IzmenjeneVeze, PrevezaneVeze;
        public bool IstiFajl;
        public List<string> Problemi = new List<string>();
        public List<ZelRegistarRazlika> Razlike = new List<ZelRegistarRazlika>();
        public List<ZelRegistarNepovezano> Nepovezana = new List<ZelRegistarNepovezano>();
        // Mesta ručno povezana u ovoj proveri (ostaju na spisku da bi ručna veza mogla da se ukloni)
        public List<ZelRegistarNepovezano> RucnoPovezana = new List<ZelRegistarNepovezano>();
        public List<string> Kriticno = new List<string>();
        public int? VerzijaID;
        public bool MozePotvrda { get { return Kriticno.Count == 0 && BrojPruga > 0; } }
    }

    public static class ZelRegistarPravila
    {
        public const string Nacrt = "NACRT", Vazeca = "VAZECA", Arhiva = "ARHIVA";
        public const string PoRegistru = "REGISTAR", PoNazivu = "NAZIV", PoUic = "UIC", Novo = "NOVO", Rucno = "RUCNO";
        public const string Izmenjeno = "IZMENJENO", Ukinuto = "UKINUTO";
        public const int PrviRedPodataka = 5;
        // Šifra koju u Registru dele dva mesta (Beograd ranžirna A i B): ne koristi se kao ključ
        public const int DeljenaSifra = 16201;
        const int NajvecaRazlikaM = 2000, NajvecaDeonicaM = 50000;
        const double NajmanjaOcenaPruge = 0.6;
        static readonly int B = K("B"), D = K("D"), E = K("E"), F = K("F"), G = K("G"), H = K("H"), I = K("I"), J = K("J"), KK = K("K"),
            L = K("L"), M = K("M"), N = K("N"), O = K("O"), P = K("P"), Q = K("Q"), R = K("R"), S = K("S"), T = K("T"), U = K("U"),
            V = K("V"), W = K("W"), X = K("X"), Y = K("Y"), Z = K("Z"), AA = K("AA"), AB = K("AB"), AC = K("AC"), AD = K("AD"), AE = K("AE");

        static int K(string slova) { return ZelRegistarList.Kolona(slova); }

        static readonly Dictionary<string, string> Vrste = new Dictionary<string, string>
        {
            ["1"] = "stanica", ["2"] = "ukrsnica", ["3"] = "stajalište", ["4"] = "rasputnica i odjavnica", ["5"] = "odjavnica i stajalište", ["6"] = "rasputnica",
            ["7"] = "rasputnica i stajalište", ["8"] = "tovarište i stajalište", ["9"] = "prelom brzine", ["10"] = "TO i stajalište", ["11"] = "STO", ["12"] = "tovarište",
            ["13"] = "TO", ["14"] = "odvojna skretnica", ["15"] = "državna granica", ["16"] = "odjavnica"
        };
        static readonly Dictionary<string, string> Osiguranja = new Dictionary<string, string>
        {
            ["1"] = "Elektrorelejni, komplet. centralizacija", ["2"] = "Elektrorelejni, delimična centralizacija", ["3"] = "Elektrorelejni, ključevna zavisnost",
            ["4"] = "Elektrorelejni, međusignalna zavisnost", ["5"] = "Elektromehanički blok aparat", ["6"] = "Elektromehanički zabravni blok",
            ["7"] = "Mehaničke signalne postavnice", ["8"] = "Elektromehanički privolni blok", ["9"] = "Prosta signalna postavnica", ["10"] = "Električne štitnice", ["11"] = "Prilazni signali"
        };

        static string Fmt(string format, params object[] args) { return string.Format(CultureInfo.InvariantCulture, format, args); }

        // ---------------- Čitanje (pravilo 8.12 starog rešenja) ----------------

        // Čita list Registra: redovi kategorije, redovi pruge („12. Назив“) pa mesta (naziv u koloni F); kraj na legendi o KiM.
        public static ZelRegistarSadrzaj Procitaj(ZelRegistarList list)
        {
            var rezultat = new ZelRegistarSadrzaj();
            char? kategorija = null;
            ZelRegistarPruga pruga = null;
            for (int r = PrviRedPodataka; r <= list.PoslednjiRed; r++)
            {
                if (!list.Redovi.ContainsKey(r)) continue;
                string b = list.Celija(r, B).Trim();
                if (b.StartsWith("*)", StringComparison.Ordinal) && b.IndexOf("Косова", StringComparison.Ordinal) >= 0) break;
                rezultat.BrojRedova++;
                char? kat = Kategorija(b);
                if (kat.HasValue) { kategorija = kat; continue; }
                // Datum u koloni B („01.10.1928.“) nije red pruge: posle rednog broja mora doći tekst.
                var mp = Regex.Match(b, @"^(\d+)\.\s*(\D.*)$");
                if (mp.Success)
                {
                    int broj = int.Parse(mp.Groups[1].Value, CultureInfo.InvariantCulture);
                    string nazivCir = Regex.Replace(mp.Groups[2].Value, @"\s+", " ").Trim();
                    pruga = new ZelRegistarPruga
                    {
                        RedniBroj = BrojPruge(kategorija, broj), BrojRegistra = broj, NazivCir = ZelNazivi.Skrati(nazivCir, 300), Naziv = ZelNazivi.Skrati(ZelNazivi.Latinica(nazivCir), 300),
                        Kategorija = kategorija, Oznaka = OznakaPruge(kategorija, broj), KiM = nazivCir.EndsWith("*)", StringComparison.Ordinal)
                    };
                    rezultat.Pruge.Add(pruga);
                    continue;
                }
                string f = list.Celija(r, F).Trim();
                if (f.Length == 0) continue;
                if (pruga == null) { rezultat.Problemi.Add(Fmt("Red {0}: mesto „{1}“ je pre prve pruge.", r, f)); continue; }
                var mesto = Mesto(list, r, f, pruga.Mesta.Count + 1, rezultat.Problemi);
                // Sve granice se u Registru zovu isto; jedna zajednička stanica bi u grafu spojila nepovezane pruge.
                if (mesto.VrstaKod == 15 && mesto.VrstaMesta == Vrste["15"]) mesto.Naziv = ZelNazivi.Skrati(mesto.Naziv + " (" + (mesto.UIC ?? pruga.Kljuc) + ")", 150);
                pruga.Mesta.Add(mesto);
            }
            foreach (var p in rezultat.Pruge)
            {
                for (int i = 0; i + 1 < p.Mesta.Count; i++) p.Mesta[i].RastojanjeDoSledecegM = Rastojanje(p, p.Mesta[i], p.Mesta[i + 1], rezultat.Problemi);
                // Pruge označene sa *) (Kosovo i Metohija) u Registru nemaju redove mesta.
                if (p.Mesta.Count == 0 && !p.KiM) rezultat.Problemi.Add(Fmt("Pruga {0} nema nijedno mesto.", p.Kljuc));
                OznaciPoPruzi(p);
            }
            return rezultat;
        }

        public static char? Kategorija(string b)
        {
            if (b.StartsWith("МАГИСТРАЛНЕ", StringComparison.Ordinal)) return 'M';
            if (b.StartsWith("РЕГИОНАЛНЕ", StringComparison.Ordinal)) return 'R';
            if (b.StartsWith("ЛОКАЛНЕ", StringComparison.Ordinal)) return 'L';
            if (b.StartsWith("МАНИПУЛАТИВНЕ", StringComparison.Ordinal)) return 'P';
            return null;
        }

        // Broj pruge: stotina po kategoriji (M 1, R 2, L 3, P 4) + broj iz Registra (stari OP_028)
        public static int BrojPruge(char? kategorija, int broj)
        {
            switch (kategorija)
            {
                case 'M': return 100 + broj;
                case 'R': return 200 + broj;
                case 'L': return 300 + broj;
                case 'P': return 400 + broj;
                default: return broj;
            }
        }

        // Zvanična oznaka po broju iz Registra: M1, R5, L18, MP3
        public static string OznakaPruge(char? kategorija, int broj)
        {
            string b = broj.ToString(CultureInfo.InvariantCulture);
            switch (kategorija)
            {
                case 'M': return "M" + b;
                case 'R': return "R" + b;
                case 'L': return "L" + b;
                case 'P': return "MP" + b;
                default: return null;
            }
        }

        // Dozvoljeno osovinsko opterećenje (t) iz klase pruge: A 16, B 18, C 20, D 22,5 (latinična ili ćirilična slova)
        public static decimal? OsovinskoIzKlase(string klasa)
        {
            if (string.IsNullOrWhiteSpace(klasa)) return null;
            switch (char.ToUpperInvariant(klasa.Trim()[0]))
            {
                case 'A': case 'А': return 16m;
                case 'B': case 'В': return 18m;
                case 'C': case 'С': return 20m;
                case 'D': return 22.5m;
                default: return null;
            }
        }

        public static string Vrsta(string sifra) { string v; return Vrste.TryGetValue((sifra ?? "").Trim(), out v) ? v : null; }
        public static string Osiguranje(string sifra) { string v; return Osiguranja.TryGetValue((sifra ?? "").Trim(), out v) ? v : null; }

        static bool JeStanjePruge(string s)
        {
            return s != null && (s.IndexOf("ПРУГА ЗАТВОРЕНА", StringComparison.Ordinal) >= 0 || s.IndexOf("ПРУГА ВАН ЕКСПЛОАТАЦИЈЕ", StringComparison.Ordinal) >= 0);
        }

        static ZelRegistarMesto Mesto(ZelRegistarList l, int r, string naziv, int rb, List<string> problemi)
        {
            // Tekst o stanju pruge je spojen preko kolona M–AE i nije podatak tih kolona.
            Func<int, string> C = k => { string v = ZelNazivi.Prazno(l.Celija(r, k)); return JeStanjePruge(v) ? null : v; };
            string orig = UjednaciCirilicu(Regex.Replace(naziv, @"\s+", " ").Trim());
            // Kilometarska oznaka nije službeno mesto, a „Rasputnica Km 2+290“ jeste.
            bool oznaka = orig.IndexOf("КРАЈ ПРУГЕ", StringComparison.Ordinal) >= 0 || Regex.IsMatch(orig, @"^(КМ\s*)?\d+\+\d+(\s+ПБ)?$", RegexOptions.IgnoreCase);
            bool zatvorena = JeStanjePruge(orig) || JeStanjePruge(l.Celija(r, M)) || JeStanjePruge(l.Celija(r, S));
            string h = C(H);
            string sifraVrste = Regex.Replace(C(G) ?? "", @"\D", "");
            var m = new ZelRegistarMesto
            {
                RB = rb, Red = r, NazivOriginal = ZelNazivi.Skrati(orig, 150), Naziv = ZelNazivi.Skrati(LepNaziv(orig), 150), UIC = ZelNazivi.Skrati(C(S), 10),
                VrstaMesta = oznaka ? "oznaka" : Vrsta(sifraVrste), VrstaKod = ZelNazivi.Ceo(sifraVrste), SifraIZS = SifraIzs(C(S)), StacionazaM = ZelNazivi.Ceo(C(E)),
                RastojanjeOdPrethodnogM = Regex.IsMatch(C(D) ?? "", @"^\d+$") ? ZelNazivi.Ceo(C(D)) : null,
                Kolosecnost = h == "Ј" || h == "J" ? (byte)1 : h == "Д" || h == "D" ? (byte)2 : (byte?)null,
                Kategorija = ZelNazivi.Skrati(Lat(C(I)), 10), Klasa = ZelNazivi.Skrati(Lat(C(J)), 10), VmaxDesni = ZelNazivi.Ceo(C(KK)), VmaxLevi = ZelNazivi.Ceo(C(L)),
                MaxDuzinaVozaAB = ZelNazivi.Ceo(C(M)), KoloseciAB = ZelNazivi.Skrati(C(N), 30), MaxDuzinaVozaBA = ZelNazivi.Ceo(C(O)), KoloseciBA = ZelNazivi.Skrati(C(P), 30),
                NacinRegulisanja = ZelNazivi.Skrati(Lat(C(Q)), 50), NacinOsiguranja = ZelNazivi.Skrati(Osiguranje(C(R)) ?? Lat(C(R)), 50),
                Vaga = ZelNazivi.Skrati(Lat(C(T)), 20), Rampa = ZelNazivi.Skrati(Lat(C(U)), 20), Posednutost = ZelNazivi.Skrati(Lat(C(V)), 10), OtvorenoZa = ZelNazivi.Skrati(Lat(C(W)), 10),
                MinPoluprecnikM = ZelNazivi.Ceo(C(X)), NagibStanice = ZelNazivi.Dec(C(Y)), MerodavniUspon = ZelNazivi.Dec(C(Z)), MerodavniPad = ZelNazivi.Dec(C(AA)),
                MerodavniOtporUspon = ZelNazivi.Dec(C(AC)), MerodavniOtporPad = ZelNazivi.Dec(C(AB)), TovarniProfil = ZelNazivi.Skrati(Lat(C(AD)), 20), NadmorskaVisina = ZelNazivi.Dec(C(AE)),
                Aktivno = !zatvorena, JeOznaka = oznaka
            };
            string g = C(G);
            if (m.VrstaMesta == null && !m.JeOznaka && g != null) problemi.Add(Fmt("Red {0} („{1}“): nepoznata vrsta „{2}“.", r, m.Naziv, g));
            return m;
        }

        // Stacionaža na nekim mestima kreće iznova; tada važi kolona D (rastojanje od prethodnog mesta).
        static int? Rastojanje(ZelRegistarPruga p, ZelRegistarMesto a, ZelRegistarMesto b, List<string> problemi)
        {
            if (!a.StacionazaM.HasValue || !b.StacionazaM.HasValue) return b.RastojanjeOdPrethodnogM;
            int razlika = Math.Abs(b.StacionazaM.Value - a.StacionazaM.Value);
            int? d = b.RastojanjeOdPrethodnogM;
            if (d.HasValue && d.Value > 0 && Math.Abs(razlika - d.Value) > NajvecaRazlikaM)
            {
                problemi.Add(Fmt("Pruga {0}, {1} – {2}: stacionaža daje {3} m, a kolona D {4} m; koristi se kolona D.", p.Kljuc, a.Naziv, b.Naziv, razlika, d.Value));
                return d;
            }
            if (!d.HasValue && razlika > NajvecaDeonicaM)
            {
                problemi.Add(Fmt("Pruga {0}, {1} – {2}: stacionaža daje {3} m; veza se ne pravi dok se podatak ne proveri.", p.Kljuc, a.Naziv, b.Naziv, razlika));
                return null;
            }
            return razlika;
        }

        // Ključ mesta, KiM, granična stanica i mesta iza državne granice unutar iste pruge.
        static void OznaciPoPruzi(ZelRegistarPruga p)
        {
            bool izaLinije = false, izaGranice = false;
            for (int i = 0; i < p.Mesta.Count; i++)
            {
                var m = p.Mesta[i];
                bool granica = m.VrstaKod == 15 && m.NazivOriginal.IndexOf("ДРЖАВНА", StringComparison.Ordinal) >= 0;
                bool linija = m.VrstaKod == 15 && m.NazivOriginal.IndexOf("АДМИНИСТРАТИВНА", StringComparison.Ordinal) >= 0;
                if (m.NazivOriginal.IndexOf("ПОЧЕТАК ПРУГЕ", StringComparison.Ordinal) >= 0) m.JeOznaka = true;
                m.Inostranstvo = izaGranice;
                m.KiM = p.KiM || izaLinije;
                if (linija) izaLinije = true;
                m.Kljuc = m.JeOznaka || m.Inostranstvo ? null
                    : m.VrstaKod == 15 ? "GR:" + p.Oznaka + ":" + m.RB.ToString(CultureInfo.InvariantCulture)
                    : KljucMesta(m.SifraIZS, m.NazivOriginal);
                if (!granica) continue;
                OznaciGranicnu(p, i, -1);
                OznaciGranicnu(p, i, 1);
                // Mesta iza granice su samo u pruzi koja se završava u inostranstvu.
                if (i > 0 && i < p.Mesta.Count - 1 && p.Mesta.Skip(i + 1).Any(x => !x.JeOznaka)) izaGranice = true;
            }
        }

        // Granična je prva stanica ili ukrsnica od reda sa državnom granicom, u oba smera pruge.
        static void OznaciGranicnu(ZelRegistarPruga p, int granica, int korak)
        {
            for (int j = granica + korak; j >= 0 && j < p.Mesta.Count; j += korak)
            {
                if (p.Mesta[j].VrstaKod == 15) return;
                if (p.Mesta[j].VrstaKod == 1 || p.Mesta[j].VrstaKod == 2) { p.Mesta[j].Granicna = true; return; }
            }
        }

        // ---------------- Nazivi ----------------

        static readonly HashSet<string> OpsteImenice = new HashSet<string> { "теретна", "ранжирна", "путничка", "станица", "стајалиште", "пристаниште", "ложионица", "болница", "фабрика",
            "поље", "центар", "главна", "варош", "село", "рудник", "луг", "брдо", "мост" };

        // Registar je pisan velikim slovima: naziv se piše kao rečenica po rečima.
        public static string LepNaziv(string cirilica)
        {
            string lat = ZelNazivi.Latinica(cirilica);
            var kultura = CultureInfo.GetCultureInfo("sr-Latn-RS");
            return lat.Any(char.IsLetter) && !lat.Any(char.IsLower) ? kultura.TextInfo.ToTitleCase(lat.ToLower(kultura)) : lat;
        }

        // Ćirilični naziv iz Registra: prvo slovo reči veliko, opšte imenice (станица, ранжирна…) male.
        public static string CirilicaLepo(string registar)
        {
            string s = Regex.Replace((registar ?? "").Trim(), @"\s+", " ").ToLowerInvariant();
            var izlaz = new StringBuilder();
            string[] delovi = Regex.Split(s, @"(\s+|-|/|\()");
            for (int i = 0; i < delovi.Length; i++)
            {
                string d = delovi[i];
                if (d.Length == 0 || Regex.IsMatch(d, @"^(\s+|-|/|\()$")) { izlaz.Append(d); continue; }
                if (i > 0 && d.Length <= 2 && Regex.IsMatch(d, @"^(а|б|в|г|к|р|т|к1|а1|1а|2а)$")) { izlaz.Append(d.ToUpperInvariant()); continue; }
                if (i > 0 && OpsteImenice.Contains(d.Trim('(', ')', '"', '.'))) { izlaz.Append(d); continue; }
                izlaz.Append(char.ToUpperInvariant(d[0])).Append(d.Substring(1));
            }
            return izlaz.ToString();
        }

        public static string LatinicaLepo(string registar) { return ZelNazivi.Latinica(CirilicaLepo(registar)); }

        // Nekoliko naziva u Registru ima latinična slova među ćirilicom (РАСПУТНИЦА 2 KАЋ).
        public static string UjednaciCirilicu(string naziv)
        {
            if (string.IsNullOrEmpty(naziv)) return naziv;
            int cirilica = naziv.Count(z => z >= 'Ѐ' && z <= 'ӿ');
            if (cirilica * 3 <= naziv.Length) return naziv;
            const string latinicna = "KAEOPCTMHXBaeopcxy", cirilicna = "КАЕОРСТМНХВаеорсху";
            var sb = new StringBuilder(naziv);
            for (int i = 0; i < sb.Length; i++) { int k = latinicna.IndexOf(sb[i]); if (k >= 0) sb[i] = cirilicna[k]; }
            return sb.ToString();
        }

        // Normalizovan ćirilični naziv iz Registra (za ključ mesta i poređenje sa NazivRegistar).
        public static string NormalizujRegistar(string naziv)
        {
            string s = (naziv ?? "").ToLowerInvariant().Replace('ё', 'е');
            s = Regex.Replace(s, @"\(.*?\)", "");
            s = Regex.Replace(s, "[\"„“”'.,\\-–/]", " ");
            s = Regex.Replace(s, @"(?<![\p{L}\p{N}_])(железничка станица|стајалиште|станица|ст)(?![\p{L}\p{N}_])", "");
            return Regex.Replace(s, @"\s+", " ").Trim();
        }

        // Ključ mesta: šifra IŽS (osim deljene) ili normalizovan naziv iz Registra.
        public static string KljucMesta(int? sifra, string nazivRegistar)
        {
            return sifra.HasValue && sifra.Value != DeljenaSifra ? "U:" + sifra.Value.ToString(CultureInfo.InvariantCulture) : "N:" + NormalizujRegistar(nazivRegistar);
        }

        // Šifra IŽS je pet cifara u koloni UIC; ostalo nije šifra.
        public static int? SifraIzs(string kolona)
        {
            string s = (kolona ?? "").Trim();
            return Regex.IsMatch(s, @"^\d{5}$") ? int.Parse(s, CultureInfo.InvariantCulture) : (int?)null;
        }

        // Kod stanice: šifra + kontrolna cifra po Luhnu (13001 -> 130013).
        public static string KodStanice(int sifra)
        {
            string s = sifra.ToString(CultureInfo.InvariantCulture);
            int zbir = 0;
            for (int i = 0; i < s.Length; i++)
            {
                int c = s[s.Length - 1 - i] - '0';
                if (i % 2 == 0) { c *= 2; if (c > 9) c -= 9; }
                zbir += c;
            }
            return s + ((10 - zbir % 10) % 10).ToString(CultureInfo.InvariantCulture);
        }

        // UIC broj stanice u Srbiji: 72 + šifra IŽS.
        public static string UicStanice(int sifra) { return "72" + sifra.ToString(CultureInfo.InvariantCulture); }

        // ---------------- Povezivanje (pravilo 8.13: Registar, naziv, UIC, ručno) ----------------

        // Ključ mesta za ručno povezivanje u pregledu: ključ pruge i redni broj mesta.
        public static string RucniKljuc(ZelRegistarPruga p, ZelRegistarMesto m) { return p.Kljuc + "|" + m.RB.ToString(CultureInfo.InvariantCulture); }

        // Mesto koje se povezuje sa stanicom (oznake i mesta u inostranstvu se ne povezuju).
        public static bool ZaStanicu(ZelRegistarMesto m) { return !m.JeOznaka && !m.Inostranstvo; }

        public static void PoveziMesta(ZelRegistarSadrzaj sadrzaj, IList<ZelStanicaZaVezu> stanice, IDictionary<string, int> rucno)
        {
            var uskladjene = stanice.Where(s => s.RegKljuc != null).ToList();
            var poKljucu = new Dictionary<string, ZelStanicaZaVezu>();
            foreach (var s in uskladjene) if (!poKljucu.ContainsKey(s.RegKljuc)) poKljucu.Add(s.RegKljuc, s);
            var poNazivu = stanice.GroupBy(s => ZelNazivi.NormalizujStanicu(s.Naziv)).Where(g => g.Key.Length > 0).ToDictionary(g => g.Key, g => g.ToList());
            var poUic = stanice.Where(s => !string.IsNullOrWhiteSpace(s.UIC)).GroupBy(s => s.UIC.Trim()).ToDictionary(g => g.Key, g => g.First());
            var postoji = new HashSet<int>(stanice.Select(s => s.Id));
            foreach (var p in sadrzaj.Pruge)
                foreach (var m in p.Mesta)
                {
                    if (!ZaStanicu(m)) continue;
                    int izabrana;
                    if (rucno != null && rucno.TryGetValue(RucniKljuc(p, m), out izabrana) && postoji.Contains(izabrana)) { m.StanicaID = izabrana; m.PovezanoPo = Rucno; continue; }
                    // Državne granice se razlikuju po šifri ili po pruzi, ne po nazivu.
                    var poRegistru = m.VrstaKod == 15 && !m.SifraIZS.HasValue && m.Kljuc != null && !poKljucu.ContainsKey(m.Kljuc)
                        ? uskladjene.FirstOrDefault(x => x.RegKljuc.StartsWith("GR:" + p.Oznaka + ":", StringComparison.Ordinal))
                        : PoRegistruNadji(m, uskladjene, poKljucu);
                    if (poRegistru != null) { m.StanicaID = poRegistru.Id; m.PovezanoPo = PoRegistru; m.Kljuc = poRegistru.RegKljuc; continue; }
                    List<ZelStanicaZaVezu> kandidati;
                    if (poNazivu.TryGetValue(ZelNazivi.NormalizujStanicu(m.Naziv), out kandidati))
                    {
                        // Kod više stanica istog naziva prednost ima ona sa istim UIC-om.
                        var izbor = kandidati.FirstOrDefault(k => !string.IsNullOrEmpty(m.UIC) && k.UIC == m.UIC) ?? kandidati[0];
                        m.StanicaID = izbor.Id; m.PovezanoPo = PoNazivu;
                        if (!string.IsNullOrEmpty(m.UIC) && !string.IsNullOrEmpty(izbor.UIC) && izbor.UIC != m.UIC)
                            sadrzaj.Problemi.Add(Fmt("Pruga {0}, {1}: povezano po nazivu, a UIC se razlikuje ({2} / {3}).", p.Kljuc, m.Naziv, m.UIC, izbor.UIC));
                        continue;
                    }
                    ZelStanicaZaVezu poSifri;
                    if (!string.IsNullOrWhiteSpace(m.UIC) && poUic.TryGetValue(m.UIC.Trim(), out poSifri)) { m.StanicaID = poSifri.Id; m.PovezanoPo = PoUic; }
                }
        }

        static ZelStanicaZaVezu PoRegistruNadji(ZelRegistarMesto m, List<ZelStanicaZaVezu> uskladjene, Dictionary<string, ZelStanicaZaVezu> poKljucu)
        {
            ZelStanicaZaVezu s;
            if (m.Kljuc != null && poKljucu.TryGetValue(m.Kljuc, out s)) return s;
            if (m.SifraIZS.HasValue && m.SifraIZS.Value != DeljenaSifra)
            {
                var poSifri = uskladjene.FirstOrDefault(x => x.SifraIZS == m.SifraIZS.Value);
                if (poSifri != null) return poSifri;
            }
            string n = NormalizujRegistar(m.NazivOriginal);
            if (n.Length == 0) return null;
            return uskladjene.FirstOrDefault(x => NormalizujRegistar(x.NazivRegistar) == n || (x.AltNazivi ?? "").Split(';').Any(a => NormalizujRegistar(a) == n));
        }

        // Pruge prethodne verzije po sličnosti naziva (najmanje 0,6): prenose se identifikacioni broj, elektrifikacija i stari ključ.
        public static void PoveziPruge(ZelRegistarSadrzaj sadrzaj, IList<ZelPrugaZaVezu> stare)
        {
            foreach (var p in sadrzaj.Pruge)
            {
                ZelPrugaZaVezu najbolja = null;
                double ocena = NajmanjaOcenaPruge - 0.001;
                foreach (var s in stare) { double o = ZelNazivi.Slicnost(p.Naziv, s.Naziv); if (o > ocena) { ocena = o; najbolja = s; } }
                if (najbolja == null) continue;
                p.IzvorniID = najbolja.IzvorniID; p.IdentBroj = najbolja.IdentBroj; p.Elektrificirana = najbolja.Elektrificirana;
            }
        }

        // ---------------- Razlike prema važećoj verziji ----------------

        // Isti naziv se može ponoviti na pruzi, pa ključ ima i redni broj pojavljivanja.
        static string KljucPoredjenja(Dictionary<string, int> pojavljivanja, string pruga, string naziv)
        {
            string k = pruga + "|" + ZelNazivi.NormalizujStanicu(naziv);
            int n;
            pojavljivanja.TryGetValue(k, out n);
            pojavljivanja[k] = n + 1;
            return k + "|" + (n + 1).ToString(CultureInfo.InvariantCulture);
        }

        // Upisuje Promena/OpisPromene na mesta i vraća spisak razlika (novo, izmenjeno, ukinuto). Bez važeće verzije nema razlika.
        public static List<ZelRegistarRazlika> Razlike(ZelRegistarSadrzaj novi, IList<ZelMestoZaPoredjenje> vazeca)
        {
            var opisi = new List<ZelRegistarRazlika>();
            if (vazeca.Count == 0) return opisi;
            var uStarom = new Dictionary<string, int>();
            var stara = new Dictionary<string, ZelMestoZaPoredjenje>();
            foreach (var v in vazeca) stara[KljucPoredjenja(uStarom, v.Pruga, v.Naziv)] = v;
            var uNovom = new Dictionary<string, int>();
            var nadjeni = new HashSet<string>();
            foreach (var p in novi.Pruge)
                foreach (var m in p.Mesta)
                {
                    string kljuc = KljucPoredjenja(uNovom, p.Kljuc, m.Naziv);
                    nadjeni.Add(kljuc);
                    ZelMestoZaPoredjenje s;
                    if (!stara.TryGetValue(kljuc, out s)) { m.Promena = Novo; opisi.Add(new ZelRegistarRazlika(p.Kljuc, m.Naziv, Novo, null)); continue; }
                    var d = new List<string>();
                    if (s.Klasa != m.Klasa) d.Add(Fmt("Klasa {0} → {1}", s.Klasa, m.Klasa));
                    if (s.VmaxDesni != m.VmaxDesni) d.Add(Fmt("Vmax desni {0} → {1}", s.VmaxDesni, m.VmaxDesni));
                    if (s.VmaxLevi != m.VmaxLevi) d.Add(Fmt("Vmax levi {0} → {1}", s.VmaxLevi, m.VmaxLevi));
                    if (s.MaxDuzinaVozaAB != m.MaxDuzinaVozaAB) d.Add(Fmt("Dužina voza A→B {0} → {1}", s.MaxDuzinaVozaAB, m.MaxDuzinaVozaAB));
                    if (s.MaxDuzinaVozaBA != m.MaxDuzinaVozaBA) d.Add(Fmt("Dužina voza B→A {0} → {1}", s.MaxDuzinaVozaBA, m.MaxDuzinaVozaBA));
                    if (s.Aktivno != m.Aktivno) d.Add(m.Aktivno ? "Pruga ponovo otvorena" : "Pruga zatvorena");
                    if (d.Count == 0) continue;
                    m.Promena = Izmenjeno;
                    m.OpisPromene = ZelNazivi.Skrati(string.Join("; ", d), 400);
                    opisi.Add(new ZelRegistarRazlika(p.Kljuc, m.Naziv, Izmenjeno, m.OpisPromene));
                }
            foreach (var s in stara.Where(x => !nadjeni.Contains(x.Key))) opisi.Add(new ZelRegistarRazlika(s.Value.Pruga, s.Value.Naziv, Ukinuto, null));
            return opisi;
        }

        // Naziv vrste promene za prikaz
        public static string NazivPromene(string vrsta)
        {
            switch (vrsta)
            {
                case Novo: return "Novo";
                case Izmenjeno: return "Izmenjeno";
                case Ukinuto: return "Ukinuto";
                default: return vrsta;
            }
        }

        // ---------------- Veze mreže iz pruga ----------------

        // Susedna mesta sa stanicom čine vezu; dužina je zbir rastojanja (i preko mesta bez stanice). Zatvoren deo i inostranstvo prekidaju prugu.
        // Deonica na dve pruge ostaje na prvoj (pruga višeg ranga). Klasa, brzina i broj koloseka se u Registru upisuju samo kad se promene.
        public static List<ZelRegistarVeza> Veze(ZelRegistarSadrzaj sadrzaj)
        {
            var veze = new List<ZelRegistarVeza>();
            var obradjeni = new HashSet<long>();
            for (int pi = 0; pi < sadrzaj.Pruge.Count; pi++)
            {
                var p = sadrzaj.Pruge[pi];
                ZelRegistarMesto prethodno = null;
                int? metara = null;
                string klasa = null; int? vmax = null; byte? kolosecnost = null;
                foreach (var m in p.Mesta)
                {
                    if (!m.Aktivno || m.Inostranstvo) { prethodno = null; metara = null; continue; }
                    if (!m.StanicaID.HasValue) { metara += m.RastojanjeDoSledecegM; continue; }
                    if (prethodno != null && prethodno.StanicaID != m.StanicaID)
                    {
                        int a = prethodno.StanicaID.Value, b = m.StanicaID.Value;
                        if (obradjeni.Add((long)Math.Min(a, b) * 0x100000000L + Math.Max(a, b)))
                            veze.Add(new ZelRegistarVeza(a, b, metara.HasValue && metara.Value > 0 ? metara.Value / 1000m : 0, pi, klasa, OsovinskoIzKlase(klasa), vmax,
                                kolosecnost.HasValue ? kolosecnost.Value == 2 : (bool?)null, prethodno.MerodavniUspon, prethodno.MerodavniPad, prethodno.KiM || m.KiM));
                    }
                    klasa = m.Klasa ?? klasa; vmax = m.VmaxDesni ?? vmax; kolosecnost = m.Kolosecnost ?? kolosecnost;
                    prethodno = m;
                    metara = m.RastojanjeDoSledecegM;
                }
            }
            return veze;
        }

        static string Lat(string s) { return s == null ? null : ZelNazivi.Latinica(s); }
    }
}
