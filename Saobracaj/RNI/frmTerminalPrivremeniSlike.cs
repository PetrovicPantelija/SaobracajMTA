using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Slike zapisa TerminalPriv: folder <OsnovniFolder>\<ID zapisa> sa podfolderima (npr. Pun, Prazan, Utovar), vidi
    // TerminalPrivFolderi. Slike se dodaju drag & drop-om (ili dugmetom) u folder izabran u 'Dodaj u folder', a broj slika
    // u folderu i svim podfolderima se upisuje u polje POSLATE SLIKE.
    public partial class frmTerminalPrivremeniSlike : Form
    {
        public static string OsnovniFolder = @"\\192.168.150.110\Leget\TerminalSlike\";

        private static readonly string[] Ekstenzije = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };
        private const int VelicinaMiniature = 120;

        private readonly int id;
        private readonly bool arhiva;   // zapis je u TerminalPrivArhiv (a ne u TerminalPriv)
        private readonly TerminalPrivIzborFoldera izborFoldera;
        private int verzijaUcitavanja;

        // Broj slika u folderu posle poslednjeg dodavanja i da li je polje POSLATE SLIKE promenjeno u bazi
        public int BrojSlika { get; private set; }
        public bool Promenjeno { get; private set; }

        public frmTerminalPrivremeniSlike(int id, string kontejner, bool arhiva = false)
        {
            this.id = id;
            this.arhiva = arhiva;
            InitializeComponent();

            Text = "Slike - ID " + id + (string.IsNullOrEmpty(kontejner) ? "" : " (" + kontejner + ")");

            // posle dugmeta 'Otvori folder' (dugmad su Dock = Left, pa kontrola sa indeksom 0 stoji poslednja)
            izborFoldera = new TerminalPrivIzborFoldera("Slike") { Koren = FolderZapisa };
            izborFoldera.FolderNapravljen += (s, e) => UcitajSlike();
            panel2.Controls.Add(izborFoldera);
            panel2.Controls.SetChildIndex(izborFoldera, 0);
            listView1.ShowGroups = true;

            Load += (s, e) => UcitajSlike();
            FormClosed += (s, e) =>
            {
                verzijaUcitavanja++;
                if (pictureBox1.Image != null)
                    pictureBox1.Image.Dispose();
            };
        }

        private string FolderZapisa
        {
            get { return Path.Combine(OsnovniFolder, id.ToString()); }
        }

        private static bool JeSlika(string putanja)
        {
            return Ekstenzije.Contains(Path.GetExtension(putanja).ToLowerInvariant());
        }

        // ---------------------------------------------------------------------------------
        // Pregled slika iz foldera
        // ---------------------------------------------------------------------------------
        private async void UcitajSlike()
        {
            int verzija = ++verzijaUcitavanja;
            string folder = FolderZapisa;

            listView1.Items.Clear();
            listView1.Groups.Clear();
            imageList1.Images.Clear();
            PrikaziSliku(null);
            lblStatus.Text = "Učitavanje slika...";

            List<KeyValuePair<string, Bitmap>> miniature;
            List<string> podfolderi;
            try
            {
                (miniature, podfolderi) = await Task.Run(() =>
                {
                    Saobracaj.Administracija.MrezniFolder.Povezi(folder);   // prijava na server iz Podešavanja
                    return (UcitajMiniature(folder), TerminalPrivFolderi.Podfolderi(folder));
                });
            }
            catch (Exception ex)
            {
                if (!IsDisposed && verzija == verzijaUcitavanja)
                    lblStatus.Text = "Folder nije dostupan: " + ex.Message;
                return;
            }

            if (IsDisposed || verzija != verzijaUcitavanja)
            {
                foreach (var m in miniature)
                    m.Value.Dispose();
                return;
            }

            izborFoldera.Popuni(podfolderi);

            // slike su grupisane po folderu: glavni folder, pa podfolderi; grupa bez slika se ne prikazuje
            var grupe = new Dictionary<string, ListViewGroup>(StringComparer.OrdinalIgnoreCase);
            var brojUGrupi = new Dictionary<ListViewGroup, int>();
            foreach (string podfolder in new[] { "" }.Concat(podfolderi))
            {
                var grupa = new ListViewGroup(TerminalPrivFolderi.Naziv(podfolder));
                listView1.Groups.Add(grupa);
                grupe[podfolder] = grupa;
                brojUGrupi[grupa] = 0;
            }

            listView1.BeginUpdate();
            foreach (var m in miniature)
            {
                imageList1.Images.Add(m.Value);
                var stavka = new ListViewItem(Path.GetFileName(m.Key), imageList1.Images.Count - 1) { Tag = m.Key };
                ListViewGroup grupa;
                if (grupe.TryGetValue(TerminalPrivFolderi.Podfolder(folder, m.Key), out grupa))
                {
                    stavka.Group = grupa;
                    brojUGrupi[grupa]++;
                }
                listView1.Items.Add(stavka);
                m.Value.Dispose();
            }
            foreach (var g in brojUGrupi)
                g.Key.Header += " (" + g.Value + ")";
            listView1.EndUpdate();

            lblStatus.Text = Directory.Exists(folder)
                ? "Folder: " + folder + "   |   Slika: " + miniature.Count + (podfolderi.Count > 0 ? "   |   Podfoldera: " + podfolderi.Count : "")
                : "Folder " + folder + " ne postoji, kreira se pri dodavanju prve slike.";
        }

        private static List<KeyValuePair<string, Bitmap>> UcitajMiniature(string folder)
        {
            var rezultat = new List<KeyValuePair<string, Bitmap>>();
            if (!Directory.Exists(folder))
                return rezultat;

            foreach (FileInfo fajl in TerminalPrivFolderi.Fajlovi(folder).Where(f => JeSlika(f.Name)))
                rezultat.Add(new KeyValuePair<string, Bitmap>(fajl.FullName, NapraviMiniaturu(fajl.FullName)));

            return rezultat;
        }

        // Miniatura VelicinaMiniature x VelicinaMiniature sa očuvanim odnosom stranica
        private static Bitmap NapraviMiniaturu(string putanja)
        {
            var miniatura = new Bitmap(VelicinaMiniature, VelicinaMiniature);
            using (Graphics g = Graphics.FromImage(miniatura))
            {
                g.Clear(Color.White);
                try
                {
                    using (var ms = new MemoryStream(File.ReadAllBytes(putanja)))
                    using (Image slika = Image.FromStream(ms))
                    {
                        double razmera = Math.Min((double)VelicinaMiniature / slika.Width, (double)VelicinaMiniature / slika.Height);
                        int sirina = Math.Max(1, (int)(slika.Width * razmera));
                        int visina = Math.Max(1, (int)(slika.Height * razmera));
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(slika, (VelicinaMiniature - sirina) / 2, (VelicinaMiniature - visina) / 2, sirina, visina);
                    }
                }
                catch (Exception)
                {
                    // slika se ne može pročitati: prazna miniatura sa oznakom
                    g.Clear(Color.LightGray);
                    g.DrawString("?", SystemFonts.DefaultFont, Brushes.Black, 5, 5);
                }
            }
            return miniatura;
        }

        private void PrikaziSliku(string putanja)
        {
            Image stara = pictureBox1.Image;
            pictureBox1.Image = null;
            if (stara != null)
                stara.Dispose();

            if (putanja == null)
                return;

            try
            {
                using (var ms = new MemoryStream(File.ReadAllBytes(putanja)))
                using (Image slika = Image.FromStream(ms))
                {
                    pictureBox1.Image = new Bitmap(slika);
                }
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Slika se ne može prikazati: " + ex.Message;
            }
        }

        private void listView1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count > 0)
                PrikaziSliku((string)listView1.SelectedItems[0].Tag);
        }

        private void listView1_DoubleClick(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count == 0)
                return;

            try
            {
                Process.Start((string)listView1.SelectedItems[0].Tag);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Slike", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnOsvezi_Click(object sender, EventArgs e)
        {
            UcitajSlike();
        }

        // Otvara folder izabran u 'Dodaj u folder': glavni folder zapisa ili podfolder
        private void btnOtvoriFolder_Click(object sender, EventArgs e)
        {
            string folder = Path.Combine(FolderZapisa, izborFoldera.Izabrani);
            try
            {
                Saobracaj.Administracija.MrezniFolder.Povezi(FolderZapisa);
            }
            catch (IOException ex)
            {
                MessageBox.Show(ex.Message, "Slike", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!Directory.Exists(folder))
            {
                MessageBox.Show(izborFoldera.Izabrani.Length == 0
                        ? "Folder još ne postoji. Kreira se pri dodavanju prve slike ili novog foldera."
                        : "Folder " + izborFoldera.Izabrani + " više ne postoji. Kliknite Osveži.",
                    "Slike", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Process.Start("explorer.exe", "\"" + folder + "\"");
        }

        // ---------------------------------------------------------------------------------
        // Dodavanje slika (drag & drop ili dugme)
        // ---------------------------------------------------------------------------------
        private void Slike_DragEnter(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void Slike_DragDrop(object sender, DragEventArgs e)
        {
            string[] putanje = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (putanje != null)
                DodajFajlove(putanje);
        }

        private void btnDodajSlike_Click(object sender, EventArgs e)
        {
            if (ofdDialog.ShowDialog(this) == DialogResult.OK)
                DodajFajlove(ofdDialog.FileNames);
        }

        private async void DodajFajlove(IEnumerable<string> putanje)
        {
            // Ispušteni folder postaje podfolder istog imena (sa svojim podfolderima) u folderu izabranom za dodavanje
            List<KeyValuePair<string, string>> svi = TerminalPrivFolderi.RazvijIzvore(putanje);
            List<KeyValuePair<string, string>> slike = svi.Where(p => JeSlika(p.Key)).ToList();
            int preskoceno = svi.Count - slike.Count;
            if (slike.Count == 0)
            {
                MessageBox.Show("Nema slika za dodavanje (podržano: " + string.Join(", ", Ekstenzije) + ").", "Slike",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string folder = FolderZapisa;
            string cilj = Path.Combine(folder, izborFoldera.Izabrani);
            var greske = new List<string>();
            int kopirano = 0;

            UseWaitCursor = true;
            lblStatus.Text = "Kopiranje slika...";
            try
            {
                await Task.Run(() =>
                {
                    Saobracaj.Administracija.MrezniFolder.Povezi(folder);
                    foreach (KeyValuePair<string, string> izvor in slike)
                    {
                        try
                        {
                            string ciljFolder = Path.Combine(cilj, izvor.Value);
                            Directory.CreateDirectory(ciljFolder);   // folder zapisa se zove po ID-u zapisa
                            File.Copy(izvor.Key, TerminalPrivFolderi.JedinstvenaPutanja(ciljFolder, Path.GetFileName(izvor.Key)));
                            kopirano++;
                        }
                        catch (Exception ex)
                        {
                            greske.Add(Path.GetFileName(izvor.Key) + ": " + ex.Message);
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                greske.Add("Folder " + folder + ": " + ex.Message);
            }
            finally
            {
                UseWaitCursor = false;
            }

            if (IsDisposed)
                return;

            // Broj slika u folderu i svim podfolderima se upisuje u POSLATE SLIKE
            if (kopirano > 0)
            {
                try
                {
                    int broj = TerminalPrivFolderi.Fajlovi(folder).Count(f => JeSlika(f.Name));
                    var ins = new insertTerminalPriv();
                    if (arhiva)
                        ins.UpdTerminalPrivArhivPoslateSlike(id, broj);
                    else
                        ins.UpdTerminalPrivPoslateSlike(id, broj);
                    BrojSlika = broj;
                    Promenjeno = true;
                }
                catch (Exception ex)
                {
                    greske.Add("Broj slika nije upisan u bazu: " + ex.Message);
                }
            }

            UcitajSlike();

            if (greske.Count > 0 || preskoceno > 0)
            {
                string poruka = "Dodato slika: " + kopirano;
                if (preskoceno > 0)
                    poruka += Environment.NewLine + "Preskočeno fajlova koji nisu slike: " + preskoceno;
                if (greske.Count > 0)
                    poruka += Environment.NewLine + string.Join(Environment.NewLine, greske.Take(10));
                MessageBox.Show(poruka, "Slike", MessageBoxButtons.OK, greske.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
        }
    }
}
