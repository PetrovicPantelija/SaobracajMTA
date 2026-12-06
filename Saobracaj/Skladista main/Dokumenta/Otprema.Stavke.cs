using System;
using System.Data;
using System.Data.SqlClient;

namespace Saobracaj.Skladista_main.Dokumenta
{
    // OSK-01: stavke otpreme se brišu i ponovo upisuju u jednoj transakciji, pa greška u sredini
    // vraća stavke kakve su bile pre snimanja.
    // Procedura InsertRnCarinskoSkladisteOtpremaStavkePom nema parametar za broj naloga. Zato se nove
    // stavke upisuju sa privremenom oznakom u Napomeni i u istoj transakciji vežu za nalog (IDNadredjena).
    // OSK-05: na isti način svaka stavka dobija ID stavke prijemnice (IDStavkePrijemnice).
    public partial class Otprema
    {
        private bool SnimiStavkeOtpreme(int rn, out string greska)
        {
            greska = "";
            // kratka oznaka, da stane i u kratku kolonu Napomena
            string oznaka = "~" + Guid.NewGuid().ToString("N").Substring(0, 7);
            InsertSkladista ins = new InsertSkladista();

            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    using (SqlCommand cmd = new SqlCommand("Delete From RNCarinskoSkladisteOtpremaStavkePom Where IDNadredjena = @RN", conn, tran))
                    {
                        cmd.Parameters.Add("@RN", SqlDbType.Int).Value = rn;
                        cmd.ExecuteNonQuery();
                    }

                    // OSK-05: posle svakog upisa red dobija ID stavke prijemnice (procedura nema taj parametar).
                    // Red bez stavke privremeno dobija -1, da ga sledeći upis ne bi uzeo; na kraju postaje NULL.
                    bool imaKolonu = StavkaPrijemnice.ImaKolonu(connection);
                    foreach (var i in list)
                    {
                        ins.InsertOtpremaStavke(i.RB, i.NHM, i.Naziv, i.Naimenovanje, i.JM, i.Koleta, i.Bruto, i.Vrednost, i.Valuta, i.Pozicija, i.Paleta, i.VrstaPalete, i.PDV, i.Carina, i.Neto,
                            oznaka, Korisnik, i.Prijemnica > 0 ? i.Prijemnica : PrijemnicaID, conn, tran);

                        if (imaKolonu)
                        {
                            using (SqlCommand cmd = new SqlCommand("Update RNCarinskoSkladisteOtpremaStavkePom Set IDStavkePrijemnice = @S Where Napomena = @Oznaka And IDStavkePrijemnice Is Null", conn, tran))
                            {
                                cmd.Parameters.Add("@S", SqlDbType.Int).Value = i.IDSkladisneStavke > 0 ? i.IDSkladisneStavke : -1;
                                cmd.Parameters.Add("@Oznaka", SqlDbType.NVarChar, 20).Value = oznaka;
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }

                    int vezano;
                    using (SqlCommand cmd = new SqlCommand("Update RNCarinskoSkladisteOtpremaStavkePom Set IDNadredjena = @RN, Napomena = ''"
                        + (imaKolonu ? ", IDStavkePrijemnice = NULLIF(IDStavkePrijemnice, -1)" : "") + " Where Napomena = @Oznaka", conn, tran))
                    {
                        cmd.Parameters.Add("@RN", SqlDbType.Int).Value = rn;
                        cmd.Parameters.Add("@Oznaka", SqlDbType.NVarChar, 20).Value = oznaka;
                        vezano = cmd.ExecuteNonQuery();
                    }
                    if (vezano != list.Count)
                    {
                        throw new Exception("Za nalog " + rn + " je upisano " + vezano + " od " + list.Count + " stavki. Proveriti proceduru InsertRnCarinskoSkladisteOtpremaStavkePom (kolona Napomena).");
                    }

                    tran.Commit();
                    return true;
                }
                catch (Exception ex)
                {
                    try { tran.Rollback(); } catch { }
                    greska = ex.Message;
                    return false;
                }
            }
        }
    }
}
