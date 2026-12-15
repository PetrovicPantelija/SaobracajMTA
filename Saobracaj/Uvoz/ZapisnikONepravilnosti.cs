using Saobracaj.Sifarnici;
using Syncfusion.Windows.Forms;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using Microsoft.Reporting.WinForms;

namespace Saobracaj.Uvoz
{
    public partial class ZapisnikONepravilnosti : Form
    {
        string Kor = Saobracaj.Sifarnici.frmLogovanje.user.ToString();
      //  bool status = false;
        string connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
        string nalog = "";

        private void ChangeTextBox()
        {

            //  toolStripHeader.BackColor = Color.FromArgb(240, 240, 248);
            //  toolStripHeader.ForeColor = Color.FromArgb(51, 51, 54);
            panelHeader.Visible = false;


            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                // toolStripHeader.Visible = false;
                panelHeader.Visible = true;
             
                this.BackColor = Color.White;
                this.commandBarController1.Style = Syncfusion.Windows.Forms.VisualStyle.Office2010;
                this.commandBarController1.Office2010Theme = Office2010Theme.Managed;
                this.ControlBox = true;
                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
                Office2010Colors.ApplyManagedColors(this, Color.White);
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
                panelHeader.Visible = false;
              
                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
                //  this.BackColor = Color.White;
                // toolStripHeader.Visible = true;
            }
        }

        private void PodesiDatagridView(DataGridView dgv)
        {

            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(90, 199, 249); // Selektovana boja
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
            dgv.BackgroundColor = Color.White;

            dgv.DefaultCellStyle.Font = new Font("Helvetica", 12F, GraphicsUnit.Pixel);
            dgv.DefaultCellStyle.ForeColor = Color.FromArgb(51, 51, 54);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 248);
            dgv.RowHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 248);


            //Header
            dgv.EnableHeadersVisualStyles = false;
            //   header.Style.Font = new Font("Arial", 12F, FontStyle.Bold);
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(51, 51, 54);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
            dgv.ColumnHeadersHeight = 30;
        }

        public ZapisnikONepravilnosti(string NalogID)
        {
            InitializeComponent();
            Saobracaj.Pomocni.ComboPretraga.UkljuciNaFormi(this);
            ChangeTextBox();
            nalog = NalogID;
        }

        private void button21_Click(object sender, EventArgs e)
        {
            int nalogID;
            if (!int.TryParse(txtNalogID.Text.Trim(), out nalogID) || nalogID <= 0)
            {
                MessageBox.Show("Nije izabran nalog za koji se čuva zapisnik.", "Sačuvaj", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool izmena;
            try
            {
                izmena = BrojZapisnika(nalogID) > 0;
                InsertZapisnikONepravilnosti ins = new InsertZapisnikONepravilnosti();
                int vrsta = Convert.ToInt32(cboVrstaKontejnera.SelectedValue);

                // Nalog već ima zapisnik: menja se postojeći, ne dodaje se nov
                if (izmena)
                    ins.UpdZapisnikONepravilnosti(nalogID, txtNapomena.Text, txtBrojKontejnera.Text, vrsta, txtBrojPlombe.Text, txtOstalePlombe.Text);
                else
                    ins.InsZapisnikONepravilnosti(nalogID, txtNapomena.Text, txtBrojKontejnera.Text, vrsta, txtBrojPlombe.Text, txtOstalePlombe.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Sačuvaj", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show(izmena ? "Zapisnik o nepravilnosti je izmenjen." : "Zapisnik o nepravilnosti je sačuvan.", "Sačuvaj", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private int BrojZapisnika(int nalogID)
        {
            using (SqlConnection con = new SqlConnection(connection))
            using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM ZapisnikONepravilnosti WHERE NalogID = @ID", con))
            {
                cmd.Parameters.AddWithValue("@ID", nalogID);
                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private void button20_Click(object sender, EventArgs e)
        {
            int nalogID;
            if (!int.TryParse(txtNalogID.Text.Trim(), out nalogID) || nalogID <= 0)
            {
                MessageBox.Show("Nije izabran nalog čiji se zapisnik briše.", "Obriši", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int brojZapisnika;
            try
            {
                using (SqlConnection con = new SqlConnection(connection))
                using (SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM ZapisnikONepravilnosti WHERE NalogID = @ID", con))
                {
                    cmd.Parameters.AddWithValue("@ID", nalogID);
                    con.Open();
                    brojZapisnika = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Obriši", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (brojZapisnika == 0)
            {
                MessageBox.Show("Za nalog " + nalogID + " nema zapisnika o nepravilnosti.", "Obriši", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show("Da li ste sigurni da želite da obrišete sve zapisnike o nepravilnosti za nalog " + nalogID + "? Broj zapisnika: " + brojZapisnika + ".", "Obriši",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;

            try
            {
                InsertZapisnikONepravilnosti ins = new InsertZapisnikONepravilnosti();
                ins.DelZapisnikONepravilnosti(nalogID);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Obriši", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            txtNapomena.Text = "";
            txtBrojKontejnera.Text = "";
            txtBrojPlombe.Text = "";
            txtOstalePlombe.Text = "";
            MessageBox.Show("Obrisano zapisnika: " + brojZapisnika + ".", "Obriši", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void VratiNapomenu()
        {
            int nalogID;
            if (!int.TryParse(txtNalogID.Text.Trim(), out nalogID) || nalogID <= 0)
                return;

            using (SqlConnection con = new SqlConnection(connection))
            using (SqlCommand cmd = new SqlCommand("select ZapisnikONepravilnosti.BrojKontejnera, ZapisnikONepravilnosti.VrstaKontejnera, ZapisnikONepravilnosti.BrojPlombe, ZapisnikONepravilnosti.OstalePlombe, Napomena from ZapisnikONepravilnosti where NalogID = @ID", con))
            {
                cmd.Parameters.AddWithValue("@ID", nalogID);
                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        txtNapomena.Text = dr["Napomena"].ToString();
                        txtBrojKontejnera.Text = dr["BrojKontejnera"].ToString();
                        if (dr["VrstaKontejnera"] == DBNull.Value)
                            cboVrstaKontejnera.SelectedIndex = -1;
                        else
                            cboVrstaKontejnera.SelectedValue = Convert.ToInt32(dr["VrstaKontejnera"]);
                        txtBrojPlombe.Text = dr["BrojPlombe"].ToString();
                        txtOstalePlombe.Text = dr["OstalePlombe"].ToString();
                    }
                }
            }
        }

        private void ZapisnikONepravilnosti_Load(object sender, EventArgs e)
        {
            txtNalogID.Text = nalog;
            FillCombo();
            VratiNapomenu();
        }
        private void FillCombo()
        {
            SqlConnection conn = new SqlConnection(connection);

            var dir4 = "Select TipKontenjera.ID,Naziv from TipKontenjera order by Naziv";
            var dirAD4 = new SqlDataAdapter(dir4, conn);
            var dirDS4 = new DataSet();
            dirAD4.Fill(dirDS4);
            cboVrstaKontejnera.DataSource = dirDS4.Tables[0];
            cboVrstaKontejnera.DisplayMember = "Naziv";
            cboVrstaKontejnera.ValueMember = "ID";
            cboVrstaKontejnera.SelectedIndex = -1;
        }

        private void button23_Click(object sender, EventArgs e)
        {
            if (txtNalogID.Text.Trim() == "")
            {
                MessageBox.Show("Niste sačuvali Zapisnik");
                return;
            }

            TestiranjeDataSet21TableAdapters.SelectZapisnikONepravilnostiTableAdapter ta = new TestiranjeDataSet21TableAdapters.SelectZapisnikONepravilnostiTableAdapter();
           TestiranjeDataSet21.SelectZapisnikONepravilnostiDataTable  dt = new TestiranjeDataSet21.SelectZapisnikONepravilnostiDataTable();




            ta.Fill(dt, Convert.ToInt32(txtNalogID.Text));
            ReportDataSource rds = new ReportDataSource();
            rds.Name = "DataSet1";
            rds.Value = dt;

          

            ReportParameter[] par = new ReportParameter[1];
            par[0] = new ReportParameter("ID", txtNalogID.Text);

            reportViewer1.LocalReport.DataSources.Clear();
            reportViewer1.LocalReport.ReportPath = "rptZapisnikONepravilnosti.rdlc";
            reportViewer1.LocalReport.SetParameters(par);
            reportViewer1.LocalReport.DataSources.Add(rds);
            
            reportViewer1.RefreshReport();
        }
    }
}
