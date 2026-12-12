using Saobracaj.Theme;
using Saobracaj.Zeleznicki.Podaci;
using Saobracaj.Zeleznicki.Pravila;
using System;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Zeleznicki.Forme
{
    // Telegrami (Amtegra ZelTelegramiHome, 100): zatvori i upozorenja na pruzi ili između stanica, sa važenjem i dnevnim prozorom.
    // Prilozi (PDF i drugo) idu u folder Dokumenta firme (Config.cs), podfolder Zeleznicki\Telegrami\<ID>; u bazi je putanja.
    public class frmZelTelegrami : ZelSifarnikForma
    {
        const long NajveciPrilog = 10 * 1024 * 1024;   // kao Amtegra
        ListBox lstPrilozi;
        Button btnDodajPrilog, btnOtvoriPrilog;
        ComboBox cboPrikaz;

        public frmZelTelegrami() : base(ZelSifarnici.Telegrami())
        {
            // Izbor prikaza iznad spiska
            GornjiDeoSpiska.Controls.Add(new Label { Text = "Prikaz", AutoSize = true, Location = new Point(360, 9) });
            cboPrikaz = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(410, 5), Width = 150 };
            cboPrikaz.Items.AddRange(new object[] { "Aktivni", "Važe danas", "Zatvori", "Upozorenja", "Svi" });
            cboPrikaz.SelectedIndex = 0;
            cboPrikaz.SelectedIndexChanged += (s, e) => { Opis.UpitSpiska = Upit(cboPrikaz.SelectedIndex); OsveziSpisak(); };
            GornjiDeoSpiska.Controls.Add(cboPrikaz);
            Opis.UpitSpiska = Upit(0);

            // Prilozi ispod polja
            int y = DnoUnosa + 8, x = 20, w = DesnaIvicaUnosa - x;
            UnosPanel.Controls.Add(new Label { Text = "Prilozi telegrama", AutoSize = true, Location = new Point(x, y), Font = SavaTheme.SubtitleFont });
            lstPrilozi = new ListBox { Location = new Point(x, y + 26), Size = new Size(w, 80), IntegralHeight = false, DisplayMember = "Naziv", ValueMember = "ID" };
            btnDodajPrilog = new Button { Text = "Dodaj prilog", Height = 32, Location = new Point(x, y + 114) };
            btnOtvoriPrilog = new Button { Text = "Otvori prilog", Height = 32 };
            UnosPanel.Controls.AddRange(new Control[] { lstPrilozi, btnDodajPrilog, btnOtvoriPrilog });
            ThemeHelper.Apply(UnosPanel);
            ThemeHelper.SirinaPoTekstu(btnDodajPrilog); ThemeHelper.SirinaPoTekstu(btnOtvoriPrilog);
            btnOtvoriPrilog.Location = new Point(btnDodajPrilog.Right + 8, btnDodajPrilog.Top);
            btnDodajPrilog.Click += (s, e) => DodajPrilog();
            btnOtvoriPrilog.Click += (s, e) => OtvoriPrilog();
            lstPrilozi.DoubleClick += (s, e) => OtvoriPrilog();

            // Predlog vrste iz koloseka (Amtegra VrstaIzKoloseka)
            var kolosek = Opis.Polja.First(p => p.Kolona == "Kolosek").Kontrola;
            var vrsta = (ComboBox)Opis.Polja.First(p => p.Kolona == "Vrsta").Kontrola;
            kolosek.TextChanged += (s, e) =>
            {
                if (!kolosek.Enabled || kolosek.Text.Trim() == "") return;
                string predlog = ZelTelegramiPravila.VrstaIzKoloseka(kolosek.Text);
                vrsta.SelectedItem = vrsta.Items.Cast<ZelIzbor>().FirstOrDefault(i => i.Vrednost == predlog);
            };
        }

        static string Upit(int prikaz)
        {
            string uslov;
            switch (prikaz)
            {
                case 0: uslov = "WHERE t.isActive = 1 AND (t.VaziDo IS NULL OR t.VaziDo >= SYSDATETIME())"; break;
                case 1: uslov = "WHERE t.isActive = 1 AND t.VaziOd < DATEADD(day, 1, CAST(CAST(SYSDATETIME() AS date) AS datetime2)) AND (t.VaziDo IS NULL OR t.VaziDo >= CAST(CAST(SYSDATETIME() AS date) AS datetime2))"; break;
                case 2: uslov = "WHERE t.Vrsta = N'ZATVOR'"; break;
                case 3: uslov = "WHERE t.Vrsta = N'UPOZORENJE'"; break;
                default: uslov = ""; break;
            }
            return "SELECT t.ID, t.Broj, CASE t.Vrsta WHEN N'ZATVOR' THEN N'Zatvor' ELSE N'Upozorenje' END AS Vrsta, "
                + "CASE WHEN so.Naziv IS NULL THEN ISNULL(t.PrugaOznaka, N'') ELSE ISNULL(t.PrugaOznaka + N': ', N'') + so.Naziv "
                + "+ CASE WHEN sd.Naziv IS NULL OR t.DoStaniceID = t.OdStaniceID THEN N'' ELSE N' – ' + sd.Naziv END END AS Mesto, "
                + "t.Kolosek, t.VaziOd AS [Važi od], t.VaziDo AS [Važi do], "
                + "CASE WHEN t.TrajeOd IS NULL THEN N'' ELSE LEFT(CONVERT(nvarchar(8), t.TrajeOd, 108), 5) + N'–' + LEFT(CONVERT(nvarchar(8), t.TrajeDo, 108), 5) END AS [Dnevni prozor], "
                + "(SELECT COUNT(*) FROM dbo.ZelTelegramiPrilozi p WHERE p.TelegramID = t.ID) AS Prilozi, t.isActive AS Aktivan "
                + "FROM dbo.ZelTelegrami t LEFT JOIN dbo.ZelStanice so ON so.ID = t.OdStaniceID LEFT JOIN dbo.ZelStanice sd ON sd.ID = t.DoStaniceID "
                + uslov + " ORDER BY t.ID DESC";
        }

        protected override void Prikazan(int? id)
        {
            if (lstPrilozi == null) return;
            lstPrilozi.DataSource = null;
            btnDodajPrilog.Enabled = id.HasValue;
            btnOtvoriPrilog.Enabled = false;
            if (!id.HasValue) return;
            try
            {
                var dt = ZelDb.Tabela("SELECT ID, Naziv, FajlPutanja FROM dbo.ZelTelegramiPrilozi WHERE TelegramID = @T ORDER BY ID DESC",
                    ZelDb.Param("@T", SqlDbType.Int, id.Value));
                lstPrilozi.DataSource = dt;
                lstPrilozi.DisplayMember = "Naziv";
                lstPrilozi.ValueMember = "ID";
                btnOtvoriPrilog.Enabled = dt.Rows.Count > 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Prilozi nisu učitani: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Folder priloga: Dokumenta firme (Config.cs) \ Zeleznicki \ Telegrami \ <ID telegrama>
        static string FolderPriloga(int telegramID)
        {
            var c = ConfigManager.GetCompanyConfiguration(Saobracaj.Sifarnici.frmLogovanje.company);
            if (c == null || string.IsNullOrWhiteSpace(c.Dokumenta))
                throw new InvalidOperationException("Za firmu nije podešen folder Dokumenta (Config.cs).");
            Saobracaj.Administracija.MrezniFolder.Povezi(c.Dokumenta);
            return Path.Combine(c.Dokumenta, "Zeleznicki", "Telegrami", telegramID.ToString());
        }

        private void DodajPrilog()
        {
            if (!TekuciID.HasValue) return;
            using (var dlg = new OpenFileDialog { Title = "Prilog telegrama", Filter = "PDF (*.pdf)|*.pdf|Svi fajlovi (*.*)|*.*" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var info = new FileInfo(dlg.FileName);
                    if (info.Length > NajveciPrilog)
                    {
                        MessageBox.Show("Prilog je veći od 10 MB.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    string folder = FolderPriloga(TekuciID.Value);
                    Directory.CreateDirectory(folder);
                    string naziv = info.Name.Length > 200 ? info.Name.Substring(0, 200) : info.Name;
                    string cilj = Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + info.Name);
                    File.Copy(dlg.FileName, cilj, false);
                    try
                    {
                        ZelDb.Izvrsi("INSERT INTO dbo.ZelTelegramiPrilozi (TelegramID, FajlPutanja, Naziv, CreatedBy) VALUES (@T, @P, @N, @K)",
                            ZelDb.Param("@T", SqlDbType.Int, TekuciID.Value), ZelDb.Param("@P", SqlDbType.NVarChar, cilj),
                            ZelDb.Param("@N", SqlDbType.NVarChar, naziv), ZelDb.Param("@K", SqlDbType.NVarChar, ZelDb.Korisnik));
                    }
                    catch
                    {
                        try { File.Delete(cilj); } catch { }   // bez reda u bazi fajl ne ostaje u folderu
                        throw;
                    }
                    Prikazan(TekuciID);
                    OsveziSpisak();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Prilog nije dodat: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void OtvoriPrilog()
        {
            var red = lstPrilozi.SelectedItem as DataRowView;
            if (red == null) return;
            string putanja = Convert.ToString(red["FajlPutanja"]);
            try
            {
                if (putanja.StartsWith(@"\\")) Saobracaj.Administracija.MrezniFolder.Povezi(putanja);
                if (!File.Exists(putanja))
                {
                    MessageBox.Show("Fajl priloga ne postoji: " + putanja, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Process.Start(new ProcessStartInfo(putanja) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Prilog nije otvoren: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
