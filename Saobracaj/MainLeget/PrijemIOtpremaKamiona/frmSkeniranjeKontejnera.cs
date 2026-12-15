using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using WIA;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Zadatak 3 (ZadatakPlatforma.docx): skeniranje dokumenata kontejnera sa Platforme.
    // Isti mehanizam kao Drumski\frmSeniranjeDokumenata (WIA skener, strane u memoriji, izmena i rotacija,
    // jedan PDF od svih strana preko PdfSharp), uz izbor tipa dokumenta i automatski naziv fajla.
    // PDF ide u <koren firme>\Dokumenta\<kontejnerId>\<Prefiks>_Usluga_<uslugaId>_<rbr>.pdf i nikad ne prepisuje postojeći.
    public class frmSkeniranjeKontejnera : Form
    {
        // Tip dokumenta: prikazni naziv i prefiks fajla
        class TipDokumenta
        {
            public string Naziv;
            public string Prefiks;
            public override string ToString() { return Naziv; }
        }

        static readonly TipDokumenta[] Tipovi =
        {
            new TipDokumenta { Naziv = "Evidencija o izmeni vozila", Prefiks = "Evidencija_izmena_vozila" },
            new TipDokumenta { Naziv = "Evidencija o nepravilnosti", Prefiks = "Evidencija_nepravilnosti" },
            new TipDokumenta { Naziv = "CIR", Prefiks = "CIR" },
            new TipDokumenta { Naziv = "Dodatne usluge", Prefiks = "Dodatne_usluge" },
            new TipDokumenta { Naziv = "Vagarska potvrda", Prefiks = "Vagarska_potvrda" },
            new TipDokumenta { Naziv = "Potvrda o uskladištenju", Prefiks = "Potvrda_uskladistenje" },
            new TipDokumenta { Naziv = "Otpremnica", Prefiks = "Otpremnica" }
        };

        // Skener: naziv za listu i DeviceID za skeniranje (kao ScannerItem u frmSeniranjeDokumenata)
        class SkenerStavka
        {
            public string Name;
            public string DeviceID;
            public override string ToString() { return Name; }
        }

        readonly int kontejnerId;   // KontID na Platformi
        readonly int uslugaId;      // KomNalID na Platformi

        readonly List<Image> scannedPages = new List<Image>();     // radne kopije (rotirane, izmenjene)
        readonly List<Image> originalImages = new List<Image>();   // original skeniranih strana
        bool editMode;

        Panel leftPanel, rightPanel;
        Label lblNaslov;
        ComboBox cboTipDokumenta, cmbScanners;
        Button btnRefreshScanners, btnScan, btnEditImage, btnDelete, btnSnimi, btnReset, btnRotate90;
        ListBox lbPages;
        PictureBox pbPreview;
        TrackBar tbRotate;

        public frmSkeniranjeKontejnera(int kontejnerId, int uslugaId, string brojKontejnera)
        {
            this.kontejnerId = kontejnerId;
            this.uslugaId = uslugaId;

            Text = "Skeniranje dokumenata kontejnera";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1200, 760);
            MinimumSize = new Size(900, 700);
            Font = new Font("Segoe UI", 9f);
            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
                Icon = Saobracaj.Properties.Resources.LegetIconPNG;
            else
                ShowIcon = false;

            NapraviKontrole(brojKontejnera);
            ThemeHelper.Apply(this);
            ThemeHelper.Kartica(leftPanel);
            rightPanel.BackColor = SavaTheme.Surface;
            lblNaslov.Font = SavaTheme.SubtitleFont;
            lblNaslov.ForeColor = SavaTheme.Text;

            Load += (s, e) => PopulateScanners();
            FormClosed += (s, e) => OslobodiStrane();
        }

        private Label Oznaka(string tekst, int y)
        {
            var l = new Label { Text = tekst, AutoSize = true, Location = new Point(12, y) };
            leftPanel.Controls.Add(l);
            return l;
        }

        private void NapraviKontrole(string brojKontejnera)
        {
            const int sirina = 296;
            leftPanel = new Panel { Dock = DockStyle.Left, Width = 320, AutoScroll = true };

            lblNaslov = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(sirina, 0),
                Location = new Point(12, 12),
                Text = "Kontejner " + (string.IsNullOrWhiteSpace(brojKontejnera) ? kontejnerId.ToString() : brojKontejnera.Trim()) +
                       Environment.NewLine + "Usluga " + uslugaId
            };
            leftPanel.Controls.Add(lblNaslov);

            Oznaka("Tip dokumenta", 68);
            cboTipDokumenta = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(12, 92), Width = sirina };
            cboTipDokumenta.Items.AddRange(Tipovi);
            leftPanel.Controls.Add(cboTipDokumenta);

            Oznaka("Odaberite skener", 130);
            cmbScanners = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(12, 154), Width = sirina };
            leftPanel.Controls.Add(cmbScanners);
            btnRefreshScanners = new Button { Text = "Osveži listu", Location = new Point(12, 188), Size = new Size(140, 32) };
            leftPanel.Controls.Add(btnRefreshScanners);

            btnScan = new Button { Text = "Započni skeniranje", Location = new Point(12, 232), Size = new Size(sirina, 32) };
            leftPanel.Controls.Add(btnScan);

            Oznaka("Strane za tekući PDF", 278);
            lbPages = new ListBox { Location = new Point(12, 302), Size = new Size(sirina, 250), IntegralHeight = false };
            leftPanel.Controls.Add(lbPages);

            btnEditImage = new Button { Text = "Započni izmenu", Location = new Point(12, 564), Size = new Size(144, 32) };
            btnDelete = new Button { Text = "Obriši stranu", Tag = "danger", Location = new Point(164, 564), Size = new Size(144, 32) };
            leftPanel.Controls.Add(btnEditImage);
            leftPanel.Controls.Add(btnDelete);

            btnSnimi = new Button { Text = "Snimi", Tag = "primary", Location = new Point(12, 612), Size = new Size(sirina, 32) };
            leftPanel.Controls.Add(btnSnimi);

            rightPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            pbPreview = new PictureBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White };

            // Traka za izmenu strane (vidi se samo u režimu izmene), kao u frmSeniranjeDokumenata
            var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(10) };
            tbRotate = new TrackBar { Minimum = -180, Maximum = 180, TickFrequency = 5, Value = 0, Dock = DockStyle.Left, Width = 200, Visible = false };
            btnReset = new Button { Text = "Resetuj", Visible = false, Size = new Size(100, 32), Location = new Point(220, 14) };
            btnRotate90 = new Button { Text = "Rotiraj 90°", Visible = false, Size = new Size(110, 32), Location = new Point(328, 14) };
            bottomPanel.Controls.Add(tbRotate);
            bottomPanel.Controls.Add(btnReset);
            bottomPanel.Controls.Add(btnRotate90);

            rightPanel.Controls.Add(pbPreview);
            rightPanel.Controls.Add(bottomPanel);

            Controls.Add(rightPanel);
            Controls.Add(leftPanel);

            btnRefreshScanners.Click += (s, e) => PopulateScanners();
            btnScan.Click += BtnScan_Click;
            lbPages.SelectedIndexChanged += LbPages_SelectedIndexChanged;
            btnEditImage.Click += BtnEditImage_Click;
            btnDelete.Click += BtnDelete_Click;
            btnSnimi.Click += BtnSnimi_Click;
            tbRotate.Scroll += TbRotate_Scroll;
            btnReset.Click += BtnReset_Click;
            btnRotate90.Click += BtnRotate90_Click;
        }

        #region Skeniranje i strane (kao frmSeniranjeDokumenata)

        private void PopulateScanners()
        {
            cmbScanners.Items.Clear();
            DeviceManager manager = null;
            try
            {
                manager = new DeviceManager();
                for (int i = 1; i <= manager.DeviceInfos.Count; i++)
                {
                    var info = manager.DeviceInfos[i];
                    if (info.Type == WiaDeviceType.ScannerDeviceType)
                    {
                        var rawName = info.Properties["Name"].get_Value()?.ToString() ?? ("Scanner " + i);
                        // Uklanja razmak, znak # i broj na kraju naziva
                        string cleanName = Regex.Replace(rawName, @"\s*#\d+$", "").Trim();
                        cmbScanners.Items.Add(new SkenerStavka { Name = cleanName, DeviceID = info.DeviceID });
                    }
                }

                if (cmbScanners.Items.Count > 0)
                    cmbScanners.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri dohvatu skenera: " + ex.Message);
            }
            finally
            {
                if (manager != null) Marshal.ReleaseComObject(manager);
            }
        }

        private void BtnScan_Click(object sender, EventArgs e)
        {
            var skener = cmbScanners.SelectedItem as SkenerStavka;
            if (skener == null)
            {
                MessageBox.Show("Izaberite skener sa liste.");
                return;
            }

            btnScan.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                using (Image rawImage = ScanSinglePage(skener.DeviceID))
                {
                    if (rawImage != null)
                    {
                        // Dve nezavisne kopije: original za reset i radna slika za rotaciju
                        originalImages.Add((Image)rawImage.Clone());
                        Image workingCopy = (Image)rawImage.Clone();
                        scannedPages.Add(workingCopy);

                        UpdatePagesList();
                        lbPages.SelectedIndex = scannedPages.Count - 1;
                        LoadScannedImage(workingCopy);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri skeniranju: " + ex.Message);
            }
            finally
            {
                Cursor = Cursors.Default;
                btnScan.Enabled = true;
            }
        }

        private Image ScanSinglePage(string deviceID)
        {
            DeviceManager manager = null;
            DeviceInfo found = null;
            Device device = null;
            Item item = null;
            ImageFile imgFile = null;

            try
            {
                manager = new DeviceManager();
                for (int i = 1; i <= manager.DeviceInfos.Count; i++)
                {
                    var info = manager.DeviceInfos[i];
                    if (info.Type == WiaDeviceType.ScannerDeviceType && info.DeviceID == deviceID)
                    {
                        found = info;
                        break;
                    }
                }

                if (found == null) return null;

                device = found.Connect();
                item = device.Items[1];

                // Boja i 300 DPI (ako ih skener podržava)
                SetWiaProperty(item.Properties, 6146, 1);
                SetWiaProperty(item.Properties, 6147, 300);
                SetWiaProperty(item.Properties, 6148, 300);

                imgFile = (ImageFile)item.Transfer(FormatID.wiaFormatJPEG);

                byte[] imageBytes = (byte[])imgFile.FileData.get_BinaryData();
                using (var ms = new MemoryStream(imageBytes))
                using (Image tempImg = Image.FromStream(ms))
                    return new Bitmap(tempImg);
            }
            finally
            {
                // Oslobađanje COM resursa da skener ne ostane zablokiran
                if (imgFile != null) Marshal.ReleaseComObject(imgFile);
                if (item != null) Marshal.ReleaseComObject(item);
                if (device != null) Marshal.ReleaseComObject(device);
                if (manager != null) Marshal.ReleaseComObject(manager);
            }
        }

        private static void SetWiaProperty(IProperties properties, int id, object value)
        {
            try
            {
                object kljuc = id;
                Property p = properties.get_Item(ref kljuc);
                if (p != null)
                    p.set_Value(ref value);
            }
            catch
            {
                // skener ne podržava svojstvo
            }
        }

        private void UpdatePagesList()
        {
            lbPages.Items.Clear();
            for (int i = 0; i < scannedPages.Count; i++)
                lbPages.Items.Add("Strana " + (i + 1));
        }

        private void LbPages_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lbPages.SelectedIndex >= 0 && lbPages.SelectedIndex < scannedPages.Count)
            {
                LoadScannedImage(scannedPages[lbPages.SelectedIndex]);
                tbRotate.Value = 0;
            }
            else
            {
                pbPreview.Image?.Dispose();
                pbPreview.Image = null;
            }
        }

        private void LoadScannedImage(Image img)
        {
            pbPreview.Image?.Dispose();
            pbPreview.Image = (Image)img.Clone();
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            int idx = lbPages.SelectedIndex;
            if (idx < 0 || idx >= scannedPages.Count)
                return;

            scannedPages[idx]?.Dispose();
            scannedPages.RemoveAt(idx);
            originalImages[idx]?.Dispose();
            originalImages.RemoveAt(idx);

            UpdatePagesList();
            if (scannedPages.Count > 0)
            {
                lbPages.SelectedIndex = Math.Min(idx, scannedPages.Count - 1);
            }
            else
            {
                pbPreview.Image?.Dispose();
                pbPreview.Image = null;
            }
        }

        private void BtnEditImage_Click(object sender, EventArgs e)
        {
            if (lbPages.SelectedIndex < 0) return;

            editMode = !editMode;
            tbRotate.Visible = editMode;
            btnReset.Visible = editMode;
            btnRotate90.Visible = editMode;
            btnEditImage.Text = editMode ? "Snimi izmenu" : "Započni izmenu";
        }

        private void TbRotate_Scroll(object sender, EventArgs e)
        {
            if (!editMode || lbPages.SelectedIndex < 0) return;

            int idx = lbPages.SelectedIndex;
            pbPreview.Image?.Dispose();
            pbPreview.Image = RotateImage(originalImages[idx], tbRotate.Value);

            scannedPages[idx]?.Dispose();
            scannedPages[idx] = (Image)pbPreview.Image.Clone();
        }

        private void BtnReset_Click(object sender, EventArgs e)
        {
            if (lbPages.SelectedIndex < 0) return;

            int idx = lbPages.SelectedIndex;
            pbPreview.Image?.Dispose();
            pbPreview.Image = (Image)originalImages[idx].Clone();
            tbRotate.Value = 0;

            scannedPages[idx]?.Dispose();
            scannedPages[idx] = (Image)originalImages[idx].Clone();
        }

        private void BtnRotate90_Click(object sender, EventArgs e)
        {
            if (lbPages.SelectedIndex < 0) return;
            int idx = lbPages.SelectedIndex;

            pbPreview.Image?.Dispose();
            pbPreview.Image = RotateImage(scannedPages[idx], 90);

            scannedPages[idx]?.Dispose();
            scannedPages[idx] = (Image)pbPreview.Image.Clone();
            tbRotate.Value = 0;
        }

        private static Bitmap RotateImage(Image img, float angle)
        {
            var bmp = new Bitmap(img.Width, img.Height);
            bmp.SetResolution(img.HorizontalResolution, img.VerticalResolution);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.TranslateTransform((float)img.Width / 2, (float)img.Height / 2);
                g.RotateTransform(angle);
                g.TranslateTransform(-(float)img.Width / 2, -(float)img.Height / 2);
                g.DrawImage(img, new Point(0, 0));
            }
            return bmp;
        }

        private void OslobodiStrane()
        {
            foreach (Image i in scannedPages) i?.Dispose();
            foreach (Image i in originalImages) i?.Dispose();
            scannedPages.Clear();
            originalImages.Clear();
            pbPreview.Image?.Dispose();
            pbPreview.Image = null;
        }

        #endregion

        #region Snimanje PDF-a

        // Sve strane u jedan PDF (isti način kao frmSeniranjeDokumenata: strana po veličini slike)
        private byte[] NapraviPdf()
        {
            using (var doc = new PdfSharp.Pdf.PdfDocument())
            {
                foreach (var img in scannedPages)
                {
                    var page = doc.AddPage();
                    page.Width = PdfSharp.Drawing.XUnit.FromPoint(img.Width * 72.0 / img.HorizontalResolution);
                    page.Height = PdfSharp.Drawing.XUnit.FromPoint(img.Height * 72.0 / img.VerticalResolution);

                    using (var gfx = PdfSharp.Drawing.XGraphics.FromPdfPage(page))
                    using (var xImg = PdfSharp.Drawing.XImage.FromGdiPlusImage(img))
                        gfx.DrawImage(xImg, 0, 0, page.Width, page.Height);
                }

                using (var ms = new MemoryStream())
                {
                    doc.Save(ms, false);
                    return ms.ToArray();
                }
            }
        }

        // Sledeći slobodan redni broj za prefiks i uslugu u folderu kontejnera
        private static int SledeciRedniBroj(string folder, string prefiks, int uslugaId)
        {
            string pocetak = prefiks + "_Usluga_" + uslugaId + "_";
            var obrazac = new Regex("^" + Regex.Escape(pocetak) + @"(\d+)\.pdf$", RegexOptions.IgnoreCase);
            int max = 0;
            foreach (string fajl in Directory.GetFiles(folder, pocetak + "*.pdf"))
            {
                Match m = obrazac.Match(Path.GetFileName(fajl));
                int rbr;
                if (m.Success && int.TryParse(m.Groups[1].Value, out rbr) && rbr > max)
                    max = rbr;
            }
            return max + 1;
        }

        private void BtnSnimi_Click(object sender, EventArgs e)
        {
            var tip = cboTipDokumenta.SelectedItem as TipDokumenta;
            if (tip == null)
            {
                MessageBox.Show("Izaberite tip dokumenta.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                cboTipDokumenta.Focus();
                return;
            }
            if (scannedPages.Count == 0)
            {
                MessageBox.Show("Nema skeniranih strana za snimanje.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Cursor = Cursors.WaitCursor;
            string putanja = null;
            try
            {
                string koren = PlatformaBaza.FolderDokumenata();
                // Prijava na deljeni folder (Mreza.Korisnik/Lozinka iz Podešavanja); baca IOException sa porukom za korisnika
                Saobracaj.Administracija.MrezniFolder.Povezi(koren);
                if (!Directory.Exists(koren))
                {
                    Cursor = Cursors.Default;
                    MessageBox.Show("Mrežna lokacija " + koren + " nije dostupna. Dokument nije snimljen.", Text,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string folder = Path.Combine(koren, kontejnerId.ToString());
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                byte[] pdf = NapraviPdf();

                // CreateNew: postojeći fajl se nikad ne prepisuje; ako ga je u međuvremenu neko napravio, uzima se sledeći broj
                int rbr = SledeciRedniBroj(folder, tip.Prefiks, uslugaId);
                for (int pokusaj = 0; ; pokusaj++)
                {
                    string kandidat = Path.Combine(folder, tip.Prefiks + "_Usluga_" + uslugaId + "_" + rbr + ".pdf");
                    FileStream fs;
                    try
                    {
                        fs = new FileStream(kandidat, FileMode.CreateNew, FileAccess.Write);
                    }
                    catch (IOException) when (File.Exists(kandidat) && pokusaj < 100)
                    {
                        rbr++;
                        continue;
                    }

                    putanja = kandidat;
                    using (fs)
                        fs.Write(pdf, 0, pdf.Length);
                    break;
                }
            }
            catch (Exception ex)
            {
                // Delimično upisan fajl se briše da ne ostane neispravan PDF
                if (putanja != null)
                {
                    try { File.Delete(putanja); } catch { }
                }
                Cursor = Cursors.Default;
                MessageBox.Show("Dokument nije snimljen. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Cursor = Cursors.Default;

            // Strane ostaju u listi, kao u frmSeniranjeDokumenata
            MessageBox.Show("Dokument je snimljen: " + Path.GetFileName(putanja) + Environment.NewLine + Path.GetDirectoryName(putanja),
                Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        #endregion
    }
}
