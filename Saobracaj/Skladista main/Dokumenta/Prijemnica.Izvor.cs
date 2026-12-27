using Syncfusion.Windows.Forms.Grid.Grouping;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace Saobracaj.Skladista_main.Dokumenta
{
    // Kolona Izvor stavke (27.12.2026): kontejner, vagon ili kamion sa naloga za prijem iz kog je roba (do sada se
    // upisivao u Napomenu). Bira se iz liste: transportne jedinice naloga (RNCarinskoKontejner, za stare naloge zbirni
    // tekst Broj kontejnera) i vozilo sa naloga; kad nalog nema nijednu, broj se upisuje kao tekst.
    // Čuva se broj (tekst), ne ID, jer nalog pri Snimi ponovo upisuje kontejnere. Kolona postoji u bazi tek posle
    // skripte Skladista main\Carina_PrijemnicaIzvor_2026_12.sql; do tada se ne prikazuje i ne snima.
    public partial class Prijemnica
    {
        const int IzvorDuzina = 50;
        bool? imaIzvor;

        private bool ImaIzvor
        {
            get
            {
                if (!imaIzvor.HasValue)
                {
                    try
                    {
                        using (var conn = new SqlConnection(connection))
                        using (var cmd = new SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.RNCarinskoPrijemnicaStavke', 'Izvor') IS NULL THEN 0 ELSE 1 END", conn))
                        {
                            conn.Open();
                            imaIzvor = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                        }
                    }
                    catch
                    {
                        imaIzvor = false;
                    }
                }
                return imaIzvor.Value;
            }
        }

        // transportne jedinice i vozilo sa naloga za prijem
        private List<string> IzvoriNaloga()
        {
            var lista = new List<string>();
            try
            {
                foreach (var k in UcitajKontejnereNaloga())
                    DodajIzvor(lista, k.Broj);
            }
            catch
            {
                // bez tabele kontejnera: samo vozilo
            }
            DodajIzvor(lista, txtVoziloPrijem.Text);
            return lista;
        }

        private static void DodajIzvor(List<string> lista, string broj)
        {
            broj = SkratiIzvor(broj);
            if (broj != "" && !lista.Contains(broj, StringComparer.OrdinalIgnoreCase))
                lista.Add(broj);
        }

        private static string SkratiIzvor(string izvor)
        {
            izvor = (izvor ?? "").Trim();
            return izvor.Length > IzvorDuzina ? izvor.Substring(0, IzvorDuzina) : izvor;
        }

        // poziva PodesiGridZaUnos; lista kad nalog ima transportne jedinice ili vozilo, inače tekst
        private void PodesiKolonuIzvor(GridTableDescriptor td)
        {
            if (td.Columns.IndexOf("Izvor") < 0)
                return;
            td.Columns["Izvor"].HeaderText = "Izvor";

            var naNalogu = IzvoriNaloga();
            if (naNalogu.Count == 0)
            {
                td.Columns["Izvor"].Appearance.AnyRecordFieldCell.CellType = "TextBox";
                return;
            }

            var dt = new DataTable();
            dt.Columns.Add("Broj", typeof(string));
            dt.Rows.Add("");   // bez izvora
            var izbor = new List<string>(naNalogu);
            foreach (var s in list)
                DodajIzvor(izbor, s.Izvor);   // izvor koga na nalogu više nema ostaje vidljiv
            foreach (var b in izbor)
                dt.Rows.Add(b);
            Lista(td, "Izvor", "Izvor", dt, "Broj", "Broj");
        }

        private static object IzvorZaBazu(string izvor)
        {
            izvor = SkratiIzvor(izvor);
            return izvor == "" ? (object)DBNull.Value : izvor;
        }

        // posle upisa stavke po ID-u (SnimiStavku, sp_PrijemnicaStavka_Snimi), u istoj transakciji
        private void SnimiIzvor(SqlConnection conn, SqlTransaction tran, PrijemnicaStavke s)
        {
            if (!ImaIzvor)
                return;
            using (var cmd = new SqlCommand("UPDATE dbo.RNCarinskoPrijemnicaStavke SET Izvor = @Izvor WHERE ID = @ID", conn, tran))
            {
                cmd.Parameters.Add("@Izvor", SqlDbType.NVarChar, IzvorDuzina).Value = IzvorZaBazu(s.Izvor);
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = s.ID;
                cmd.ExecuteNonQuery();
            }
        }

        #region Dodela paleta (tačka 6)

        // Stavka sa izvorom u dodeli paleta nudi samo taj izvor (kontejner, vagon ili kamion) i on je predlog;
        // prazan red kontejnera dobija izvor. Stavka bez izvora nudi sve kontejnere naloga kao ranije (RAZ-09).

        private string IzvorStavke(int idStavke)
        {
            if (!ImaIzvor)
                return "";
            var s = list.FirstOrDefault(x => x.ID == idStavke);
            return s == null ? "" : SkratiIzvor(s.Izvor);
        }

        // poziva PrikaziPaleteIzabranih pre predloga; "" = sve sa naloga
        private void PonudiIzvorZaPalete(string izvor)
        {
            if (izvor != "")
                PonudiKontejnere(new List<string> { izvor }, false);
            else
                PonudiKontejnere(kontejneriZaPalete, true);
        }

        private string KontejnerIliIzvor(string kontejner, int idStavke)
        {
            kontejner = (kontejner ?? "").Trim();
            return kontejner != "" ? kontejner : IzvorStavke(idStavke);
        }

        #endregion

        // tok bez packing liste: stavke se brišu i upisuju procedurom koja ne vraća ID, pa se izvor vezuje po RB
        private void SnimiIzvorePoRB(SqlConnection conn, SqlTransaction tran, int idPrijemnice)
        {
            if (!ImaIzvor)
                return;
            foreach (var s in list.Where(x => SkratiIzvor(x.Izvor) != ""))
                using (var cmd = new SqlCommand("UPDATE dbo.RNCarinskoPrijemnicaStavke SET Izvor = @Izvor WHERE IDNadredjena = @P AND RB = @RB", conn, tran))
                {
                    cmd.Parameters.Add("@Izvor", SqlDbType.NVarChar, IzvorDuzina).Value = IzvorZaBazu(s.Izvor);
                    cmd.Parameters.Add("@P", SqlDbType.Int).Value = idPrijemnice;
                    cmd.Parameters.Add("@RB", SqlDbType.Int).Value = s.RB;
                    cmd.ExecuteNonQuery();
                }
        }
    }
}
