using Saobracaj.MainLeget.PrijemIOtpremaKamiona;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.Uvoz
{
    // Zadatak 2 (Pregledac-zahtevi.md): unos dodatne usluge iz Pregledača za jedan kontejner izvoza.
    // Ostaju kontejner, izbor usluge, napomena i „Sačuvaj promenu“; količina je uvek 1.
    // Upis (IzvozKonacnaVrstaManipulacije, RadniNalogInterni, RadniNalogInterniPotvrda) je u PregledacBaza.DodajDodatnuUslugu.
    // Desno su sve dodatne usluge kontejnera. Ostali pozivi forme (bez ovog konstruktora) rade kao ranije.
    public partial class frmDodatneUsluge
    {
        int pregledacKontID;          // IzvozKonacna.ID; 0 = forma nije otvorena iz Pregledača
        string pregledacKontejner = "";

        public frmDodatneUsluge(int kontID, string brojKontejnera)
        {
            InitializeComponent();
            pregledacKontID = kontID;
            pregledacKontejner = brojKontejnera ?? "";
            ChangeTextBox();
            PrimeniSava();   // redizajn Sava (frmDodatneUsluge.Sava.cs)
        }

        // Poziva se iz frmDodatneUsluge_Load, posle punjenja liste usluga
        private void PripremiPregledac()
        {
            Text = "Dodatne usluge, kontejner " + pregledacKontejner;

            foreach (Control c in new Control[] { chkIzvoz, chkUvoz, chkDodatne, button3, label15, cboBukingPrijema,
                txtBrojOsnov, txtKonkretnaMan, txtNalogID, chkUvozniPosao, button2, button1,
                lblKolicina1, lblKolicina2, lblJM, lblJM2, num1, num2, chkPotvrdiUradjen })
                c.Visible = false;

            num1.Value = 1;
            txtkontejner.Text = pregledacKontejner;
            txtkontejner.ReadOnly = true;
            txtkontejner.TabStop = false;
            txtkontejner.BackColor = Saobracaj.Theme.SavaTheme.Surface;

            // Raspored bez skrivenih polja: kontejner, usluga, napomena, Sačuvaj promenu
            int y = 20;
            Rasporedi(label1, txtkontejner, ref y);
            Rasporedi(label2, cboUsluga, ref y);
            Rasporedi(label31, txtNapomena, ref y);
            button4.Location = new Point(txtNapomena.Left, y);

            OsveziUslugePregledac();
        }

        private static void Rasporedi(Label oznaka, Control polje, ref int y)
        {
            oznaka.Location = new Point(polje.Left, y);
            polje.Top = y + oznaka.Height + 4;
            y = polje.Bottom + 16;
        }

        private void OsveziUslugePregledac()
        {
            try
            {
                gridGroupingControl1.DataSource = null;
                gridGroupingControl1.DataSource = PregledacBaza.DodatneUsluge(pregledacKontID);
                gridGroupingControl1.TableDescriptor.VisibleColumns.Remove("KonkretaIDUsluge");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Dodate usluge nisu učitane: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Sačuvaj promenu u režimu Pregledača
        private void SacuvajPregledac()
        {
            if (cboUsluga.SelectedValue == null)
            {
                MessageBox.Show("Izaberite dodatnu uslugu.", "Sačuvaj promenu", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                PregledacBaza.DodajDodatnuUslugu(pregledacKontID, pregledacKontejner, Convert.ToInt32(cboUsluga.SelectedValue), txtNapomena.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Usluga nije upisana. " + ex.Message, "Sačuvaj promenu", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            txtNapomena.Text = "";
            OsveziUslugePregledac();
            MessageBox.Show("Dodatna usluga „" + cboUsluga.Text + "“ je upisana za kontejner " + pregledacKontejner + ".",
                "Sačuvaj promenu", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
