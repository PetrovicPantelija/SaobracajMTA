using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Zadatak 2 (ZadatakPlatforma.docx): Platforma -> Radni nalog Vaga. Za izabranu uslugu:
    // radni nalog za vagu (Potvrdi RN Vaga = postojeća radnja Platforme, Štampaj = postojeći VaganjeRpt)
    // i potvrda vaganja (RadniNalogInterniPotvrda.Vaganje = 2).
    public class frmVagaPlatforma : Form
    {
        readonly int komNalID;   // RadniNalogInterni.ID (KomNalID na Platformi)
        readonly int kontID;     // KontID na Platformi; za izvozni nalog IzvozKonacna.ID
        readonly string brojKontejnera;
        readonly bool izvozni;
        readonly Func<int> potvrdiRnVaga;   // vraća broj aktiviranih naloga

        Button btnPotvrdiRn, btnStampaj, btnPotvrdiVaganje;
        Label lblNaslov, lblStatus;
        readonly List<Label> odeljci = new List<Label>();

        // Platforma treba ponovo da učita naloge (potvrđeno vaganje)
        public bool TrebaOsveziti { get; private set; }

        public frmVagaPlatforma(int komNalID, int kontID, string brojKontejnera, bool izvozni, Func<int> potvrdiRnVaga)
        {
            this.komNalID = komNalID;
            this.kontID = kontID;
            this.brojKontejnera = (brojKontejnera ?? "").Trim();
            this.izvozni = izvozni;
            this.potvrdiRnVaga = potvrdiRnVaga;

            Text = "Vaga";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(640, 280);
            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
                Icon = Saobracaj.Properties.Resources.LegetIconPNG;
            else
                ShowIcon = false;

            NapraviKontrole();
            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            foreach (Label l in odeljci)
            {
                l.Font = SavaTheme.SubtitleFont;
                l.ForeColor = SavaTheme.Text;
            }
            Load += (s, e) => OsveziStatus();
        }

        private Label Oznaka(string tekst, int y)
        {
            var l = new Label { Text = tekst, AutoSize = true, Location = new Point(20, y + 6) };
            odeljci.Add(l);
            return l;
        }

        private static Button Dugme(string tekst, string tag, int x, int y)
        {
            return new Button { Text = tekst, Tag = tag, Height = 32, Width = 160, Location = new Point(x, y) };
        }

        private void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            lblNaslov = new Label { AutoSize = true };
            lblNaslov.Text = "Usluga " + komNalID + (brojKontejnera == "" ? "" : ", kontejner " + brojKontejnera);
            traka.Controls.Add(lblNaslov);
            ThemeHelper.Toolbar(traka);
            lblNaslov.Location = new Point(20, 10);   // posle Toolbar: padding trake pomera kontrole dodate pre njega

            var sadrzaj = new Panel { Dock = DockStyle.Fill };
            const int x = 240;

            sadrzaj.Controls.Add(Oznaka("Radni nalog za vagu", 20));
            btnPotvrdiRn = Dugme("Potvrdi RN Vaga", "primary", x, 20);
            btnStampaj = Dugme("Štampaj", null, x + 168, 20);
            sadrzaj.Controls.Add(btnPotvrdiRn);
            sadrzaj.Controls.Add(btnStampaj);

            sadrzaj.Controls.Add(Oznaka("Potvrda vaganja", 76));
            btnPotvrdiVaganje = Dugme("Potvrdi vaganje", null, x, 76);
            sadrzaj.Controls.Add(btnPotvrdiVaganje);

            lblStatus = new Label { AutoSize = true, MaximumSize = new Size(600, 0), Location = new Point(20, 136) };
            sadrzaj.Controls.Add(lblStatus);

            Controls.Add(sadrzaj);
            Controls.Add(traka);

            btnPotvrdiRn.Click += (s, e) => PotvrdiRnVaga();
            btnStampaj.Click += (s, e) => Stampaj();
            btnPotvrdiVaganje.Click += (s, e) => PotvrdiVaganje();
        }

        // RadniNalogInterniPotvrda.Vaganje glavnog naloga: 2 = potvrđeno. Potvrdi RN Vaga (PromeniStatusUslugeVaganje)
        // ovu kolonu ne menja, nego FazaUsluge naloga vaganja, pa se ovde vidi samo da li je vaganje potvrđeno.
        private static string OpisStatusa(int? status)
        {
            if (!status.HasValue)
                return "Usluga nema potvrdu naloga (RadniNalogInterniPotvrda).";
            return status.Value == 2 ? "Vaganje je potvrđeno." : "Vaganje nije potvrđeno.";
        }

        private void OsveziStatus()
        {
            try
            {
                int? status = PlatformaBaza.StatusVaganja(komNalID);
                lblStatus.Text = OpisStatusa(status);
                btnPotvrdiVaganje.Enabled = status.HasValue && status.Value != 2;
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Status vaganja nije učitan: " + ex.Message;
            }
            if (!izvozni)
                lblStatus.Text += Environment.NewLine + "Štampa merenja postoji samo za izvozne naloge.";
            btnStampaj.Enabled = izvozni;
        }

        // Postojeća radnja Platforme (PromeniStatusUslugeVaganje); posle aktiviranja Platforma sama osvežava naloge
        private void PotvrdiRnVaga()
        {
            int aktivirano;
            try
            {
                aktivirano = potvrdiRnVaga();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Radni nalog za vagu nije aktiviran. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (aktivirano > 0)
                Close();
        }

        // Postojeći izveštaj VaganjeRpt.rdlc (forma IzvestajVaganja, kao dugme Štampaj u formi Vaganje)
        private void Stampaj()
        {
            int vaganjeID;
            bool cerada;
            try
            {
                vaganjeID = PlatformaBaza.PoslednjeVaganje(kontID);
                cerada = PlatformaBaza.Cerada(kontID);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Štampaj", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (vaganjeID == 0)
            {
                MessageBox.Show("Za kontejner još nema unetog merenja (forma Vaganje), pa nema šta da se štampa.", "Štampaj",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var frm = new Saobracaj.Izvoz.IzvestajVaganja(vaganjeID, cerada ? 1 : 0);
            frm.Show();
        }

        private void PotvrdiVaganje()
        {
            int? status;
            try
            {
                status = PlatformaBaza.StatusVaganja(komNalID);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Status vaganja nije učitan. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!status.HasValue)
            {
                MessageBox.Show(OpisStatusa(status), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (status.Value == 2)
            {
                MessageBox.Show("Vaganje je već potvrđeno za uslugu " + komNalID + ".", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                OsveziStatus();
                return;
            }
            int izmenjeno;
            try
            {
                izmenjeno = PlatformaBaza.PotvrdiVaganje(komNalID);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Vaganje nije potvrđeno. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (izmenjeno == 0)
            {
                // Potvrđeno u međuvremenu (drugi korisnik)
                MessageBox.Show("Vaganje je već potvrđeno za uslugu " + komNalID + ".", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                OsveziStatus();
                return;
            }

            MessageBox.Show("Vaganje je potvrđeno za uslugu " + komNalID + ".", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            TrebaOsveziti = true;
            Close();
        }
    }
}
