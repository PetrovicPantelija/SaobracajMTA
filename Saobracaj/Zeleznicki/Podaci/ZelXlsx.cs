using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Packaging;
using System.Linq;
using System.Xml.Linq;

namespace Saobracaj.Zeleznicki.Podaci
{
    // List Excel fajla: ćelije po redu i koloni (obe od 1, kao u Excelu); spojena oblast ima vrednost u svakoj ćeliji.
    // Prenos Amtegra ZelRegistarList (085); koriste ga uvoz Registra pruga i uvoz reda vožnje (trase).
    public class ZelRegistarList
    {
        public readonly Dictionary<int, Dictionary<int, string>> Redovi = new Dictionary<int, Dictionary<int, string>>();
        public int PoslednjiRed { get; private set; }

        public string Celija(int red, int kolona)
        {
            Dictionary<int, string> r; string v;
            return Redovi.TryGetValue(red, out r) && r.TryGetValue(kolona, out v) ? v : "";
        }

        public void Upisi(int red, int kolona, string vrednost)
        {
            Dictionary<int, string> r;
            if (!Redovi.TryGetValue(red, out r)) Redovi[red] = r = new Dictionary<int, string>();
            r[kolona] = vrednost;
            if (red > PoslednjiRed) PoslednjiRed = red;
        }

        // "AB" -> 28
        public static int Kolona(string slova)
        {
            return slova.Aggregate(0, (k, z) => k * 26 + (char.ToUpperInvariant(z) - 'A' + 1));
        }
    }

    // Čitanje .xlsx (Office Open XML) bez Office-a i bez dodatnog paketa: System.IO.Packaging (WindowsBase) + XML.
    // Prenos Amtegra TableFileReader.ReadSheet: ćelije kao tekst (brojevi u invarijantnom zapisu kako ih Excel čuva).
    public static class ZelXlsx
    {
        static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        public const int MaxBytes = 10 * 1024 * 1024;
        public const int MaxRows = 5000;

        // List po nazivu (inače prvi). Greška u fajlu daje ArgumentException sa porukom za korisnika.
        public static ZelRegistarList ProcitajList(byte[] sadrzaj, string nazivLista)
        {
            if (sadrzaj.Length > MaxBytes) throw new ArgumentException("Fajl je veći od 10 MB.");
            try
            {
                using (var ms = new MemoryStream(sadrzaj, false))
                using (var paket = Package.Open(ms, FileMode.Open, FileAccess.Read))
                {
                    Func<string, XDocument> ucitaj = putanja =>
                    {
                        var uri = PackUriHelper.CreatePartUri(new Uri(putanja, UriKind.Relative));
                        if (!paket.PartExists(uri)) throw new InvalidDataException(putanja);
                        using (var s = paket.GetPart(uri).GetStream(FileMode.Open, FileAccess.Read))
                            return XDocument.Load(s);
                    };

                    var radnaKnjiga = paket.GetPart(PackUriHelper.CreatePartUri(new Uri("/xl/workbook.xml", UriKind.Relative)));
                    var listovi = ucitaj("/xl/workbook.xml").Root.Element(Main + "sheets").Elements(Main + "sheet").ToList();
                    var list = listovi.FirstOrDefault(x => nazivLista != null && string.Equals((string)x.Attribute("name"), nazivLista, StringComparison.OrdinalIgnoreCase))
                               ?? listovi.FirstOrDefault();
                    string putanjaLista = "/xl/worksheets/sheet1.xml";
                    string relId = list == null ? null : (string)list.Attribute(Rel + "id");
                    if (relId != null && radnaKnjiga.RelationshipExists(relId))
                    {
                        var veza = radnaKnjiga.GetRelationship(relId);
                        putanjaLista = PackUriHelper.ResolvePartUri(radnaKnjiga.Uri, veza.TargetUri).OriginalString;
                    }

                    var zajednicki = new List<string>();
                    var uriZajednicki = PackUriHelper.CreatePartUri(new Uri("/xl/sharedStrings.xml", UriKind.Relative));
                    if (paket.PartExists(uriZajednicki))
                        foreach (var si in ucitaj("/xl/sharedStrings.xml").Root.Elements(Main + "si"))
                            zajednicki.Add(string.Concat(si.Descendants(Main + "t").Select(t => t.Value)));

                    var dokument = ucitaj(putanjaLista);
                    var rezultat = new ZelRegistarList();
                    foreach (var c in dokument.Descendants(Main + "c"))
                    {
                        int kolona, red;
                        if (!Adresa((string)c.Attribute("r"), out kolona, out red)) continue;
                        if (red > MaxRows) throw new ArgumentException("Fajl ima više od " + MaxRows + " redova.");
                        string tip = (string)c.Attribute("t");
                        string sirovo = c.Element(Main + "v") == null ? "" : c.Element(Main + "v").Value;
                        string vrednost;
                        int i;
                        if (tip == "s") vrednost = int.TryParse(sirovo, NumberStyles.Integer, CultureInfo.InvariantCulture, out i) && i >= 0 && i < zajednicki.Count ? zajednicki[i] : "";
                        else if (tip == "inlineStr") vrednost = string.Concat(c.Descendants(Main + "t").Select(t => t.Value));
                        else vrednost = sirovo;
                        vrednost = vrednost.Trim();
                        if (vrednost.Length > 0) rezultat.Upisi(red, kolona, vrednost);
                    }
                    foreach (var m in dokument.Descendants(Main + "mergeCell"))
                    {
                        var opseg = ((string)m.Attribute("ref") ?? "").Split(':');
                        int c1, r1, c2, r2;
                        if (opseg.Length != 2 || !Adresa(opseg[0], out c1, out r1) || !Adresa(opseg[1], out c2, out r2)) continue;
                        string v = rezultat.Celija(r1, c1);
                        if (v.Length == 0 || (long)(r2 - r1 + 1) * (c2 - c1 + 1) > 10000) continue;
                        for (int r = r1; r <= r2; r++)
                            for (int k = c1; k <= c2; k++) rezultat.Upisi(r, k, v);
                    }
                    return rezultat;
                }
            }
            catch (InvalidDataException ex) { throw new ArgumentException("Fajl nije ispravan .xlsx (Excel) fajl.", ex); }
            catch (System.Xml.XmlException ex) { throw new ArgumentException("Fajl nije ispravan .xlsx (Excel) fajl.", ex); }
            catch (FileFormatException ex) { throw new ArgumentException("Fajl nije ispravan .xlsx (Excel) fajl.", ex); }
        }

        // "AB12" -> kolona 28, red 12 (obe od 1)
        static bool Adresa(string adresa, out int kolona, out int red)
        {
            kolona = 0; red = 0;
            if (string.IsNullOrEmpty(adresa)) return false;
            int i = 0;
            while (i < adresa.Length && ((adresa[i] >= 'A' && adresa[i] <= 'Z') || (adresa[i] >= 'a' && adresa[i] <= 'z')))
            {
                kolona = kolona * 26 + (char.ToUpperInvariant(adresa[i]) - 'A' + 1);
                i++;
            }
            return kolona > 0 && i < adresa.Length && int.TryParse(adresa.Substring(i), NumberStyles.Integer, CultureInfo.InvariantCulture, out red) && red > 0;
        }
    }
}
