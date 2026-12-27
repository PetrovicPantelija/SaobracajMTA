using Syncfusion.Windows.Forms.Grid;
using Syncfusion.Windows.Forms.Grid.Grouping;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main
{
    // Neto i bruto naimenovanja (27.12.2026), isto pravilo kao na prijemnici (Dokumenta\Prijemnica.NetoBruto.cs):
    // neto ne sme biti veći od bruto ni na naimenovanju ni ukupno. Dodaj i Izmeni odbijaju takvo naimenovanje, Snimi
    // odbija nalog čiji magacinski predmet ga već ima (stari podaci), a ćelija Neto u tabeli je crvena.
    // Bruto i neto se u tabeli prikazuju na dve decimale; poređenje ide na dve decimale, kao što se unosi.
    public partial class frmNalogPrijem
    {
        const string FormatKg = "N2";
        static readonly Color NetoGreskaPozadina = Color.FromArgb(0xFB, 0xE9, 0xE7);
        static readonly Color NetoGreskaTekst = Color.FromArgb(0xB3, 0x26, 0x1E);
        const string NetoGreskaOpis = "Neto je veći od bruto";

        private static decimal Kg(decimal vrednost)
        {
            return Math.Round(vrednost, 2, MidpointRounding.AwayFromZero);
        }

        private static decimal KgIzBaze(object vrednost)
        {
            return vrednost == null || vrednost == DBNull.Value ? 0m : Convert.ToDecimal(vrednost);
        }

        private void PoveziNetoBruto()
        {
            gridGroupingControl1.QueryCellStyleInfo += GridNaimenovanja_NetoStil;
        }

        // Dodaj i Izmeni: neto i bruto iz polja za unos naimenovanja
        private bool NetoBrutoNaimenovanjaUredu()
        {
            if (Kg(txtNetoE.Value) <= Kg(txtBrutoE.Value))
                return true;
            MessageBox.Show("Neto ne sme biti veći od bruto.\n\nNeto " + txtNetoE.Value.ToString(FormatKg) + " kg, bruto "
                + txtBrutoE.Value.ToString(FormatKg) + " kg.", "Neto i bruto", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtNetoE.Focus();
            return false;
        }

        // Snimi: naimenovanja svih magacinskih predmeta naloga i njihov zbir (koleta, neto i bruto predmeta su zbir naimenovanja).
        // Predmet bez naimenovanja se proverava po poljima samo kad se ona mogu menjati; inače se greška ne bi mogla ispraviti.
        private bool NetoBrutoNalogaUredu()
        {
            if (!GrupeForme.Vidljiva(panelMP))
                return true;

            var greske = new List<string>();
            decimal neto = 0, bruto = 0;
            int broj = 0;
            if (int.TryParse(txtID.Text, out int nalogID) && nalogID > 0)
            {
                try
                {
                    using (var conn = new SqlConnection(connection))
                    using (var cmd = new SqlCommand(@"SELECT s.RB, RTRIM(CONVERT(nvarchar(200), s.Naimenovanje)) AS Naimenovanje, s.Neto, s.Bruto
                                                      FROM dbo.RNCarinskoStavke s
                                                      INNER JOIN dbo.MagacinskiPredmet mp ON mp.ID = s.IDNadredjena
                                                      WHERE mp.RN = @RN
                                                      ORDER BY s.RB, s.ID", conn))
                    {
                        cmd.Parameters.AddWithValue("@RN", nalogID);
                        conn.Open();
                        using (var dr = cmd.ExecuteReader())
                            while (dr.Read())
                            {
                                broj++;
                                decimal n = KgIzBaze(dr["Neto"]), b = KgIzBaze(dr["Bruto"]);
                                neto += n;
                                bruto += b;
                                if (Kg(n) > Kg(b))
                                    greske.Add("RB " + Convert.ToString(dr["RB"]) + (Convert.ToString(dr["Naimenovanje"]) == "" ? "" : " " + dr["Naimenovanje"])
                                        + ": neto " + n.ToString(FormatKg) + " kg, bruto " + b.ToString(FormatKg) + " kg");
                            }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Neto i bruto naimenovanja nisu provereni: " + ex.Message, "Neto i bruto", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return true;   // provera ne sme da zaključa snimanje naloga kad baza ne odgovori na upit
                }
            }
            if (broj == 0)
            {
                if (txtNeto.ReadOnly || txtBruto.ReadOnly)
                    return true;
                neto = txtNeto.Value;
                bruto = txtBruto.Value;
            }

            if (greske.Count == 0 && Kg(neto) <= Kg(bruto))
                return true;

            var poruka = new StringBuilder("Neto ne sme biti veći od bruto. Snimanje nije moguće.\n");
            foreach (var g in greske.Take(15))
                poruka.Append("\n" + g);
            if (greske.Count > 15)
                poruka.Append("\n… i još " + (greske.Count - 15) + " naimenovanja");
            poruka.Append("\n\nUkupno: neto " + neto.ToString(FormatKg) + " kg, bruto " + bruto.ToString(FormatKg) + " kg");
            if (broj > 0)
                poruka.Append("\n\nIspravite naimenovanje (klik na red, pa Izmeni), zatim ponovo Snimi.");
            MessageBox.Show(poruka.ToString(), "Neto i bruto", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void GridNaimenovanja_NetoStil(object sender, GridTableCellStyleInfoEventArgs e)
        {
            var celija = e.TableCellIdentity;
            if (celija.Column == null)
                return;
            if (celija.TableCellType != GridTableCellType.RecordFieldCell && celija.TableCellType != GridTableCellType.AlternateRecordFieldCell)
                return;
            string kolona = celija.Column.Name;
            if (kolona != "Neto" && kolona != "Bruto")
                return;

            e.Style.Format = FormatKg;
            e.Style.HorizontalAlignment = GridHorizontalAlignment.Right;
            if (kolona != "Neto")
                return;

            var zapis = celija.DisplayElement == null ? null : celija.DisplayElement.GetRecord();
            if (zapis == null)
                return;
            try
            {
                if (Kg(KgIzBaze(zapis.GetValue("Neto"))) <= Kg(KgIzBaze(zapis.GetValue("Bruto"))))
                    return;
            }
            catch
            {
                return;
            }
            e.Style.BackColor = NetoGreskaPozadina;
            e.Style.TextColor = NetoGreskaTekst;
            e.Style.CellTipText = NetoGreskaOpis;
        }
    }
}
