using Saobracaj.Theme;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): otprema kontejnera kamionom (uvoz). Traka i polja kao
    // SavaForme.ZbijenaFormaSaTrakom (Novo / Sačuvaj plavo / Obriši crveno i akcije u jednom redu, polja 9 pt, oznake bez
    // žute pozadine, običnim slovima, tik iznad polja). Polja koja samo prikazuju podatak su samo za čitanje umesto
    // isključenih. Drugo dugme „Promeni“ menja podatke u modulu Uvoz, pa se zove „Promeni u uvozu“ (bilo crvenkasto);
    // dugmad stavke u jednom redu, 32 px; „Mapa skladišta“ je obično dugme. Poziva se na kraju konstruktora, posle
    // ChangeTextBox.
    public partial class frmOtpremaKontejneraUvozKamion
    {
        private void PrimeniSava()
        {
            button3.Tag = "danger";
            button8.Text = "Promeni u uvozu";
            button8.BackColor = System.Drawing.SystemColors.Control;
            button7.Text = "Mapa skladišta";
            SavaForme.ZbijenaFormaSaTrakom(this, panelHeader, panel9, panel8, meniHeader, button22, button21, button20,
                button23, button24, button10, button11);
            ThemeHelper.ZameniOznake(this, "ST", "Stavka");
            SavaForme.SamoZaCitanje(txtBukingBrodar, txtStavka, txtRB, textBox1, txtKontejnerID, txtNapomenaS2, txtNalogID);
            SavaForme.SamoZaCitanje(txtNeto, bttoRobe, bttoKontejnera);
            int y = button1.Top;
            SavaForme.RedDugmadi(button8.Left, y, button8);
            SavaForme.RedDugmadi(button1.Left, y, button1, button2, button3, button4, button9);
            SavaForme.RedDugmadi(button7.Left, button7.Top, button7);
        }
    }
}
