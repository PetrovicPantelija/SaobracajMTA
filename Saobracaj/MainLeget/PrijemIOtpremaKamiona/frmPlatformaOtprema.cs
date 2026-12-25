using PdfSharp.Forms;
using Saobracaj.RadniNalozi;
using Saobracaj.Skladista_main;
using Saobracaj.Uvoz;
using Syncfusion.GridHelperClasses;
using Syncfusion.Grouping;
using Syncfusion.Windows.Forms;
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

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    public partial class frmPlatformaOtprema: Form
    {
        private const string KljucGrid = "PlatformaOtprema";

        public frmPlatformaOtprema()
        {
            InitializeComponent();
            ChangeTextBox();
            PrimeniSava();
        }

        private void ChangeTextBox()
        {

            //  toolStripHeader.BackColor = Color.FromArgb(240, 240, 248);
            //  toolStripHeader.ForeColor = Color.FromArgb(51, 51, 54);



            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                // toolStripHeader.Visible = false;
                //  meniHeader.Visible = false;
                this.BackColor = Color.White;
                this.commandBarController1.Style = Syncfusion.Windows.Forms.VisualStyle.Office2010;
                this.commandBarController1.Office2010Theme = Office2010Theme.Managed;
                this.ControlBox = true;
                this.FormBorderStyle = FormBorderStyle.FixedSingle;
                Office2010Colors.ApplyManagedColors(this, Color.White);
                this.Icon = Saobracaj.Properties.Resources.LegetIconPNG;
                // this.FormBorderStyle = FormBorderStyle.None;
                this.BackColor = Color.White;


                foreach (Control control in this.Controls)
                {
                    if (control is System.Windows.Forms.Button buttons)
                    {

                        buttons.BackColor = Color.FromArgb(90, 199, 249); // Example: Change background color  -- Svetlo plava
                        buttons.ForeColor = Color.White;  //51; 51; 54  - Pozadina Bela
                        buttons.Font = new System.Drawing.Font("Helvetica", 9);  // Example: Change font
                        buttons.FlatStyle = FlatStyle.Flat;
                    }
                }


                foreach (Control control in this.Controls)
                {

                    if (control is System.Windows.Forms.TextBox textBox)
                    {

                        textBox.BackColor = Color.White;// Example: Change background color
                        textBox.ForeColor = Color.FromArgb(51, 51, 54); //Boja slova u kvadratu
                        textBox.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                        // Example: Change font
                    }


                    if (control is System.Windows.Forms.Label label)
                    {
                        // Change properties here
                        label.ForeColor = Color.FromArgb(110, 110, 115); // Example: Change background color
                        label.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);  // Example: Change font

                        // textBox.ReadOnly = true;              // Example: Make text boxes read-only
                    }

                    if (control is DateTimePicker dtp)
                    {
                        dtp.ForeColor = Color.FromArgb(51, 51, 54); // Example: Change background color
                        dtp.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.CheckBox chk)
                    {
                        chk.ForeColor = Color.FromArgb(110, 110, 115); // Example: Change background color
                        chk.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.ListBox lb)
                    {
                        lb.ForeColor = Color.FromArgb(51, 51, 54); // Example: Change background color
                        lb.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.ComboBox cb)
                    {
                        cb.ForeColor = Color.FromArgb(51, 51, 54);
                        cb.BackColor = Color.White;// Example: Change background color
                        cb.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.NumericUpDown nu)
                    {
                        nu.ForeColor = Color.FromArgb(51, 51, 54);
                        nu.BackColor = Color.White;// Example: Change background color
                        nu.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                    }
                }
            }
            else
            {
                // meniHeader.Visible = true;
                this.FormBorderStyle = FormBorderStyle.FixedSingle;
                //  this.BackColor = Color.White;
                // toolStripHeader.Visible = true;
            }
        }

        private void button8_Click(object sender, EventArgs e)
        {
          
        }

        private void button27_Click(object sender, EventArgs e)
        {
            foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
            {
                InsertRadniNalogInterni ir = new InsertRadniNalogInterni();
                ir.PromeniStatusKapija(Convert.ToInt32(selectedRecord.Record.GetValue("KomNalID").ToString()));

                int uslugaID = Convert.ToInt32(selectedRecord.Record.GetValue("KomNalID").ToString());
              //  UpisiLog(uslugaID, "POTVRDI");
            }
            MessageBox.Show("Uspešno potvrđena kapija!");
        }
        private void VratiPodatke()
        {
            var select = "";
            /*
                 select = "  select Distinct RadniNalogInterni.PlanID, UvozKonacna.BrojKontejnera, Scenario.Naziv, 'Uvozni' as OJ from RadniNalogInterni " +
               "  inner join UvozKonacna on RadniNalogInterni.BrojOsnov = UvozKonacna.ID inner join Scenario on UvozKonacna.Scenario = Scenario.ID " +
               "  where Uradjen not in (1, 2) " +
                " union " +
               "  select Distinct RadniNalogInterni.PlanID, IzvozKonacna.BrojKontejnera, Scenario.Naziv , 'Izvozni' as OJ  from RadniNalogInterni " +
               "  inner join IzvozKonacna on RadniNalogInterni.BrojOsnov = IzvozKonacna.ID " +
               "  inner   join Scenario on IzvozKonacna.Scenario = Scenario.ID " +
               "  where Uradjen not in (1, 2)";
            */

            select = "     SELECT RadniNalogInterni.[ID] as KomNalID, RadniNalogInterni.BrojOsnov as KontID," +
            " DatumOtpreme as DatumOtpreme, " +
            "  REgBrKamiona, ImeVozaca, " +
            "  n1.[Datum] ,n1.[Korisnik] ,  RadniNalogInterniPotvrda.KapijaUlaz, RadniNalogInterniPotvrda.Pregledac," +
            " RadniNalogInterniPotvrda.Kalmar, " +
             "  (SELECT  STUFF((SELECT distinct   '/ ' + Cast(ts.BrojKontejnera as nvarchar(20)) " +
             "  FROM OtpremaKontejneraVozStavke ts where n1.ID = ts.IDNadredjenog " +
            "  FOR XML PATH('')), 1, 1, ''  ) As Skupljen)  " +
             "  as Kontejner , OrganizacioneJedinice.Naziv as Modul,  CASE WHEN n1.VrstaKamiona = 0 THEN 'PLATFORMA' ELSE 'CIRADA' END as POREKLO " +
            "  FROM[dbo].[OtpremaKontejnera] as n1 " +
            "  inner join organizacioneJedinice on OrganizacioneJedinice.ID = n1.Poreklo " +
            "  inner join OtpremaKontejneraVozStavke on OtpremaKontejneraVozStavke.IDNadredjenog = n1.ID " +
            "  inner join RadniNalogInterni on RadniNalogInterni.ID = OtpremaKontejneraVozStavke.NalogID " +
            "  inner join RadniNalogInterniPotvrda on RadniNalogInterni.ID = RadniNalogInterniPotvrda.IDNaloga " +
            "  where RadniNalogInterniPotvrda.FazaUsluge = 1 AND RadniNalogInterniPotvrda.DozvolaIzlaz = 0 AND n1.NacinOtpreme = 0 and VrstaKamiona = 0 order by n1.ID desc";
            // ovo ide da bi požuteo
            //"AND ( " +
            //  "(RadniNalogInterniPotvrda.KapijaUlaz >= 1 AND RadniNalogInterniPotvrda.Kalmar = 0) " + 
            //  "OR "+
            //  "(RadniNalogInterniPotvrda.Kalmar = 1 AND RadniNalogInterniPotvrda.Pregledac = 2)" + 
            //") order by n1.ID desc";
            // proveri zasto u PrijemKontejneraVoz za id 304,305,306 vozom = 1 a ne 0 to se odnosi na OtpremaKontejneraVozStavke.IDNadredjenog = 304,305,306 kontejner test scenario2-1
            // where RadniNalogInterniPotvrda.Kamion = 0 and (Pregledac = 1 or Pregledac = 2)  order by n1.ID desc
            var s_connection = Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new DataSet();
            dataAdapter.Fill(ds);
            this.gridGroupingControl2.Table.Records.DeleteAll();

            gridGroupingControl2.DataSource = ds.Tables[0];
            gridGroupingControl2.ShowGroupDropArea = true;
            KoloneGrida.Primeni(gridGroupingControl2, KljucGrid);

            foreach (GridColumnDescriptor column in this.gridGroupingControl2.TableDescriptor.Columns)
            {
                column.AllowFilter = true;
            }


            //GridConditionalFormatDescriptor gcfd3 = new GridConditionalFormatDescriptor();
            //gcfd3.Appearance.AnyRecordFieldCell.BackColor = Color.Yellow;
            //gcfd3.Appearance.AnyRecordFieldCell.TextColor = Color.Black;

            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Clear();

            // Uslov 1: KapijaUlaz >= 1 AND Kalmar = 0
            GridConditionalFormatDescriptor gcfd1 = new GridConditionalFormatDescriptor();
            gcfd1.Appearance.AnyRecordFieldCell.BackColor = Color.Yellow;
            gcfd1.Appearance.AnyRecordFieldCell.TextColor = Color.Black;
            gcfd1.Expression = "[KapijaUlaz] >= 1 AND [Kalmar] = 0";

            // Uslov 2: Kalmar = 1 AND Pregledac = 2
            GridConditionalFormatDescriptor gcfd2 = new GridConditionalFormatDescriptor();
            gcfd2.Appearance.AnyRecordFieldCell.BackColor = Color.Yellow;
            gcfd2.Appearance.AnyRecordFieldCell.TextColor = Color.Black;
            gcfd2.Expression = "[Kalmar] = 1 AND [Pregledac] = 2";

            // Dodavanje oba uslova u Grid
            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Add(gcfd1);
            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Add(gcfd2);

            //gcfd3.Expression = "(RadniNalogInterniPotvrda.KapijaUlaz >= 1 AND RadniNalogInterniPotvrda.Kalmar = 0)  OR (RadniNalogInterniPotvrda.Kalmar = 1 AND RadniNalogInterniPotvrda.Pregledac = 2)";
            //this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Add(gcfd3);

            PoveziExcelFilter();
        }

        // Filter kao u Excel-u (ikonica u zaglavlju kolone). Grid pri svakom novom DataSource pravi kolone iznova,
        // pa se filter povezuje posle učitavanja; prethodno povezivanje se prvo uklanja da se ne gomila.
        private GridExcelFilter gridExcelFilter;

        private void PoveziExcelFilter()
        {
            if (gridExcelFilter != null)
                gridExcelFilter.UnWireGrid(this.gridGroupingControl2);

            // EnableDateFilter: za datumske kolone lista je drvo godina > mesec > dan
            gridExcelFilter = new GridExcelFilter();
            gridExcelFilter.EnableDateFilter = true;
            gridExcelFilter.WireGrid(this.gridGroupingControl2);
        }
        private void button9_Click(object sender, EventArgs e)
        {
            VratiPodatke();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
            {
                InsertRadniNalogInterni ir = new InsertRadniNalogInterni();
                ir.DozvoliIzlaz(Convert.ToInt32(selectedRecord.Record.GetValue("KomNalID").ToString()));

                int uslugaID = Convert.ToInt32(selectedRecord.Record.GetValue("KomNalID").ToString());
                //  UpisiLog(uslugaID, "POTVRDI");
            }
            MessageBox.Show("Uspešno potvrđena dozvola izlaza!");
            VratiPodatke();
        }

        private void gridGroupingControl2_TableControlCellClick(object sender, GridTableControlCellClickEventArgs e)
        {
            try
            {

                // ČISTO REŠENJE: Sinhronizacija i čišćenje selekcije
                if (gridGroupingControl2.Table.CurrentRecord != null)
                {
                    // 1. Prvo čistimo sve stare redove da se ne bi gomilali u memoriji!
                    gridGroupingControl2.Table.SelectedRecords.Clear();

                    // 2. Dodajemo isključivo i samo ovaj trenutno kliknuti red
                    gridGroupingControl2.Table.SelectedRecords.Add(gridGroupingControl2.Table.CurrentRecord);
                }

            }
            catch (Exception ex) { }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
            {
                InsertRadniNalogInterni ir = new InsertRadniNalogInterni();
                ir.ObavljenPregled(Convert.ToInt32(selectedRecord.Record.GetValue("KomNalID").ToString()));

            }
            MessageBox.Show("Uspešno potvrđen pregled!");
        }

        private void button5_Click(object sender, EventArgs e)
        {
            if (this.gridGroupingControl2.Table.SelectedRecords.Count == 0)
            {
                MessageBox.Show("Izaberite nalog u tabeli.");
                return;
            }

            int komNalID = Convert.ToInt32(this.gridGroupingControl2.Table.SelectedRecords[0].Record.GetValue("KomNalID").ToString());
            int OtpremaID = VratiOtpremu(komNalID);
            if (OtpremaID == 0)
            {
                MessageBox.Show("Za nalog " + komNalID + " nije pronađena otprema kamionom.");
                return;
            }

            // Otprema platformom je RN6 (RNOtpremaPlatforme.OtpremaID = zaglavlje otpreme).
            // Kalmar status na otpremi menja dugme Kalmar (PromeniStatusKalmar), ne RN4 metoda prijema.
            Saobracaj.RadniNalozi.frmDodelaSkladista ds = new frmDodelaSkladista(OtpremaID.ToString(), 6);
            ds.Show();
        }

        int VratiOtpremu(int KomNalID)
        {
            int OtpremaID = 0;
            var s_connection = Sifarnici.frmLogovanje.connectionString;
            using (SqlConnection con = new SqlConnection(s_connection))
            using (SqlCommand cmd = new SqlCommand("Select top 1 IDNadredjenog from OtpremaKontejneraVozStavke where NalogID = @NalogID order by ID desc", con))
            {
                cmd.Parameters.AddWithValue("@NalogID", KomNalID);
                con.Open();
                object o = cmd.ExecuteScalar();
                if (o != null && o != DBNull.Value)
                {
                    OtpremaID = Convert.ToInt32(o);
                }
            }
            return OtpremaID;
        }

        private void button6_Click(object sender, EventArgs e)
        {
            foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
            {
                InsertRadniNalogInterni ir = new InsertRadniNalogInterni();
                ir.PromeniStatusKalmar(Convert.ToInt32(selectedRecord.Record.GetValue("KomNalID").ToString()));

            }
            VratiPodatke();
        }

        private void frmPlatformaOtprema_Load(object sender, EventArgs e)
        {
            var meni = KoloneGrida.Ukljuci(gridGroupingControl2, KljucGrid);
            // Tabela se puni pri otvaranju, ne tek na Refresh (isto kao Prijem)
            try
            {
                VratiPodatke();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nalozi nisu učitani: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
