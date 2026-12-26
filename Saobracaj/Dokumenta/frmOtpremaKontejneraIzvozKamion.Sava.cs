using Saobracaj.Theme;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): otprema kontejnera kamionom (izvoz). Traka i polja kao
    // SavaForme.ZbijenaFormaSaTrakom (Novo / Sačuvaj plavo / Obriši crveno i akcije u jednom redu, polja 9 pt, oznake bez
    // žute pozadine, običnim slovima, tik iznad polja). Polja koja samo prikazuju podatak su samo za čitanje umesto
    // isključenih (Šifru kod uključuje, pa ostaje). Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmOtpremaKontejneraIzvozKamion
    {
        private void PrimeniSava()
        {
            button3.Tag = "danger";
            button10.Text = "Radni nalozi brodar";
            button11.Text = "Radni nalog otprema";
            SavaForme.ZbijenaFormaSaTrakom(this, panelHeader, panel9, panel8, meniHeader, button22, button21, button20,
                button23, button24, button10, button11);
            SavaForme.SamoZaCitanje(txtPlaniraniLager, txtPLOMBAVLASN, txtStavka, txtRB, txtKOntejnerID, txtNalogID, txtBukingBrodar);
            SavaForme.SamoZaCitanje(bttoRobeKontejner, bttoRobeFaktura, txtNeto);
        }
    }
}
