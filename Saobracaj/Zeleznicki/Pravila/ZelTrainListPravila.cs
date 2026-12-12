using Saobracaj.Zeleznicki.Podaci;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Pravila
{
    // TrainList po pravcu Train-a, prenos Amtegra ZelTrainListModels.cs (102). Pravila iz LG rešenja: TrainListItemDAO.ReadFromExcel
    // (raspored A–AA, ista pozicija, liste), Total.cs i frmTrainList (zbirovi). Mase: D-03 bruto = neto + tara kontejnera + tara kola;
    // D-04 bez stare zamene neto/bruto; D-05 TrainList u kg, pravac u tonama. Čiste funkcije, bez baze.
    // Ista pravila i iste poruke kao u Amtegri; svaka promena pravila radi se na oba mesta.

    // Zaglavlje TrainList-a (jedan po pravcu). Upis samo kroz ZelTrainListServis.
    public class ZelTrainList
    {
        public int Id;
        public int TrainPravacID;
        public DateTime? VremePolaska;
        public string Napomena, OriginalniNaziv, Sha256;
        public DateTime? Uvezeno, ZbiroviPreneti;
        public string CreatedBy, ModifiedBy;
        public DateTime CreatedAt;
        public DateTime? ModifiedAt;
        public byte[] RowVersion;

        public ZelTrainList Kopija() { return (ZelTrainList)MemberwiseClone(); }
    }

    // Kod iz liste stavke (NHM ili UN) sa nađenim šifarnikom
    public class ZelTrainListKod
    {
        public readonly string Kod;
        public readonly int? Id;
        public ZelTrainListKod(string kod, int? id) { Kod = kod; Id = id; }
    }

    // Stavka TrainList-a: jedan red po kontejneru ili po kolima bez kontejnera
    public class ZelTrainListStavka
    {
        public int Id;
        public int Red;   // red u fajlu (samo pri uvozu)
        public int RB, PozicijaKola;
        public string BrojKola;
        public bool BrojKolaIspravan;
        public string SerijaKola;
        public int? SerijaVagonaID;
        public decimal? TaraKolaKg, KocnaMasaG, KocnaMasaP, DuzinaKolaM;
        public byte? BrojOsovina;
        public string BrojKontejnera;
        public bool? KontejnerIspravan;
        public string TipKontejneraTekst;
        public int? TipKontejneraID;
        public decimal? TaraKontejneraKg, NetoKg, RIDMasaKg;
        public int? BrojKomada;
        public string CIM, OtpravnaTekst, UputnaTekst, Posiljalac, Primalac, Klijent, Roba, T1, Booking, Greska;
        public List<ZelTrainListKod> NHM = new List<ZelTrainListKod>();
        public List<ZelTrainListKod> UN = new List<ZelTrainListKod>();
        public List<string> MRN = new List<string>();
        public List<string> Plombe = new List<string>();

        // Samo za prikaz
        public string NHMText { get { return string.Join(", ", NHM.Select(x => x.Kod)); } }
        public string UNText { get { return string.Join(", ", UN.Select(x => x.Kod)); } }
        public string MRNText { get { return string.Join(", ", MRN); } }
        public string PlombeText { get { return string.Join(", ", Plombe); } }
        public string BrojKolaText { get { return ZelTrainListPravila.FormatKola(BrojKola); } }
        public bool ImaGresku { get { return !string.IsNullOrEmpty(Greska); } }
    }

    // Zbirno po kolima (kartica „Zbirno po kolima“)
    public class ZelTrainListKola
    {
        public int PozicijaKola, BrojKontejnera;
        public string BrojKola, Serija;
        public decimal TaraKolaKg, DuzinaM, NetoKg, TaraKontejneraKg;
        public string BrojKolaText { get { return ZelTrainListPravila.FormatKola(BrojKola); } }
        public decimal BrutoKg { get { return NetoKg + TaraKontejneraKg + TaraKolaKg; } }
    }

    // Zbirovi TrainList-a u kg (D-03: bruto = neto + tara kontejnera + tara kola)
    public class ZelTrainListZbir
    {
        public int BrojKola, BrojKontejnera;
        public decimal TaraKolaKg, TaraKontejneraKg, NetoKg, DuzinaM;
        public decimal TaraKg { get { return TaraKolaKg + TaraKontejneraKg; } }
        public decimal BrutoKg { get { return NetoKg + TaraKg; } }
    }

    // Vrednosti koje prenos zbirova upisuje u pravac (tone, D-05)
    public class ZelTrainListPrenos
    {
        public decimal NetoT, TaraT, BrutoT, DuzinaM;
        public int BrojKola;
        public int? NHMID, SerijaVagonaID;
        public string OMBroj;
    }

    // Šifarnici za kontrolu stavki: brojčana serija -> serija, tip kontejnera (oznaka, naziv, ISO), NHM broj, UN kod
    public class ZelTrainListSifarnici
    {
        public readonly Dictionary<string, int> Serije = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, int> TipoviKontejnera = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, int> NHM = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public readonly Dictionary<string, int> UN = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    }

    // TrainList pravca sa stavkama (prikaz)
    public class ZelTrainListPrikaz
    {
        public int TrainID, TrainPravacID;
        public string TrainBroj, Relacija, IzvorZbirova;
        public byte Pravac;
        public ZelTrainList TrainList;   // null dok nije uvezen
        public List<ZelTrainListStavka> Stavke = new List<ZelTrainListStavka>();
        public int? PravacTrainListID;
        public ZelTrainListZbir Zbir { get { return ZelTrainListPravila.Zbirovi(Stavke); } }
        public List<ZelTrainListKola> PoKolima { get { return ZelTrainListPravila.PoKolima(Stavke); } }
        public int Greske { get { return Stavke.Count(x => x.ImaGresku); } }
    }

    // Uvoz TrainList-a: pravac i .xlsx fajl
    public class ZelTrainListUvoz
    {
        public int TrainPravacID;
        public string NazivFajla;
        public byte[] Sadrzaj;
    }

    // Rezultat probe ili potvrde uvoza (D-09: potvrda zamenjuje sve stavke)
    public class ZelTrainListPregled
    {
        public List<ZelTrainListStavka> Stavke = new List<ZelTrainListStavka>();
        public int Preskoceno, PrethodnoStavki, PrethodnoKola;
        public bool IstiFajl;
        public int? TrainListID;
        public ZelTrainListZbir Zbir { get { return ZelTrainListPravila.Zbirovi(Stavke); } }
        public int Greske { get { return Stavke.Count(x => x.ImaGresku); } }
    }

    // Train-ov pravac za izbor u formi TrainList (kartica TrainList u meniju)
    public class ZelTrainPravacIzbor
    {
        public int PravacID, TrainID;
        public byte Pravac;
        public string TrainBroj, Relacija, Status;
        public bool Zatvoren, ImaTrainList;
        public DateTime? ETD;
        public override string ToString()
        {
            return "Train " + TrainBroj + " · pravac " + Pravac.ToString(CultureInfo.InvariantCulture) + ": " + Relacija
                + (ETD.HasValue ? " · " + ETD.Value.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture) : "")
                + (ImaTrainList ? " · ima TrainList" : "");
        }
    }

    public static class ZelTrainListPravila
    {
        public const int PrviRedPodataka = 2, PoslednjaKolona = 27;
        static readonly char[] Razdvajaci = { '-', ',', ';' };
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");

        // Čita prvi list: zaglavlje u 1. redu, podaci od 2. reda, kolone A–AA (Pozicija, Broj kola, Serija, Tara kola, G, P, Dužina, Osovine, Kontejner, Tip,
        // Tara kont., Neto, NHM, UN, RID masa, Komada, CIM, Otpravna, Uputna, Pošiljalac, Primalac, Roba, T1, MRN, Klijent, Plombe, Booking). Kolone posle AA se zanemaruju.
        // Red bez pozicije se preskače (broj preskočenih se vraća). Ista pozicija kao prethodni red: serija, tara, G, P, dužina i osovine se prepisuju; prazan broj kola
        // se prepisuje, a različit je greška. Greške kontrola dodaje Proveri.
        public static List<ZelTrainListStavka> Procitaj(ZelRegistarList list, out int preskoceno)
        {
            var rows = new List<ZelTrainListStavka>();
            preskoceno = 0;
            ZelTrainListStavka prethodna = null;
            for (int r = PrviRedPodataka; r <= list.PoslednjiRed; r++)
            {
                int red = r;
                Func<int, string> cell = k => list.Celija(red, k).Trim();
                Func<int, int, string> opt = (k, n) => { string v = cell(k); return v.Length > 0 ? ZelNazivi.Skrati(v, n) : null; };
                // Prazna ćelija je null; neispravan broj (tekst, negativan, prevelik) je takođe null, ali se kolona pamti kao greška reda (inače bi zbirovi bili manji).
                var losiBrojevi = new List<int>();
                Func<int, decimal?> num = k =>
                {
                    string c = cell(k);
                    if (c.Length == 0) return null;
                    decimal? d = ZelNazivi.Dec(c);
                    if (d.HasValue && d.Value >= 0 && d.Value < 100000000m) return decimal.Round(d.Value, 4);
                    losiBrojevi.Add(k);
                    return null;
                };
                Func<int, int, int, int?> ceo = (k, min, max) =>
                {
                    string c = cell(k);
                    if (c.Length == 0) return null;
                    int? v = ZelNazivi.Ceo(c);
                    if (v.HasValue && v.Value >= min && v.Value < max) return v;
                    losiBrojevi.Add(k);
                    return null;
                };
                bool prazan = Enumerable.Range(1, PoslednjaKolona).All(k => cell(k).Length == 0);
                if (prazan) continue;
                int? pozicija = ZelNazivi.Ceo(cell(1));
                if (!pozicija.HasValue || pozicija.Value <= 0) { preskoceno++; continue; }

                string bk = opt(2, 40);
                string kont = opt(9, 40);
                decimal? dz = num(7);
                int? os = ceo(8, 1, 256);
                var s = new ZelTrainListStavka
                {
                    Red = r, RB = rows.Count + 1, PozicijaKola = pozicija.Value, BrojKola = bk != null ? NormalizujKola(bk) : null, SerijaKola = opt(3, 30),
                    TaraKolaKg = num(4), KocnaMasaG = num(5), KocnaMasaP = num(6), DuzinaKolaM = dz.HasValue ? decimal.Round(dz.Value, 2) : (decimal?)null,
                    BrojOsovina = os.HasValue ? (byte)os.Value : (byte?)null,
                    BrojKontejnera = kont != null ? ZelNazivi.Skrati(NormalizujKontejner(kont), 20) : null, TipKontejneraTekst = opt(10, 30),
                    TaraKontejneraKg = num(11), NetoKg = num(12), RIDMasaKg = num(15), BrojKomada = ceo(16, 0, int.MaxValue),
                    CIM = opt(17, 30), OtpravnaTekst = opt(18, 50), UputnaTekst = opt(19, 50), Posiljalac = opt(20, 100), Primalac = opt(21, 100), Roba = opt(22, 255), T1 = opt(23, 50),
                    Klijent = opt(25, 100), Booking = opt(27, 50),
                    NHM = Lista(cell(13), 24).Select(x => new ZelTrainListKod(x, null)).ToList(),
                    UN = Lista(cell(14), 20).Select(x => new ZelTrainListKod(x, null)).ToList(),
                    MRN = Lista(cell(24), 30), Plombe = Lista(cell(26), 50)
                };
                if (s.BrojKola != null && s.BrojKola.Length == 0) s.BrojKola = null;
                if (s.BrojKontejnera != null && s.BrojKontejnera.Length == 0) s.BrojKontejnera = null;
                if (prethodna != null && prethodna.PozicijaKola == s.PozicijaKola)
                {
                    // Ista kola (sledeći kontejner): tehnički podaci kola se prepisuju iz prethodnog reda (staro :85-88, 126-132).
                    s.SerijaKola = prethodna.SerijaKola; s.TaraKolaKg = prethodna.TaraKolaKg; s.KocnaMasaG = prethodna.KocnaMasaG; s.KocnaMasaP = prethodna.KocnaMasaP;
                    s.DuzinaKolaM = prethodna.DuzinaKolaM; s.BrojOsovina = prethodna.BrojOsovina;
                    if (s.BrojKola == null) s.BrojKola = prethodna.BrojKola;
                    else if (s.BrojKola != prethodna.BrojKola) s.Greska = "broj kola se razlikuje od prethodnog reda iste pozicije";
                    // Kolone kola (D–H) se prepisuju, pa njihova neispravna vrednost u ovom redu ne ulazi u zbirove.
                    losiBrojevi.RemoveAll(k => k >= 4 && k <= 8);
                }
                if (losiBrojevi.Count > 0)
                {
                    string greska = "neispravan broj u koloni " + string.Join(", ", losiBrojevi.Distinct().Select(k => NazivKolone(list, k))) + " (vrednost nije upisana)";
                    s.Greska = string.IsNullOrEmpty(s.Greska) ? greska : s.Greska + "; " + greska;
                }
                rows.Add(s);
                prethodna = s;
            }
            return rows;
        }

        // Naziv kolone za poruku: zaglavlje iz 1. reda i slovo kolone („Neto (L)“); bez zaglavlja samo slovo
        public static string NazivKolone(ZelRegistarList list, int k)
        {
            string slovo = k <= 26 ? ((char)('A' + k - 1)).ToString() : "A" + (char)('A' + k - 27);
            string zaglavlje = list.Celija(1, k).Trim();
            return zaglavlje.Length == 0 ? slovo : zaglavlje + " (" + slovo + ")";
        }

        // Lista iz ćelije: delovi razdvojeni sa „-“, „,“ ili „;“, bez praznih i ponovljenih
        public static List<string> Lista(string cell, int max)
        {
            return (cell ?? "").Split(Razdvajaci, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0)
                .Select(x => ZelNazivi.Skrati(x, max)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        static bool Cifra(char c) { return c >= '0' && c <= '9'; }
        static bool Slovo(char c) { return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'); }
        static bool SveCifre(string s) { return s.All(Cifra); }

        // Brojčana serija kola: cifre 5–8 UIC broja (12 cifara)
        public static string BrojcanaSerija(string brojKola)
        {
            return brojKola != null && brojKola.Length == 12 && SveCifre(brojKola) ? brojKola.Substring(4, 4) : null;
        }

        #region Kontrolni brojevi (Amtegra IVWagonRules, TerminalContainerRules)

        // Broj kola: samo cifre („31 80 665 3 125-1“ -> „318066531251“)
        public static string NormalizujKola(string s) { return new string((s ?? "").Where(Cifra).ToArray()); }

        // UIC kontrolna cifra: prvih 11 cifara naizmenično ×2, ×1 (od prve), zbir cifara proizvoda, dopuna do sledeće desetice
        public static int UicKontrolna(string jedanaest)
        {
            if (jedanaest == null || jedanaest.Length != 11 || !SveCifre(jedanaest)) throw new ArgumentException("Broj kola mora imati 12 cifara sa ispravnom kontrolnom cifrom (UIC).");
            int zbir = 0;
            for (int i = 0; i < 11; i++)
            {
                int proizvod = (jedanaest[i] - '0') * (i % 2 == 0 ? 2 : 1);
                zbir += proizvod / 10 + proizvod % 10;
            }
            return (10 - zbir % 10) % 10;
        }

        // Ispravan UIC broj kola: 12 cifara (dozvoljeni razmaci i crtice) sa ispravnom kontrolnom cifrom
        public static bool UicIspravan(string broj)
        {
            string cifre = NormalizujKola(broj);
            return cifre.Length == 12 && (broj ?? "").All(c => Cifra(c) || c == ' ' || c == '-') && UicKontrolna(cifre.Substring(0, 11)) == cifre[11] - '0';
        }

        // Prikaz „21 81 2471 217-3“; drugačiji zapis ostaje kakav jeste
        public static string FormatKola(string broj)
        {
            string d = NormalizujKola(broj);
            return d.Length == 12 && d == (broj ?? "").Trim()
                ? d.Substring(0, 2) + " " + d.Substring(2, 2) + " " + d.Substring(4, 4) + " " + d.Substring(8, 3) + "-" + d.Substring(11, 1)
                : (broj ?? "").Trim();
        }

        static readonly int[] SlovaIso = NapraviSlova();
        static int[] NapraviSlova()
        {
            var a = new int[26]; int n = 10;
            for (int i = 0; i < 26; i++) { if (n % 11 == 0) n++; a[i] = n++; }
            return a;
        }

        // Kontejner: velika slova, bez razmaka, crtica i tačaka („seku 466428-0“ -> „SEKU4664280“)
        public static string NormalizujKontejner(string s)
        {
            return new string((s ?? "").ToUpperInvariant().Where(c => Cifra(c) || Slovo(c)).ToArray());
        }

        // Kontrolna cifra ISO 6346 za prvih 10 znakova (ostatak 10 daje 0)
        public static int IsoKontrolna(string prvih10)
        {
            long zbir = 0;
            for (int i = 0; i < 10; i++)
            {
                char c = prvih10[i];
                zbir += (Cifra(c) ? c - '0' : SlovaIso[c - 'A']) * (1L << i);
            }
            return (int)(zbir % 11 % 10);
        }

        // ISO 6346: tri slova vlasnika, kategorija U/J/Z, šest cifara i kontrolna cifra
        public static bool KontejnerIspravan(string broj)
        {
            string s = NormalizujKontejner(broj);
            if (s.Length != 11) return false;
            for (int i = 0; i < 3; i++) if (s[i] < 'A' || s[i] > 'Z') return false;
            if (s[3] != 'U' && s[3] != 'J' && s[3] != 'Z') return false;
            for (int i = 4; i < 11; i++) if (!Cifra(s[i])) return false;
            return IsoKontrolna(s) == s[10] - '0';
        }

        #endregion

        // Kontrole reda (greška se čuva uz red, red se ne odbacuje): broj kola (UIC), serija (cifre 5–8 nisu u šifarniku), kontejner (ISO 6346),
        // tip kontejnera (nema u šifarniku), NHM nije broj ili ga nema, UN nema u šifarniku, kola ili kontejner ponovljeni na drugoj poziciji.
        public static void Proveri(IList<ZelTrainListStavka> stavke, ZelTrainListSifarnici sifarnici)
        {
            // Ponovljena kola (na drugoj poziciji) i ponovljen kontejner se prijavljuju na kasnijem redu; prvi red ostaje ispravan.
            var prvaPozicija = new Dictionary<string, int>();
            var kontejneri = new HashSet<string>();
            foreach (var s in stavke)
            {
                var greske = new List<string>();
                if (!string.IsNullOrEmpty(s.Greska)) greske.Add(s.Greska);
                s.BrojKolaIspravan = s.BrojKola != null && UicIspravan(s.BrojKola);
                if (!s.BrojKolaIspravan) greske.Add("neispravan broj kola „" + (s.BrojKola ?? "") + "“ (UIC kontrolni broj)");
                else if (prvaPozicija.ContainsKey(s.BrojKola))
                {
                    if (prvaPozicija[s.BrojKola] != s.PozicijaKola) greske.Add("kola " + FormatKola(s.BrojKola) + " su na više pozicija");
                }
                else prvaPozicija[s.BrojKola] = s.PozicijaKola;
                string serija = s.BrojKolaIspravan ? BrojcanaSerija(s.BrojKola) : null;
                int sid;
                s.SerijaVagonaID = serija != null && sifarnici.Serije.TryGetValue(serija, out sid) ? sid : (int?)null;
                if (s.BrojKolaIspravan && s.SerijaVagonaID == null) greske.Add("serija " + BrojcanaSerija(s.BrojKola) + " (cifre 5–8) nije u šifarniku Serije vagona");
                if (s.BrojKontejnera != null)
                {
                    s.KontejnerIspravan = KontejnerIspravan(s.BrojKontejnera);
                    if (s.KontejnerIspravan != true) greske.Add("neispravan broj kontejnera „" + s.BrojKontejnera + "“ (ISO 6346)");
                    else if (!kontejneri.Add(s.BrojKontejnera)) greske.Add("kontejner " + s.BrojKontejnera + " je naveden više puta");
                }
                else s.KontejnerIspravan = null;
                int tid;
                s.TipKontejneraID = s.TipKontejneraTekst != null && sifarnici.TipoviKontejnera.TryGetValue(Kljuc(s.TipKontejneraTekst), out tid) ? tid : (int?)null;
                if (s.TipKontejneraTekst != null && s.TipKontejneraID == null) greske.Add("tip kontejnera „" + s.TipKontejneraTekst + "“ nije u šifarniku");
                s.NHM = s.NHM.Select(n =>
                {
                    int nid;
                    return new ZelTrainListKod(n.Kod, SveCifre(n.Kod) && sifarnici.NHM.TryGetValue(n.Kod, out nid) ? nid : (int?)null);
                }).ToList();
                foreach (var n in s.NHM.Where(n => n.Id == null))
                    greske.Add(SveCifre(n.Kod) ? "NHM " + n.Kod + " nije u šifarniku" : "NHM „" + n.Kod + "“ nije broj");
                s.UN = s.UN.Select(u =>
                {
                    string kod = UnKod(u.Kod);
                    int uid;
                    return kod != null ? new ZelTrainListKod(kod, sifarnici.UN.TryGetValue(kod, out uid) ? uid : (int?)null) : new ZelTrainListKod(ZelNazivi.Skrati(u.Kod, 4), null);
                }).ToList();
                foreach (var u in s.UN.Where(u => u.Id == null)) greske.Add("UN " + u.Kod + " nije u šifarniku ADR");
                s.Greska = greske.Count == 0 ? null : ZelNazivi.Skrati(string.Join("; ", greske.Distinct()), 400);
            }
        }

        // UN broj: četiri cifre („UN1202“ i „1202“ su isto); drugo nije UN broj
        public static string UnKod(string s)
        {
            string t = (s ?? "").Trim().ToUpperInvariant();
            if (t.StartsWith("UN", StringComparison.Ordinal)) t = t.Substring(2).Trim();
            return t.Length == 4 && SveCifre(t) ? t : null;
        }

        // Ključ za tip kontejnera i šifarnike po tekstu: velika slova bez razmaka
        public static string Kljuc(string s) { return string.Concat((s ?? "").Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant(); }

        // Zbirovi (D-03): kola = različite pozicije; tara kola i dužina jednom po kolima (najveća u poziciji); kontejneri = redovi sa kontejnerom;
        // neto i tara kontejnera po redovima; bruto = neto + tara kontejnera + tara kola
        public static ZelTrainListZbir Zbirovi(IList<ZelTrainListStavka> stavke)
        {
            var kola = PoKolima(stavke);
            return new ZelTrainListZbir
            {
                BrojKola = kola.Count, BrojKontejnera = stavke.Count(x => x.BrojKontejnera != null), TaraKolaKg = kola.Sum(x => x.TaraKolaKg),
                TaraKontejneraKg = stavke.Sum(x => x.TaraKontejneraKg ?? 0), NetoKg = stavke.Sum(x => x.NetoKg ?? 0), DuzinaM = kola.Sum(x => x.DuzinaM)
            };
        }

        // Zbirno po kolima: pozicija, broj kola, serija, tara i dužina kola (najveća u poziciji), Σ neto, Σ tara kontejnera, broj kontejnera
        public static List<ZelTrainListKola> PoKolima(IList<ZelTrainListStavka> stavke)
        {
            return stavke.GroupBy(x => x.PozicijaKola).OrderBy(g => g.Key).Select(g => new ZelTrainListKola
            {
                PozicijaKola = g.Key, BrojKola = g.Select(x => x.BrojKola).FirstOrDefault(x => x != null), Serija = g.Select(x => x.SerijaKola).FirstOrDefault(x => x != null),
                TaraKolaKg = g.Max(x => x.TaraKolaKg ?? 0), DuzinaM = g.Max(x => x.DuzinaKolaM ?? 0), NetoKg = g.Sum(x => x.NetoKg ?? 0),
                TaraKontejneraKg = g.Sum(x => x.TaraKontejneraKg ?? 0), BrojKontejnera = g.Count(x => x.BrojKontejnera != null)
            }).ToList();
        }

        // Prenos na pravac (D-03, D-04, D-05): mase iz kg u tone (3 decimale), broj kola, dužina, najčešći NHM (po stavkama), najčešća serija (po kolima),
        // UN brojevi spojeni zarezom do 50 znakova. Bez stare zamene neto/bruto.
        public static ZelTrainListPrenos Prenos(IList<ZelTrainListStavka> stavke)
        {
            var z = Zbirovi(stavke);
            Func<decimal, decimal> t = kg => decimal.Round(kg / 1000m, 3, MidpointRounding.AwayFromZero);
            int? nhm = stavke.SelectMany(x => x.NHM.Where(n => n.Id != null).Select(n => n.Id.Value).Distinct()).GroupBy(x => x)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => (int?)g.Key).FirstOrDefault();
            int? serija = stavke.Where(x => x.SerijaVagonaID != null).GroupBy(x => x.PozicijaKola).Select(g => g.First().SerijaVagonaID.Value)
                .GroupBy(x => x).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => (int?)g.Key).FirstOrDefault();
            string om = null;
            foreach (var un in stavke.SelectMany(x => x.UN.Select(u => u.Kod)).Distinct())
            {
                string sledeci = om == null ? un : om + ", " + un;
                if (sledeci.Length > 50) break;
                om = sledeci;
            }
            return new ZelTrainListPrenos
            {
                NetoT = t(z.NetoKg), TaraT = t(z.TaraKg), BrutoT = t(z.NetoKg) + t(z.TaraKg), BrojKola = z.BrojKola, DuzinaM = decimal.Round(z.DuzinaM, 2),
                NHMID = nhm, SerijaVagonaID = serija, OMBroj = om
            };
        }

        public static string Kg(decimal v) { return v.ToString("N0", Sr); }
    }
}
