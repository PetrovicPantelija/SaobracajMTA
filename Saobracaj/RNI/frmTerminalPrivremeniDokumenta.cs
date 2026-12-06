using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Dokumenta zapisa TerminalPriv: folder <OsnovniFolder>\<ID zapisa> sa podfolderima, vidi TerminalPrivFolderi.
    // Dokumenta se dodaju drag & drop-om (ili dugmetom) u folder izabran u 'Dodaj u folder', a spisak dokumenata iz foldera
    // i svih podfoldera se prikazuje u dataGridView2 (kolona Folder).
    public partial class frmTerminalPrivremeniDokumenta : Form
    {
        public static string OsnovniFolder = @"\\192.168.150.110\Leget\TerminalDokumenta\";

        private readonly int id;
        private readonly TerminalPrivIzborFoldera izborFoldera;
        private int verzijaUcitavanja;

        // Broj dokumenata dodatih u ovoj sesiji
        public int Dodato { get; private set; }

        public frmTerminalPrivremeniDokumenta(int id, string kontejner)
        {
            this.id = id;
            InitializeComponent();

            Text = "Dokumenta - ID " + id + (string.IsNullOrEmpty(kontejner) ? "" : " (" + kontejner + ")");

            // posle dugmeta 'Otvori folder' (dugmad su Dock = Left, pa kontrola sa indeksom 0 stoji poslednja)
            izborFoldera = new TerminalPrivIzborFoldera("Dokumenta") { Koren = FolderZapisa };
            izborFoldera.FolderNapravljen += (s, e) => UcitajDokumenta();
            panel2.Controls.Add(izborFoldera);
            panel2.Controls.SetChildIndex(izborFoldera, 0);

            Load += (s, e) => UcitajDokumenta();
            FormClosed += (s, e) => verzijaUcitavanja++;
        }

        private string FolderZapisa
        {
            get { return Path.Combine(OsnovniFolder, id.ToString()); }
        }

        // ---------------------------------------------------------------------------------
        // Spisak dokumenata iz foldera
        // ---------------------------------------------------------------------------------
        private async void UcitajDokumenta()
        {
            int verzija = ++verzijaUcitavanja;
            string folder = FolderZapisa;

            lblStatus.Text = "Učitavanje dokumenata...";

            DataTable tabela;
            List<string> podfolderi;
            try
            {
                (tabela, podfolderi) = await Task.Run(() =>
                {
                    Saobracaj.Administracija.MrezniFolder.Povezi(folder);   // prijava na server iz Podešavanja
                    return (NapraviSpisak(folder), TerminalPrivFolderi.Podfolderi(folder));
                });
            }
            catch (Exception ex)
            {
                if (!IsDisposed && verzija == verzijaUcitavanja)
                    lblStatus.Text = "Folder nije dostupan: " + ex.Message;
                return;
            }

            if (IsDisposed || verzija != verzijaUcitavanja)
                return;

            izborFoldera.Popuni(podfolderi);

            dataGridView2.DataSource = tabela;
            dataGridView2.Columns["Putanja"].Visible = false;
            dataGridView2.Columns["Folder"].Width = 160;
            dataGridView2.Columns["Naziv"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            dataGridView2.Columns["Naziv"].FillWeight = 300;
            dataGridView2.Columns["Tip"].Width = 80;
            dataGridView2.Columns["Veličina (KB)"].Width = 110;
            dataGridView2.Columns["Veličina (KB)"].DefaultCellStyle.Format = "N0";
            dataGridView2.Columns["Veličina (KB)"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dataGridView2.Columns["Datum izmene"].Width = 140;
            dataGridView2.Columns["Datum izmene"].DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";

            lblStatus.Text = Directory.Exists(folder)
                ? "Folder: " + folder + "   |   Dokumenata: " + tabela.Rows.Count + (podfolderi.Count > 0 ? "   |   Podfoldera: " + podfolderi.Count : "")
                : "Folder " + folder + " ne postoji, kreira se pri dodavanju prvog dokumenta.";
        }

        // Dokumenta foldera i svih podfoldera: prvo glavni folder, pa podfolderi po imenu
        private static DataTable NapraviSpisak(string folder)
        {
            var tabela = new DataTable();
            tabela.Columns.Add("Folder", typeof(string));
            tabela.Columns.Add("Naziv", typeof(string));
            tabela.Columns.Add("Tip", typeof(string));
            tabela.Columns.Add("Veličina (KB)", typeof(double));
            tabela.Columns.Add("Datum izmene", typeof(DateTime));
            tabela.Columns.Add("Putanja", typeof(string));

            foreach (FileInfo fajl in TerminalPrivFolderi.Fajlovi(folder))
            {
                tabela.Rows.Add(TerminalPrivFolderi.Naziv(TerminalPrivFolderi.Podfolder(folder, fajl.FullName)), fajl.Name,
                    fajl.Extension.TrimStart('.').ToUpperInvariant(), Math.Ceiling(fajl.Length / 1024.0), fajl.LastWriteTime, fajl.FullName);
            }
            return tabela;
        }

        private string PutanjaIzabranog()
        {
            if (dataGridView2.CurrentRow == null || dataGridView2.Columns["Putanja"] == null)
                return null;
            return dataGridView2.CurrentRow.Cells["Putanja"].Value as string;
        }

        private void OtvoriDokument(string putanja)
        {
            try
            {
                Process.Start(putanja);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Dokumenta", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dataGridView2_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            string putanja = dataGridView2.Rows[e.RowIndex].Cells["Putanja"].Value as string;
            if (putanja != null)
                OtvoriDokument(putanja);
        }

        private void btnOtvoriDokument_Click(object sender, EventArgs e)
        {
            string putanja = PutanjaIzabranog();
            if (putanja == null)
            {
                MessageBox.Show("Izaberite dokument u spisku.", "Dokumenta", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            OtvoriDokument(putanja);
        }

        private void btnOsvezi_Click(object sender, EventArgs e)
        {
            UcitajDokumenta();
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
                MessageBox.Show(ex.Message, "Dokumenta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!Directory.Exists(folder))
            {
                MessageBox.Show(izborFoldera.Izabrani.Length == 0
                        ? "Folder još ne postoji. Kreira se pri dodavanju prvog dokumenta ili novog foldera."
                        : "Folder " + izborFoldera.Izabrani + " više ne postoji. Kliknite Osveži.",
                    "Dokumenta", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Process.Start("explorer.exe", "\"" + folder + "\"");
        }

        // ---------------------------------------------------------------------------------
        // Dodavanje dokumenata (drag & drop ili dugme)
        // ---------------------------------------------------------------------------------
        private void Dokumenta_DragEnter(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void Dokumenta_DragDrop(object sender, DragEventArgs e)
        {
            string[] putanje = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (putanje != null)
                DodajFajlove(putanje);
        }

        private void btnDodajDokumenta_Click(object sender, EventArgs e)
        {
            if (ofdDialog.ShowDialog(this) == DialogResult.OK)
                DodajFajlove(ofdDialog.FileNames);
        }

        private async void DodajFajlove(IEnumerable<string> putanje)
        {
            // Ispušteni folder postaje podfolder istog imena (sa svojim podfolderima) u folderu izabranom za dodavanje
            List<KeyValuePair<string, string>> fajlovi = TerminalPrivFolderi.RazvijIzvore(putanje);

            if (fajlovi.Count == 0)
            {
                MessageBox.Show("Nema dokumenata za dodavanje.", "Dokumenta", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string folder = FolderZapisa;
            string cilj = Path.Combine(folder, izborFoldera.Izabrani);
            var greske = new List<string>();
            int kopirano = 0;

            UseWaitCursor = true;
            lblStatus.Text = "Kopiranje dokumenata...";
            try
            {
                await Task.Run(() =>
                {
                    Saobracaj.Administracija.MrezniFolder.Povezi(folder);
                    foreach (KeyValuePair<string, string> izvor in fajlovi)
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

            Dodato += kopirano;
            UcitajDokumenta();

            if (greske.Count > 0)
            {
                MessageBox.Show("Dodato dokumenata: " + kopirano + Environment.NewLine + string.Join(Environment.NewLine, greske.Take(10)),
                    "Dokumenta", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
