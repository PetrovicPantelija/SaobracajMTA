using Saobracaj.RNI;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using System.Drawing.Drawing2D;
using Syncfusion.Windows.Forms;
using System.Diagnostics;


//namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
//{
//    public partial class frmPregledacSlike: Form
//    {

//        public static string OsnovniFolder = @"\\192.168.150.110\Leget\Pregledac\Kontejner";

//        private static readonly string[] Ekstenzije = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };
//        private const int VelicinaMiniature = 120;
//        private readonly int id;

//        public int BrojSlika { get; private set; }
//        public bool Promenjeno { get; private set; }
//        private readonly TerminalPrivIzborFoldera izborFoldera;

//        public frmPregledacSlike(int ID)
//        {
//            InitializeComponent();
//            id = ID;
//            ChangeTextBox();
//        }
//        private void ChangeTextBox()
//        {
//            this.BackColor = Color.White;
//            this.commandBarController1.Style = Syncfusion.Windows.Forms.VisualStyle.Office2010;
//            this.commandBarController1.Office2010Theme = Office2010Theme.Managed;
//            Office2010Colors.ApplyManagedColors(this, Color.White);
//            //  toolStripHeader.BackColor = Color.FromArgb(240, 240, 248);
//            //  toolStripHeader.ForeColor = Color.FromArgb(51, 51, 54);
//            // meniHeader.Visible = false;
//            this.ControlBox = true;
//            // this.FormBorderStyle = FormBorderStyle.FixedSingle;

//            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
//            {
//                // toolStripHeader.Visible = false;
//                //meniHeader.Visible = true;
//                //meniHeader.Visible = false;
//                this.Icon = Saobracaj.Properties.Resources.LegetIconPNG;
//                // this.FormBorderStyle = FormBorderStyle.None;
//                this.BackColor = Color.White;
//                Office2010Colors.ApplyManagedColors(this, Color.White);

//                //foreach (Control control in groupBox1.Controls)
//                //{
//                //    if (control is System.Windows.Forms.Button buttons)
//                //    {

//                //        buttons.BackColor = Color.FromArgb(90, 199, 249); // Example: Change background color  -- Svetlo plava
//                //        buttons.ForeColor = Color.White;  //51; 51; 54  - Pozadina Bela
//                //        buttons.Font = new System.Drawing.Font("Helvetica", 9);  // Example: Change font
//                //        buttons.FlatStyle = FlatStyle.Flat;
//                //    }
//                //}


//                foreach (System.Windows.Forms.Control control in this.Controls)
//                {

//                    if (control is System.Windows.Forms.TextBox textBox)
//                    {

//                        textBox.BackColor = Color.White;// Example: Change background color
//                        textBox.ForeColor = Color.FromArgb(51, 51, 54); //Boja slova u kvadratu
//                        textBox.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
//                        // Example: Change font
//                    }


//                    if (control is System.Windows.Forms.Label label)
//                    {
//                        // Change properties here
//                        label.ForeColor = Color.FromArgb(110, 110, 115); // Example: Change background color
//                        label.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);  // Example: Change font

//                        // textBox.ReadOnly = true;              // Example: Make text boxes read-only
//                    }

//                    if (control is DateTimePicker dtp)
//                    {
//                        dtp.ForeColor = Color.FromArgb(51, 51, 54); // Example: Change background color
//                        dtp.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
//                    }

//                    if (control is System.Windows.Forms.CheckBox chk)
//                    {
//                        chk.ForeColor = Color.FromArgb(110, 110, 115); // Example: Change background color
//                        chk.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
//                    }

//                    if (control is System.Windows.Forms.ListBox lb)
//                    {
//                        lb.ForeColor = Color.FromArgb(51, 51, 54); // Example: Change background color
//                        lb.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
//                    }

//                    if (control is System.Windows.Forms.ComboBox cb)
//                    {
//                        cb.ForeColor = Color.FromArgb(51, 51, 54);
//                        cb.BackColor = Color.White;// Example: Change background color
//                        cb.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
//                    }

//                    if (control is System.Windows.Forms.NumericUpDown nu)
//                    {
//                        nu.ForeColor = Color.FromArgb(51, 51, 54);
//                        nu.BackColor = Color.White;// Example: Change background color
//                        nu.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
//                    }
//                }
//            }
//            else
//            {
//                //meniHeader.Visible = false;
//                //meniHeader.Visible = true;
//                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
//                //  this.BackColor = Color.White;
//                // toolStripHeader.Visible = true;
//            }
//        }



//        private void btnDodajSlike_Click(object sender, EventArgs e)
//        {
//            if (ofdDialog.ShowDialog(this) == DialogResult.OK)
//                DodajFajlove(ofdDialog.FileNames);
//        }

//        private string FolderZapisa
//        {
//            get { return Path.Combine(OsnovniFolder, id.ToString(), "Slike"); }
//        }

//        private static bool JeSlika(string putanja)
//        {
//            return Ekstenzije.Contains(Path.GetExtension(putanja).ToLowerInvariant());
//        }



//        private async void DodajFajlove(IEnumerable<string> putanje)
//        {
//            // Ispušteni folder postaje podfolder istog imena (sa svojim podfolderima) u folderu izabranom za dodavanje
//            List<KeyValuePair<string, string>> svi = TerminalPrivFolderi.RazvijIzvore(putanje);
//            List<KeyValuePair<string, string>> slike = svi.Where(p => JeSlika(p.Key)).ToList();
//            int preskoceno = svi.Count - slike.Count;
//            if (slike.Count == 0)
//            {
//                MessageBox.Show("Nema slika za dodavanje (podržano: " + string.Join(", ", Ekstenzije) + ").", "Slike",
//                    MessageBoxButtons.OK, MessageBoxIcon.Information);
//                return;
//            }

//            string folder = FolderZapisa;
//            //   string cilj = Path.Combine(folder, izborFoldera.Izabrani);
//            string cilj = folder;
//            var greske = new List<string>();
//            int kopirano = 0;

//            UseWaitCursor = true;
//            lblStatus.Text = "Kopiranje slika...";
//            try
//            {
//                await Task.Run(() =>
//                {
//                    Saobracaj.Administracija.MrezniFolder.Povezi(folder);
//                    foreach (KeyValuePair<string, string> izvor in slike)
//                    {
//                        try
//                        {
//                            string ciljFolder = Path.Combine(cilj, izvor.Value);
//                            Directory.CreateDirectory(ciljFolder);   // folder zapisa se zove po ID-u zapisa
//                            File.Copy(izvor.Key, TerminalPrivFolderi.JedinstvenaPutanja(ciljFolder, Path.GetFileName(izvor.Key)));
//                            kopirano++;
//                        }
//                        catch (Exception ex)
//                        {
//                            greske.Add(Path.GetFileName(izvor.Key) + ": " + ex.Message);
//                        }
//                    }
//                });
//            }
//            catch (Exception ex)
//            {
//                greske.Add("Folder " + folder + ": " + ex.Message);
//            }
//            finally
//            {
//                UseWaitCursor = false;
//            }

//            if (IsDisposed)
//                return;

//            // Broj slika u folderu i svim podfolderima se upisuje u POSLATE SLIKE
//            if (kopirano > 0)
//            {
//                try
//                {
//                    int broj = TerminalPrivFolderi.Fajlovi(folder).Count(f => JeSlika(f.Name));
//                    var ins = new insertTerminalPriv();
//               //     ins.UpdTerminalPrivPoslateSlike(id, broj);
//                    BrojSlika = broj;
//                    Promenjeno = true;
//                }
//                catch (Exception ex)
//                {
//                    greske.Add("Broj slika nije upisan u bazu: " + ex.Message);
//                }
//            }

//            UcitajSlike();

//            if (greske.Count > 0 || preskoceno > 0)
//            {
//                string poruka = "Dodato slika: " + kopirano;
//                if (preskoceno > 0)
//                    poruka += Environment.NewLine + "Preskočeno fajlova koji nisu slike: " + preskoceno;
//                if (greske.Count > 0)
//                    poruka += Environment.NewLine + string.Join(Environment.NewLine, greske.Take(10));
//                MessageBox.Show(poruka, "Slike", MessageBoxButtons.OK, greske.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
//            }
//        }
//        private async void UcitajSlike()
//        {
//           // int verzija = ++verzijaUcitavanja;
//            string folder = FolderZapisa;

//            listView1.Items.Clear();
//            listView1.Groups.Clear();
//            imageList1.Images.Clear();
//            PrikaziSliku(null);
//            lblStatus.Text = "Učitavanje slika...";

//            List<KeyValuePair<string, Bitmap>> miniature;
//            List<string> podfolderi;
//            try
//            {
//                (miniature, podfolderi) = await Task.Run(() =>
//                {
//                    Saobracaj.Administracija.MrezniFolder.Povezi(folder);   // prijava na server iz Podešavanja
//                    return (UcitajMiniature(folder), TerminalPrivFolderi.Podfolderi(folder));
//                });
//            }
//            catch (Exception ex)
//            {
//                //if (!IsDisposed && verzija == verzijaUcitavanja)
//                //    lblStatus.Text = "Folder nije dostupan: " + ex.Message;
//                return;
//            }

//            //if (IsDisposed || verzija != verzijaUcitavanja)
//            //{
//            //    foreach (var m in miniature)
//            //        m.Value.Dispose();
//            //    return;
//            //}

//            izborFoldera.Popuni(podfolderi);

//            // slike su grupisane po folderu: glavni folder, pa podfolderi; grupa bez slika se ne prikazuje
//            var grupe = new Dictionary<string, ListViewGroup>(StringComparer.OrdinalIgnoreCase);
//            var brojUGrupi = new Dictionary<ListViewGroup, int>();
//            foreach (string podfolder in new[] { "" }.Concat(podfolderi))
//            {
//                var grupa = new ListViewGroup(TerminalPrivFolderi.Naziv(podfolder));
//                listView1.Groups.Add(grupa);
//                grupe[podfolder] = grupa;
//                brojUGrupi[grupa] = 0;
//            }

//            listView1.BeginUpdate();
//            foreach (var m in miniature)
//            {
//                imageList1.Images.Add(m.Value);
//                var stavka = new ListViewItem(Path.GetFileName(m.Key), imageList1.Images.Count - 1) { Tag = m.Key };
//                ListViewGroup grupa;
//                if (grupe.TryGetValue(TerminalPrivFolderi.Podfolder(folder, m.Key), out grupa))
//                {
//                    stavka.Group = grupa;
//                    brojUGrupi[grupa]++;
//                }
//                listView1.Items.Add(stavka);
//                m.Value.Dispose();
//            }
//            foreach (var g in brojUGrupi)
//                g.Key.Header += " (" + g.Value + ")";
//            listView1.EndUpdate();

//            lblStatus.Text = Directory.Exists(folder)
//                ? "Folder: " + folder + "   |   Slika: " + miniature.Count + (podfolderi.Count > 0 ? "   |   Podfoldera: " + podfolderi.Count : "")
//                : "Folder " + folder + " ne postoji, kreira se pri dodavanju prve slike.";
//        }

//        private void PrikaziSliku(string putanja)
//        {
//            Image stara = pictureBox1.Image;
//            pictureBox1.Image = null;
//            if (stara != null)
//                stara.Dispose();

//            if (putanja == null)
//                return;

//            try
//            {
//                using (var ms = new MemoryStream(File.ReadAllBytes(putanja)))
//                using (Image slika = Image.FromStream(ms))
//                {
//                    pictureBox1.Image = new Bitmap(slika);
//                }
//            }
//            catch (Exception ex)
//            {
//                lblStatus.Text = "Slika se ne može prikazati: " + ex.Message;
//            }
//        }

//        private static List<KeyValuePair<string, Bitmap>> UcitajMiniature(string folder)
//        {
//            var rezultat = new List<KeyValuePair<string, Bitmap>>();
//            if (!Directory.Exists(folder))
//                return rezultat;

//            foreach (FileInfo fajl in TerminalPrivFolderi.Fajlovi(folder).Where(f => JeSlika(f.Name)))
//                rezultat.Add(new KeyValuePair<string, Bitmap>(fajl.FullName, NapraviMiniaturu(fajl.FullName)));

//            return rezultat;
//        }

//        private static Bitmap NapraviMiniaturu(string putanja)
//        {
//            var miniatura = new Bitmap(VelicinaMiniature, VelicinaMiniature);
//            using (Graphics g = Graphics.FromImage(miniatura))
//            {
//                g.Clear(Color.White);
//                try
//                {
//                    using (var ms = new MemoryStream(File.ReadAllBytes(putanja)))
//                    using (Image slika = Image.FromStream(ms))
//                    {
//                        double razmera = Math.Min((double)VelicinaMiniature / slika.Width, (double)VelicinaMiniature / slika.Height);
//                        int sirina = Math.Max(1, (int)(slika.Width * razmera));
//                        int visina = Math.Max(1, (int)(slika.Height * razmera));
//                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
//                        g.DrawImage(slika, (VelicinaMiniature - sirina) / 2, (VelicinaMiniature - visina) / 2, sirina, visina);
//                    }
//                }
//                catch (Exception)
//                {
//                    // slika se ne može pročitati: prazna miniatura sa oznakom
//                    g.Clear(Color.LightGray);
//                    g.DrawString("?", SystemFonts.DefaultFont, Brushes.Black, 5, 5);
//                }
//            }
//            return miniatura;
//        }


//    }
//}


namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    public partial class frmPregledacSlike : Form
    {
        public static string OsnovniFolder = @"\\192.168.150.110\Leget\Pregledac";
        private static readonly string[] PodrazumevaniFolderi = { "Tara", "Plomba", "Kontejner" };

        private static readonly string[] Ekstenzije = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };
        private const int VelicinaMiniature = 120;
        private readonly int id;

        private readonly TerminalPrivIzborFoldera izborFoldera;
        private int verzijaUcitavanja;

        public int BrojSlika { get; private set; }
        public bool Promenjeno { get; private set; }

        public frmPregledacSlike(int ID)
        {
            InitializeComponent();
            id = ID;
            ChangeTextBox();

            // Kontrola za izbor postojećeg i kreiranje novog podfoldera
            izborFoldera = new TerminalPrivIzborFoldera("Fotografije") { Koren = FolderZapisa };
            izborFoldera.FolderNapravljen += (s, e) => UcitajSlike();
            panel2.Controls.Add(izborFoldera);
            panel2.Controls.SetChildIndex(izborFoldera, 0);

            // Prikaz slika grupisanih po podfolderima
            listView1.ShowGroups = true;

            // Automatsko učitavanje pri otvaranju forme i oslobađanje memorije pri zatvaranju
            Load += async (s, e) =>
            {
                try
                {
                    await Task.Run(() =>
                    {
                        Saobracaj.Administracija.MrezniFolder.Povezi(OsnovniFolder);
                        foreach (string naziv in PodrazumevaniFolderi)
                            Directory.CreateDirectory(Path.Combine(OsnovniFolder, naziv));
                    });
                }
                catch { }

                UcitajSlike();
            };
            FormClosed += (s, e) =>
            {
                verzijaUcitavanja++;
                if (pictureBox1.Image != null)
                    pictureBox1.Image.Dispose();
            };
        }

        private void ChangeTextBox()
        {
            this.BackColor = Color.White;
            this.commandBarController1.Style = Syncfusion.Windows.Forms.VisualStyle.Office2010;
            this.commandBarController1.Office2010Theme = Office2010Theme.Managed;
            Office2010Colors.ApplyManagedColors(this, Color.White);
            this.ControlBox = true;

            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                this.Icon = Saobracaj.Properties.Resources.LegetIconPNG;
                this.BackColor = Color.White;
                Office2010Colors.ApplyManagedColors(this, Color.White);

                foreach (System.Windows.Forms.Control control in this.Controls)
                {
                    if (control is System.Windows.Forms.TextBox textBox)
                    {
                        textBox.BackColor = Color.White;
                        textBox.ForeColor = Color.FromArgb(51, 51, 54);
                        textBox.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.Label label)
                    {
                        label.ForeColor = Color.FromArgb(110, 110, 115);
                        label.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }

                    if (control is DateTimePicker dtp)
                    {
                        dtp.ForeColor = Color.FromArgb(51, 51, 54);
                        dtp.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.CheckBox chk)
                    {
                        chk.ForeColor = Color.FromArgb(110, 110, 115);
                        chk.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.ListBox lb)
                    {
                        lb.ForeColor = Color.FromArgb(51, 51, 54);
                        lb.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.ComboBox cb)
                    {
                        cb.ForeColor = Color.FromArgb(51, 51, 54);
                        cb.BackColor = Color.White;
                        cb.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.NumericUpDown nu)
                    {
                        nu.ForeColor = Color.FromArgb(51, 51, 54);
                        nu.BackColor = Color.White;
                        nu.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }
                }
            }
        }

        private string FolderZapisa
        {
            get { return Path.Combine(OsnovniFolder, id.ToString(), "Fotografije"); }
        }

        private static bool JeSlika(string putanja)
        {
            return Ekstenzije.Contains(Path.GetExtension(putanja).ToLowerInvariant());
        }

        // ---------------------------------------------------------------------------------
        // Pregled slika iz foldera i podfoldera
        // ---------------------------------------------------------------------------------
        private async void UcitajSlike()
        {
            int verzija = ++verzijaUcitavanja;

            listView1.Items.Clear();
            listView1.Groups.Clear();
            imageList1.Images.Clear();
            PrikaziSliku(null);
            lblStatus.Text = "Učitavanje slika...";

            List<string> podfolderi = new List<string>();
            var rezultatiPoKategoriji = new Dictionary<string, List<KeyValuePair<string, Bitmap>>>(StringComparer.OrdinalIgnoreCase);

            try
            {
                (podfolderi, rezultatiPoKategoriji) = await Task.Run(() =>
                {
                    Saobracaj.Administracija.MrezniFolder.Povezi(OsnovniFolder);
                    List<string> listaFoldera = TerminalPrivFolderi.Podfolderi(OsnovniFolder);

                    var mapa = new Dictionary<string, List<KeyValuePair<string, Bitmap>>>(StringComparer.OrdinalIgnoreCase);
                    foreach (string kategorija in listaFoldera)
                    {
                        var listaZaKategoriju = new List<KeyValuePair<string, Bitmap>>();
                        string folderKontejnera = Path.Combine(OsnovniFolder, kategorija, id.ToString());

                        if (Directory.Exists(folderKontejnera))
                        {
                            foreach (FileInfo fajl in TerminalPrivFolderi.Fajlovi(folderKontejnera).Where(f => JeSlika(f.Name)))
                                listaZaKategoriju.Add(new KeyValuePair<string, Bitmap>(fajl.FullName, NapraviMiniaturu(fajl.FullName)));
                        }
                        mapa[kategorija] = listaZaKategoriju;
                    }
                    return (listaFoldera, mapa);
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
                foreach (var lista in rezultatiPoKategoriji.Values)
                    foreach (var m in lista)
                        m.Value.Dispose();
                return;
            }

            izborFoldera.Popuni(podfolderi);

            int ukupnoSlika = 0;
            listView1.BeginUpdate();
            foreach (string kategorija in podfolderi)
            {
                var slikeUKategoriji = rezultatiPoKategoriji[kategorija];
                var grupa = new ListViewGroup(kategorija + " (" + slikeUKategoriji.Count + ")");
                listView1.Groups.Add(grupa);

                foreach (var m in slikeUKategoriji)
                {
                    imageList1.Images.Add(m.Value);
                    var stavka = new ListViewItem(Path.GetFileName(m.Key), imageList1.Images.Count - 1)
                    {
                        Tag = m.Key,
                        Group = grupa
                    };
                    listView1.Items.Add(stavka);
                    m.Value.Dispose();
                    ukupnoSlika++;
                }
            }
            listView1.EndUpdate();
            BrojSlika = ukupnoSlika;

            lblStatus.Text = "Folder: " + OsnovniFolder + "   |   Kontejner ID: " + id + "   |   Slika: " + ukupnoSlika + "   |   Foldera: " + podfolderi.Count;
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

        // Klik na sliku u listi -> prikazuje je sa desne strane u pictureBox1
        private void listView1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count > 0)
                PrikaziSliku((string)listView1.SelectedItems[0].Tag);
        }

        // Dvoklik na sliku -> otvara je u podrazumevanom Windows pregledaču slika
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
        // Dodavanje slika (dugme ili drag & drop) u izabrani folder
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
            if (string.IsNullOrEmpty(izborFoldera.Izabrani))
            {
                MessageBox.Show("Izaberite folder u padajućoj listi (npr. Tara, Plomba, Kontejner) ili kreirajte novi klikom na 'Novi folder...'.",
                    "Izbor foldera", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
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
            string izabranaKategorija = izborFoldera.Izabrani;
            string cilj = Path.Combine(OsnovniFolder, izabranaKategorija, id.ToString());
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
                            Directory.CreateDirectory(ciljFolder);
                            // JedinstvenaPutanja automatski pravi verzije fajla ako isti naziv već postoji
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

            if (kopirano > 0)
            {
                try
                {
                    int broj = TerminalPrivFolderi.Fajlovi(folder).Count(f => JeSlika(f.Name));
                    BrojSlika = broj;
                    Promenjeno = true;
                }
                catch (Exception ex)
                {
                    greske.Add("Greška pri brojanju slika: " + ex.Message);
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
