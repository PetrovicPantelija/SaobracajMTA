using Syncfusion.Grouping;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main
{
    // Izvor naimenovanja (27.12.2026): pošiljka, tj. kontejner, vagon ili kamion sa naloga iz kog naimenovanje stiže;
    // isto kao kolona Izvor na stavkama prijemnice (Dokumenta\Prijemnica.Izvor.cs). Bira se iz liste transportnih
    // jedinica naloga (tabela iz dugmeta Tabela, i pre snimanja naloga) i vozila sa naloga, ili se upisuje kao tekst.
    // Čuva se broj (tekst), ne ID, jer nalog pri Snimi ponovo upisuje kontejnere. Procedure Insert/UpdateCarinskoStavke
    // ne znaju za kolonu, pa se izvor upisuje posebnim UPDATE-om posle njih. Kolona postoji tek posle skripte
    // Skladista main\Carina_NaimenovanjeIzvor_2026_12.sql; do tada se polje i kolona ne prikazuju, a Napomena ostaje gde je bila.
    public partial class frmNalogPrijem
    {
        const int IzvorDuzina = 50;
        Label lblIzvorNaimenovanja;
        ComboBox cboIzvorNaimenovanja;
        bool? imaIzvorNaimenovanja;

        private bool ImaIzvorNaimenovanja
        {
            get
            {
                if (!imaIzvorNaimenovanja.HasValue)
                {
                    try
                    {
                        using (var conn = new SqlConnection(connection))
                        using (var cmd = new SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.RNCarinskoStavke', 'Izvor') IS NULL THEN 0 ELSE 1 END", conn))
                        {
                            conn.Open();
                            imaIzvorNaimenovanja = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                        }
                    }
                    catch
                    {
                        imaIzvorNaimenovanja = false;
                    }
                }
                return imaIzvorNaimenovanja.Value;
            }
        }

        // deo upita VratiCarinskeStavke, ispred Napomene
        private string IzvorUUpitu
        {
            get { return ImaIzvorNaimenovanja ? "   RNCarinskoStavke.Izvor AS [Izvor], " : ""; }
        }

        // Poziva InitMagacinskiPredmet (pre InitRaspored i PrimeniSava): Izvor dobija mesto Napomene u gornjem redu,
        // a Napomena prelazi ispod njega, u red sa Bruto, Neto i PDV. Širina prati Napomenu, koju PoravnajDugmadTarife
        // menja tek u PrimeniSava; visina i red Napomene prate polje PDV posle promene fonta.
        private void InitIzvorNaimenovanja()
        {
            if (!ImaIzvorNaimenovanja)
                return;

            var panel = txtNapomenaE.Parent;
            lblIzvorNaimenovanja = new Label
            {
                Text = "IZVOR",
                AutoSize = true,
                Font = label42.Font,
                ForeColor = label42.ForeColor,
                Location = label42.Location
            };
            cboIzvorNaimenovanja = new ComboBox
            {
                Name = "cboIzvorNaimenovanja",
                DropDownStyle = ComboBoxStyle.DropDown,
                MaxLength = IzvorDuzina,
                Font = txtNapomenaE.Font,
                Location = txtNapomenaE.Location,
                Width = txtNapomenaE.Width,
                TabIndex = txtNapomenaE.TabIndex
            };
            txtNapomenaE.TabIndex = cboIzvorNaimenovanja.TabIndex + 1;
            new ToolTip().SetToolTip(cboIzvorNaimenovanja,
                "Pošiljka: kontejner, vagon ili kamion sa naloga iz kog stiže ovo naimenovanje.\n" +
                "Lista su transportne jedinice naloga (dugme Tabela) i vozilo; može se upisati i broj kog nema na listi.");
            cboIzvorNaimenovanja.DropDown += (s, e) => NapuniIzvoreNaimenovanja();
            cboIzvorNaimenovanja.Leave += (s, e) => cboIzvorNaimenovanja.Text = SkratiIzvor(cboIzvorNaimenovanja.Text);
            panel.Controls.Add(lblIzvorNaimenovanja);
            panel.Controls.Add(cboIzvorNaimenovanja);

            label42.Top = label43.Top;
            Action napomenaUDonjiRed = () =>
            {
                txtNapomenaE.Top = txtPDV.Top;
                txtNapomenaE.Height = txtPDV.Height;
            };
            napomenaUDonjiRed();
            txtPDV.LocationChanged += (s, e) => napomenaUDonjiRed();
            txtPDV.SizeChanged += (s, e) => napomenaUDonjiRed();
            txtNapomenaE.SizeChanged += (s, e) => cboIzvorNaimenovanja.Width = txtNapomenaE.Width;
            txtNapomenaE.LocationChanged += (s, e) => cboIzvorNaimenovanja.Left = txtNapomenaE.Left;
        }

        // transportne jedinice sa naloga (i nesnimljene izmene tabele) i vozilo; uneti broj kog nema na listi ostaje u polju
        private void NapuniIzvoreNaimenovanja()
        {
            var lista = new List<string>();
            foreach (var k in kontejneriLista)
                DodajIzvor(lista, k.Broj);
            DodajIzvor(lista, VoziloNaloga());

            string tekst = cboIzvorNaimenovanja.Text;
            cboIzvorNaimenovanja.BeginUpdate();
            cboIzvorNaimenovanja.Items.Clear();
            cboIzvorNaimenovanja.Items.AddRange(lista.Cast<object>().ToArray());
            cboIzvorNaimenovanja.EndUpdate();
            cboIzvorNaimenovanja.Text = tekst;
        }

        private string VoziloNaloga()
        {
            if (!int.TryParse(txtID.Text, out int id) || id <= 0)
                return "";
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand("SELECT RTRIM(CONVERT(nvarchar(100), VoziloPrijem)) FROM dbo.RadniNalogSkladista WHERE ID = @ID", conn))
                {
                    cmd.Parameters.AddWithValue("@ID", id);
                    conn.Open();
                    return Convert.ToString(cmd.ExecuteScalar());
                }
            }
            catch
            {
                return "";   // lista ostaje bez vozila
            }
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

        // klik ili dvoklik na red naimenovanja
        private void PrikaziIzvorNaimenovanja(Record zapis)
        {
            if (cboIzvorNaimenovanja == null)
                return;
            string izvor = "";
            try
            {
                izvor = Convert.ToString(zapis.GetValue("Izvor"));
            }
            catch
            {
                // tabela učitana pre skripte: bez kolone Izvor
            }
            cboIzvorNaimenovanja.Text = izvor;
        }

        private void IsprazniIzvorNaimenovanja()
        {
            if (cboIzvorNaimenovanja != null)
                cboIzvorNaimenovanja.Text = "";
        }

        // posle InsertCarinskoStavke (idNaimenovanja = 0: procedura ne vraća ID, a novo naimenovanje ima najveći ID u predmetu,
        // jer je ID = MAX + 1) ili UpdateCarinskoStavke
        private void SnimiIzvorNaimenovanja(int idNaimenovanja, int magacinskiPredmet)
        {
            if (cboIzvorNaimenovanja == null)
                return;
            string izvor = SkratiIzvor(cboIzvorNaimenovanja.Text);
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand(@"UPDATE dbo.RNCarinskoStavke SET Izvor = @Izvor
                                                  WHERE ID = CASE WHEN @ID > 0 THEN @ID
                                                                  ELSE (SELECT MAX(ID) FROM dbo.RNCarinskoStavke WHERE IDNadredjena = @MP) END", conn))
                {
                    cmd.Parameters.Add("@Izvor", SqlDbType.NVarChar, IzvorDuzina).Value = izvor == "" ? (object)DBNull.Value : izvor;
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = idNaimenovanja;
                    cmd.Parameters.Add("@MP", SqlDbType.Int).Value = magacinskiPredmet;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Naimenovanje je snimljeno, ali izvor nije: " + ex.Message + "\n\nIzaberite naimenovanje i ponovo kliknite Izmeni.",
                    "Izvor", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
