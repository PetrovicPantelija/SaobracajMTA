using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Prijava i odjava mašinovođe na lokomotivu (Amtegra 104, ZelPrijaveModels.cs; 108 N-12 preklapanje smena). Staro: frmPrijavaMasinovodje / LokomotivaPrijava
    // (Smer 0/1, otvorena prijava = više prijava nego odjava po zaposlenom). Ovde odjava pokazuje na svoju prijavu (PrijavaID). Čiste funkcije, bez SQL-a.

    /// <summary>Prijava (P) ili odjava (O) zaposlenog na lokomotivu (red tabele dbo.ZelPrijaveLokomotiva). Upis samo kroz ZelPrijaveServis.</summary>
    public class ZelPrijava
    {
        public int Id;
        public string Vrsta = ZelPrijavePravila.Prijava;
        public int LokomotivaID;
        public int ZaposleniID;                 // Delavci.DeSifra
        public DateTime Vreme;
        public int? StanicaID;
        public int? TrainID;
        public int? PrijavaID;                  // samo kod odjave
        public string Napomena;
        public string Izvor = ZelPrijavePravila.Web;
        public Guid? KlijentGuid;
        public DateTime? VremeUredjaja;
        public decimal? GpsLat, GpsLon;
        public string CreatedBy, ModifiedBy;
        public DateTime CreatedAt;
        public DateTime? ModifiedAt;
        public byte[] RowVersion;
        // Samo za prikaz (popunjava servis)
        public string Lokomotiva, Zaposleni, Stanica;
        /// <summary>Kod prijave: ID odjave koja je zatvara (prazno = otvorena).</summary>
        public int? OdjavaID;
        public DateTime? VremeOdjave;

        public bool Otvorena { get { return Vrsta == ZelPrijavePravila.Prijava && !OdjavaID.HasValue; } }
        public string VrstaText { get { return ZelPrijavePravila.NazivVrste(Vrsta); } }
        public string IzvorText { get { return ZelPrijavePravila.NazivIzvora(Izvor); } }

        public ZelPrijava Kopija()
        {
            var k = (ZelPrijava)MemberwiseClone();
            k.RowVersion = RowVersion == null ? null : (byte[])RowVersion.Clone();
            return k;
        }
    }

    /// <summary>Par prijava–odjava (ili otvorena prijava) za analizu.</summary>
    public class ZelPrijavaPar
    {
        public int PrijavaID, LokomotivaID, ZaposleniID;
        public string Lokomotiva, Zaposleni, StanicaPrijave, StanicaOdjave, Train;
        public DateTime Prijava;
        public DateTime? Odjava;

        public bool Otvorena { get { return !Odjava.HasValue; } }
        public decimal Sati(DateTime sada) { return ZelPrijavePravila.Sati(Prijava, Odjava ?? sada); }
        public string SatiText { get { return Odjava.HasValue ? ZelPrijavePravila.Sati(Prijava, Odjava.Value).ToString("N2", ZelPrijavePravila.Sr) : ""; } }
    }

    /// <summary>Zbir sati po zaposlenom ili lokomotivi u periodu.</summary>
    public class ZelPrijavaZbir
    {
        public string Naziv;
        public int Smena;
        public decimal Sati;
        public int Otvorenih;
    }

    /// <summary>Lokomotiva za izbor u prijavi (broj · naziv, aktivna).</summary>
    public class ZelLokomotivaIzbor
    {
        public int Id;
        public string Broj, Naziv;
        public bool Aktivna;
        public string Tekst { get { return string.IsNullOrEmpty(Naziv) || Naziv == Broj ? Broj : Broj + " · " + Naziv; } }
    }

    public static class ZelPrijavePravila
    {
        public const string Prijava = "P", Odjava = "O", Web = "WEB", Mobilni = "MOBILNI";
        internal static readonly CultureInfo Sr = CultureInfo.GetCultureInfo("sr-Latn-RS");

        /// <summary>E-03: vreme prijave ili odjave najviše 15 minuta unapred (sat servera).</summary>
        public static readonly TimeSpan Unapred = TimeSpan.FromMinutes(15);

        // Oznake polja (Amtegra UiStrings Zel.Signin.*)
        public const string OznakaLokomotiva = "Lokomotiva", OznakaZaposleni = "Zaposleni", OznakaVreme = "Vreme", OznakaStanica = "Stanica", OznakaNapomena = "Napomena";

        public static string NazivVrste(string vrsta) { return vrsta == Odjava ? "Odjava" : vrsta == Prijava ? "Prijava" : vrsta; }
        public static string NazivIzvora(string izvor) { return izvor == Mobilni ? "Mobilni" : izvor == Web ? "Web" : izvor; }

        /// <summary>Datum i vreme u porukama (kao Amtegra: dd.MM.yyyy HH:mm).</summary>
        public static string Datum(DateTime d) { return d.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture); }

        public static string Obavezno(string polje) { return "Polje " + polje + " je obavezno."; }

        public static decimal Sati(DateTime od, DateTime @do)
        {
            return @do <= od ? 0 : decimal.Round((decimal)(@do - od).TotalMinutes / 60m, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>Vreme ne sme biti više od 15 minuta posle sata servera; sekunde se odbacuju.</summary>
        public static DateTime Vreme(DateTime vreme, DateTime sada)
        {
            if (vreme == default(DateTime)) throw new ArgumentException(Obavezno(OznakaVreme));
            if (vreme > sada + Unapred) throw new ArgumentException("Vreme ne može biti više od 15 minuta unapred.");
            return new DateTime(vreme.Year, vreme.Month, vreme.Day, vreme.Hour, vreme.Minute, 0, vreme.Kind);
        }

        /// <summary>Napomena do 200 znakova, GPS u opsegu (Amtegra DataAnnotations na zapisu).</summary>
        public static void ProveriOpsege(ZelPrijava p)
        {
            if (p.Napomena != null && p.Napomena.Length > 200) throw new ArgumentException("Polje " + OznakaNapomena + " može imati najviše 200 karaktera.");
            if (p.GpsLat.HasValue && (p.GpsLat < -90m || p.GpsLat > 90m)) throw new ArgumentException("Polje GpsLat mora biti između -90 i 90.");
            if (p.GpsLon.HasValue && (p.GpsLon < -180m || p.GpsLon > 180m)) throw new ArgumentException("Polje GpsLon mora biti između -180 i 180.");
        }

        /// <summary>Parovi iz prijava i odjava (odjava pokazuje na prijavu), u periodu: prijava pre kraja perioda i (otvorena ili odjava posle početka).</summary>
        public static List<ZelPrijavaPar> Parovi(IList<ZelPrijava> redovi, DateTime? od, DateTime? @do)
        {
            var odjave = redovi.Where(r => r.Vrsta == Odjava && r.PrijavaID.HasValue).GroupBy(r => r.PrijavaID.Value).ToDictionary(g => g.Key, g => g.First());
            return redovi.Where(r => r.Vrsta == Prijava).Select(p =>
            {
                ZelPrijava o;
                odjave.TryGetValue(p.Id, out o);
                return new ZelPrijavaPar
                {
                    PrijavaID = p.Id, LokomotivaID = p.LokomotivaID, Lokomotiva = p.Lokomotiva ?? "", ZaposleniID = p.ZaposleniID, Zaposleni = p.Zaposleni ?? "",
                    Prijava = p.Vreme, Odjava = o == null ? (DateTime?)null : o.Vreme, StanicaPrijave = p.Stanica, StanicaOdjave = o == null ? null : o.Stanica,
                    Train = p.TrainID.HasValue ? p.TrainID.Value.ToString(CultureInfo.InvariantCulture) : null
                };
            }).Where(x => (!@do.HasValue || x.Prijava < @do.Value) && (!od.HasValue || !x.Odjava.HasValue || x.Odjava >= od.Value))
              .OrderByDescending(x => x.Prijava).ToList();
        }

        /// <summary>Zbir zatvorenih smena (sati) i broj otvorenih po ključu (zaposleni ili lokomotiva); sati se seku granicama perioda.</summary>
        public static List<ZelPrijavaZbir> Zbir(IEnumerable<ZelPrijavaPar> parovi, Func<ZelPrijavaPar, string> kljuc, DateTime? od, DateTime? @do)
        {
            return parovi.GroupBy(kljuc).Select(g => new ZelPrijavaZbir
            {
                Naziv = g.Key,
                Smena = g.Count(x => !x.Otvorena),
                Sati = g.Where(x => !x.Otvorena).Sum(x => Sati(od.HasValue && x.Prijava < od.Value ? od.Value : x.Prijava,
                                                              @do.HasValue && x.Odjava > @do.Value ? @do.Value : x.Odjava.Value)),
                Otvorenih = g.Count(x => x.Otvorena)
            }).OrderByDescending(x => x.Sati).ThenBy(x => x.Naziv).ToList();
        }
    }
}
