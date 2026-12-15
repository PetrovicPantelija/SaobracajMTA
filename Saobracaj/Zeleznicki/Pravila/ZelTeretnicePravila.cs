using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Teretnice, prenos Amtegra ZelTeretniceModels.cs (103, 107). Pravila iz LG rešenja: frmTeretnica (zaglavlje iz pravca, redosled, provera broja kola,
    // predlog iz poslednje stavke istih kola), InsertTeretnicaStavkeTrainList (prenos), InsertTeretnicaStavkaKopiraj, OP_vTeretnicaNajava (zbirovi).
    // Mase u tonama (D-05): tara = tara kola, neto = neto + tara kontejnera (kontejner je teret kola). Čiste funkcije, bez baze.
    // Ista pravila i iste poruke kao u Amtegri; svaka promena pravila radi se na oba mesta.

    // Teretnica (zaglavlje). Upis samo kroz ZelTeretniceServis (stavke, status i datum postavlja servis).
    public class ZelTeretnica
    {
        public int Id;
        public string Status = ZelTeretnicePravila.Fo;
        public DateTime Datum;
        public string BrojVoza, BrojLista;
        public int? StanicaOdID, StanicaDoID, StanicaPopisaID;
        public DateTime? VremeOd, VremeDo;
        public bool Prijemna, Predajna, Prevozna, Carinska;
        public int? TrainID, TrainPravacID, TrainListID;
        public string Napomena;
        public DateTime? DatumZakljucenja;
        public List<ZelTeretnicaStavka> Stavke = new List<ZelTeretnicaStavka>();
        public string CreatedBy, ModifiedBy;
        public DateTime CreatedAt;
        public DateTime? ModifiedAt;
        public byte[] RowVersion;
        // Samo za prikaz (popunjava servis)
        public string StanicaOd, StanicaDo, TrainBroj, Korisnik;
        public byte? Pravac;
        public int BrojKola;
        public decimal BrutoT;

        public string StatusText { get { return ZelTeretnicePravila.NazivStatusa(Status); } }
        public string Relacija { get { return (StanicaOd ?? "—") + " → " + (StanicaDo ?? "—"); } }
        public string TrainText
        {
            get { return TrainBroj == null ? "" : TrainBroj + (Pravac.HasValue ? " / " + Pravac.Value.ToString(CultureInfo.InvariantCulture) : ""); }
        }
        public string VrstaText
        {
            get
            {
                var v = new List<string>();
                if (Prijemna) v.Add(ZelTeretnicePravila.Prijemna);
                if (Predajna) v.Add(ZelTeretnicePravila.Predajna);
                if (Prevozna) v.Add(ZelTeretnicePravila.Prevozna);
                if (Carinska) v.Add(ZelTeretnicePravila.Carinska);
                return string.Join(", ", v);
            }
        }

        // Kopija sa kopijama stavki
        public ZelTeretnica Kopija()
        {
            var k = (ZelTeretnica)MemberwiseClone();
            k.Stavke = (Stavke ?? new List<ZelTeretnicaStavka>()).Select(s => s.Kopija()).ToList();
            return k;
        }
    }

    // Stavka teretnice: jedna kola. Mase u tonama.
    public class ZelTeretnicaStavka
    {
        public int Id;
        public int TeretnicaID, RB;
        public int? TrainPravacID;
        public string BrojKola = "";
        public bool BrojKolaIspravan;
        public string Serija;
        public byte? BrojOsovina;
        public decimal? DuzinaM, TaraT, NetoT, KocnaG, KocnaP, KocnaR, KocnaRR, RucnaKocnicaT;
        public string VRNP;
        public int? UvrstenaID, OtkacenaID, OtpravnaID, UputnaID, UvoznaID, IzvoznaID;
        public string Reon, Primedba, RID, Dokument;
        public string CreatedBy, ModifiedBy;
        public DateTime CreatedAt;
        public DateTime? ModifiedAt;
        public byte[] RowVersion;
        // Samo za prikaz
        public string Otpravna, Uputna;

        public decimal BrutoT { get { return (TaraT ?? 0) + (NetoT ?? 0); } }
        public string BrojKolaText { get { return ZelTrainListPravila.FormatKola(BrojKola); } }

        public ZelTeretnicaStavka Kopija() { return (ZelTeretnicaStavka)MemberwiseClone(); }
    }

    // TrainList za prenos u teretnicu (izbor)
    public class ZelTrainListZaTeretnicu
    {
        public int TrainListID, TrainID, BrojKola, Teretnica;
        public string TrainBroj, Relacija;
        public byte Pravac;
        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "Train {0} · pravac {1}: {2} · {3} kola · teretnica: {4}", TrainBroj, Pravac, Relacija, BrojKola, Teretnica);
        }
    }

    // Rezultat prenosa ili kopiranja stavki: teretnica i preskočena kola (već postoje ili bez broja)
    public class ZelTeretnicaPrenos
    {
        public ZelTeretnica Teretnica;
        public int Dodato;
        public List<string> Preskoceno = new List<string>();
    }

    // Zbirovi teretnice (OP_vTeretnicaNajava): kola, osovine, dužina, tara, neto, bruto = Σ(tara + neto)
    public class ZelTeretnicaZbir
    {
        public int BrojKola, Osovine;
        public decimal DuzinaM, TaraT, NetoT;
        public decimal BrutoT { get { return TaraT + NetoT; } }
    }

    // Štampa teretnice (Amtegra DocumentReportContext, vrsta ZTR): zaglavlje, stavke po redosledu, zbirovi, napomena, upozorenja
    public class ZelTeretnicaIzvestaj
    {
        public int Id;
        public string Naslov;
        public readonly List<KeyValuePair<string, string>> Polja = new List<KeyValuePair<string, string>>();
        public string[] Kolone;
        public readonly List<string[]> Redovi = new List<string[]>();
        public readonly List<KeyValuePair<string, string>> Zbirovi = new List<KeyValuePair<string, string>>();
        public readonly List<string> Upozorenja = new List<string>();
        public string Napomena, Referent;
    }

    public static class ZelTeretnicePravila
    {
        public const string Fo = "FO", Re = "RE", VrstaIzvestaja = "ZTR";
        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");

        // Poruke (Amtegra UiStrings, Zel.Waybill.*)
        public const string Zakljucana = "Zaključena teretnica (RE) se ne menja.", Prazna = "Teretnica nema kola.",
            IstaTeretnica = "Izaberite drugu teretnicu.", NistaIzabrano = "Izaberite kola u tabeli (Ctrl ili Shift za više).",
            NemaPredloga = "Za ova kola nema ranije teretnice ni serije u šifarniku.", UpozorenjeUic = "Kontrolni broj kola nije ispravan (UIC); teretnica se može sačuvati.",
            VremeDoPreOd = "Vreme do ne može biti pre vremena od.", PrvoSacuvajte = "Prvo sačuvajte dokument.";

        // Nazivi polja (oznake na formi, zaglavlje i kolone štampe)
        public const string BrojVoza = "Voz broj", BrojLista = "Broj lista", StanicaOd = "Stanica od", StanicaDo = "Stanica do", StanicaPopisa = "Stanica popisa",
            VremeOd = "Vreme od", VremeDo = "Vreme do", Prijemna = "Prijemna", Predajna = "Predajna", Prevozna = "Prevozna", Carinska = "Carinska", Vrsta = "Vrsta",
            TrainPravac = "Train / pravac", Zakljucena = "Zaključena", Napomena = "Napomena", Kola = "Kola",
            BrojKola = "Broj kola", Serija = "Serija kola", Osovine = "Osovine", DuzinaM = "Dužina (m)", TaraT = "Tara (t)", NetoT = "Neto (t)", BrutoT = "Bruto (t)",
            KocnaG = "Kočna G (t)", KocnaP = "Kočna P (t)", KocnaR = "Kočna R (t)", KocnaRR = "Kočna RR (t)", RucnaKocnica = "Ručna kočnica (t)", Vrnp = "VRNP",
            Uvrstena = "Uvrštena u", Otkacena = "Otkačena u", Otpravna = "Otpravna stanica", Uputna = "Uputna stanica", Uvozna = "Uvozna stanica", Izvozna = "Izvozna stanica",
            Reon = "Reon", Primedba = "Primedba", Rid = "RID", Dokument = "Dokument";

        public static bool Izmenljiva(string status) { return status == Fo; }

        public static string NazivStatusa(string status)
        {
            return status == Fo ? "Formirana" : status == Re ? "Zaključena" : status ?? "";
        }

        static bool Cifra(char c) { return c >= '0' && c <= '9'; }

        // Broj kola: UIC zapis („31 81 4561 001-7“) se čuva kao 12 cifara; drugačiji zapis ostaje kakav je (velika slova, bez razmaka na krajevima).
        public static string NormalizujBrojKola(string broj)
        {
            string cifre = ZelTrainListPravila.NormalizujKola(broj);
            string t = (broj ?? "").Trim().ToUpperInvariant();
            return cifre.Length == 12 && t.All(c => Cifra(c) || c == ' ' || c == '-') ? cifre : t;
        }

        static string Prazno(string s) { return string.IsNullOrWhiteSpace(s) ? null : s.Trim(); }

        // Priprema stavke za upis: broj kola normalizovan i proveren (D-11: neispravan je upozorenje), tekst bez praznih, isti broj kola dva puta se odbija.
        public static void Pripremi(IList<ZelTeretnicaStavka> stavke)
        {
            foreach (var s in stavke)
            {
                s.BrojKola = NormalizujBrojKola(s.BrojKola);
                if (s.BrojKola.Length == 0) throw new ArgumentException("Polje " + BrojKola + " je obavezno.");
                s.BrojKolaIspravan = ZelTrainListPravila.UicIspravan(s.BrojKola);
                s.Serija = Prazno(s.Serija); s.VRNP = Prazno(s.VRNP); s.Reon = Prazno(s.Reon); s.Primedba = Prazno(s.Primedba); s.RID = Prazno(s.RID); s.Dokument = Prazno(s.Dokument);
            }
            var dupla = stavke.GroupBy(x => x.BrojKola, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
            if (dupla != null) throw new ArgumentException("Kola " + ZelTrainListPravila.FormatKola(dupla.Key) + " su već u teretnici.");
        }

        // 107 (N-10): broj kola upisan samo ciframa (razmak i crtica dozvoljeni) mora imati 12 cifara UIC broja („123“ se odbija). Pogrešan kontrolni broj
        // ostaje upozorenje (D-11), a zapis sa slovima ostaje dozvoljen. Već sačuvani brojevi (i preneti iz TrainList-a) se ne proveravaju ponovo.
        public static void ProveriDuzinuBrojaKola(IEnumerable<ZelTeretnicaStavka> stavke, IEnumerable<string> sacuvani)
        {
            var stari = new HashSet<string>(sacuvani ?? new string[0], StringComparer.OrdinalIgnoreCase);
            foreach (var s in stavke)
            {
                if (stari.Contains(s.BrojKola) || !s.BrojKola.All(c => Cifra(c) || c == ' ' || c == '-')) continue;
                if (s.BrojKola.Count(Cifra) != 12) throw new ArgumentException("Broj kola „" + s.BrojKola + "“ mora imati 12 cifara (UIC broj).");
            }
        }

        // Dužine i opsezi pre upisa (Amtegra: atributi StringLength i Range na ZelTeretnicaRecord i ZelTeretnicaStavkaRecord)
        public static void ProveriOpsege(ZelTeretnica t)
        {
            ZelTrainPravila.Duzina(t.BrojVoza, BrojVoza, 50);
            ZelTrainPravila.Duzina(t.BrojLista, BrojLista, 20);
            ZelTrainPravila.Duzina(t.Napomena, Napomena, 300);
        }

        public static void ProveriOpsege(ZelTeretnicaStavka s)
        {
            ZelTrainPravila.Duzina(s.BrojKola, BrojKola, 20);
            ZelTrainPravila.Duzina(s.Serija, Serija, 20);
            ZelTrainPravila.Opseg(s.DuzinaM, DuzinaM, 99999999m);
            ZelTrainPravila.Opseg(s.TaraT, TaraT, 999999999m);
            ZelTrainPravila.Opseg(s.NetoT, NetoT, 999999999m);
            ZelTrainPravila.Opseg(s.KocnaG, KocnaG, 999999999m);
            ZelTrainPravila.Opseg(s.KocnaP, KocnaP, 999999999m);
            ZelTrainPravila.Opseg(s.KocnaR, KocnaR, 999999999m);
            ZelTrainPravila.Opseg(s.KocnaRR, KocnaRR, 999999999m);
            ZelTrainPravila.Opseg(s.RucnaKocnicaT, RucnaKocnica, 999999999m);
            ZelTrainPravila.Duzina(s.VRNP, Vrnp, 20);
            ZelTrainPravila.Duzina(s.Reon, Reon, 20);
            ZelTrainPravila.Duzina(s.Primedba, Primedba, 50);
            ZelTrainPravila.Duzina(s.RID, Rid, 30);
            ZelTrainPravila.Duzina(s.Dokument, Dokument, 50);
        }

        // Kola sa neispravnim UIC kontrolnim brojem (upozorenje na formi i štampi)
        public static List<string> NeispravnaKola(IEnumerable<ZelTeretnicaStavka> stavke)
        {
            return stavke.Where(s => !ZelTrainListPravila.UicIspravan(s.BrojKola)).Select(s => s.BrojKolaText).ToList();
        }

        public static string TekstNeispravnih(IList<string> kola) { return "Neispravan kontrolni broj kola: " + string.Join(", ", kola); }

        public static ZelTeretnicaZbir Zbirovi(IEnumerable<ZelTeretnicaStavka> stavke)
        {
            var l = stavke.ToList();
            return new ZelTeretnicaZbir
            {
                BrojKola = l.Count, Osovine = l.Sum(x => (int)(x.BrojOsovina ?? 0)), DuzinaM = l.Sum(x => x.DuzinaM ?? 0), TaraT = l.Sum(x => x.TaraT ?? 0), NetoT = l.Sum(x => x.NetoT ?? 0)
            };
        }

        // „Kola: 3 · osovina: 12 · dužina: 59,10 m · tara: 65,200 t · neto: 78,300 t · bruto: 143,500 t“
        public static string TekstZbirova(ZelTeretnicaZbir z)
        {
            return string.Format(Sr, "Kola: {0} · osovina: {1} · dužina: {2} m · tara: {3} t · neto: {4} t · bruto: {5} t",
                z.BrojKola, z.Osovine, z.DuzinaM.ToString("N2", Sr), T(z.TaraT), T(z.NetoT), T(z.BrutoT));
        }

        public static string T(decimal v) { return v.ToString("N3", Sr); }
        static string N(decimal? v) { return v.HasValue ? v.Value.ToString("N3", Sr) : ""; }

        static decimal? UTone(decimal? kg) { return kg.HasValue ? decimal.Round(kg.Value / 1000m, 3, MidpointRounding.AwayFromZero) : (decimal?)null; }

        // Prenos iz TrainList-a (spec §4.2): jedna stavka po kolima (pozicija); broj kola, serija, osovine i dužina iz stavke; tara = tara kola / 1000;
        // neto = (Σ neto + Σ tara kontejnera) / 1000 (D-05); G i P kočna; otpravna i uputna = stanice pravca; RID = UN brojevi. Kola bez broja i kola koja
        // već postoje u teretnici se preskaču i navode. RB se nastavlja posle poslednje stavke.
        public static List<ZelTeretnicaStavka> IzTrainList(IList<ZelTrainListStavka> stavke, IEnumerable<string> postojeca, int pravacId, int? otpravnaId, int? uputnaId,
            int poslednjiRb, List<string> preskoceno)
        {
            var vec = new HashSet<string>(postojeca, StringComparer.OrdinalIgnoreCase);
            var nove = new List<ZelTeretnicaStavka>();
            foreach (var g in stavke.GroupBy(x => x.PozicijaKola).OrderBy(g => g.Key))
            {
                var prva = g.First();
                string broj = g.Select(x => x.BrojKola).FirstOrDefault(x => !string.IsNullOrEmpty(x));
                if (broj == null) { preskoceno.Add("pozicija " + g.Key.ToString(CultureInfo.InvariantCulture) + " nema broj kola"); continue; }
                broj = NormalizujBrojKola(broj);
                if (!vec.Add(broj)) { preskoceno.Add("kola " + ZelTrainListPravila.FormatKola(broj) + " su već u teretnici"); continue; }
                string un = string.Join(", ", g.SelectMany(x => x.UN.Select(u => u.Kod)).Distinct());
                nove.Add(new ZelTeretnicaStavka
                {
                    RB = poslednjiRb + nove.Count + 1, TrainPravacID = pravacId, BrojKola = broj, BrojKolaIspravan = ZelTrainListPravila.UicIspravan(broj),
                    Serija = ZelNazivi.Skrati(g.Select(x => x.SerijaKola).FirstOrDefault(x => !string.IsNullOrEmpty(x)), 20), BrojOsovina = prva.BrojOsovina,
                    DuzinaM = g.Max(x => x.DuzinaKolaM), TaraT = UTone(g.Max(x => x.TaraKolaKg)), NetoT = UTone(g.Sum(x => (x.NetoKg ?? 0) + (x.TaraKontejneraKg ?? 0))),
                    KocnaG = prva.KocnaMasaG.HasValue ? decimal.Round(prva.KocnaMasaG.Value, 3) : (decimal?)null,
                    KocnaP = prva.KocnaMasaP.HasValue ? decimal.Round(prva.KocnaMasaP.Value, 3) : (decimal?)null,
                    OtpravnaID = otpravnaId, UputnaID = uputnaId, RID = un.Length == 0 ? null : ZelNazivi.Skrati(un, 30)
                });
            }
            return nove;
        }

        // Kopija stavke u drugu teretnicu (InsertTeretnicaStavkaKopiraj): svi podaci osim veze, RB i audita
        public static ZelTeretnicaStavka Kopija(ZelTeretnicaStavka s, int rb)
        {
            var c = s.Kopija();
            c.Id = 0; c.RowVersion = null; c.TeretnicaID = 0; c.RB = rb; c.CreatedBy = null; c.CreatedAt = default(DateTime); c.ModifiedBy = null; c.ModifiedAt = null;
            return c;
        }

        // Stavka je promenjena (čuva se samo promenjena; RB i pravac se ne porede)
        public static bool Promenjena(ZelTeretnicaStavka a, ZelTeretnicaStavka b)
        {
            return a.BrojKola != b.BrojKola || a.Serija != b.Serija || a.BrojOsovina != b.BrojOsovina || a.DuzinaM != b.DuzinaM || a.TaraT != b.TaraT || a.NetoT != b.NetoT
                || a.KocnaG != b.KocnaG || a.KocnaP != b.KocnaP || a.KocnaR != b.KocnaR || a.KocnaRR != b.KocnaRR || a.RucnaKocnicaT != b.RucnaKocnicaT || a.VRNP != b.VRNP
                || a.UvrstenaID != b.UvrstenaID || a.OtkacenaID != b.OtkacenaID || a.OtpravnaID != b.OtpravnaID || a.UputnaID != b.UputnaID || a.UvoznaID != b.UvoznaID
                || a.IzvoznaID != b.IzvoznaID || a.Reon != b.Reon || a.Primedba != b.Primedba || a.RID != b.RID || a.Dokument != b.Dokument;
        }

        // Štampa teretnice: zaglavlje (samo popunjena polja), stavke po redosledu, zbirovi; upozorenje za neispravne brojeve kola
        public static ZelTeretnicaIzvestaj Izvestaj(ZelTeretnica t, IDictionary<int, string> stanice, string referent)
        {
            Func<int?, string> st = id =>
            {
                if (!id.HasValue) return "";
                string n;
                return stanice.TryGetValue(id.Value, out n) ? n : id.Value.ToString(CultureInfo.InvariantCulture);
            };
            var c = new ZelTeretnicaIzvestaj { Id = t.Id, Naslov = "Teretnica", Napomena = t.Napomena, Referent = referent };
            Action<string, string> polje = (k, v) => { if (!string.IsNullOrWhiteSpace(v)) c.Polja.Add(new KeyValuePair<string, string>(k, v)); };
            polje("Status", t.StatusText);
            polje("Datum", t.Datum.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
            polje(BrojVoza, t.BrojVoza);
            polje(BrojLista, t.BrojLista);
            polje(StanicaOd, st(t.StanicaOdID));
            polje(StanicaDo, st(t.StanicaDoID));
            polje(StanicaPopisa, st(t.StanicaPopisaID));
            polje(VremeOd, t.VremeOd.HasValue ? t.VremeOd.Value.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) : null);
            polje(VremeDo, t.VremeDo.HasValue ? t.VremeDo.Value.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) : null);
            polje(Vrsta, t.VrstaText);
            polje("Train", t.TrainText);
            c.Kolone = new[] { "RB", BrojKola, Serija, Osovine, DuzinaM, TaraT, NetoT, BrutoT, KocnaG, KocnaP, Otpravna, Uputna, Rid, Primedba };
            foreach (var s in t.Stavke.OrderBy(x => x.RB))
                c.Redovi.Add(new[]
                {
                    s.RB.ToString(CultureInfo.InvariantCulture), s.BrojKolaText, s.Serija ?? "", s.BrojOsovina.HasValue ? s.BrojOsovina.Value.ToString(CultureInfo.InvariantCulture) : "",
                    s.DuzinaM.HasValue ? s.DuzinaM.Value.ToString("N2", Sr) : "", N(s.TaraT), N(s.NetoT), N(s.BrutoT), N(s.KocnaG), N(s.KocnaP), st(s.OtpravnaID), st(s.UputnaID),
                    s.RID ?? "", s.Primedba ?? ""
                });
            var z = Zbirovi(t.Stavke);
            Action<string, string> zbir = (k, v) => c.Zbirovi.Add(new KeyValuePair<string, string>(k, v));
            zbir(BrojKola, z.BrojKola.ToString(CultureInfo.InvariantCulture));
            zbir(Osovine, z.Osovine.ToString(CultureInfo.InvariantCulture));
            zbir(DuzinaM, z.DuzinaM.ToString("N2", Sr));
            zbir(TaraT, T(z.TaraT));
            zbir(NetoT, T(z.NetoT));
            zbir(BrutoT, T(z.BrutoT));
            var lose = NeispravnaKola(t.Stavke);
            if (lose.Count > 0) c.Upozorenja.Add(TekstNeispravnih(lose));
            return c;
        }
    }
}
