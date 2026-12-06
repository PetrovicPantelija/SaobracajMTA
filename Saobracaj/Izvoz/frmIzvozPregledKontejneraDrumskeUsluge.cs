using Microsoft.Office.Interop.Excel;
using Saobracaj.Drumski;
using Saobracaj.Izvoz;
using Saobracaj.MainLeget.Drumski;
using Saobracaj.Uvoz;
using Syncfusion.GridHelperClasses;
using Syncfusion.Grouping;
using Syncfusion.Windows.Forms.Grid.Grouping;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.Izvoz
{
    public partial class frmIzvozPregledKontejneraDrumskeUsluge: Form
    {
        int nadredjeni = 0;
        int kontejner = 0;
        int StavkaPorudzbineID = 0;
        public frmIzvozPregledKontejneraDrumskeUsluge(int idNadredjeni, int id)
        {
            InitializeComponent();
            nadredjeni = idNadredjeni;
            kontejner = id;
            RefreshGridPoPorudzbini();
        }

        public frmIzvozPregledKontejneraDrumskeUsluge(int Porudzbina)
        {
            InitializeComponent();
            RefreshGrid();
            StavkaPorudzbineID = Porudzbina;
        }

        private void RefreshGrid()
        {

            var select = "";


            if (nadredjeni == 0)
            {
                
                select = "select IzvozVrstaManipulacije.ID as IKID,IzvozVrstaManipulacije.IDNadredjena as KontejnerID, IzvozKonacna.BrojKontejnera, " +
                    " VrstaManipulacije.ID as ManipulacijaID,VrstaManipulacije.Naziv as ManipulacijaNaziv, " +
                     " OrganizacioneJedinice.Naziv as OrganizacionaJedinica,  " +
                    " RadniNalogDrumski.NalogID, CONVERT(varchar,RadniNalogDrumski.DatumKreiranjaNaloga,104) AS KreiranjeNaloga, StatusVozila.Naziv AS StatusVozila, " +
                    " CONVERT(varchar,RadniNalogDrumski.DatumPromeneStatusa,104) AS PromenaStatusa, Automobili.RegBr, IzvozKonacna.Cirada , IzvozKonacna.Scenario " +
                    " from IzvozVrstaManipulacije " +
                    " Inner join VrstaManipulacije on VrstaManipulacije.ID = IzvozVrstaManipulacije.IDVrstaManipulacije " +
                    " inner join OrganizacioneJedinice on OrganizacioneJedinice.ID = IzvozVrstaManipulacije.OrgJed " +
                    // IZV-14: tabela Izvoz nije u upitu (Izvoz.ID je davao SqlException posle formiranja naloga); kao u RefreshGridPoPorudzbini
                    " inner join IzvozKonacna on IzvozVrstaManipulacije.IDNadredjena = IzvozKonacna.ID" +
                    " left join RadniNalogDrumski on IzvozKonacna.ID = RadniNalogDrumski.KontejnerID and IzvozVrstaManipulacije.IDVrstaManipulacije = RadniNalogDrumski.IDVrstaManipulacije AND IzvozVrstaManipulacije.ID = RadniNalogDrumski.UKID " +
                    " left join StatusVozila  ON StatusVozila.ID = RadniNalogDrumski.Status " +
                    " left join Automobili ON RadniNalogDrumski.KamionID = Automobili.ID " +
                    " where  IzvozKonacna.ID = " + kontejner + " and OrganizacioneJedinice.Naziv = 'Drumski prevoz' order by IzvozVrstaManipulacije.ID";

            }
            else
            {
                select = "select  IzvozKonacnaVrstaManipulacije.ID as IKID, IzvozKonacnaVrstaManipulacije.IDNadredjena as KontejnerID, IzvozKonacna.BrojKontejnera, " +
                    " VrstaManipulacije.ID as ManipulacijaID,VrstaManipulacije.Naziv as ManipulacijaNaziv, " +
                    " OrganizacioneJedinice.Naziv as OrganizacionaJedinica,  " +
                    " RadniNalogDrumski.NalogID, CONVERT(varchar,RadniNalogDrumski.DatumKreiranjaNaloga,104) AS KreiranjeNaloga, StatusVozila.Naziv AS StatusVozila," +
                    " CONVERT(varchar,RadniNalogDrumski.DatumPromeneStatusa,104) AS PromenaStatusa, Automobili.RegBr,  IzvozKonacna.Cirada, IzvozKonacna.Scenario  " +
                    " from IzvozKonacnaVrstaManipulacije " +
                    " Inner join VrstaManipulacije on VrstaManipulacije.ID = IzvozKonacnaVrstaManipulacije.IDVrstaManipulacije" +
                    " inner join OrganizacioneJedinice on OrganizacioneJedinice.ID = IzvozKonacnaVrstaManipulacije.OrgJed " +
                    " inner join IzvozKonacna on IzvozKonacnaVrstaManipulacije.IDNadredjena = IzvozKonacna.ID  " +
                    " left join RadniNalogDrumski on IzvozKonacna.ID = RadniNalogDrumski.KontejnerID and IzvozKonacnaVrstaManipulacije.IDVrstaManipulacije = RadniNalogDrumski.IDVrstaManipulacije AND IzvozKonacnaVrstaManipulacije.ID = RadniNalogDrumski.UKID " +
                    " left join StatusVozila  ON StatusVozila.ID = RadniNalogDrumski.Status " +
                    " left join Automobili ON RadniNalogDrumski.KamionID = Automobili.ID" +
                      " where IzvozKonacna.IDNadredjena = " + nadredjeni + " and OrganizacioneJedinice.Naziv = 'Drumski prevoz' order by IzvozKonacnaVrstaManipulacije.ID";
            }

            var s_connection = Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new System.Data.DataSet();
            dataAdapter.Fill(ds);
            // dataGridView1.ReadOnly = true;
            gridGroupingControl1.DataSource = ds.Tables[0];
            gridGroupingControl1.ShowGroupDropArea = true;
            this.gridGroupingControl1.TopLevelGroupOptions.ShowFilterBar = true;
            foreach (GridColumnDescriptor column in this.gridGroupingControl1.TableDescriptor.Columns)
            {
                column.AllowFilter = true;
            }

            GridDynamicFilter dynamicFilter = new GridDynamicFilter();

            //Wiring the Dynamic Filter to GridGroupingControl
            dynamicFilter.WireGrid(this.gridGroupingControl1);
        }

        private void RefreshGridPoPorudzbini()
        {

            var select = "";


            if (nadredjeni == 0)
            {

                select = "select IzvozVrstaManipulacije.ID as IKID,IzvozVrstaManipulacije.IDNadredjena as KontejnerID, IzvozKonacna.BrojKontejnera, " +
                    " VrstaManipulacije.ID as ManipulacijaID,VrstaManipulacije.Naziv as ManipulacijaNaziv, " +
                     " OrganizacioneJedinice.Naziv as OrganizacionaJedinica,  " +
                    " RadniNalogDrumski.NalogID, CONVERT(varchar,RadniNalogDrumski.DatumKreiranjaNaloga,104) AS KreiranjeNaloga, StatusVozila.Naziv AS StatusVozila, " +
                    " CONVERT(varchar,RadniNalogDrumski.DatumPromeneStatusa,104) AS PromenaStatusa, Automobili.RegBr, IzvozKonacna.Cirada, IzvozKonacna.Scenario  " +
                    " from IzvozVrstaManipulacije " +
                    " Inner join VrstaManipulacije on VrstaManipulacije.ID = IzvozVrstaManipulacije.IDVrstaManipulacije " +
                    " inner join OrganizacioneJedinice on OrganizacioneJedinice.ID = IzvozVrstaManipulacije.OrgJed " +
                    " inner join IzvozKonacna on IzvozVrstaManipulacije.IDNadredjena = IzvozKonacna.ID" +
                    " left join RadniNalogDrumski on IzvozKonacna.ID = RadniNalogDrumski.KontejnerID and IzvozVrstaManipulacije.IDVrstaManipulacije = RadniNalogDrumski.IDVrstaManipulacije AND IzvozVrstaManipulacije.ID = RadniNalogDrumski.UKID " +
                    " left join StatusVozila  ON StatusVozila.ID = RadniNalogDrumski.Status " +
                    " left join Automobili ON RadniNalogDrumski.KamionID = Automobili.ID " +
                    " where  IzvozKonacna.ID = " + kontejner + " and OrganizacioneJedinice.Naziv = 'Drumski prevoz' order by IzvozVrstaManipulacije.ID";

            }
            else
            {
                select = "select  IzvozKonacnaVrstaManipulacije.ID as IKID, IzvozKonacnaVrstaManipulacije.IDNadredjena as KontejnerID, IzvozKonacna.BrojKontejnera, " +
                    " VrstaManipulacije.ID as ManipulacijaID,VrstaManipulacije.Naziv as ManipulacijaNaziv, " +
                    " OrganizacioneJedinice.Naziv as OrganizacionaJedinica,  " +
                    " RadniNalogDrumski.NalogID, CONVERT(varchar,RadniNalogDrumski.DatumKreiranjaNaloga,104) AS KreiranjeNaloga, StatusVozila.Naziv AS StatusVozila," +
                    " CONVERT(varchar,RadniNalogDrumski.DatumPromeneStatusa,104) AS PromenaStatusa, Automobili.RegBr,  IzvozKonacna.Cirada, IzvozKonacna.Scenario  " +
                    " from IzvozKonacnaVrstaManipulacije " +
                    " Inner join VrstaManipulacije on VrstaManipulacije.ID = IzvozKonacnaVrstaManipulacije.IDVrstaManipulacije" +
                    " inner join OrganizacioneJedinice on OrganizacioneJedinice.ID = IzvozKonacnaVrstaManipulacije.OrgJed " +
                    " inner join IzvozKonacna on IzvozKonacnaVrstaManipulacije.IDNadredjena = IzvozKonacna.ID  " +
                    " left join RadniNalogDrumski on IzvozKonacna.ID = RadniNalogDrumski.KontejnerID and IzvozKonacnaVrstaManipulacije.IDVrstaManipulacije = RadniNalogDrumski.IDVrstaManipulacije AND IzvozKonacnaVrstaManipulacije.ID = RadniNalogDrumski.UKID " +
                    " left join StatusVozila  ON StatusVozila.ID = RadniNalogDrumski.Status " +
                    " left join Automobili ON RadniNalogDrumski.KamionID = Automobili.ID" +
                      " where IzvozKonacna.IDNadredjena = " + nadredjeni + " and OrganizacioneJedinice.Naziv = 'Drumski prevoz' order by IzvozKonacnaVrstaManipulacije.ID";
            }

            var s_connection = Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new System.Data.DataSet();
            dataAdapter.Fill(ds);
            // dataGridView1.ReadOnly = true;
            gridGroupingControl1.DataSource = ds.Tables[0];
            gridGroupingControl1.ShowGroupDropArea = true;
            this.gridGroupingControl1.TopLevelGroupOptions.ShowFilterBar = true;
            foreach (GridColumnDescriptor column in this.gridGroupingControl1.TableDescriptor.Columns)
            {
                column.AllowFilter = true;
            }

            GridDynamicFilter dynamicFilter = new GridDynamicFilter();

            //Wiring the Dynamic Filter to GridGroupingControl
            dynamicFilter.WireGrid(this.gridGroupingControl1);
        }

        // LI-08: bez izabranih stavki poruka; greška pri formiranju naloga se prikazuje
        private void button23_Click(object sender, EventArgs e)
        {
            if (this.gridGroupingControl1.Table.SelectedRecords.Count == 0)
            {
                MessageBox.Show("Izaberite stavke.", "Formiranje naloga", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                InsertUvoz isu = new InsertUvoz();
                int uvoz = 0;

                List<(int kontejnerID, int manipulacijaID, int IKID, int Cirada, int Status)> stavke = new List<(int, int, int, int, int)>();

                foreach (SelectedRecord selectedRecord in this.gridGroupingControl1.Table.SelectedRecords)
                {
                    object nalogIdValue = selectedRecord.Record.GetValue("NalogID");
                    if (nalogIdValue != null && nalogIdValue.ToString() != "" && nalogIdValue.ToString() != "0")
                    {
                        MessageBox.Show("Radni nalog se može kreirati samo za stavke koje još nisu dodeljene nalogu.",
                                   "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    int IKID = Convert.ToInt32(selectedRecord.Record.GetValue("IKID"));
                    int kontejnerID = Convert.ToInt32(selectedRecord.Record.GetValue("KontejnerID"));
                    int manipulacijaID = Convert.ToInt32(selectedRecord.Record.GetValue("ManipulacijaID"));
                    int cirada = Convert.ToInt32(selectedRecord.Record.GetValue("Cirada"));
                    int scenario = Convert.ToInt32(selectedRecord.Record.GetValue("Scenario"));
                    stavke.Add((kontejnerID, manipulacijaID, IKID, cirada, scenario));
                }

                isu.KreirajRadniNalogDrumski(stavke, uvoz);
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Radni nalog nije formiran: " + ex.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                int uvoz = 0;
                InsertUvoz isu = new InsertUvoz();
                List<(int kontejnerID, int manipulacijaID, int IKID, int Cirada, int Scenario)> stavkeBezNaloga = new List<(int, int, int, int, int)>();
                HashSet<int> nalogIds = new HashSet<int>();

                foreach (SelectedRecord selectedRecord in this.gridGroupingControl1.Table.SelectedRecords)
                {
                    object nalogIdValue = selectedRecord.Record.GetValue("NalogID");
                    int nalogId = 0;
                    if (nalogIdValue != null && int.TryParse(nalogIdValue.ToString(), out int parsedId))
                    {
                        nalogId = parsedId;
                    }

                    if (nalogId != 0)
                    {
                        nalogIds.Add(nalogId);
                    }
                    else
                    {
                        int IKID = Convert.ToInt32(selectedRecord.Record.GetValue("IKID"));
                        int kontejnerID = Convert.ToInt32(selectedRecord.Record.GetValue("KontejnerID"));
                        int manipulacijaID = Convert.ToInt32(selectedRecord.Record.GetValue("ManipulacijaID"));
                        int cirada = Convert.ToInt32(selectedRecord.Record.GetValue("Cirada"));
                        int scenario = Convert.ToInt32(selectedRecord.Record.GetValue("Scenario"));
                        stavkeBezNaloga.Add((kontejnerID, manipulacijaID, IKID,cirada, scenario ));
                    }
                }

                if (nalogIds.Count > 1)
                {
                    MessageBox.Show("Stavke se mogu dodati samo u jedan nalog. Selektovano je više različitih naloga.",
                                    "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (nalogIds.Count == 1 && stavkeBezNaloga.Count > 0)
                {
                    int nalogId = nalogIds.First();

                    DialogResult result = MessageBox.Show($"Da li želite da dodate stavke u postojeći nalog ID: {nalogId}?",
                                                          "Potvrda", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
               
                    if (result == DialogResult.Yes)
                    {
                        isu.UpdateRadniNalogDrumski(stavkeBezNaloga, nalogId, uvoz);
                        RefreshGrid();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Dopuna naloga nije završena: " + ex.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void frmIzvozPregledKontejneraDrumskeUsluge_Load(object sender, EventArgs e)
        {

        }
    }
}
