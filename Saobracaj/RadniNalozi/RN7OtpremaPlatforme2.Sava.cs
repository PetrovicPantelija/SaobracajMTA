using Saobracaj.Theme;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): radni nalog otpreme platforme za brodara (RN7). Zajednički deo u RadniNalogSava
    // (traka, polja 9 pt, oznake); ID samo za čitanje. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class RN7OtpremaPlatforme2
    {
        private void PrimeniSava()
        {
            RadniNalogSava.Primeni(this, panelHeader, panel8, panel7, meniHeader, button22, button21, button20,
                button24, button4, button1);
            SavaForme.SamoZaCitanje(txtID);
            chkZavrsen.Text = "Završen";
            // srednja kolona: na 9 pt su oznake Nalog ID i Kamion zalazile 1 px u polje iznad sebe
            foreach (System.Windows.Forms.Control c in new System.Windows.Forms.Control[] { label19, txtNalogID, label2, txtKamion, label5, txtOtpremaID })
                c.Top += 4;
            label2.Top += 4;
            txtKamion.Top += 4;
            label5.Top += 8;
            txtOtpremaID.Top += 8;
        }
    }
}
