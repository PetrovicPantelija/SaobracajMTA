using System.Windows.Forms;

namespace Saobracaj.Skladista_main.Dokumenta
{
    // Izveštaj 10 (test SC1–SC5), nalaz 17: vrsta prevoza otpreme je bila uvek „Kamion“, jer lista sama bira prvu
    // stavku i ona se snima i kad korisnik ništa ne izabere. Nov nalog počinje sa praznim poljem, a Snimi traži izbor.
    public partial class Otprema
    {
        // poziva Otprema_Load posle učitavanja naloga
        private void PodesiVrstuPrevoza()
        {
            if (txtID.Text.Trim() == "")
                cboTipTransportaOtprema.SelectedIndex = -1;
        }

        // nalaz 16: SQL izraz za nerazdužena koleta magacinskog broja (naimenovanja C7 minus dokumenti razduženja);
        // bez tabele razduženja (Carina_Izlaz_2026_11.sql) svaki MB se smatra nerazduženim
        private string NerazduzenoKoletaMB(string kolonaMB)
        {
            bool imaRazduzenje;
            try
            {
                using (var con = new System.Data.SqlClient.SqlConnection(connection))
                using (var cmd = new System.Data.SqlClient.SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.RNCarinskoRazduzenjeStavka', 'U') IS NULL THEN 0 ELSE 1 END", con))
                {
                    con.Open();
                    imaRazduzenje = System.Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                }
            }
            catch (System.Data.SqlClient.SqlException)
            {
                imaRazduzenje = false;
            }
            if (!imaRazduzenje)
                return "1";
            return @"(Select ISNULL(SUM(n.Koleta), 0) - ISNULL(SUM(rz.Koleta), 0)
	              From RNCarinskoStavke n
	              inner join MagacinskiPredmet mpr on mpr.ID = n.IDNadredjena
	              inner join RadniNalogSkladista r2 on r2.ID = mpr.RN
	              outer apply (Select SUM(rs.Koleta) as Koleta From RNCarinskoRazduzenjeStavka rs Where rs.IDNaimenovanja = n.ID) rz
	              Where r2.MagacinskiBroj = " + kolonaMB + ")";
        }

        private bool VrstaPrevozaIzabrana()
        {
            if (cboTipTransportaOtprema.SelectedValue != null)
                return true;
            MessageBox.Show("Izaberite vrstu prevoznog sredstva otpreme (kamion, kontejner, vagon).");
            cboTipTransportaOtprema.Focus();
            return false;
        }
    }
}
