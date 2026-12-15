using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Zadatak 1.3 (ZadatakPlatforma.docx): evidencija o izmeni vozila, Dodaj.
    // Polja su popunjena aktuelnim podacima iz IzvozKonacna; Snimi upisuje prethodne vrednosti
    // u RadniNalogInterniNoviVozac i nove u IzvozKonacna (jedna transakcija, PlatformaBaza.SnimiIzmenuVozila).
    public class frmIzmenaVozila : Form
    {
        readonly int kontID;     // IzvozKonacna.ID
        readonly int komNalID;   // RadniNalogInterni.ID (usluga)
        VoziloVrednosti stare;

        TextBox txtVozac, txtVozilo, txtBrojLK, txtBrojTelefona;
        Button btnSnimi, btnOdustani;

        public frmIzmenaVozila(int kontID, int komNalID, string brojKontejnera)
        {
            this.kontID = kontID;
            this.komNalID = komNalID;

            Text = "Izmena vozila, usluga " + komNalID + (string.IsNullOrWhiteSpace(brojKontejnera) ? "" : ", kontejner " + brojKontejnera.Trim());
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(380, 350);

            NapraviKontrole();
            ThemeHelper.Apply(this);
            Load += Form_Load;
        }

        private TextBox Polje(string oznaka, int y)
        {
            Controls.Add(new Label { Text = oznaka, AutoSize = true, Location = new Point(20, y) });
            var t = new TextBox { Location = new Point(20, y + 24), Width = 340 };
            Controls.Add(t);
            return t;
        }

        private void NapraviKontrole()
        {
            txtVozac = Polje("Vozač", 20);
            txtVozilo = Polje("Vozilo", 80);
            txtBrojLK = Polje("Broj lične karte", 140);
            txtBrojTelefona = Polje("Broj telefona", 200);

            btnSnimi = new Button { Text = "Snimi", Tag = "primary", Size = new Size(110, 32), Location = new Point(132, 296) };
            btnOdustani = new Button { Text = "Odustani", Size = new Size(110, 32), Location = new Point(250, 296), DialogResult = DialogResult.Cancel };
            Controls.Add(btnSnimi);
            Controls.Add(btnOdustani);
            CancelButton = btnOdustani;

            btnSnimi.Click += (s, e) => Snimi();
        }

        private void Form_Load(object sender, EventArgs e)
        {
            try
            {
                Dictionary<string, int> duzine = PlatformaBaza.DuzineVozila();
                PostaviDuzinu(txtVozac, duzine, "Vozac");
                PostaviDuzinu(txtVozilo, duzine, "Vozilo");
                PostaviDuzinu(txtBrojLK, duzine, "BrojLK");
                PostaviDuzinu(txtBrojTelefona, duzine, "BrojTelefona");

                stare = PlatformaBaza.UcitajVozilo(kontID);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Podaci vozila nisu učitani: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnSnimi.Enabled = false;
                return;
            }

            if (stare == null)
            {
                MessageBox.Show("Kontejner " + kontID + " nije pronađen u izvozu.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                btnSnimi.Enabled = false;
                return;
            }

            txtVozac.Text = Convert.ToString(stare.Vozac).Trim();
            txtVozilo.Text = Convert.ToString(stare.Vozilo).Trim();
            txtBrojLK.Text = Convert.ToString(stare.BrojLK).Trim();
            txtBrojTelefona.Text = Convert.ToString(stare.BrojTelefona).Trim();
        }

        private static void PostaviDuzinu(TextBox t, Dictionary<string, int> duzine, string kolona)
        {
            int d;
            if (duzine.TryGetValue(kolona, out d) && d > 0)
                t.MaxLength = d;
        }

        // Nova vrednost polja: nepromenjen tekst zadržava staru vrednost (i NULL), prazno polje je NULL
        private static object Nova(string tekst, object stara)
        {
            string t = (tekst ?? "").Trim();
            string s = stara == null || stara == DBNull.Value ? "" : Convert.ToString(stara).Trim();
            if (t == s)
                return stara ?? DBNull.Value;
            return t == "" ? (object)DBNull.Value : t;
        }

        private void Snimi()
        {
            if (stare == null)
                return;

            var nove = new VoziloVrednosti
            {
                Vozac = Nova(txtVozac.Text, stare.Vozac),
                Vozilo = Nova(txtVozilo.Text, stare.Vozilo),
                BrojLK = Nova(txtBrojLK.Text, stare.BrojLK),
                BrojTelefona = Nova(txtBrojTelefona.Text, stare.BrojTelefona)
            };

            if (nove.IstoKao(stare))
            {
                MessageBox.Show("Podaci vozila nisu promenjeni.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int id;
            try
            {
                id = PlatformaBaza.SnimiIzmenuVozila(kontID, komNalID, stare, nove);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Izmena vozila nije snimljena. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show("Izmena vozila je snimljena, evidencija broj " + id + ".", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
