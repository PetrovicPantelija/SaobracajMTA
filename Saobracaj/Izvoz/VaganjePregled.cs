using Microsoft.Ajax.Utilities;
using Microsoft.ReportingServices.Diagnostics.Internal;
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
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.Izvoz
{
    public partial class VaganjePregled : Form
    {
        string brojKontejnera,vrstaKontejnera;
        int KontID;
        string Vozilo, Vozac;
        public string connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
        int Cerada = 1;

        private void ChangeTextBox()
        {
            this.BackColor = Color.White;
            this.commandBarController1.Style = Syncfusion.Windows.Forms.VisualStyle.Office2010;
            this.commandBarController1.Office2010Theme = Office2010Theme.Managed;
            Office2010Colors.ApplyManagedColors(this, Color.White);
            //  toolStripHeader.BackColor = Color.FromArgb(240, 240, 248);
            //  toolStripHeader.ForeColor = Color.FromArgb(51, 51, 54);
            panelHeader.Visible = false;
            this.ControlBox = true;
            // this.FormBorderStyle = FormBorderStyle.FixedSingle;

            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                meniHeader.Visible = false;
                panelHeader.Visible = true;
                this.Icon = Saobracaj.Properties.Resources.LegetIconPNG;
                // this.FormBorderStyle = FormBorderStyle.None;
                this.BackColor = Color.White;
                Office2010Colors.ApplyManagedColors(this, Color.White);




                foreach (Control control in this.Controls)
                {
                    if (control is System.Windows.Forms.Button buttons)
                    {

                        buttons.BackColor = Color.FromArgb(90, 199, 249); // Example: Change background color  -- Svetlo plava
                        buttons.ForeColor = Color.White;  //51; 51; 54  - Pozadina Bela
                        buttons.Font = new System.Drawing.Font("Helvetica", 9);  // Example: Change font
                        buttons.FlatStyle = FlatStyle.Flat;
                    }

                    if (control is System.Windows.Forms.TextBox textBox)
                    {

                        textBox.BackColor = Color.White;// Example: Change background color
                        textBox.ForeColor = Color.FromArgb(51, 51, 54); //Boja slova u kvadratu
                        textBox.Font = new System.Drawing.Font("Helvetica", 9, FontStyle.Regular);
                        // Example: Change font
                    }


                    if (control is System.Windows.Forms.Label label)
                    {
                        // Change properties here
                        label.ForeColor = Color.FromArgb(110, 110, 115); // Example: Change background color
                        label.Font = new System.Drawing.Font("Helvetica", 9, FontStyle.Regular);  // Example: Change font

                        // textBox.ReadOnly = true;              // Example: Make text boxes read-only
                    }
                    if (control is DateTimePicker dtp)
                    {
                        dtp.ForeColor = Color.FromArgb(51, 51, 54); // Example: Change background color
                        dtp.Font = new System.Drawing.Font("Helvetica", 9, FontStyle.Regular);
                    }
                    if (control is System.Windows.Forms.CheckBox chk)
                    {
                        chk.ForeColor = Color.FromArgb(110, 110, 115); // Example: Change background color
                        chk.Font = new System.Drawing.Font("Helvetica", 9, FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.ListBox lb)
                    {
                        lb.ForeColor = Color.FromArgb(51, 51, 54); // Example: Change background color
                        lb.Font = new System.Drawing.Font("Helvetica", 9, FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.ComboBox cb)
                    {
                        cb.ForeColor = Color.FromArgb(51, 51, 54);
                        cb.BackColor = Color.White;// Example: Change background color
                        cb.Font = new System.Drawing.Font("Helvetica", 9, FontStyle.Regular);
                    }

                    if (control is System.Windows.Forms.NumericUpDown nu)
                    {
                        nu.ForeColor = Color.FromArgb(51, 51, 54);
                        nu.BackColor = Color.White;// Example: Change background color
                        nu.Font = new System.Drawing.Font("Helvetica", 9, FontStyle.Regular);
                    }

                }
            }
            else
            {
                meniHeader.Visible = true;
                panelHeader.Visible = false;
                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
                //  this.BackColor = Color.White;
                // toolStripHeader.Visible = true;
            }
        }



        public VaganjePregled(int cerada)  // 1 je za platformu, 2 za ceradu
        {
            InitializeComponent();
            ChangeTextBox();
            PrimeniSava();
            Cerada = cerada;
        }

        public VaganjePregled()  
        {
            InitializeComponent();
            ChangeTextBox();
            PrimeniSava();
        }

        private void VaganjePregled_Load(object sender, EventArgs e)
        {
            FillGV();
        }
        private void FillGV()
        {
            var select = "";
          //  if(Cerada == 2)
                select = "select IzvozKonacna.ID , BrojKontejnera, VrstaKontejnera, Cirada, napomenazarobu, Vozilo, Vozac " +
                    "from IzvozKonacna " +
                    "INNER JOIN RadniNalogInterni on IzvozKonacna.ID = RadniNalogInterni.BrojOsnov and IDManipulacijaJED = 102 " +
                    "INNER JOIN RadniNalogInterniPotvrda on RadniNalogInterni.ID = RadniNalogInterniPotvrda.IDNaloga " +
                    "Where  IzvozKonacna.Vaganje = 1 and Cirada = @Cerada and ((FazaUsluge = 1  AND RadniNalogInterniPotvrda.Scenario > 1) OR(RadniNalogInterniPotvrda.Scenario <= 1)) order by IzvozKonacna.ID desc";
           // else 
            //    select = "select IzvozKonacna.ID , BrojKontejnera, VrstaKontejnera, Cirada, napomenazarobu, Vozilo, Vozac from IzvozKonacna Where Vaganje = 1 and Cirada = @Cerada order by IzvozKonacna.ID desc";
            SqlConnection conn = new SqlConnection(connection);
            var da = new SqlDataAdapter(select, conn);
            da.SelectCommand.Parameters.AddWithValue("@Cerada", Cerada);
            var ds = new System.Data.DataSet();
            da.Fill(ds);
            Napuni(ds.Tables[0]);
        }

        // Syncfusion tabela sa filterom kao u Excel-u (ikonica u zaglavlju kolone). Grid pri svakom novom
        // DataSource pravi kolone iznova, pa se filter povezuje posle učitavanja; prethodno povezivanje se prvo uklanja.
        private GridExcelFilter gridExcelFilter;

        private void Napuni(DataTable podaci)
        {
            if (gridExcelFilter != null)
                gridExcelFilter.UnWireGrid(gridGroupingControl1);

            gridGroupingControl1.DataSource = podaci;
            gridGroupingControl1.ShowGroupDropArea = true;
            foreach (GridColumnDescriptor kolona in gridGroupingControl1.TableDescriptor.Columns)
                kolona.AllowFilter = true;

            // EnableDateFilter: za datumske kolone lista je drvo godina > mesec > dan
            gridExcelFilter = new GridExcelFilter();
            gridExcelFilter.EnableDateFilter = true;
            gridExcelFilter.WireGrid(gridGroupingControl1);
        }

        // Izabrani kontejner: broj, KontID i ID reda (textBox1); false ako red nije izabran
        private bool IzabraniKontejner()
        {
            Record zapis = null;
            if (gridGroupingControl1.Table.SelectedRecords.Count > 0)
                zapis = gridGroupingControl1.Table.SelectedRecords[0].Record;
            else
                zapis = gridGroupingControl1.Table.CurrentRecord;

            if (zapis == null)
            {
                MessageBox.Show("Izaberite kontejner u tabeli.");
                return false;
            }

            textBox1.Text = Convert.ToString(zapis.GetValue("ID"));
            brojKontejnera = Convert.ToString(zapis.GetValue("BrojKontejnera")).TrimEnd();
            // u prikazu „Izvagani kontejneri“ ID je ID vaganja, a kontejner je u koloni KontID
            string kolonaKontejnera = gridGroupingControl1.TableDescriptor.Fields.IndexOf("KontID") >= 0 ? "KontID" : "ID";
            KontID = Convert.ToInt32(Convert.ToString(zapis.GetValue(kolonaKontejnera)));
            return true;
        }

        private void OtvoriVaganje()
        {
            if (!IzabraniKontejner())
                return;
            Vaganje frm = new Vaganje(brojKontejnera, KontID, Vozilo, Vozac);
            frm.Show();
        }

        private void toolStripButton1_Click(object sender, EventArgs e)
        {
            FillGV();
        }

        private void button23_Click(object sender, EventArgs e)
        {
            this.Text = "SPISAK IZVOZNIH KONTEJNERA ZA VAGANJE";
            FillGV();
        }

        private void button4_Click(object sender, EventArgs e)
        {
            OtvoriVaganje();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            var select = "Select VagANJE.ID, IzvozKonacna.ID as KontID, IzvozKonacna.BrojKontejnera , Vaganje.Kamion, Vaganje.VagarskaPotvrdaBroj, Vaganje.Bruto, Vaganje.Neto, Vaganje.Tara, Vaganje.DatumMerenja, Vaganje.Korisnik, IzvozKonacna.IDVaganja,  IzvozKonacna.Cirada from Vaganje inner join IzvozKonacna on IzvozKonacna.ID = Vaganje.IzvozKonacnaID";
            SqlConnection conn = new SqlConnection(connection);
            var da = new SqlDataAdapter(select, conn);
            var ds = new System.Data.DataSet();
            da.Fill(ds);
            Napuni(ds.Tables[0]);
        }

        private void toolStripButton3_Click(object sender, EventArgs e)
        {
            this.Text = "SPISAK KONTEJNERA ZA KOJE JE URADJENO VAGANJE";
            var select = "Select VagANJE.ID, IzvozKonacna.ID as KontID, IzvozKonacna.BrojKontejnera , Vaganje.Kamion, Vaganje.VagarskaPotvrdaBroj, Vaganje.Bruto, Vaganje.Neto, Vaganje.Tara, Vaganje.DatumMerenja, Vaganje.Korisnik, IzvozKonacna.IDVaganja,  IzvozKonacna.Cirada from Vaganje inner join IzvozKonacna on IzvozKonacna.ID = Vaganje.IzvozKonacnaID where IDVaganja <> 0 ORDER BY Vaganje.ID desc";
            SqlConnection conn = new SqlConnection(connection);
            var da = new SqlDataAdapter(select, conn);
            var ds = new System.Data.DataSet();
            da.Fill(ds);
            Napuni(ds.Tables[0]);
        }

        private void toolStripButton2_Click(object sender, EventArgs e)
        {
            OtvoriVaganje();
        }
    }
}
