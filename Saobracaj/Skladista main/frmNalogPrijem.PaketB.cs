using System;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main
{
    // Izveštaj 10 (test SC1–SC5):
    //   nalaz 4: RB naimenovanja se dodeljuje sam (sledeći u predmetu) kad je polje prazno; isti RB dva puta se ne prihvata;
    //   nalaz 6: broj C7 unet bez godine dobija godinu magacinskog predmeta; program to kaže, jer C7 može biti iz ranije godine.
    public partial class frmNalogPrijem
    {
        readonly ToolTip napomenaC7 = new ToolTip { IsBalloon = true, ToolTipTitle = "Godina C7" };

        // poziva se iz InitMagacinskiPredmet
        private void InitPaketB()
        {
            string otkucano = "";   // tekst pre dopune (Leave ga pretvara u CI/C7/broj/godina pre Validating)
            txtSmestajniDokument.Enter += (s, e) => { napomenaC7.Hide(txtSmestajniDokument); otkucano = ""; };
            txtSmestajniDokument.TextChanged += (s, e) =>
            {
                // dopuna iz Leave (oblik CI/C7/broj/godina) ne briše ono što je korisnik otkucao
                if (txtSmestajniDokument.Focused && !Regex.IsMatch(txtSmestajniDokument.Text.Trim(), @"^\d+/C7/\d+/\d{4}$", RegexOptions.IgnoreCase))
                    otkucano = txtSmestajniDokument.Text;
            };
            txtSmestajniDokument.Validating += (s, e) =>
            {
                string unos = (otkucano ?? "").Trim();
                otkucano = "";
                // samo broj (ili C7/broj): godina se dopunjuje, pa se korisnik upozorava
                if (Regex.IsMatch(unos, @"^(?:C7/)?\d+$", RegexOptions.IgnoreCase))
                    napomenaC7.Show("Godina je dopunjena: " + (int)numGodina.Value + ". Za C7 iz druge godine upišite broj/godina, npr. "
                                    + unos.Replace("C7/", "").Replace("c7/", "") + "/" + ((int)numGodina.Value - 1) + ".",
                                    txtSmestajniDokument, 0, txtSmestajniDokument.Height, 6000);
            };
        }

        // prazan RB -> sledeći u predmetu; zauzet RB (drugo naimenovanje istog predmeta) -> poruka
        private bool RBNaimenovanjaUredu(int magacinskiPredmet, int idNaimenovanja, ref int? rb)
        {
            try
            {
                using (var conn = new SqlConnection(connection))
                {
                    conn.Open();
                    if (!rb.HasValue)
                    {
                        using (var cmd = new SqlCommand("SELECT ISNULL(MAX(RB), 0) + 1 FROM dbo.RNCarinskoStavke WHERE IDNadredjena = @MP", conn))
                        {
                            cmd.Parameters.AddWithValue("@MP", magacinskiPredmet);
                            rb = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        return true;
                    }
                    using (var cmd = new SqlCommand(@"SELECT TOP 1 RTRIM(CONVERT(nvarchar(200), Naimenovanje)) FROM dbo.RNCarinskoStavke
                                                      WHERE IDNadredjena = @MP AND RB = @RB AND ID <> @ID", conn))
                    {
                        cmd.Parameters.AddWithValue("@MP", magacinskiPredmet);
                        cmd.Parameters.AddWithValue("@RB", rb.Value);
                        cmd.Parameters.AddWithValue("@ID", idNaimenovanja);
                        object zauzeto = cmd.ExecuteScalar();
                        if (zauzeto == null || zauzeto == DBNull.Value)
                            return true;
                        MessageBox.Show("RB " + rb.Value + " već ima naimenovanje „" + zauzeto + "“ u ovom magacinskom predmetu.\n"
                                        + "Upišite drugi RB ili ostavite polje prazno (sledeći broj).", "RB naimenovanja",
                                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                        txtRBNaimenovanje.Focus();
                        return false;
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("RB naimenovanja nije proveren: " + ex.Message);
                return false;
            }
        }
    }
}
