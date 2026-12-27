using System;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main
{
    // Tačka 8 (27.12.2026): potvrđena prijemnica ulazi u magacinsku knjigu tek kad je magacinski predmet popunjen
    // (KnjigaPrijemnica.cs). Broj C7 se često unese na nalogu posle potvrde, pa Snimi upisuje knjigu za sve potvrđene,
    // a neupisane prijemnice naloga.
    public partial class frmNalogPrijem
    {
        // poziva se iz Snimi (button24_Click), posle upisa naloga i magacinskog predmeta
        private void UpisiPrijemniceUKnjigu()
        {
            int nalogID;
            if (!int.TryParse(txtID.Text, out nalogID))
                return;
            try
            {
                string poruka = KnjigaPrijemnica.UpisiZaNalog(connection, nalogID);
                if (poruka != "")
                    MessageBox.Show(poruka, "Magacinska knjiga", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Magacinska knjiga nije upisana: " + ex.Message, "Magacinska knjiga", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
