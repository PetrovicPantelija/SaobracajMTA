using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Backup Terminala privremenog i izveštaja brodaru u CSV fajlove i učitavanje (vraćanje) iz njih.
    // Pokreće ga korisnik iz trake forme Terminal privremeni (dugme 'Backup').
    //
    // Backup: korisnik bira folder; u njemu se pravi podfolder TerminalPriv_Backup_<datum>_<vreme> sa po jednim fajlom
    // <Tabela>.csv za svaku tabelu iz liste Tabele koja postoji u bazi. Fajl: UTF-8, separator ';', prvi red su nazivi
    // kolona, tekst je uvek pod navodnicima, prazno polje bez navodnika je NULL, datum je yyyy-MM-dd HH:mm:ss.fff.
    //
    // Učitavanje: korisnik bira folder sa CSV fajlovima backup-a. Za svaku tabelu čiji fajl postoji u tom folderu brišu se
    // sadašnji zapisi i upisuju zapisi iz fajla sa istim ID-jevima (veza TerminalPriv - izveštaji brodaru - folderi slika i
    // dokumenata ostaje). Tabela bez fajla se ne dira. Sve tabele se menjaju u jednoj transakciji: greška vraća sve.
    // Upis koristi SqlBulkCopy sa KeepIdentity (bez okidača), pa korisnik iz konekcije mora imati ALTER nad tabelama, isto
    // kao za 'Vrati iz arhive'. Brisanje iz TerminalPriv okidač trg_TerminalPriv_Log upisuje u log kao DELETE.
    //
    // Poslednji izabrani folderi (za backup i za učitavanje) pamte se po korisniku Windows-a u
    // %AppData%\Saobracaj\TerminalPrivBackupFolderi.txt.
    public static class TerminalPrivBackup
    {
        private const string NaslovBackup = "Backup Terminal privremeni";
        private const string NaslovUcitaj = "Učitaj backup Terminal privremeni";
        private const char Separator = ';';
        private const string FormatDatuma = "yyyy-MM-dd HH:mm:ss.fff";

        // tabele u backup-u: Terminal privremeni, arhiva i izveštaji brodaru
        public static readonly string[] Tabele =
        {
            "TerminalPriv", "TerminalPrivArhiv",
            "TerminalPrivMaersk", "TerminalPrivMSC", "TerminalPrivCMA", "TerminalPrivOOCL",
            "TerminalPrivHMM", "TerminalPrivHAPAG", "TerminalPrivFLEXBOX", "TerminalPrivCOSCO"
        };

        private static string KonekcijaBaze
        {
            get { return Saobracaj.Sifarnici.frmLogovanje.connectionString; }
        }

        #region Backup

        // Vraća folder u koji je backup upisan, ili null ako backup nije napravljen.
        public static string NapraviBackup(IWin32Window vlasnik)
        {
            string osnovni = IzaberiFolder(vlasnik, "Izaberite folder u koji se smešta backup Terminala privremenog i izveštaja brodaru (CSV).",
                ProcitajFolder(0), true);
            if (osnovni == null)
                return null;
            SacuvajFolder(0, osnovni);

            string cilj = Path.Combine(osnovni, "TerminalPriv_Backup_" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss"));
            var izvestaj = new StringBuilder();
            int ukupno = 0;

            Cursor.Current = Cursors.WaitCursor;
            try
            {
                Directory.CreateDirectory(cilj);
                using (var conn = new SqlConnection(KonekcijaBaze))
                {
                    conn.Open();
                    foreach (string tabela in Tabele)
                    {
                        if (!TabelaPostoji(conn, null, tabela))
                            continue;

                        int broj = IzveziTabelu(conn, tabela, Path.Combine(cilj, tabela + ".csv"));
                        ukupno += broj;
                        izvestaj.AppendLine(tabela + ": " + broj);
                    }
                }
            }
            catch (Exception ex)
            {
                Cursor.Current = Cursors.Default;
                MessageBox.Show(vlasnik, "Backup nije napravljen.\n\n" + ex.Message, NaslovBackup, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
            Cursor.Current = Cursors.Default;

            if (izvestaj.Length == 0)
            {
                MessageBox.Show(vlasnik, "U bazi nema nijedne tabele Terminala privremenog.", NaslovBackup, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }

            MessageBox.Show(vlasnik, "Backup je napravljen u folderu:\n" + cilj + "\n\nBroj zapisa po tabeli:\n" + izvestaj +
                "\nUkupno: " + ukupno, NaslovBackup, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return cilj;
        }

        private static int IzveziTabelu(SqlConnection conn, string tabela, string fajl)
        {
            int broj = 0;
            using (var cmd = new SqlCommand("SELECT * FROM dbo." + Zagradi(tabela) + " ORDER BY 1", conn) { CommandTimeout = 0 })
            using (SqlDataReader citac = cmd.ExecuteReader())
            using (var pisac = new StreamWriter(fajl, false, new UTF8Encoding(true)))
            {
                var polja = new string[citac.FieldCount];
                for (int i = 0; i < citac.FieldCount; i++)
                    polja[i] = SaNavodnicima(citac.GetName(i));
                pisac.Write(string.Join(Separator.ToString(), polja));
                pisac.Write("\r\n");

                while (citac.Read())
                {
                    for (int i = 0; i < citac.FieldCount; i++)
                        polja[i] = UTekst(citac.GetValue(i));
                    pisac.Write(string.Join(Separator.ToString(), polja));
                    pisac.Write("\r\n");
                    broj++;
                }
            }
            return broj;
        }

        // NULL je prazno polje bez navodnika; tekst je uvek pod navodnicima (i prazan), pa se NULL i "" razlikuju
        private static string UTekst(object vrednost)
        {
            if (vrednost == null || vrednost is DBNull)
                return "";
            if (vrednost is string)
                return SaNavodnicima((string)vrednost);
            if (vrednost is DateTime)
                return ((DateTime)vrednost).ToString(FormatDatuma, CultureInfo.InvariantCulture);
            if (vrednost is bool)
                return (bool)vrednost ? "1" : "0";
            if (vrednost is byte[])
                return Convert.ToBase64String((byte[])vrednost);
            var formatiran = vrednost as IFormattable;
            string tekst = formatiran != null ? formatiran.ToString(null, CultureInfo.InvariantCulture) : vrednost.ToString();
            return SaNavodnicima(tekst);
        }

        private static string SaNavodnicima(string tekst)
        {
            return "\"" + tekst.Replace("\"", "\"\"") + "\"";
        }

        #endregion

        #region Učitavanje

        // Vraća true ako su podaci učitani (forma tada osvežava grid).
        public static bool UcitajBackup(IWin32Window vlasnik)
        {
            string izvor = IzaberiFolder(vlasnik, "Izaberite folder sa backup-om (CSV fajlovi TerminalPriv*.csv) iz kog se učitavaju podaci.",
                ProcitajFolder(1) ?? ProcitajFolder(0), false);
            if (izvor == null)
                return false;
            SacuvajFolder(1, izvor);

            List<string> fajlovi = Tabele.Where(t => File.Exists(Path.Combine(izvor, t + ".csv"))).ToList();
            if (fajlovi.Count == 0)
            {
                // izabran je folder u kom su backup-i, a ne sam backup
                string najnoviji = Directory.GetDirectories(izvor, "TerminalPriv_Backup_*").OrderByDescending(d => d).FirstOrDefault();
                MessageBox.Show(vlasnik, "U folderu\n" + izvor + "\nnema nijednog fajla backup-a (" + string.Join(", ", Tabele.Select(t => t + ".csv")) + ")." +
                    (najnoviji != null ? "\n\nIzaberite jedan od foldera TerminalPriv_Backup_..., npr. najnoviji:\n" + najnoviji : ""),
                    NaslovUcitaj, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // 1. čitanje i provera svih fajlova pre bilo kakve izmene u bazi
            var podaci = new List<DataTable>();
            var sadasnji = new Dictionary<string, int>();
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                using (var conn = new SqlConnection(KonekcijaBaze))
                {
                    conn.Open();
                    foreach (string tabela in fajlovi)
                    {
                        if (!TabelaPostoji(conn, null, tabela))
                            throw new InvalidOperationException("Tabela " + tabela + " ne postoji u bazi, a postoji fajl " + tabela + ".csv.");

                        podaci.Add(ProcitajFajl(conn, tabela, Path.Combine(izvor, tabela + ".csv")));
                        sadasnji[tabela] = BrojZapisa(conn, null, tabela);
                    }
                }
            }
            catch (Exception ex)
            {
                Cursor.Current = Cursors.Default;
                MessageBox.Show(vlasnik, "Backup nije učitan, baza nije menjana.\n\n" + ex.Message, NaslovUcitaj, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            Cursor.Current = Cursors.Default;

            // 2. potvrda korisnika
            var pregled = new StringBuilder();
            foreach (DataTable t in podaci)
                pregled.AppendLine(t.TableName + ": sada " + sadasnji[t.TableName] + ", iz backup-a " + t.Rows.Count);

            string bezFajla = string.Join(", ", Tabele.Except(fajlovi));
            string poruka = "Učitavanje iz foldera:\n" + izvor + "\n\nBRIŠE sve sadašnje zapise u ovim tabelama i upisuje zapise iz backup-a:\n" +
                pregled + (bezFajla.Length > 0 ? "\nTabele bez fajla se ne menjaju: " + bezFajla + "\n" : "") +
                "\nDa li da pre učitavanja napravim backup sadašnjeg stanja?\n\nDa = prvo backup, pa učitavanje\nNe = učitavanje bez backup-a\nOtkaži = ništa se ne menja";
            DialogResult odgovor = MessageBox.Show(vlasnik, poruka, NaslovUcitaj, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button1);
            if (odgovor == DialogResult.Cancel)
                return false;
            if (odgovor == DialogResult.Yes && NapraviBackup(vlasnik) == null)
            {
                MessageBox.Show(vlasnik, "Backup sadašnjeg stanja nije napravljen, pa učitavanje nije pokrenuto.", NaslovUcitaj,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            // 3. zamena podataka u jednoj transakciji
            Cursor.Current = Cursors.WaitCursor;
            try
            {
                using (var conn = new SqlConnection(KonekcijaBaze))
                {
                    conn.Open();
                    using (SqlTransaction tran = conn.BeginTransaction())
                    {
                        foreach (DataTable t in podaci)
                        {
                            using (var brisanje = new SqlCommand("DELETE FROM dbo." + Zagradi(t.TableName), conn, tran) { CommandTimeout = 0 })
                                brisanje.ExecuteNonQuery();

                            if (t.Rows.Count == 0)
                                continue;

                            using (var upis = new SqlBulkCopy(conn, SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.CheckConstraints | SqlBulkCopyOptions.KeepNulls, tran))
                            {
                                upis.DestinationTableName = "dbo." + Zagradi(t.TableName);
                                upis.BulkCopyTimeout = 0;
                                foreach (DataColumn kolona in t.Columns)
                                    upis.ColumnMappings.Add(kolona.ColumnName, kolona.ColumnName);
                                upis.WriteToServer(t);
                            }

                            int upisano = BrojZapisa(conn, tran, t.TableName);
                            if (upisano != t.Rows.Count)
                                throw new InvalidOperationException(t.TableName + ": upisano " + upisano + " zapisa, a u fajlu ih je " + t.Rows.Count + ".");
                        }
                        tran.Commit();
                    }
                }
            }
            catch (Exception ex)
            {
                Cursor.Current = Cursors.Default;
                MessageBox.Show(vlasnik, "Backup nije učitan, sve izmene su vraćene (baza je kao pre učitavanja).\n\n" + ex.Message,
                    NaslovUcitaj, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            Cursor.Current = Cursors.Default;

            MessageBox.Show(vlasnik, "Backup je učitan iz foldera:\n" + izvor + "\n\nBroj zapisa po tabeli:\n" +
                string.Join("\n", podaci.Select(t => t.TableName + ": " + t.Rows.Count)), NaslovUcitaj, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        // Čita CSV u DataTable sa kolonama i tipovima iz tabele u bazi (samo kolone koje postoje u fajlu).
        private static DataTable ProcitajFajl(SqlConnection conn, string tabela, string fajl)
        {
            var sema = new DataTable(tabela);
            using (var adapter = new SqlDataAdapter("SELECT TOP 0 * FROM dbo." + Zagradi(tabela), conn))
                adapter.Fill(sema);

            List<List<Polje>> redovi = ParsirajCsv(File.ReadAllText(fajl, Encoding.UTF8));
            if (redovi.Count == 0)
                throw new InvalidDataException(Path.GetFileName(fajl) + ": fajl je prazan (nema ni red sa nazivima kolona).");

            List<string> zaglavlje = redovi[0].Select(p => p.Tekst).ToList();
            var nepoznate = zaglavlje.Where(k => !sema.Columns.Contains(k)).ToList();
            if (nepoznate.Count > 0)
                throw new InvalidDataException(Path.GetFileName(fajl) + ": kolone " + string.Join(", ", nepoznate) + " ne postoje u tabeli " + tabela + ".");
            if (zaglavlje.Distinct(StringComparer.OrdinalIgnoreCase).Count() != zaglavlje.Count)
                throw new InvalidDataException(Path.GetFileName(fajl) + ": ista kolona se ponavlja u prvom redu.");

            var rezultat = new DataTable(tabela);
            var kolone = new DataColumn[zaglavlje.Count];
            for (int i = 0; i < zaglavlje.Count; i++)
            {
                DataColumn izBaze = sema.Columns[zaglavlje[i]];
                kolone[i] = rezultat.Columns.Add(izBaze.ColumnName, izBaze.DataType);
            }

            for (int r = 1; r < redovi.Count; r++)
            {
                List<Polje> red = redovi[r];
                if (red.Count == 1 && !red[0].PodNavodnicima && red[0].Tekst.Length == 0)
                    continue;   // prazan red (npr. na kraju fajla)
                if (red.Count != kolone.Length)
                    throw new InvalidDataException(Path.GetFileName(fajl) + ", red " + (r + 1) + ": " + red.Count + " polja, a kolona ima " + kolone.Length + ".");

                DataRow novi = rezultat.NewRow();
                for (int i = 0; i < kolone.Length; i++)
                {
                    try
                    {
                        novi[i] = UVrednost(red[i], kolone[i].DataType);
                    }
                    catch (FormatException)
                    {
                        throw new InvalidDataException(Path.GetFileName(fajl) + ", red " + (r + 1) + ", kolona " + kolone[i].ColumnName +
                            ": vrednost \"" + red[i].Tekst + "\" nije ispravna.");
                    }
                }
                rezultat.Rows.Add(novi);
            }
            return rezultat;
        }

        private static object UVrednost(Polje polje, Type tip)
        {
            if (!polje.PodNavodnicima && polje.Tekst.Length == 0)
                return DBNull.Value;

            string s = polje.Tekst;
            if (tip == typeof(string))
                return s;
            if (tip == typeof(DateTime))
                return DateTime.ParseExact(s, new[] { FormatDatuma, "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm", "yyyy-MM-dd" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None);
            if (tip == typeof(bool))
            {
                if (s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase)) return true;
                if (s == "0" || s.Equals("false", StringComparison.OrdinalIgnoreCase)) return false;
                throw new FormatException();
            }
            if (tip == typeof(byte[]))
                return Convert.FromBase64String(s);
            if (tip == typeof(Guid))
                return Guid.Parse(s);
            if (tip == typeof(TimeSpan))
                return TimeSpan.Parse(s, CultureInfo.InvariantCulture);
            if (tip == typeof(DateTimeOffset))
                return DateTimeOffset.Parse(s, CultureInfo.InvariantCulture);
            try
            {
                return Convert.ChangeType(s, tip, CultureInfo.InvariantCulture);
            }
            catch (InvalidCastException)
            {
                throw new FormatException();
            }
            catch (OverflowException)
            {
                throw new FormatException();
            }
        }

        private class Polje
        {
            public string Tekst;
            public bool PodNavodnicima;
        }

        // CSV sa separatorom ';': polje pod navodnicima može sadržati ';', prelom reda i "" (jedan navodnik)
        private static List<List<Polje>> ParsirajCsv(string sadrzaj)
        {
            var redovi = new List<List<Polje>>();
            var red = new List<Polje>();
            var tekst = new StringBuilder();
            bool podNavodnicima = false;   // polje je počelo navodnikom
            bool uNavodnicima = false;     // trenutno smo između navodnika
            int i = 0;
            if (sadrzaj.Length > 0 && sadrzaj[0] == '\uFEFF')
                i = 1;

            Action zavrsiPolje = () =>
            {
                red.Add(new Polje { Tekst = tekst.ToString(), PodNavodnicima = podNavodnicima });
                tekst.Clear();
                podNavodnicima = false;
            };

            for (; i < sadrzaj.Length; i++)
            {
                char c = sadrzaj[i];
                if (uNavodnicima)
                {
                    if (c == '"')
                    {
                        if (i + 1 < sadrzaj.Length && sadrzaj[i + 1] == '"')
                        {
                            tekst.Append('"');
                            i++;
                        }
                        else
                            uNavodnicima = false;
                    }
                    else
                        tekst.Append(c);
                }
                else if (c == '"' && tekst.Length == 0 && !podNavodnicima)
                {
                    podNavodnicima = true;
                    uNavodnicima = true;
                }
                else if (c == Separator)
                    zavrsiPolje();
                else if (c == '\r' || c == '\n')
                {
                    if (c == '\r' && i + 1 < sadrzaj.Length && sadrzaj[i + 1] == '\n')
                        i++;
                    zavrsiPolje();
                    redovi.Add(red);
                    red = new List<Polje>();
                }
                else
                    tekst.Append(c);
            }

            if (uNavodnicima)
                throw new InvalidDataException("Fajl se završava unutar navodnika (fajl je oštećen ili nepotpun).");
            if (tekst.Length > 0 || podNavodnicima || red.Count > 0)
            {
                zavrsiPolje();
                redovi.Add(red);
            }
            return redovi;
        }

        #endregion

        #region Pomoćne

        private static bool TabelaPostoji(SqlConnection conn, SqlTransaction tran, string tabela)
        {
            using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(@ime, 'U') IS NULL THEN 0 ELSE 1 END", conn, tran))
            {
                cmd.Parameters.AddWithValue("@ime", "dbo." + tabela);
                return (int)cmd.ExecuteScalar() == 1;
            }
        }

        private static int BrojZapisa(SqlConnection conn, SqlTransaction tran, string tabela)
        {
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo." + Zagradi(tabela), conn, tran) { CommandTimeout = 0 })
                return (int)cmd.ExecuteScalar();
        }

        private static string Zagradi(string ime)
        {
            return "[" + ime.Replace("]", "]]") + "]";
        }

        private static string IzaberiFolder(IWin32Window vlasnik, string opis, string pocetni, bool noviFolder)
        {
            using (var dijalog = new FolderBrowserDialog { Description = opis, ShowNewFolderButton = noviFolder })
            {
                if (!string.IsNullOrEmpty(pocetni) && Directory.Exists(pocetni))
                    dijalog.SelectedPath = pocetni;
                return dijalog.ShowDialog(vlasnik) == DialogResult.OK ? dijalog.SelectedPath : null;
            }
        }

        // red 0: folder za backup, red 1: folder iz kog je poslednji put učitano
        private static string FajlFoldera
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Saobracaj", "TerminalPrivBackupFolderi.txt"); }
        }

        private static string ProcitajFolder(int red)
        {
            try
            {
                if (!File.Exists(FajlFoldera))
                    return null;
                string[] redovi = File.ReadAllLines(FajlFoldera, Encoding.UTF8);
                return redovi.Length > red && redovi[red].Trim().Length > 0 ? redovi[red].Trim() : null;
            }
            catch (Exception)
            {
                return null;   // folder se samo predlaže; bez fajla dijalog počinje od podrazumevanog
            }
        }

        private static void SacuvajFolder(int red, string folder)
        {
            try
            {
                var redovi = new[] { ProcitajFolder(0) ?? "", ProcitajFolder(1) ?? "" };
                redovi[red] = folder;
                Directory.CreateDirectory(Path.GetDirectoryName(FajlFoldera));
                File.WriteAllLines(FajlFoldera, redovi, Encoding.UTF8);
            }
            catch (Exception)
            {
                // pamćenje foldera nije obavezno
            }
        }

        #endregion
    }
}
