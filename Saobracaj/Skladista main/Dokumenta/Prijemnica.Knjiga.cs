using System;
using System.Data;
using System.Data.SqlClient;

namespace Saobracaj.Skladista_main.Dokumenta
{
    // Tačka 8 (27.12.2026): Potvrdi prijemnicu upisuje Promet; magacinska knjiga se upisuje kad je i magacinski predmet
    // popunjen, pri potvrdi ili kasnije, posle Snimi (KnjigaPrijemnica.cs, Carina_KnjigaPosebno_2026_12.sql).
    public partial class Prijemnica
    {
        // PotvrdiPrijem; vraća dodatak poruci o magacinskoj knjizi ("" sa starom procedurom, koja upisuje i knjigu)
        private string IzvrsiPotvrduPrijema(int idPrijemnice)
        {
            using (var conn = new SqlConnection(connection))
            using (var cmd = new SqlCommand("PotvrdiPrijem", conn) { CommandType = CommandType.StoredProcedure })
            {
                cmd.Parameters.Add("@Prijemnica", SqlDbType.Int).Value = idPrijemnice;
                CarinaPotvrda.DodajKorisnika(cmd);
                conn.Open();
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read() || dr.FieldCount < 2)
                        return "";
                    return KnjigaPrijemnica.PorukaPoslePotvrde(Convert.ToBoolean(dr["UKnjizi"]), Convert.ToString(dr["Nedostaje"]).Trim());
                }
            }
        }

        // posle Snimi: prijemnica je potvrđena ranije, a broj C7 (ili drugi podatak predmeta) je možda tek sada unet
        private string UpisiUKnjiguPosleSnimanja()
        {
            int nalogID;
            if (!int.TryParse(txtID.Text, out nalogID))
                return "";
            try
            {
                string poruka = KnjigaPrijemnica.UpisiZaNalog(connection, nalogID);
                return poruka == "" ? "" : "\n\n" + poruka;
            }
            catch (Exception ex)
            {
                return "\n\nMagacinska knjiga nije upisana: " + ex.Message;
            }
        }
    }
}
