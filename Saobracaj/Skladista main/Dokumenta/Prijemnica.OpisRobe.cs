using System;

namespace Saobracaj.Skladista_main.Dokumenta
{
    // Opis robe se deli sa nalogom za prijem (OpisRobeNaloga.cs): prijemnica nema svoju kolonu za njega, pa se izmena ovde
    // upisuje na nalog i njegov magacinski predmet. Polje je u dizajneru zaključano (Enabled = false), ovde se otključava.
    // Snima se samo kad je promenjen na ovoj formi, da Snimi ne vrati stari opis preko izmene sa naloga. Kad se forma
    // ponovo prikaže, opis koji ovde nije menjan osvežava se iz baze.
    public partial class Prijemnica
    {
        private string opisRobeUcitan = "";

        // poziva se iz PreuzmiIzNaloga (Prijemnica.IzNaloga.cs)
        private void PoveziOpisRobe()
        {
            txtVrstaRobe.Enabled = true;
            txtVrstaRobe.MaxLength = OpisRobeNaloga.MaxDuzina;
            VisibleChanged += (s, e) => { if (Visible) OsveziOpisRobe(); };
            Activated += (s, e) => OsveziOpisRobe();
            UcitajOpisRobe();
        }

        private void UcitajOpisRobe()
        {
            txtVrstaRobe.Text = opisRobeUcitan = OpisRobeNaloga.Ucitaj(connection, RN);
        }

        // poziva se iz Snimi (button24_Click), posle upisa prijemnice
        private void SnimiOpisRobe()
        {
            string opis = txtVrstaRobe.Text.Trim();
            if (RN <= 0 || opis == opisRobeUcitan)
                return;
            OpisRobeNaloga.Snimi(connection, RN, opis);
            opisRobeUcitan = opis;
        }

        private void OsveziOpisRobe()
        {
            if (RN <= 0 || txtVrstaRobe.Text.Trim() != opisRobeUcitan)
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
