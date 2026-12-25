using Saobracaj.Theme;
using System.Windows.Forms;

namespace Saobracaj.Kapija
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): unos dolaska kamiona na kapiju. Traka od 52 px sa dugmadima sa tekstom umesto
    // okruglih ikonica (Novo, Sačuvaj plavo, Obriši crveno); polja u dve kolone kao i do sada, oznaka tik iznad polja i
    // poravnata sa njegovom levom ivicom. Traka postoji samo za Leget (ChangeTextBox je za ostale firme sakriva, pa se
    // tada ne pomera ništa). Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmKamionDetalji
    {
        private void PrimeniSava()
        {
            SavaForme.DugmeSaTekstom(button22, "Novo", null);
            SavaForme.DugmeSaTekstom(button21, "Sačuvaj", "primary");
            SavaForme.DugmeSaTekstom(button20, "Obriši", "danger");

            // ID samo prikazuje broj zapisa: ReadOnly umesto isključenog polja (tekst čitljiv, pozadina radne površine);
            // Novo (button22_Click) ga ponovo isključuje, pa se odmah vraća na ReadOnly
            txtID.ReadOnly = true;
            txtID.TabStop = false;
            txtID.Enabled = true;
            txtID.EnabledChanged += (s, e) => { if (!txtID.Enabled) txtID.Enabled = true; };

            ThemeHelper.Apply(this);
            SavaForme.TrakaURed(panelHeader, panel3, button22, button21, button20);

            // leva kolona: datumi su bili pomereni za 1 px; desna kolona: Status za 1 px
            int levo = txtVozac.Left, desno = txtRegistarskiBroj.Left;
            foreach (Control c in new Control[] { txtID, dtpDatum, txtKontakt, dtpZakazaniDatumDolaska, dtpDatumOdlaska })
                c.Left = levo;
            foreach (Control c in new Control[] { cboStatus, txtKontaktUFirmi, txtRazlogDolaska })
                c.Left = desno;
            cboStatus.Width = txtRegistarskiBroj.Width;

            Oznaka(label1, txtID);
            Oznaka(label2, dtpDatum);
            Oznaka(lblVozac, txtVozac);
            Oznaka(label11, txtKontakt);
            Oznaka(label3, dtpZakazaniDatumDolaska);
            Oznaka(label4, dtpDatumOdlaska);
            Oznaka(label5, cboStatus);
            Oznaka(label10, txtRegistarskiBroj);
            Oznaka(label6, txtKontaktUFirmi);
            Oznaka(label12, txtRazlogDolaska);
        }

        // Oznaka iznad polja: ista leva ivica, 2 px iznad gornje ivice polja
        private static void Oznaka(Label oznaka, Control polje)
        {
            oznaka.AutoSize = true;
            oznaka.Left = polje.Left;
            oznaka.Top = polje.Top - oznaka.Height - 2;
        }
    }
}
