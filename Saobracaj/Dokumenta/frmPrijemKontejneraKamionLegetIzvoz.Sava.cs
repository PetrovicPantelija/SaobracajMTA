using Saobracaj.Theme;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): prijem kontejnera kamionom (izvoz). Traka i polja kao
    // SavaForme.ZbijenaFormaSaTrakom (Novo / Sačuvaj plavo / Obriši crveno i akcije u jednom redu, polja 9 pt, oznake bez
    // žute pozadine, običnim slovima, tik iznad polja). Polja koja samo prikazuju podatak (stavka, RB, ID-jevi, težine iz
    // naloga) su samo za čitanje umesto isključenih; dugmad stavke u jednom redu, 32 px. Dugmad bez funkcije ostaju
    // narandžasta. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmPrijemKontejneraKamionLegetIzvoz
    {
        private void PrimeniSava()
        {
            button3.Tag = "danger";
            SavaForme.ZbijenaFormaSaTrakom(this, panelHeader, panel9, panel8, meniHeader, button22, button21, button20,
                button23, button24, button8);
            SavaForme.SamoZaCitanje(txtPLOMBAVLASN, txtBukingBrodar, txtStavka, txtRB, txtKontejnerID, txtNalogID);
            SavaForme.SamoZaCitanje(txtNeto, bttoRobe, bttoKontejnera);
            SavaForme.RedDugmadi(button1.Left, button1.Top, button1, button2, button3, button4, button9);
        }
    }
}
