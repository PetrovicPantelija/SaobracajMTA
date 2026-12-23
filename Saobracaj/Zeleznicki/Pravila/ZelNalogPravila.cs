using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Nalog za prevoz: pravi se iz Train-a. Broj naloga je ID. Podtabele: lokomotive (najviše jedna vučna), trase (koje lokomotive voze, REŽI vožnja)
    // i osoblje (radno mesto po potrebi, zaposleni sa spiska). Upis samo kroz ZelNalogServis. Čista pravila, bez baze.
    public class ZelNalog
    {
        public int Id, TrainID;
        public DateTime DatumOd;
        public DateTime? DatumDo;
        public string Napomena;
        public List<ZelNalogLokomotiva> Lokomotive = new List<ZelNalogLokomotiva>();
        public List<ZelNalogTrasa> Trase = new List<ZelNalogTrasa>();
        public List<ZelNalogOsoblje> Osoblje = new List<ZelNalogOsoblje>();
        public string CreatedBy, ModifiedBy;
        public DateTime CreatedAt;
        public DateTime? ModifiedAt;
        public byte[] RowVersion;
        // Samo za prikaz (popunjava servis)
        public string Train, InternaOznaka, Relacija, VucnaLokomotiva;

        public ZelNalog Kopija()
        {
            var k = (ZelNalog)MemberwiseClone();
            k.Lokomotive = Lokomotive.Select(x => x.Kopija()).ToList();
            k.Trase = Trase.Select(x => x.Kopija()).ToList();
            k.Osoblje = Osoblje.Select(x => x.Kopija()).ToList();
            return k;
        }
    }

    public class ZelNalogLokomotiva
    {
        public int LokomotivaID, StanicaOdID, StanicaDoID;
        public bool Vucna;
        public string Lokomotiva, StanicaOd, StanicaDo;   // prikaz
        public ZelNalogLokomotiva Kopija() { return (ZelNalogLokomotiva)MemberwiseClone(); }
    }

    public class ZelNalogTrasa
    {
        public int TrasaID;
        public bool Rezi;
        public List<int> Lokomotive = new List<int>();   // LokomotivaID sa istog naloga
        public string BrojVoza, Relacija, Polazak, Dolazak;   // prikaz
        public ZelNalogTrasa Kopija() { var k = (ZelNalogTrasa)MemberwiseClone(); k.Lokomotive = new List<int>(Lokomotive); return k; }
    }

    public class ZelNalogOsoblje
    {
        public int RadnoMestoID, StanicaOdID, StanicaDoID;
        public int? ZaposleniID;   // prazno: radno mesto je dodato, čovek još nije određen
        public string RadnoMesto, Zaposleni, StanicaOd, StanicaDo;   // prikaz
        public ZelNalogOsoblje Kopija() { return (ZelNalogOsoblje)MemberwiseClone(); }
    }

    public static class ZelNalogPravila
    {
        public static string Datum(DateTime? d) { return d.HasValue ? d.Value.ToString("dd.MM.yyyy. HH:mm", CultureInfo.InvariantCulture) : ""; }

        // Provera pre upisa; greška je ArgumentException sa porukom za korisnika
        public static void Proveri(ZelNalog n)
        {
            n.Napomena = string.IsNullOrWhiteSpace(n.Napomena) ? null : n.Napomena.Trim();
            if (n.TrainID <= 0) throw new ArgumentException("Izaberite Train za koji se pravi nalog.");
            if (n.DatumOd == default(DateTime)) throw new ArgumentException("Unesite datum od.");
            if (n.DatumDo.HasValue && n.DatumDo.Value < n.DatumOd) throw new ArgumentException("Datum do ne može biti pre datuma od.");
            if (n.Napomena != null && n.Napomena.Length > 1000) throw new ArgumentException("Napomena može imati najviše 1000 znakova.");

            foreach (var l in n.Lokomotive)
            {
                if (l.LokomotivaID <= 0) throw new ArgumentException("Izaberite lokomotivu.");
                if (l.StanicaOdID <= 0 || l.StanicaDoID <= 0) throw new ArgumentException("Lokomotiva " + l.Lokomotiva + ": izaberite stanicu od i stanicu do.");
            }
            var dupla = n.Lokomotive.GroupBy(l => l.LokomotivaID).FirstOrDefault(g => g.Count() > 1);
            if (dupla != null) throw new ArgumentException("Lokomotiva " + dupla.First().Lokomotiva + " je već na nalogu.");
            if (n.Lokomotive.Count(l => l.Vucna) > 1) throw new ArgumentException("Samo jedna lokomotiva može biti vučna.");

            foreach (var t in n.Trase)
            {
                if (t.TrasaID <= 0) throw new ArgumentException("Izaberite trasu.");
                t.Lokomotive = t.Lokomotive.Distinct().ToList();
                if (t.Lokomotive.Count == 0) throw new ArgumentException("Trasa " + t.BrojVoza + ": označite bar jednu lokomotivu.");
                if (t.Lokomotive.Any(id => n.Lokomotive.All(l => l.LokomotivaID != id)))
                    throw new ArgumentException("Trasa " + t.BrojVoza + ": lokomotiva mora biti na istom nalogu.");
            }

            foreach (var o in n.Osoblje)
            {
                if (o.RadnoMestoID <= 0) throw new ArgumentException("Izaberite radno mesto.");
                if (o.StanicaOdID <= 0 || o.StanicaDoID <= 0) throw new ArgumentException(o.RadnoMesto + ": izaberite stanicu od i stanicu do.");
            }
            var isti = n.Osoblje.Where(o => o.ZaposleniID.HasValue)
                .GroupBy(o => new { o.ZaposleniID, o.RadnoMestoID, o.StanicaOdID, o.StanicaDoID }).FirstOrDefault(g => g.Count() > 1);
            if (isti != null) throw new ArgumentException(isti.First().Zaposleni + " je već na nalogu za isto radno mesto i iste stanice.");
        }

        // Šta nedostaje da bi nalog bio potpun (pita se pre štampe; čuvanje je dozvoljeno)
        public static List<string> Nedostaje(ZelNalog n)
        {
            var l = new List<string>();
            if (n.Lokomotive.Count == 0) l.Add("nema lokomotiva");
            else if (n.Lokomotive.All(x => !x.Vucna)) l.Add("nijedna lokomotiva nije označena kao vučna");
            if (n.Trase.Count == 0) l.Add("nema trasa");
            if (n.Osoblje.Count == 0) l.Add("nema osoblja");
            foreach (var o in n.Osoblje.Where(x => !x.ZaposleniID.HasValue)) l.Add("nije određen zaposleni za radno mesto " + o.RadnoMesto);
            return l;
        }

        // Lokomotive na trasi, redom kao na nalogu; vučna je označena kad ih je više
        public static string LokomotiveText(ZelNalog n, ZelNalogTrasa t)
        {
            var na = n.Lokomotive.Where(l => t.Lokomotive.Contains(l.LokomotivaID)).ToList();
            return string.Join(", ", na.Select(l => l.Lokomotiva + (l.Vucna && na.Count > 1 ? " (vučna)" : "")));
        }
    }
}
