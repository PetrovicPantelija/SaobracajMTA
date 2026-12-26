using Saobracaj.Theme;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): prijem kontejnera vozom (uvoz). Traka i polja kao SavaForme.ZbijenaFormaSaTrakom
    // (Novo / Sačuvaj plavo / Obriši crveno i akcije u jednom redu, polja 9 pt, oznake bez žute pozadine, običnim slovima,
    // tik iznad polja). Polja koja samo prikazuju podatak su samo za čitanje umesto isključenih; dugmad stavke u jednom
    // redu, 32 px. Dugmad bez funkcije ostaju narandžasta. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmPrijemKontejneraLegetVozUvoz
    {
        private void PrimeniSava()
        {
            button3.Tag = "danger";
            button2.BackColor = System.Drawing.SystemColors.Control;   // bilo crvenkasto; crvena je samo za brisanje
            button12.Text = "Tekuće stanje";
            SavaForme.ZbijenaFormaSaTrakom(this, panelHeader, panel9, panel8, meniHeader, button22, button21, button20,
                button23, button24, button8, button10, button11, button12);
            SavaForme.SamoZaCitanje(txtStavka, txtRB, txtKontejnerID, txtNalogID, txtBukingBrodar, txtNapomenaS2);
            SavaForme.SamoZaCitanje(txtNeto, bttoRobe, bttoKontejnera);
            SavaForme.RedDugmadi(button2.Left, button1.Top, button2, button1, button3, button4, button9);
        }
    }
}
