using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Evidencija rada: smene terenaca (Prijave terenaca) i cene rada. Prenos Amtegra ZelEvidencijaModels (105, spec-faza-1F-Operater.md).
    // Smena je jedan red (prijava i odjava, staro ZaposleniPrijava); otvorena smena = bez odjave. Čiste funkcije, bez SQL-a.

    // Smena terenca (dbo.ZelSmene)
    public class ZelSmena
    {
        public int Id;
        public int ZaposleniID;
        public DateTime Prijava;
        public DateTime? Odjava;
        public int? TrainID;
        public string Napomena;
        public string Izvor = ZelEvidencijaPravila.Web;
        public Guid? KlijentGuid;
        public DateTime? VremeUredjaja;
        public decimal? LatPrijave, LonPrijave, LatOdjave, LonOdjave;
        public string CreatedBy, ModifiedBy;
        public DateTime CreatedAt;
        public DateTime? ModifiedAt;
        public byte[] RowVersion;

        // Samo za prikaz (popunjava servis)
        public string Zaposleni;

        public bool Otvorena { get { return !Odjava.HasValue; } }
        public decimal? Sati { get { return Odjava.HasValue ? ZelEvidencijaPravila.Sati(Prijava, Odjava.Value) : (decimal?)null; } }
        public string IzvorText { get { return ZelEvidencijaPravila.NazivIzvora(Izvor); } }

        public ZelSmena Kopija()
        {
            var k = (ZelSmena)MemberwiseClone();
            k.RowVersion = RowVersion == null ? null : (byte[])RowVersion.Clone();
            return k;
        }
    }

    // Cena rada zaposlenog po načinu obračuna, sa periodom važenja (dbo.ZelCeneRada; unos u šifarniku Cene rada)
    public class ZelCenaRada
    {
        public int Id;
        public int ZaposleniID;
        public bool ObracunPoSatu = true;
        public decimal Cena;
        public DateTime VaziOd;
        public DateTime? VaziDo;
        public string Napomena;
        public bool Aktivan = true;
        public string Zaposleni;

        public string ObracunText { get { return ObracunPoSatu ? ZelEvidencijaPravila.ObracunPoSatu : ZelEvidencijaPravila.ObracunPoVagonu; } }
    }

    // Zbir po zaposlenom u periodu: broj zatvorenih smena, sati i broj otvorenih smena
    public class ZelSmenaZbir
    {
        public string Naziv;
        public int Smena;
        public decimal Sati;
        public int Otvorenih;
    }

    public static class ZelEvidencijaPravila
    {
        public const string Web = "WEB", Mobilni = "MOBILNI";

        // Tekstovi (Amtegra UiStrings, ključevi Zel.Work.* i Zel.Signin.*)
        public const string Zaposleni = "Zaposleni", Prijava = "Prijava", Odjava = "Odjava", Train = "Train", Napomena = "Napomena", OznakaSati = "Sati", Izvor = "Izvor",
            OznakaVreme = "Vreme", Otvorena = "Otvorena", ObracunPoSatu = "Obračun po satu", ObracunPoVagonu = "Obračun po vagonu";
        public const string PorukaBuducnost = "Vreme ne može biti više od 15 minuta unapred.";
        public const string PorukaOdjavaPrePrijave = "Odjava ne može biti pre prijave.";
        public const string PorukaZaposleniNePostoji = "Zaposleni ne postoji u firmi.";
        public const string PorukaOtvorena = "Zaposleni već ima otvorenu smenu od {0}; prvo je odjavite.";
        public const string PorukaPreklapanje = "Smena se preklapa sa smenom istog zaposlenog od {0} do {1}.";
        public const string PorukaPeriod = "Datum do mora biti posle datuma od.";
        public const string PorukaCenaPreklapanje = "Zaposleni već ima aktivnu cenu za isti obračun od {0} do {1}.";
        public const string NapomenaOtvorena = "Prazno = smena je otvorena.";
        public const string NapomenaOtvoreneUvek = "Otvorene smene su uvek u spisku, bez obzira na period.";

        // E-03 (kao prijava mašinovođe): vreme prijave ili odjave najviše 15 minuta posle sata servera
        public static readonly TimeSpan Unapred = TimeSpan.FromMinutes(15);

        public static string Obavezno(string polje) { return "Polje " + polje + " je obavezno."; }
        public static string NajviseZnakova(string polje, int n) { return "Polje " + polje + " može imati najviše " + n.ToString(CultureInfo.InvariantCulture) + " karaktera."; }

        public static string NazivIzvora(string izvor)
        {
            switch ((izvor ?? "").Trim())
            {
                case Web: return "Web";
                case Mobilni: return "Mobilni";
                default: return izvor;
            }
        }

        // Sati između dva vremena, zaokruženo na 2 decimale (0 kad kraj nije posle početka)
        public static decimal Sati(DateTime od, DateTime @do)
        {
            return @do <= od ? 0 : decimal.Round((decimal)(@do - od).TotalMinutes / 60m, 2, MidpointRounding.AwayFromZero);
        }

        // Vreme ne sme biti više od 15 minuta posle sata servera; sekunde se odbacuju
        public static DateTime Vreme(DateTime vreme, DateTime sada)
        {
            if (vreme == default(DateTime)) throw new ArgumentException(Obavezno(OznakaVreme));
            if (vreme > sada + Unapred) throw new ArgumentException(PorukaBuducnost);
            return new DateTime(vreme.Year, vreme.Month, vreme.Day, vreme.Hour, vreme.Minute, 0, vreme.Kind);
        }

        // Važeća aktivna cena zaposlenog za način obračuna i dan (period od–do uključivo); bez cene null
        public static ZelCenaRada CenaZa(IEnumerable<ZelCenaRada> cene, int zaposleni, bool poSatu, DateTime dan)
        {
            return cene.Where(c => c.Aktivan && c.ZaposleniID == zaposleni && c.ObracunPoSatu == poSatu && c.VaziOd.Date <= dan.Date && (!c.VaziDo.HasValue || c.VaziDo.Value.Date >= dan.Date))
                .OrderByDescending(c => c.VaziOd).FirstOrDefault();
        }

        // Dva perioda važenja (do prazno = otvoren) se preklapaju
        public static bool Preklapa(DateTime od1, DateTime? do1, DateTime od2, DateTime? do2)
        {
            DateTime kraj1 = do1.HasValue ? do1.Value.Date : DateTime.MaxValue.Date, kraj2 = do2.HasValue ? do2.Value.Date : DateTime.MaxValue.Date;
            return od1.Date <= kraj2 && od2.Date <= kraj1;
        }

        // Dve smene se preklapaju (otvorena traje do „sada“; smene koje se samo dodiruju se ne preklapaju)
        public static bool SmenePreklapaju(DateTime p1, DateTime? o1, DateTime p2, DateTime? o2, DateTime sada)
        {
            return p1 < (o2 ?? sada) && p2 < (o1 ?? sada);
        }

        // Analiza: kraj perioda (do + 1 dan) mora biti posle početka
        public static void ProveriPeriod(DateTime? od, DateTime? @do)
        {
            if (od.HasValue && @do.HasValue && @do.Value <= od.Value) throw new ArgumentException(PorukaPeriod);
        }

        // Sati smena po zaposlenom u periodu (sati se seku granicama perioda), broj zatvorenih i otvorenih smena
        public static List<ZelSmenaZbir> Zbir(IEnumerable<ZelSmena> smene, DateTime? od, DateTime? @do)
        {
            return smene.GroupBy(s => s.Zaposleni ?? s.ZaposleniID.ToString(CultureInfo.InvariantCulture))
                .Select(g => new ZelSmenaZbir
                {
                    Naziv = g.Key,
                    Smena = g.Count(x => !x.Otvorena),
                    Sati = g.Where(x => !x.Otvorena).Sum(x => Sati(od.HasValue && x.Prijava < od.Value ? od.Value : x.Prijava,
                                                                 @do.HasValue && x.Odjava > @do.Value ? @do.Value : x.Odjava.Value)),
                    Otvorenih = g.Count(x => x.Otvorena)
                })
                .OrderByDescending(x => x.Sati).ThenBy(x => x.Naziv, StringComparer.CurrentCulture).ToList();
        }
    }
}
