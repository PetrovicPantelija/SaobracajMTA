using Saobracaj.Theme;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): prijem kontejnera kamionom (uvoz). Traka i polja kao
    // SavaForme.ZbijenaFormaSaTrakom (Novo / Sačuvaj plavo / Obriši crveno i akcije u jednom redu, polja 9 pt, oznake bez
    // žute pozadine, običnim slovima, tik iznad polja). Polja koja samo prikazuju podatak su samo za čitanje umesto
    // isključenih; dugmad stavke u dva reda kao i do sada, 32 px. Dugmad bez funkcije ostaju narandžasta. Poziva se na
    // kraju konstruktora, posle ChangeTextBox.
    public partial class frmPrijemKontejneraKamionLegetUvoz
    {
        private void PrimeniSava()
        {
            button3.Tag = "danger";
            SavaForme.ZbijenaFormaSaTrakom(this, panelHeader, panel9, panel8, meniHeader, button22, button21, button20,
                button23, button24, button8);
            ThemeHelper.ZameniOznake(this, "RELACIJA L/R/SRB", "Relacija L/R/SRB", "NALOGID", "Nalog ID");
            SavaForme.SamoZaCitanje(txtNapomenaS2, txtBukingBrodar, txtStavka, txtRB, txtKontejnerID, txtNalogID);
            SavaForme.SamoZaCitanje(txtNeto, bttoRobe, bttoKontejnera);
            int y = button2.Top;
            SavaForme.RedDugmadi(button2.Left, y, button2, button1, button3);
            SavaForme.RedDugmadi(button2.Left, y + SavaTheme.ButtonHeight + 6, button4, button9);
        }
    }
}
