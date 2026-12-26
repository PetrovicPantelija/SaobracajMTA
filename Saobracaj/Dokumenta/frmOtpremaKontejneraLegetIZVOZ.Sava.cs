using Saobracaj.Theme;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): otprema kontejnera vozom (izvoz). Traka i polja kao
    // SavaForme.ZbijenaFormaSaTrakom (Novo / Sačuvaj plavo / Obriši crveno i akcije u jednom redu, polja 9 pt, oznake bez
    // žute pozadine, običnim slovima, tik iznad polja); dugmad stavke u jednom redu, 32 px. Dugmad bez funkcije ostaju
    // narandžasta. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmOtpremaKontejneraLegetIZVOZ
    {
        private void PrimeniSava()
        {
            button3.Tag = "danger";
            SavaForme.ZbijenaFormaSaTrakom(this, panelHeader, panel9, panel8, meniHeader, button22, button21, button20,
                button23, button24, button10, button11, button7);
            // „NALOG UV ID“ je prepisano iz uvoza; polje se ovde puni iz IzvozKonacnaVrstaManipulacije.ID (izvozna usluga)
            ThemeHelper.ZameniOznake(this, "KONTEJNERID", "Kontejner ID", "NALOG UV ID", "Nalog ID");
            SavaForme.RedDugmadi(button1.Left, button1.Top, button1, button2, button3, button4, button9);
        }
    }
}
