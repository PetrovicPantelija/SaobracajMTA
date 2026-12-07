using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Izvoz slika i dokumenata zapisa (TerminalPriv ili TerminalPrivArhiv) na Desktop lokalnog računara, za slanje komitentima.
    // Za svaki kontejner pravi se folder Desktop\<kontejner> sa svim slikama i dokumentima zapisa; podfolderi zapisa (Pun,
    // Prazan...) ostaju podfolderi, a isti podfolder slika i dokumenata se spaja. Fajl istog imena iz ranijeg izvoza se
    // zamenjuje, pa se izvoz može ponoviti.
    public static class TerminalPrivFajloviNaDesktop
    {
        private const string Naslov = "Izvezi slike i dokumenta";

        // zapisi: ID zapisa i kontejner
        public static void Izvezi(IWin32Window vlasnik, IList<KeyValuePair<int, string>> zapisi)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var izvori = new[] { frmTerminalPrivremeniSlike.OsnovniFolder, frmTerminalPrivremeniDokumenta.OsnovniFolder };

            foreach (string osnovni in izvori)
            {
                try
                {
                    Saobracaj.Administracija.MrezniFolder.Povezi(osnovni);   // prijava na server iz Podešavanja
                }
                catch (IOException ex)
                {
                    MessageBox.Show(vlasnik, ex.Message, Naslov, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!Directory.Exists(osnovni))
                {
                    MessageBox.Show(vlasnik, "Folder " + osnovni + " nije dostupan. Proverite vezu sa serverom.", Naslov,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            var folderi = new List<string>();     // folderi na Desktop-u u koje je nešto izvezeno
            var bezFajlova = new List<string>();
            var greske = new List<string>();
            int brojFajlova = 0;

            // imena već iskopirana u ovom izvozu, po folderu: slika i dokument istog imena (ili dva zapisa istog kontejnera)
            // ne zamenjuju jedan drugog
            var kopirano = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

            Cursor.Current = Cursors.WaitCursor;
            try
            {
                foreach (KeyValuePair<int, string> zapis in zapisi)
                {
                    string ime = ImeFoldera(zapis.Key, zapis.Value);
                    List<KeyValuePair<string, string>> fajlovi;   // fajl i njegov podfolder u folderu zapisa
                    try
                    {
                        fajlovi = izvori.SelectMany(osnovni => Fajlovi(Path.Combine(osnovni, zapis.Key.ToString()))).ToList();
                    }
                    catch (Exception ex)
                    {
                        greske.Add(ime + ": " + ex.Message);
                        continue;
                    }
                    if (fajlovi.Count == 0)
                    {
                        bezFajlova.Add(ime);
                        continue;
                    }

                    string cilj = Path.Combine(desktop, ime);
                    foreach (KeyValuePair<string, string> izvor in fajlovi)
                    {
                        string ciljFolder = izvor.Value.Length == 0 ? cilj : Path.Combine(cilj, izvor.Value);
                        HashSet<string> imena;
                        if (!kopirano.TryGetValue(ciljFolder, out imena))
                        {
                            imena = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            kopirano[ciljFolder] = imena;
                        }

                        string imeFajla = SlobodnoIme(imena, Path.GetFileName(izvor.Key));
                        try
                        {
                            Directory.CreateDirectory(ciljFolder);
                            File.Copy(izvor.Key, Path.Combine(ciljFolder, imeFajla), true);
                            imena.Add(imeFajla);
                            brojFajlova++;
                            if (!folderi.Contains(cilj, StringComparer.OrdinalIgnoreCase))
                                folderi.Add(cilj);
                        }
                        catch (Exception ex)
                        {
                            greske.Add(Path.Combine(ime, izvor.Value, Path.GetFileName(izvor.Key)) + ": " + ex.Message);
                        }
                    }
                }
            }
            finally
            {
                Cursor.Current = Cursors.Default;
            }

            PrikaziRezultat(vlasnik, brojFajlova, folderi, bezFajlova, greske);
        }

        private static void PrikaziRezultat(IWin32Window vlasnik, int brojFajlova, List<string> folderi, List<string> bezFajlova, List<string> greske)
        {
            if (brojFajlova == 0 && greske.Count == 0)
            {
                MessageBox.Show(vlasnik, (bezFajlova.Count == 1 ? "Kontejner " + bezFajlova[0] + " nema" : "Izabrani kontejneri nemaju")
                    + " slika ni dokumenata.", Naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var poruka = new System.Text.StringBuilder();
            poruka.AppendLine("Izvezeno fajlova: " + brojFajlova);
            poruka.AppendLine((folderi.Count == 1 ? "Folder: " : "Folderi: ") + string.Join(", ", folderi));
            if (bezFajlova.Count > 0)
                poruka.AppendLine("Bez slika i dokumenata: " + string.Join(", ", bezFajlova));
            if (greske.Count > 0)
            {
                poruka.AppendLine();
                poruka.AppendLine("Nije izvezeno:");
                foreach (string greska in greske.Take(10))
                    poruka.AppendLine(greska);
                if (greske.Count > 10)
                    poruka.AppendLine("... i još " + (greske.Count - 10));
            }

            if (folderi.Count == 1)
            {
                poruka.AppendLine();
                poruka.Append("Otvoriti folder?");
                if (MessageBox.Show(vlasnik, poruka.ToString(), Naslov, MessageBoxButtons.YesNo,
                    greske.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Question) == DialogResult.Yes)
                    Process.Start("explorer.exe", "\"" + folderi[0] + "\"");
                return;
            }

            MessageBox.Show(vlasnik, poruka.ToString(), Naslov, MessageBoxButtons.OK,
                greske.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }

        // Fajlovi foldera zapisa i svih podfoldera (bez skrivenih i sistemskih), sa podfolderom u kom je fajl ("" za glavni)
        private static IEnumerable<KeyValuePair<string, string>> Fajlovi(string folder)
        {
            return TerminalPrivFolderi.Fajlovi(folder)
                .Select(f => new KeyValuePair<string, string>(f.FullName, TerminalPrivFolderi.Podfolder(folder, f.FullName)));
        }

        // Ime foldera je kontejner, bez znakova koje Windows ne dozvoljava; zapis bez kontejnera dobija "ID <broj>"
        private static string ImeFoldera(int id, string kontejner)
        {
            string ime = new string((kontejner ?? "").Trim().Where(z => !Path.GetInvalidFileNameChars().Contains(z)).ToArray()).Trim().TrimEnd('.');
            return ime.Length > 0 ? ime : "ID " + id;
        }

        // Ime koje u ovom izvozu još nije iskorišćeno u folderu: slika.jpg, slika (2).jpg, ...
        private static string SlobodnoIme(HashSet<string> imena, string imeFajla)
        {
            if (!imena.Contains(imeFajla))
                return imeFajla;

            string ime = Path.GetFileNameWithoutExtension(imeFajla);
            string ekstenzija = Path.GetExtension(imeFajla);
            for (int i = 2; ; i++)
            {
                string novo = ime + " (" + i + ")" + ekstenzija;
                if (!imena.Contains(novo))
                    return novo;
            }
        }
    }
}
