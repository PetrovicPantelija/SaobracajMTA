using Saobracaj.Theme;

namespace Saobracaj.Uvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): zapisnik o nepravilnosti. Traka od 52 px: Sačuvaj (plavo) i Obriši (crveno)
    // sa tekstom umesto ikonica, pa Štampaj; Nalog ID samo za čitanje; oznake tik iznad polja; izveštaj desno ostaje.
    // Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class ZapisnikONepravilnosti
    {
        private void PrimeniSava()
        {
            SavaForme.DugmeSaTekstom(button21, "Sačuvaj", "primary");
            SavaForme.DugmeSaTekstom(button20, "Obriši", "danger");
            ThemeHelper.Apply(this);
            SavaForme.SamoZaCitanje(txtNalogID);
            ThemeHelper.OznakeIznadPolja(this);
            SavaForme.TrakaURed(panelHeader, panel3, button21, button20, button23);

            // polja i oznake na istoj levoj ivici (margina 20 px), polja iste širine
            var parovi = new System.Windows.Forms.Control[,] { { label1, txtNalogID }, { lblKolicinaKontejnera, txtBrojKontejnera },
                { lblVrstaKontejnera, cboVrstaKontejnera }, { label2, txtBrojPlombe }, { label4, txtOstalePlombe }, { label3, txtNapomena } };
            for (int i = 0; i < parovi.GetLength(0); i++)
            {
                parovi[i, 1].Left = 20;
                parovi[i, 0].Left = 20;
                if (parovi[i, 1] != txtNalogID && parovi[i, 1] != txtNapomena)
                    parovi[i, 1].Width = 232;
            }
        }
    }
}
