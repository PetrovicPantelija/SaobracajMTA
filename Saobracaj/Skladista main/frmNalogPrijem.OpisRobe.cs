using System;

namespace Saobracaj.Skladista_main
{
    // Opis robe se deli sa prijemnicom naloga (OpisRobeNaloga.cs). Snima se samo kad je promenjen na ovoj formi, da Snimi
    // ne vrati stari opis preko izmene sa prijemnice. Kad se forma ponovo prikaže (jezičak u glavnom prozoru ili aktiviran
    // prozor), opis koji ovde nije menjan osvežava se iz baze.
    public partial class frmNalogPrijem
    {
        private string opisRobeUcitan = "";

        // poziva se iz Load-a
        private void PoveziOpisRobe()
        {
            txtOpisRobe.MaxLength = OpisRobeNaloga.MaxDuzina;
            UcitajOpisRobe();
            VisibleChanged += (s, e) => { if (Visible) OsveziOpisRobe(); };
            Activated += (s, e) => OsveziOpisRobe();
        }

        private void UcitajOpisRobe()
        {
            int nalogID;
            if (!int.TryParse(txtID.Text, out nalogID) || nalogID <= 0)
                return;
            txtOpisRobe.Text = opisRobeUcitan = OpisRobeNaloga.Ucitaj(connection, nalogID);
        }

        // poziva se iz Snimi, posle upisa naloga
        private void SnimiOpisRobe()
        {
            int nalogID;
            if (!int.TryParse(txtID.Text, out nalogID) || nalogID <= 0)
                return;
            string opis = txtOpisRobe.Text.Trim();
            if (opis == opisRobeUcitan)
                return;
            OpisRobeNaloga.Snimi(connection, nalogID, opis);
            opisRobeUcitan = opis;
        }

        private void OsveziOpisRobe()
        {
            if (txtOpisRobe.Text.Trim() != opisRobeUcitan)
                return;   // korisnik je opis promenio, a nije snimio
            try
            {
                UcitajOpisRobe();
            }
            catch (Exception)
            {
                // samo osvežavanje prikaza; greška veze sa bazom javiće se pri snimanju
            }
        }
    }
}
