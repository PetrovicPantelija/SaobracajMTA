using Saobracaj.Theme;
using System.Windows.Forms;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): radni nalog prijema voza (RN1). Zajednički deo u RadniNalogSava (traka,
    // polja 9 pt, oznake); ovde: ID samo za čitanje, „Dodela polja“ kao obično dugme ispod polja Na polje, podnaslov
    // „Određivanje skladišta za prijem“, oznaka NHM premeštena na stranicu iznad svoje tabele. Poziva se na kraju
    // konstruktora, posle ChangeTextBox.
    public partial class RN1PrijemVoza
    {
        private void PrimeniSava()
        {
            RadniNalogSava.Primeni(this, panelHeader, panel8, panel7, meniHeader, button22, button21, button20,
                button23, button24, button25, button26, button27);
            SavaForme.SamoZaCitanje(txtID);

            label20.Font = SavaTheme.SubtitleFont;   // naslov dela forme, ne oznaka polja
            label20.ForeColor = SavaTheme.Text;
            RadniNalogSava.DugmeIspod(button2, cboNaSkladiste);
            button4.Height = SavaTheme.ButtonHeight;   // Uradi CIR (još bez funkcije)

            // NHM: oznaka je bila na formi, preko stranice; sada na stranici, tik iznad tabele (tabela malo niže)
            tabSplitterPage1.Controls.Add(label41);
            dataGridView3.SetBounds(dataGridView3.Left, txtNapomenaVP.Bottom + label41.Height + 6, dataGridView3.Width,
                tabSplitterPage1.Height - (txtNapomenaVP.Bottom + label41.Height + 6) - 6);
            label41.Location = new System.Drawing.Point(dataGridView3.Left, dataGridView3.Top - label41.Height - 2);
        }
    }
}
