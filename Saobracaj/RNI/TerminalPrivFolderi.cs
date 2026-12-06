using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Podfolderi u folderu zapisa TerminalPriv (slike i dokumenta). Jedan kontejner može imati više grupa fajlova
    // (npr. Pun, Prazan, Utovar), svaku u svom podfolderu foldera <OsnovniFolder>\<ID zapisa>. Fajlovi se čitaju iz foldera
    // zapisa i svih njegovih podfoldera; skriveni i sistemski fajlovi i folderi (Thumbs.db, desktop.ini) se preskaču.
    public static class TerminalPrivFolderi
    {
        public const string GlavniFolder = "(glavni folder)";

        public static bool Vidljiv(FileSystemInfo f)
        {
            return (f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0;
        }

        // Fajlovi foldera i svih podfoldera: prvo fajlovi samog foldera, pa podfolderi po imenu
        public static List<FileInfo> Fajlovi(string folder)
        {
            var rezultat = new List<FileInfo>();
            var dir = new DirectoryInfo(folder);
            if (dir.Exists)
                DodajFajlove(dir, rezultat);
            return rezultat;
        }

        private static void DodajFajlove(DirectoryInfo dir, List<FileInfo> rezultat)
        {
            rezultat.AddRange(dir.EnumerateFiles().Where(Vidljiv).OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase));
            foreach (DirectoryInfo pod in dir.EnumerateDirectories().Where(Vidljiv).OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
                DodajFajlove(pod, rezultat);
        }

        // Podfolderi sa svojim podfolderima, kao putanje u odnosu na folder: "Pun", "Pun\Detalji", "Prazan"...
        public static List<string> Podfolderi(string folder)
        {
            var rezultat = new List<string>();
            var dir = new DirectoryInfo(folder);
            if (dir.Exists)
                DodajPodfoldere(dir, "", rezultat);
            return rezultat;
        }

        private static void DodajPodfoldere(DirectoryInfo dir, string relativna, List<string> rezultat)
        {
            foreach (DirectoryInfo pod in dir.EnumerateDirectories().Where(Vidljiv).OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase))
            {
                string putanja = relativna.Length == 0 ? pod.Name : Path.Combine(relativna, pod.Name);
                rezultat.Add(putanja);
                DodajPodfoldere(pod, putanja, rezultat);
            }
        }

        // Podfolder u kom je fajl, u odnosu na koren; "" za fajl u samom korenu
        public static string Podfolder(string koren, string putanjaFajla)
        {
            string folder = Path.GetDirectoryName(putanjaFajla) ?? "";
            string k = koren.TrimEnd('\\');
            if (folder.Length <= k.Length || !folder.StartsWith(k, StringComparison.OrdinalIgnoreCase))
                return "";
            return folder.Substring(k.Length).Trim('\\');
        }

        // Naziv za prikaz: "(glavni folder)" za fajlove u samom folderu zapisa
        public static string Naziv(string podfolder)
        {
            return string.IsNullOrEmpty(podfolder) ? GlavniFolder : podfolder;
        }

        // Ispušteni ili izabrani fajlovi i folderi. Fajl ide u ciljni folder, a ispušteni folder postaje podfolder istog imena,
        // sa svojim podfolderima. Vraća parove (izvorni fajl, podfolder u odnosu na ciljni folder).
        public static List<KeyValuePair<string, string>> RazvijIzvore(IEnumerable<string> putanje)
        {
            var rezultat = new List<KeyValuePair<string, string>>();
            foreach (string p in putanje)
            {
                if (Directory.Exists(p))
                {
                    var dir = new DirectoryInfo(p);
                    foreach (FileInfo f in Fajlovi(dir.FullName))
                        rezultat.Add(new KeyValuePair<string, string>(f.FullName, Path.Combine(dir.Name, Podfolder(dir.FullName, f.FullName))));
                }
                else if (File.Exists(p))
                {
                    rezultat.Add(new KeyValuePair<string, string>(p, ""));
                }
            }
            return rezultat;
        }

        // Slobodna putanja u folderu: ako fajl postoji dodaje se " (2)", " (3)"...
        public static string JedinstvenaPutanja(string folder, string imeFajla)
        {
            string putanja = Path.Combine(folder, imeFajla);
            string ime = Path.GetFileNameWithoutExtension(imeFajla);
            string ekstenzija = Path.GetExtension(imeFajla);
            for (int i = 2; File.Exists(putanja); i++)
                putanja = Path.Combine(folder, ime + " (" + i + ")" + ekstenzija);
            return putanja;
        }

        // Poruka o grešci za naziv novog foldera; null ako je naziv ispravan
        public static string GreskaUNazivu(string naziv)
        {
            if (naziv.Length == 0)
                return "Unesite naziv foldera.";
            if (naziv.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                return "Naziv foldera ne sme da sadrži znakove \\ / : * ? \" < > |";
            if (naziv.EndsWith("."))
                return "Naziv foldera ne sme da se završava tačkom.";
            return null;
        }
    }

    // Deo toolbar-a formi Slike i Dokumenta: izbor podfoldera u koji se dodaju fajlovi i dugme 'Novi folder...'.
    // Novi folder se pravi u folderu zapisa (Koren); posle toga forma ponovo učitava spisak (FolderNapravljen).
    public class TerminalPrivIzborFoldera : Panel
    {
        private readonly ComboBox cboFolder;
        private readonly Button btnNoviFolder;
        private readonly string naslov;
        private string izabratiPosleUcitavanja;

        public string Koren { get; set; }
        public event EventHandler FolderNapravljen;

        public TerminalPrivIzborFoldera(string naslov)
        {
            this.naslov = naslov;

            var font = new Font("Arial", 14F, FontStyle.Regular, GraphicsUnit.Pixel);
            var boja = Color.FromArgb(51, 51, 54);

            var lblFolder = new Label { Text = "Dodaj u folder", AutoSize = true, Font = font, ForeColor = boja, Location = new Point(12, 8) };
            int sirinaOznake = TextRenderer.MeasureText(lblFolder.Text, font).Width;

            cboFolder = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = font,
                Width = 220,
                Location = new Point(lblFolder.Left + sirinaOznake + 6, 4)
            };

            btnNoviFolder = new Button
            {
                Text = "Novi folder...",
                Font = font,
                ForeColor = boja,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(cboFolder.Right + 6, 0),
                Size = new Size(120, 31),
                UseVisualStyleBackColor = true
            };
            btnNoviFolder.FlatAppearance.BorderSize = 0;
            btnNoviFolder.FlatAppearance.MouseDownBackColor = Color.White;
            btnNoviFolder.FlatAppearance.MouseOverBackColor = Color.White;
            btnNoviFolder.Click += btnNoviFolder_Click;

            Controls.Add(lblFolder);
            Controls.Add(cboFolder);
            Controls.Add(btnNoviFolder);

            Dock = DockStyle.Left;
            Width = btnNoviFolder.Right;

            cboFolder.Items.Add(TerminalPrivFolderi.GlavniFolder);
            cboFolder.SelectedIndex = 0;
        }

        // Podfolder u koji se dodaju fajlovi, u odnosu na folder zapisa; "" za glavni folder
        public string Izabrani
        {
            get { return cboFolder.SelectedIndex <= 0 ? "" : (string)cboFolder.SelectedItem; }
        }

        // Puni spisak podfoldera posle učitavanja; izbor ostaje isti ako folder još postoji
        public void Popuni(IList<string> podfolderi)
        {
            string izabran = izabratiPosleUcitavanja ?? Izabrani;
            izabratiPosleUcitavanja = null;

            cboFolder.BeginUpdate();
            cboFolder.Items.Clear();
            cboFolder.Items.Add(TerminalPrivFolderi.GlavniFolder);
            foreach (string podfolder in podfolderi)
                cboFolder.Items.Add(podfolder);

            int indeks = 0;
            if (izabran.Length > 0)
            {
                for (int i = 1; i < cboFolder.Items.Count; i++)
                {
                    if (string.Equals((string)cboFolder.Items[i], izabran, StringComparison.OrdinalIgnoreCase))
                    {
                        indeks = i;
                        break;
                    }
                }
            }
            cboFolder.SelectedIndex = indeks;
            cboFolder.EndUpdate();
        }

        private void btnNoviFolder_Click(object sender, EventArgs e)
        {
            string naziv = UnesiNaziv();
            if (naziv == null)
                return;

            string putanja = Path.Combine(Koren, naziv);
            try
            {
                Saobracaj.Administracija.MrezniFolder.Povezi(Koren);   // prijava na server iz Podešavanja
                if (Directory.Exists(putanja))
                    MessageBox.Show(FindForm(), "Folder " + naziv + " već postoji. Izabran je za dodavanje.", naslov,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    Directory.CreateDirectory(putanja);   // pravi i folder zapisa, ako još ne postoji
            }
            catch (Exception ex)
            {
                MessageBox.Show(FindForm(), "Folder nije napravljen: " + ex.Message, naslov, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            izabratiPosleUcitavanja = naziv;
            FolderNapravljen?.Invoke(this, EventArgs.Empty);
        }

        private string UnesiNaziv()
        {
            using (var forma = new Form
            {
                Text = naslov + " - novi folder",
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                ClientSize = new Size(360, 116)
            })
            {
                var lblNaziv = new Label { Text = "Naziv foldera (npr. Pun, Prazan, Utovar)", AutoSize = true, Location = new Point(12, 12) };
                var txtNaziv = new TextBox { Location = new Point(12, 34), Width = 336 };
                var btnNapravi = new Button { Text = "Napravi folder", DialogResult = DialogResult.OK, Location = new Point(150, 74), Size = new Size(116, 30) };
                var btnOtkazi = new Button { Text = "Otkaži", DialogResult = DialogResult.Cancel, Location = new Point(272, 74), Size = new Size(76, 30) };

                forma.Controls.AddRange(new Control[] { lblNaziv, txtNaziv, btnNapravi, btnOtkazi });
                forma.AcceptButton = btnNapravi;
                forma.CancelButton = btnOtkazi;
                forma.FormClosing += (s, e) =>
                {
                    if (forma.DialogResult != DialogResult.OK)
                        return;
                    string greska = TerminalPrivFolderi.GreskaUNazivu(txtNaziv.Text.Trim());
                    if (greska != null)
                    {
                        MessageBox.Show(forma, greska, forma.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        e.Cancel = true;
                    }
                };

                return forma.ShowDialog(FindForm()) == DialogResult.OK ? txtNaziv.Text.Trim() : null;
            }
        }
    }
}
