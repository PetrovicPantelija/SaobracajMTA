namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): radni nalog prijema platforme (RN4). Zajednički deo u RadniNalogSava (traka,
    // polja 9 pt, oznake); „Dodela polja“ je obično dugme ispod polja Na polje. Poziva se na kraju konstruktora,
    // posle ChangeTextBox.
    public partial class RN4PrijemPlatforme
    {
        private void PrimeniSava()
        {
            RadniNalogSava.Primeni(this, panelHeader, panel8, panel7, meniHeader, button22, button21, button20,
                button24, button25, button3, button4);
            chkVizuelniZavrsen.Text = "Vizuelni završen";
            chkVizuelniZavrsen.Left = chkVizuelni.Right + 12;   // na 9 pt su se kvačice preklapale
            RadniNalogSava.DugmeIspod(button2, cboNaSklad);
        }
    }
}
