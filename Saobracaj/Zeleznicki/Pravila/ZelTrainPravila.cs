using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Train (stari JOBS) sa pravcima i istorijom izmena, prenos Amtegra ZelTrainModels.cs (101, 107, 108). Pravila iz starog rešenja:
    // JobsRepo.Sacuvaj/Obrisi, JobsModeli (BrojPravaca, OdPravca/DoPravca, ZaLog), OP_vJobPravac. Čiste funkcije, bez baze.
    // Ista pravila i iste poruke kao u Amtegri; svaka promena pravila radi se na oba mesta.

    // Train (posao). Upis samo kroz ZelTrainServis (pravci i istorija u istoj transakciji).
    public class ZelTrain
    {
        public int Id;
        public int? PlatilacID, OrganizatorID, PreuzimaOdID, PredajeOperateruID, TipPrevozaID;
        public int StatusID;
        public int? OtpravnaID, UputnaID;
        public int Stanica1ID;
        public int? Stanica2ID;
        public int Stanica3ID;
        public DateTime? ETD;
        public string Napomena;
        public string InternaOznaka, Smer;   // Smer: DOLAZNI, ODLAZNI ili prazno
        public int? IzvorniID;
        public List<ZelTrainPravac> Pravci = new List<ZelTrainPravac>();
        public string CreatedBy, ModifiedBy;
        public DateTime CreatedAt;
        public DateTime? ModifiedAt;
        public byte[] RowVersion;
        // Samo za prikaz (popunjava servis)
        public string Platilac, Status, Relacija;
        public bool Zatvoren;
        public decimal? BrutoT;
        public int? BrojKola;

        public string SmerText { get { return ZelTrainPravila.NazivSmera(Smer); } }

        // Broj kao na ekranu: ID, a za Train prenet iz starog rešenja i stari broj u zagradi
        public string BrojText
        {
            get { return Id.ToString(CultureInfo.InvariantCulture) + (IzvorniID.HasValue ? " (" + IzvorniID.Value.ToString(CultureInfo.InvariantCulture) + ")" : ""); }
        }

        public ZelTrain Kopija()
        {
            var k = (ZelTrain)MemberwiseClone();
            k.Pravci = (Pravci ?? new List<ZelTrainPravac>()).Select(p => p.Kopija()).ToList();
            return k;
        }
    }

    // Pravac Train-a: 1 = stanica 1 -> stanica 2 (ili 3), 2 = stanica 2 -> stanica 3. Stanice pravca računa servis.
    public class ZelTrainPravac
    {
        public int Id;
        public int TrainID;
        public byte Pravac = 1;
        public int OdStaniceID, DoStaniceID;
        public int? NHMID;
        public decimal? BrutoT, NetoT, TaraT;
        public int? BrojKola;
        public decimal? DuzinaM;
        public int? SerijaVagonaID;
        public string RIDBroj, OMBroj;
        public string IzvorZbirova = ZelTrainPravila.Rucno;
        public int? TrainListID;
        public string CreatedBy, ModifiedBy;
        public DateTime CreatedAt;
        public DateTime? ModifiedAt;
        public byte[] RowVersion;
        // Samo za prikaz
        public string OdStanice, DoStanice;
        // 108 (N-14): NHM pravca je u šifarniku označen kao RID roba. RID broj (odobrenje, npr. „4520/26“) se ne izvodi iz TrainList-a,
        // pa forma upozorava dok je prazan.
        public bool NhmRid;

        public string IzvorText { get { return ZelTrainPravila.NazivIzvora(IzvorZbirova); } }

        public ZelTrainPravac Kopija() { return (ZelTrainPravac)MemberwiseClone(); }
    }

    // Red poslovne istorije Train-a
    public class ZelTrainLogRed
    {
        public int Id;
        public DateTime Vreme;
        public string Korisnik, Akcija, Opis;
        public string AkcijaText { get { return ZelTrainPravila.NazivAkcije(Akcija); } }
    }

    public static class ZelTrainPravila
    {
        public const string Rucno = "RUCNO", TrainList = "TRAINLIST";
        public const string Dolazni = "DOLAZNI", Odlazni = "ODLAZNI";
        public const string Nov = "NOV", Izmena = "IZMENA", Brisanje = "BRISANJE", Prenos = "PRENOS", Teretnica = "TERETNICA";

        // Nazivi polja (oznake na formi, ključevi u istoriji „polje: staro -> novo“)
        public const string Platilac = "Platilac", Organizator = "Organizator", PreuzimaOd = "Preuzima od", PredajeOperateru = "Predaje operateru",
            TipPrevoza = "Tip prevoza", Status = "Status", Otpravna = "Otpravna stanica", Uputna = "Uputna stanica", Stanica1 = "Stanica 1 (prijem)",
            Stanica2 = "Stanica 2 (između)", Stanica3 = "Stanica 3 (predaja)", Etd = "ETD", Napomena = "Napomena", InternaOznaka = "Interna oznaka", Smer = "Dolazni / odlazni",
            Nhm = "NHM", BrutoT = "Bruto (t)", NetoT = "Neto (t)", TaraT = "Tara (t)", BrojKola = "Broj kola", DuzinaM = "Dužina (m)", SerijaKola = "Serija kola",
            RidBroj = "RID broj", OmBroj = "OM broj", IzvorZbirova = "Izvor zbirova";

        static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");

        public static string NazivIzvora(string izvor)
        {
            return izvor == TrainList ? "TrainList" : izvor == Rucno ? "Ručno" : izvor ?? "";
        }

        public static string NazivSmera(string smer) { return smer == Dolazni ? "Dolazni" : smer == Odlazni ? "Odlazni" : smer ?? ""; }

        public static string NazivAkcije(string akcija)
        {
            switch (akcija)
            {
                case Nov: return "Nov";
                case Izmena: return "Izmena";
                case Brisanje: return "Brisanje";
                case Prenos: return "Prenos";
                case TrainList: return "TrainList";
                case Teretnica: return "Teretnica";
                default: return akcija ?? "";
            }
        }

        // Ključ pravca u istoriji: „Pravac 1 – Bruto (t)“
        public static string PoljePravca(int pravac, string polje)
        {
            return "Pravac " + pravac.ToString(CultureInfo.InvariantCulture) + " – " + polje;
        }

        // Broj pravaca: dva kad postoji stanica 2 (staro BrojPravaca)
        public static int BrojPravaca(ZelTrain t) { return t.Stanica2ID.HasValue ? 2 : 1; }

        // Stanice pravca (staro OdPravca/DoPravca, OP_vJobPravac)
        public static void Stanice(ZelTrain t, int pravac, out int od, out int @do)
        {
            if (pravac == 1) { od = t.Stanica1ID; @do = t.Stanica2ID ?? t.Stanica3ID; }
            else { od = t.Stanica2ID ?? 0; @do = t.Stanica3ID; }
        }

        // Stanice 1 i 3 obavezne; bez stanice 2 moraju biti različite; stanica 2 različita od 1 i 3 (JobsRepo.Sacuvaj:141-144).
        // Pravci se usklađuju sa stanicama: pravac 2 postoji samo sa stanicom 2; prazan red pravca 2 se dodaje, višak se uklanja.
        public static void Proveri(ZelTrain t)
        {
            if (t.Stanica1ID <= 0 || t.Stanica3ID <= 0) throw new ArgumentException("Unesite stanicu prijema (1) i stanicu predaje (3).");
            if (!t.Stanica2ID.HasValue && t.Stanica1ID == t.Stanica3ID) throw new ArgumentException("Bez stanice 2, stanica prijema i stanica predaje moraju biti različite.");
            if (t.Stanica2ID.HasValue && (t.Stanica2ID.Value == t.Stanica1ID || t.Stanica2ID.Value == t.Stanica3ID))
                throw new ArgumentException("Stanica 2 mora biti različita od stanice prijema i stanice predaje.");
            t.Napomena = string.IsNullOrWhiteSpace(t.Napomena) ? null : t.Napomena.Trim();
            t.InternaOznaka = string.IsNullOrWhiteSpace(t.InternaOznaka) ? null : t.InternaOznaka.Trim();
            t.Smer = string.IsNullOrWhiteSpace(t.Smer) ? null : t.Smer;
            if (t.Smer != null && t.Smer != Dolazni && t.Smer != Odlazni) throw new ArgumentException("Train je dolazni ili odlazni.");
            int broj = BrojPravaca(t);
            var pravci = new List<ZelTrainPravac>();
            var dati = t.Pravci ?? new List<ZelTrainPravac>();
            for (int p = 1; p <= broj; p++)
            {
                var red = dati.FirstOrDefault(x => x.Pravac == p) ?? new ZelTrainPravac { Pravac = (byte)p };
                int od, @do;
                Stanice(t, p, out od, out @do);
                red.OdStaniceID = od; red.DoStaniceID = @do;
                red.TrainID = t.Id;
                red.RIDBroj = string.IsNullOrWhiteSpace(red.RIDBroj) ? null : red.RIDBroj.Trim();
                red.OMBroj = string.IsNullOrWhiteSpace(red.OMBroj) ? null : red.OMBroj.Trim();
                pravci.Add(red);
            }
            t.Pravci = pravci;
        }

        // Dužine i opsezi pre upisa (Amtegra: atributi StringLength i Range na ZelTrainRecord i ZelTrainPravacRecord)
        public static void ProveriOpsege(ZelTrain t)
        {
            Duzina(t.Napomena, Napomena, 1000);
            Duzina(t.InternaOznaka, InternaOznaka, 50);
            foreach (var p in t.Pravci)
            {
                string pre = "Pravac " + p.Pravac.ToString(CultureInfo.InvariantCulture) + ", ";
                Opseg(p.BrutoT, pre + BrutoT, 999999999m);
                Opseg(p.NetoT, pre + NetoT, 999999999m);
                Opseg(p.TaraT, pre + TaraT, 999999999m);
                Opseg(p.BrojKola, pre + BrojKola, 9999m);
                Opseg(p.DuzinaM, pre + DuzinaM, 99999999m);
                Duzina(p.RIDBroj, pre + RidBroj, 50);
                Duzina(p.OMBroj, pre + OmBroj, 50);
            }
        }

        public static void Duzina(string v, string oznaka, int n)
        {
            if (v != null && v.Length > n) throw new ArgumentException(oznaka + ": najviše " + n.ToString(CultureInfo.InvariantCulture) + " znakova.");
        }

        public static void Opseg(decimal? v, string oznaka, decimal max)
        {
            if (v.HasValue && (v.Value < 0 || v.Value > max))
                throw new ArgumentException(oznaka + ": vrednost mora biti između 0 i " + max.ToString("N0", Sr) + ".");
        }

        // Roba pravca se promenila (posle prenosa iz TrainList-a ručna izmena vraća izvor na RUCNO)
        public static bool RobaPromenjena(ZelTrainPravac a, ZelTrainPravac b)
        {
            return a.NHMID != b.NHMID || a.BrutoT != b.BrutoT || a.NetoT != b.NetoT || a.TaraT != b.TaraT || a.BrojKola != b.BrojKola || a.DuzinaM != b.DuzinaM
                || a.SerijaVagonaID != b.SerijaVagonaID || a.RIDBroj != b.RIDBroj || a.OMBroj != b.OMBroj;
        }

        // Razlike dva snimka (naziv polja -> vrednost za prikaz): „Polje: staro → novo; …“ (staro ZaLog, ali sa nazivima umesto ID-jeva). Null kad nema razlike.
        public static string Razlike(IList<KeyValuePair<string, string>> staro, IList<KeyValuePair<string, string>> novo)
        {
            var a = new Dictionary<string, string>();
            var b = new Dictionary<string, string>();
            var kljucevi = new List<string>();
            foreach (var kv in staro) { if (!a.ContainsKey(kv.Key)) { a[kv.Key] = kv.Value; kljucevi.Add(kv.Key); } }
            foreach (var kv in novo) { if (!b.ContainsKey(kv.Key)) { b[kv.Key] = kv.Value; if (!a.ContainsKey(kv.Key)) kljucevi.Add(kv.Key); } }
            var delovi = new List<string>();
            foreach (var k in kljucevi)
            {
                string x, y;
                a.TryGetValue(k, out x); b.TryGetValue(k, out y);
                x = x ?? ""; y = y ?? "";
                if (x != y) delovi.Add(k + ": " + (x.Length == 0 ? "—" : x) + " → " + (y.Length == 0 ? "—" : y));
            }
            return delovi.Count == 0 ? null : string.Join("; ", delovi);
        }

        // Broj za istoriju i poruke kao na ekranu (107, N-09): srpski separatori, bez suvišnih nula („143,5“, ne „143.5“)
        public static string Broj(decimal? v) { return v.HasValue ? v.Value.ToString("#,##0.####", Sr) : ""; }
    }
}
