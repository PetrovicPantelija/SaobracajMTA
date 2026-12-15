using Saobracaj.Theme;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Zadatak 1 (ZadatakPlatforma.docx): Platforma -> Potvrdi kapiju. Za izabranu uslugu:
    // potvrda kapije (postojeća radnja Platforme), poništavanje kapije (samo dok pregled nije započet)
    // i evidencija o izmeni vozila (Dodaj, Štampaj).
    public class frmKapijaPlatforma : Form
    {
        readonly int komNalID;   // RadniNalogInterni.ID (KomNalID na Platformi)
        readonly int kontID;     // KontID na Platformi; za izvozni nalog IzvozKonacna.ID
        readonly string brojKontejnera;
        readonly bool izvozni;
        readonly Action potvrdiKapiju;

        Button btnPotvrdi, btnPonisti, btnDodaj, btnStampaj;
        DataGridView dgvIzmene;
        Label lblNaslov, lblVozilo;

        // Platforma treba ponovo da učita naloge (poništena kapija ili izmenjeno vozilo)
        public bool TrebaOsveziti { get; private set; }

        public frmKapijaPlatforma(int komNalID, int kontID, string brojKontejnera, bool izvozni, Action potvrdiKapiju)
        {
            this.komNalID = komNalID;
            this.kontID = kontID;
            this.brojKontejnera = (brojKontejnera ?? "").Trim();
            this.izvozni = izvozni;
            this.potvrdiKapiju = potvrdiKapiju;

            Text = "Kapija";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(860, 560);
            MinimumSize = new Size(760, 480);
            Font = new Font("Segoe UI", 9f);
            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
                Icon = Saobracaj.Properties.Resources.LegetIconPNG;
            else
                ShowIcon = false;
            ShowInTaskbar = false;

            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            foreach (Label l in odeljci)
            {
                l.Font = SavaTheme.SubtitleFont;
                l.ForeColor = SavaTheme.Text;
            }
            Load += (s, e) => OsveziIzmene();
        }

        readonly System.Collections.Generic.List<Label> odeljci = new System.Collections.Generic.List<Label>();

        // Naziv odeljka levo od dugmadi (font se postavlja posle ThemeHelper.Apply)
        private Label Oznaka(string tekst, int y)
        {
            var l = new Label { Text = tekst, AutoSize = true, Location = new Point(20, y + 6) };
            odeljci.Add(l);
            return l;
        }

        private static Button Dugme(string tekst, string tag, int x, int y)
        {
            return new Button { Text = tekst, Tag = tag, Height = 32, Width = 150, Location = new Point(x, y) };
        }

        private void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            lblNaslov = new Label { AutoSize = true };
            lblNaslov.Text = "Usluga " + komNalID + (brojKontejnera == "" ? "" : ", kontejner " + brojKontejnera);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            lblNaslov.Location = new Point(20, 10);   // posle Toolbar: padding trake pomera kontrole dodate pre njega

            var sadrzaj = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 20) };
            const int x = 280;

            // Potvrda kapije: postojeća radnja Platforme
            sadrzaj.Controls.Add(Oznaka("Potvrda kapije", 16));
            btnPotvrdi = Dugme("Potvrdi kapiju", "primary", x, 16);
            sadrzaj.Controls.Add(btnPotvrdi);

            // Poništi kapiju
            sadrzaj.Controls.Add(Oznaka("Poništi kapiju", 68));
            btnPonisti = Dugme("Poništi kapiju", "danger", x, 68);
            sadrzaj.Controls.Add(btnPonisti);
            sadrzaj.Controls.Add(new Label
            {
                Text = "Samo ako pregled nije urađen: pregledač nije počeo, nema nepravilnosti, CIR-a, dodatnih usluga ni fotografija kontejnera.",
                AutoSize = true,
                MaximumSize = new Size(380, 0),
                Location = new Point(x + 162, 68)
            });

            // Evidencija o izmeni vozila
            sadrzaj.Controls.Add(Oznaka("Evidencija o izmeni vozila", 128));
            btnDodaj = Dugme("Dodaj", null, x, 128);
            btnStampaj = Dugme("Štampaj", null, x + 158, 128);
            sadrzaj.Controls.Add(btnDodaj);
            sadrzaj.Controls.Add(btnStampaj);
            lblVozilo = new Label { AutoSize = true, MaximumSize = new Size(220, 0), Location = new Point(x + 320, 128) };
            sadrzaj.Controls.Add(lblVozilo);

            dgvIzmene = new DataGridView
            {
                Location = new Point(20, 176),
                Size = new Size(800, 300),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells,
                RowHeadersVisible = false
            };
            sadrzaj.Controls.Add(dgvIzmene);
            sadrzaj.Resize += (s, e) => dgvIzmene.Size = new Size(sadrzaj.ClientSize.Width - 40, sadrzaj.ClientSize.Height - dgvIzmene.Top - 20);

            Controls.Add(sadrzaj);
            Controls.Add(traka);

            btnPotvrdi.Click += (s, e) => PotvrdiKapiju();
            btnPonisti.Click += (s, e) => PonistiKapiju();
            btnDodaj.Click += (s, e) => DodajIzmenu();
            btnStampaj.Click += (s, e) => StampajIzmenu();
        }

        // Podaci vozila su u IzvozKonacna, pa evidencija postoji samo za izvozne naloge
        private void OsveziIzmene()
        {
            if (!izvozni)
            {
                btnDodaj.Enabled = false;
                btnStampaj.Enabled = false;
                dgvIzmene.Visible = false;
                lblVozilo.Text = "Evidencija o izmeni vozila je dostupna samo za izvozne naloge.";
                return;
            }

            try
            {
                dgvIzmene.DataSource = PlatformaBaza.IzmeneVozila(komNalID);
                lblVozilo.Text = dgvIzmene.Rows.Count == 0 ? "Za uslugu nema evidencije o izmeni vozila." : "";
            }
            catch (Exception ex)
            {
                dgvIzmene.DataSource = null;
                lblVozilo.Text = "Evidencije nisu učitane: " + ex.Message;
            }
            btnStampaj.Enabled = dgvIzmene.Rows.Count > 0;
        }

        // Postojeća radnja Platforme (PromeniStatusKapija i istorija kontejnera); Platforma posle nje sama osvežava naloge
        private void PotvrdiKapiju()
        {
            try
            {
                potvrdiKapiju();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kapija nije potvrđena. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Close();
        }

        private void Odbij(string razlog)
        {
            MessageBox.Show(razlog + Environment.NewLine + Environment.NewLine + "Kapija nije poništena.", "Poništi kapiju",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void PonistiKapiju()
        {
            Cursor = Cursors.WaitCursor;
            string razlog;
            try
            {
                // Provere 1-4: pregledač, nepravilnosti, CIR, dodatne usluge
                razlog = PlatformaBaza.RazlogIzBaze(komNalID, kontID, izvozni);

                // Provera 5: fotografije pregledača; nedostupna lokacija ne dozvoljava poništavanje
                if (razlog == null)
                {
                    try
                    {
                        string slika = PlatformaBaza.PrvaFotografija(kontID);
                        if (slika != null)
                            razlog = "Za kontejner postoje fotografije pregledača (" + slika + ").";
                    }
                    catch (Exception ex)
                    {
                        razlog = "Fotografije kontejnera nije moguće proveriti: " + ex.Message;
                    }
                }
            }
            catch (Exception ex)
            {
                razlog = "Provera nije izvršena: " + ex.Message;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            if (razlog != null)
            {
                Odbij(razlog);
                return;
            }

            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Pregled za uslugu " + komNalID + " nije započet. Da li želite da poništite kapiju?", "Poništi kapiju"))
                return;

            try
            {
                PlatformaBaza.PonistiKapiju(komNalID, kontID, izvozni);
            }
            catch (InvalidOperationException ex)
            {
                // Pregled je počeo između provere i potvrde
                Odbij(ex.Message);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kapija nije poništena. " + ex.Message, "Poništi kapiju", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show("Kapija je poništena za uslugu " + komNalID + ".", "Poništi kapiju", MessageBoxButtons.OK, MessageBoxIcon.Information);
            TrebaOsveziti = true;
            Close();
        }

        private void DodajIzmenu()
        {
            using (var frm = new frmIzmenaVozila(kontID, komNalID, brojKontejnera))
            {
                if (frm.ShowDialog(this) != DialogResult.OK)
                    return;
            }
            TrebaOsveziti = true;
            OsveziIzmene();
        }

        private void StampajIzmenu()
        {
            if (dgvIzmene.CurrentRow == null)
            {
                MessageBox.Show("Izaberite evidenciju u tabeli.", Text);
                return;
            }
            int id = Convert.ToInt32(dgvIzmene.CurrentRow.Cells["Evidencija broj"].Value);
            try
            {
                PregledacIzvestaji.OtvoriProzor(this, "Evidencija o izmeni vozila " + id, PlatformaBaza.IzvestajIzmeneVozila,
                    PlatformaBaza.IzvestajIzmene(id, kontID));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Štampaj", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
