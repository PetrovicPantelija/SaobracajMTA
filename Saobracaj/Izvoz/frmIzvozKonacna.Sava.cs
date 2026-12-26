using Saobracaj.Theme;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): plan izvoza (konačna). Traka od 52 px sa akcijama plana u jednom redu (obična
    // slova, „neraspoređene“); ikonice Sačuvaj / Obriši su i do sada bile sakrivene u panelu širokom 3 px i ostaju takve.
    // Polja 9 pt (zbijena), oznake bez obojene pozadine, tik iznad polja; Unesi / Izbriši uz HS međunarodni 32 px, Izbriši
    // crveno; stranice i tabele u stilu Sava; meni ostalih firmi sa tekstom. Poziva se na kraju konstruktora, posle
    // ChangeTextBox.
    public partial class frmIzvozKonacna
    {
        private void PrimeniSava()
        {
            button3.Tag = "danger";
            button27.Text = "Dodaj neraspoređene";
            button5.Text = "Vrati u neraspoređene";
            SavaForme.ZbijenaFormaSaTrakom(this, panelHeader, panel3, null, meniHeader, null, null, null,
                button23, button24, button25, button26, button27, button5, button28, button31, button32);
            SavaForme.SamoZaCitanje(txtID, txtNadredjeni, txtUvozniID);   // ID-jevi se samo prikazuju (Enabled = false u Designer-u)
            SavaForme.RedDugmadi(button1.Left, button1.Top, button1, button3);
        }
    }
}
