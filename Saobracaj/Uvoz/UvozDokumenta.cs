using Microsoft.ReportingServices.Diagnostics.Internal;
using Saobracaj.Testiranje;
using Syncfusion.Windows.Forms;
using System;
using System.Configuration;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using static Syncfusion.WinForms.Core.NativeScroll;
//using iTextSharp.text;
//using iTextSharp.text.pdf;
//using iTextSharp;

namespace Saobracaj.Uvoz
{
    public partial class UvozDokumenta : Form
    {
        bool status = false;
        string pomNadredjeni = "0";
        string pomSifra = "0";
        string pomUsluga = "0";
        int IzForme = 0;
        public UvozDokumenta()
        {
            InitializeComponent();
            PrimeniSava();   // redizajn Sava (UvozDokumenta.Sava.cs)
        }

        private void ChangeTextBox()
        {
            panelHeader.Visible = false;

            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                // toolStripHeader.Visible = false;
                panelHeader.Visible = true;
                meniHeader.Visible = false;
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
                meniHeader.Visible = true;
                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
                //  this.BackColor = Color.White;
                // toolStripHeader.Visible = true;
            }
        }

        private void PodesiDatagridView(DataGridView dgv)
        {
            Saobracaj.Theme.ThemeHelper.StyleGrid(dgv);   // redizajn Sava
        }

        public UvozDokumenta(string sifra, string Nadredjeni, string Usluga)
        {
            InitializeComponent();

            ChangeTextBox();

            pomNadredjeni = Nadredjeni;
            pomSifra = sifra;
            pomUsluga = Usluga;
            FillCombo();

            PrimeniSava();   // redizajn Sava (UvozDokumenta.Sava.cs)
        }

        public UvozDokumenta(string sifra, string Nadredjeni)
        {
            InitializeComponent();
          
            ChangeTextBox();
           
            pomNadredjeni = Nadredjeni;
            pomSifra = sifra;
            IzForme = 1;
            FillCombo();
            PrimeniSava();   // redizajn Sava (UvozDokumenta.Sava.cs)
        }

        private void FillCombo()
        {
           string connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
           SqlConnection conn = new SqlConnection(connection);

            var dir = "Select ID,Naziv from TipKomercijalnogDokumenta order by Naziv";
            var dirAD = new SqlDataAdapter(dir, conn);
            var dirDS = new System.Data.DataSet();
            dirAD.Fill(dirDS);
            cboTipDokumenta.DataSource = dirDS.Tables[0];
            cboTipDokumenta.DisplayMember = "Naziv";
            cboTipDokumenta.ValueMember = "ID";


        }

        private void RefreshDataGrid()
        {
            if (txtSifraUvoza.Text == "")
            {
                MessageBox.Show("Odaberite stavku");
                return;
            }
            int pomNaj = Convert.ToInt32(txtSifraUvoza.Text);
            var select = "";
            /*
            select UvozDokumentaCeoVoz.ID, PlanID, Putanja, TipKomercijalnogDokumentaID, TipKomercijalnogDokumenta.Naziv, TipKomercijalnogDokumenta.PotrebnoZaFakturu from UvozDokumentaCeoVoz " +
                " Inner join TipKomercijalnogDokumenta on TipKomercijalnogDokumenta.ID = TipKomercijalnogDokumentaID" +
                " where UvozDokumentaCeoVoz.PlanID =  " + txtPlanID.Text
            */
            if (txtPlanID.Text == "0")
            {
                select = "select UvozDokumenta.ID, Uvoz.ID, Putanja, TipKomercijalnogDokumenta.ID, TipKomercijalnogDokumenta.Naziv, TipKomercijalnogDokumenta.PotrebnoZaFakturu as Fakturno from UvozDokumenta  inner join Uvoz on Uvoz.ID = UvozDokumenta.IDUvoz inner Join TipKomercijalnogDokumenta on TipKomercijalnogDokumentaID = TipKomercijalnogDokumenta.ID  where IDUvoz = " + txtSifraUvoza.Text;
            }
            else
            {
                select = "select UvozDokumenta.ID, UvozKonacna.ID, Putanja, TipKomercijalnogDokumenta.ID, TipKomercijalnogDokumenta.Naziv, TipKomercijalnogDokumenta.PotrebnoZaFakturu as Fakturno from UvozDokumenta  inner join UvozKonacna on UvozKonacna.ID = UvozDokumenta.IDUvoz inner Join TipKomercijalnogDokumenta on TipKomercijalnogDokumentaID = TipKomercijalnogDokumenta.ID   where IdNadredjeni = " + txtPlanID.Text;
            }

            //PAnta tacka

            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new System.Data.DataSet();
            dataAdapter.Fill(ds);
            dataGridView1.ReadOnly = true;
            dataGridView1.DataSource = ds.Tables[0];


            PodesiDatagridView(dataGridView1);

            DataGridViewColumn column = dataGridView1.Columns[0];
            dataGridView1.Columns[0].HeaderText = "ID";
            dataGridView1.Columns[0].Width = 30;

            DataGridViewColumn column2 = dataGridView1.Columns[1];
            dataGridView1.Columns[1].HeaderText = "KontejnerID";
            dataGridView1.Columns[1].Width = 50;

            DataGridViewColumn column3 = dataGridView1.Columns[2];
            dataGridView1.Columns[2].HeaderText = "Putanja";
            dataGridView1.Columns[2].Width = 450;

            DataGridViewColumn column4 = dataGridView1.Columns[3];
            dataGridView1.Columns[3].HeaderText = "ID2";
            dataGridView1.Columns[3].Width = 50;
            dataGridView1.Columns[3].Visible = false;

            DataGridViewColumn column5 = dataGridView1.Columns[4];
            dataGridView1.Columns[4].HeaderText = "Tip dok";
            dataGridView1.Columns[4].Width = 150;
           // dataGridView1.Columns[4].Visible = false;
        }

        private void RefreshDataGridCeoVoz()
        {
           
            int pomNaj = Convert.ToInt32(txtSifraUvoza.Text);
            var select = "select UvozDokumentaCeoVoz.ID, PlanID, Putanja, TipKomercijalnogDokumentaID, TipKomercijalnogDokumenta.Naziv, TipKomercijalnogDokumenta.PotrebnoZaFakturu from UvozDokumentaCeoVoz " +
                " Inner join TipKomercijalnogDokumenta on TipKomercijalnogDokumenta.ID = TipKomercijalnogDokumentaID" +
                " where UvozDokumentaCeoVoz.PlanID =  " + txtPlanID.Text;
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new System.Data.DataSet();
            dataAdapter.Fill(ds);
            dataGridView2.ReadOnly = true;
            dataGridView2.DataSource = ds.Tables[0];


            PodesiDatagridView(dataGridView2);

            DataGridViewColumn column = dataGridView2.Columns[0];
            dataGridView2.Columns[0].HeaderText = "ID";
            dataGridView2.Columns[0].Width = 30;

            DataGridViewColumn column2 = dataGridView2.Columns[1];
            dataGridView2.Columns[1].HeaderText = "Plan ID";
            dataGridView2.Columns[1].Width = 50;
            dataGridView2.Columns[1].Visible = false;

            DataGridViewColumn column3 = dataGridView2.Columns[2];
            dataGridView2.Columns[2].HeaderText = "Putanja";
            dataGridView2.Columns[2].Width = 450;

            DataGridViewColumn column4 = dataGridView2.Columns[3];
            dataGridView2.Columns[3].HeaderText = "Tip ID";
            dataGridView2.Columns[3].Width = 50;
            dataGridView2.Columns[3].Visible = false;

            DataGridViewColumn column5 = dataGridView2.Columns[4];
            dataGridView2.Columns[4].HeaderText = "Tip";
            dataGridView2.Columns[4].Width = 150;

            DataGridViewColumn column6 = dataGridView2.Columns[5];
            dataGridView2.Columns[5].HeaderText = "Fakturno";
            dataGridView2.Columns[5].Width = 30;
        }


        private void RefreshDataGridKontejnere()
        {
            if (txtSifraUvoza.Text == "")
            {
                MessageBox.Show("Odaberite stavku");
                return;
            }
            int pomNaj = Convert.ToInt32(txtSifraUvoza.Text);
            var select = "";
            if (txtPlanID.Text == "0")
            { 
            select = "select ID, BrojKontejnera from Uvoz where BrojKontejnera is not null";
            
            }
            else
            {
                select = "select ID, BrojKontejnera from UvozKonacna where IdNadredjeni = " + txtPlanID.Text;
            }


               
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new System.Data.DataSet();
            dataAdapter.Fill(ds);
            dataGridView4.ReadOnly = true;
            dataGridView4.DataSource = ds.Tables[0];


            PodesiDatagridView(dataGridView4);

            DataGridViewColumn column = dataGridView4.Columns[0];
            dataGridView4.Columns[0].HeaderText = "ID";
            dataGridView4.Columns[0].Width = 30;

            DataGridViewColumn column2 = dataGridView4.Columns[1];
            dataGridView4.Columns[1].HeaderText = "Kontejner";
            dataGridView4.Columns[1].Width = 150;
            if (IzForme == 1)
            {
                SelektujPozvaniKontejner();
            }
      

        }
        private void SelektujPozvaniKontejner()
        {
            dataGridView4.ClearSelection();

            // Select rows where the value in the first cell is greater than 10
            foreach (DataGridViewRow row in dataGridView4.Rows)
            {
                if (Convert.ToInt32(row.Cells[0].Value) == Convert.ToInt32(txtSifraUvoza.Text))
                {
                    row.Selected = true;
                }
            }

        }

        private void RefreshDataGridUslugaSvePoVozu()
        {
            if (txtSifraUvoza.Text == "")
            {
                MessageBox.Show("Odaberite stavku");
                return;
            }
            int pomNaj = Convert.ToInt32(txtSifraUvoza.Text);
            var select = "";
            if (chkZaVoz.Checked == true)
            {
                select = "select UvozDokumentaUsluge.ID, UvozDokumentaUsluge.IDUsluge, UvozDokumentaUsluge.Putanja, VrstaManipulacije.Naziv as Usluga " +
                                 "from UvozDokumentaUsluge inner join UvozKonacnaVrstaManipulacije on UvozKonacnaVrstaManipulacije.ID = UvozDokumentaUsluge.IDUsluge" +
                                 " inner join UvozKonacna on UvozKonacna.ID = UvozKonacnaVrstaManipulacije.IDNAdredjena " +
                                 "inner join VrstaManipulacije on VrstaManipulacije.ID = UvozKonacnaVrstaManipulacije.IDVrstaManipulacije where UvozKonacna.IDNadredjeni =  " + txtPlanID.Text;

            }

           
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new System.Data.DataSet();
            dataAdapter.Fill(ds);
            dataGridView3.ReadOnly = true;
            dataGridView3.DataSource = ds.Tables[0];


            PodesiDatagridView(dataGridView3);

            DataGridViewColumn column = dataGridView3.Columns[0];
            dataGridView3.Columns[0].HeaderText = "ID";
            dataGridView3.Columns[0].Width = 30;

            DataGridViewColumn column2 = dataGridView3.Columns[1];
            dataGridView3.Columns[1].HeaderText = "UslugaID";
            dataGridView3.Columns[1].Width = 50;

            DataGridViewColumn column3 = dataGridView3.Columns[2];
            dataGridView3.Columns[2].HeaderText = "Putanja";
            dataGridView3.Columns[2].Width = 550;
        }


        private void RefreshDataGridUsluga()
        {
            var select = "";
            if (txtSifraUsluge.Text.Trim() != "")
           {
                select = " select UvozDokumentaUsluge.ID, UvozDokumentaUsluge.IDUsluge, UvozDokumentaUsluge.Putanja,VrstaManipulacije.Naziv, TipKomercijalnogDokumenta.ID, TipKomercijalnogDokumenta.Naziv, TipKomercijalnogDokumenta.PotrebnoZaFakturu from UvozDokumentaUsluge " +
" inner Join TipKomercijalnogDokumenta on TipKomercijalnogDokumentaID = TipKomercijalnogDokumenta.ID " +
" inner join UvozKonacnaVrstaManipulacije on UvozKonacnaVrstaManipulacije.ID = UvozDokumentaUsluge.IDUsluge " +
" inner join VrstaManipulacije on VrstaManipulacije.ID = UvozKonacnaVrstaManipulacije.IDVrstaManipulacije " +
                " where UvozDokumentaUsluge.IDUsluge = " + txtSifraUsluge.Text;

                int pomNaj = Convert.ToInt32(txtSifraUvoza.Text);

                var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
                SqlConnection myConnection = new SqlConnection(s_connection);
                var c = new SqlConnection(s_connection);
                var dataAdapter = new SqlDataAdapter(select, c);

                var commandBuilder = new SqlCommandBuilder(dataAdapter);
                var ds = new System.Data.DataSet();
                dataAdapter.Fill(ds);
                dataGridView3.ReadOnly = true;
                dataGridView3.DataSource = ds.Tables[0];


                PodesiDatagridView(dataGridView3);

                DataGridViewColumn column = dataGridView3.Columns[0];
                dataGridView3.Columns[0].HeaderText = "ID";
                dataGridView3.Columns[0].Width = 30;

                DataGridViewColumn column2 = dataGridView3.Columns[1];
                dataGridView3.Columns[1].HeaderText = "UslugaID";
                dataGridView3.Columns[1].Width = 50;

                DataGridViewColumn column3 = dataGridView3.Columns[2];
                dataGridView3.Columns[2].HeaderText = "Putanja";
                dataGridView3.Columns[2].Width = 450;

                DataGridViewColumn column4 = dataGridView3.Columns[3];
                dataGridView3.Columns[3].HeaderText = "Usluga";
                dataGridView3.Columns[3].Width = 250;

                DataGridViewColumn column5 = dataGridView3.Columns[4];
                dataGridView3.Columns[4].HeaderText = "Tip ID";
                dataGridView3.Columns[4].Width = 50;
                dataGridView3.Columns[4].Visible = false;

                DataGridViewColumn column6 = dataGridView3.Columns[5];
                dataGridView3.Columns[5].HeaderText = "Tip dok";
                dataGridView3.Columns[5].Width = 100;
               

            }

         
           
        }

        private void RefreshDataGridUslugaWindows()
        {
            var select = "";
        
            select = " select ID from UvozKonacnaVrstaManipulacije " +
            " where UvozKonacnaVrstaManipulacije.ID = " + txtSifraUsluge.Text;
           
            int pomNaj = Convert.ToInt32(txtSifraUvoza.Text);

            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new System.Data.DataSet();
            dataAdapter.Fill(ds);
            dataGridView5.ReadOnly = true;
            dataGridView5.DataSource = ds.Tables[0];


            PodesiDatagridView(dataGridView3);

            DataGridViewColumn column = dataGridView3.Columns[0];
            dataGridView5.Columns[0].HeaderText = "ID";
            dataGridView5.Columns[0].Width = 30;
            /*
            DataGridViewColumn column2 = dataGridView3.Columns[1];
            dataGridView3.Columns[1].HeaderText = "UslugaID";
            dataGridView3.Columns[1].Width = 50;

            DataGridViewColumn column3 = dataGridView3.Columns[2];
            dataGridView3.Columns[2].HeaderText = "Putanja";
            dataGridView3.Columns[2].Width = 550;
            */
        }

        private void PozoviUslugu(string KontejnerID)
        {
            if (KontejnerID == "")
            {
                MessageBox.Show("Odaberite stavku");
                return;
            }
            int pomNaj = Convert.ToInt32(txtSifraUvoza.Text);
            var select = "";
            if (txtPlanID.Text == "0")
            {
                select = "select UvozVrstaManipulacije.ID, IdNadredjena, VrstaManipulacije.Naziv from UvozVrstaManipulacije INNER JOIN VrstaManipulACIJE ON VrstaManipulacije.ID = UvozVrstaManipulacije.IDVrstaManipulacije where IDNadredjena = " + KontejnerID ;
            }
            else
            {
                select = "select UvozKonacnaVrstaManipulacije.ID, IdNadredjena, VrstaManipulacije.Naziv from UvozKonacnaVrstaManipulacije INNER JOIN VrstaManipulACIJE ON VrstaManipulacije.ID = UvozKonacnaVrstaManipulacije.IDVrstaManipulacije where IDNadredjena = " + KontejnerID ;
            }



            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new System.Data.DataSet();
            dataAdapter.Fill(ds);
            dataGridView5.ReadOnly = true;
            dataGridView5.DataSource = ds.Tables[0];


            PodesiDatagridView(dataGridView5);

            DataGridViewColumn column = dataGridView5.Columns[0];
            dataGridView5.Columns[0].HeaderText = "ID";
            dataGridView5.Columns[0].Width = 30;

            DataGridViewColumn column2 = dataGridView5.Columns[1];
            dataGridView5.Columns[1].HeaderText = "Nadredjena";
            dataGridView5.Columns[1].Width = 150;

            DataGridViewColumn column3 = dataGridView5.Columns[2];
            dataGridView5.Columns[2].HeaderText = "Usluga";
            dataGridView5.Columns[2].Width = 350;

        }

        private void KopirajFajlPoTipu(string putanja, string FolderDestinacije, int Tip)
        {
            string fileName = ofd1.FileName; //Ovde ce trebati promena
            fileName = fileName.Replace(" ", "_");
            string sourcePath = fbd1.SelectedPath.ToString();
            string result = Path.GetFileName(fileName);
            string targetPath = "";

            targetPath = Saobracaj.Administracija.Podesavanja.Putanja("Putanje.Dokumenta") + @"Uvoz\" + FolderDestinacije + @"\Uvoz";

            string sourceFile = putanja;
            string destFile = System.IO.Path.Combine(targetPath, result);

            if (!System.IO.Directory.Exists(targetPath))
            {
                System.IO.Directory.CreateDirectory(targetPath);
            }

            var remote = Path.Combine(targetPath, result);
            File.Copy(sourceFile, remote);
            txtPutanja.Text = remote;

            if (System.IO.Directory.Exists(sourcePath))
            {
                string[] files = System.IO.Directory.GetFiles(sourcePath);
                // Copy the files and overwrite destination files if they already exist.
                foreach (string s in files)
                {
                    // Use static Path methods to extract only the file name from the path.
                    fileName = System.IO.Path.GetFileName(s);
                    destFile = System.IO.Path.Combine(targetPath, fileName);
                    System.IO.File.Copy(s, destFile, true);
                }
            }
        }

        private void KopirajFajlPoTipuCeoVoz(string putanja, string FolderDestinacije, int Tip)
        {
            string fileName = ofd1.FileName; //Ovde ce trebati promena
            fileName = fileName.Replace(" ", "_");
            string sourcePath = fbd1.SelectedPath.ToString();
            string result = Path.GetFileName(fileName);
            string targetPath = "";

            targetPath = Saobracaj.Administracija.Podesavanja.Putanja("Putanje.Dokumenta") + @"Uvoz\Voz\" + FolderDestinacije ;

            string sourceFile = putanja;
            string destFile = System.IO.Path.Combine(targetPath, result);

            if (!System.IO.Directory.Exists(targetPath))
            {
                System.IO.Directory.CreateDirectory(targetPath);
            }

            var remote = Path.Combine(targetPath, result);
            File.Copy(sourceFile, remote);
            txtPutanja.Text = remote;

            if (System.IO.Directory.Exists(sourcePath))
            {
                string[] files = System.IO.Directory.GetFiles(sourcePath);
                // Copy the files and overwrite destination files if they already exist.
                foreach (string s in files)
                {
                    // Use static Path methods to extract only the file name from the path.
                    fileName = System.IO.Path.GetFileName(s);
                    destFile = System.IO.Path.Combine(targetPath, fileName);
                    System.IO.File.Copy(s, destFile, true);
                }
            }
        }

        private void KopirajFajlPoTipuUsluga(string putanja, string FolderDestinacije, int Tip)
        {
            string fileName = ofd1.FileName; //Ovde ce trebati promena
            fileName = fileName.Replace(" ", "_");
            string sourcePath = fbd1.SelectedPath.ToString();
            string result = Path.GetFileName(fileName);
            string targetPath = "";

            targetPath = Saobracaj.Administracija.Podesavanja.Putanja("Putanje.Dokumenta") + @"Uvoz\Usluga\" + FolderDestinacije;

            string sourceFile = putanja;
            string destFile = System.IO.Path.Combine(targetPath, result);

            if (!System.IO.Directory.Exists(targetPath))
            {
                System.IO.Directory.CreateDirectory(targetPath);
            }

            var remote = Path.Combine(targetPath, result);
            File.Copy(sourceFile, remote);
            txtPutanja.Text = remote;

            if (System.IO.Directory.Exists(sourcePath))
            {
                string[] files = System.IO.Directory.GetFiles(sourcePath);
                // Copy the files and overwrite destination files if they already exist.
                foreach (string s in files)
                {
                    // Use static Path methods to extract only the file name from the path.
                    fileName = System.IO.Path.GetFileName(s);
                    destFile = System.IO.Path.Combine(targetPath, fileName);
                    System.IO.File.Copy(s, destFile, true);
                }
            }
        }

        private void tsNew_Click(object sender, EventArgs e)
        {
            status = true;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string PictureFolder = txtPutanja.Text;
            ofd1.InitialDirectory = PictureFolder;

            if (ofd1.ShowDialog() == DialogResult.OK)
            {
                txtPutanja.Text = fbd1.SelectedPath.ToString() + ofd1.FileName;
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            
            System.Diagnostics.Process.Start(txtPutanja.Text);
        }

        private void button4_Click(object sender, EventArgs e)
        {
            try
            {
                //  if (status == true)
                // {
                InsertUvozDokumenta ins = new InsertUvozDokumenta();
           

                if (chkZaVoz.Checked == true)
                {
                    KopirajFajlPoTipuCeoVoz(txtPutanja.Text, txtPlanID.Text, 6);
                    ins.InsUvozDokumentaCeoVoz(Convert.ToInt32(txtPlanID.Text), txtPutanja.Text, Convert.ToInt32(cboTipDokumenta.SelectedValue));
                    RefreshDataGridCeoVoz();

                }
                else if (chkKontejner.Checked == true)
                {
                    foreach (DataGridViewRow row in dataGridView4.Rows)
                    {
                        if (row.Selected)
                        {
                            KopirajFajlPoTipu(txtPutanja.Text, row.Cells[0].Value.ToString(), 6);
                            ins.InsUvozDokumenta(Convert.ToInt32(row.Cells[0].Value.ToString()), txtPutanja.Text,Convert.ToInt32(cboTipDokumenta.SelectedValue));
                        

                        }
                    }
                    RefreshDataGrid();
                }
                else if (chkUsluge.Checked == true)
                {
                    foreach (DataGridViewRow row in dataGridView5.Rows)
                    {
                    
                        if (row.Selected)
                        {
                            KopirajFajlPoTipuUsluga(txtPutanja.Text, row.Cells[0].Value.ToString(), 6);
                            ins.InsUvozDokumentaUsluga(Convert.ToInt32(row.Cells[0].Value.ToString()), txtPutanja.Text, Convert.ToInt32(cboTipDokumenta.SelectedValue));


                        }
                    }
              
                    RefreshDataGridUsluga();
                }
          

          
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Sačuvaj", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            try
            {
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (row.Selected)
                    {
                        txtSifra.Text = row.Cells[0].Value.ToString();
                        txtPutanja.Text = row.Cells[2].Value.ToString();

                    }
                }


            }
            catch
            {
                MessageBox.Show("Nije uspela selekcija stavki");
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                // OS-02: provera izbora i potvrda sa brojem dokumenata, poruka posle brisanja
                int brojZaBrisanje = 0;
                string poruka;
                if (chkZaVoz.Checked == true)
                {
                    // izabrani dokument mora biti u tabeli dokumenata za ceo voz
                    bool uTabeli = false;
                    int dokumenataVoza = 0;
                    foreach (DataGridViewRow row in dataGridView2.Rows)
                    {
                        if (row.IsNewRow)
                            continue;
                        dokumenataVoza++;
                        if (row.Cells[0].Value != null && row.Cells[0].Value.ToString() == txtSifra.Text.Trim())
                            uTabeli = true;
                    }
                    if (txtSifra.Text.Trim() == "" || !uTabeli)
                    {
                        MessageBox.Show("Izaberite dokument za ceo voz u tabeli.", "Izbriši", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    brojZaBrisanje = 1;
                    poruka = "Štiklirano je „" + chkZaVoz.Text + "“: briše se dokument celog voza (plan " + txtPlanID.Text.Trim() +
                        "), koji važi za sve kontejnere tog voza.\n\nZa ovaj voz je upisano dokumenata za ceo voz: " + dokumenataVoza +
                        ". Izbrisati izabrani dokument (ID " + txtSifra.Text.Trim() + ")?";
                }
                else if (chkKontejner.Checked == true)
                {
                    foreach (DataGridViewRow row in dataGridView1.Rows)
                        if (row.Selected && !row.IsNewRow)
                            brojZaBrisanje++;
                    poruka = "Izbrisati izabrane dokumente kontejnera (" + brojZaBrisanje + ")?";
                }
                else if (chkUsluge.Checked == true)
                {
                    foreach (DataGridViewRow row in dataGridView3.Rows)
                        if (row.Selected && !row.IsNewRow)
                            brojZaBrisanje++;
                    poruka = "Izbrisati izabrane dokumente usluge (" + brojZaBrisanje + ")?";
                }
                else
                {
                    MessageBox.Show("Štiklirajte na šta se dokument odnosi (ceo voz, kontejneri ili usluga).", "Izbriši", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (brojZaBrisanje == 0)
                {
                    MessageBox.Show("Nije izabran nijedan dokument za brisanje.", "Izbriši", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (MessageBox.Show(poruka + "\n\nBrisanje ne može da se poništi.", "Izbriši", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;

                InsertUvozDokumenta ins = new InsertUvozDokumenta();
                int obrisano = 0;
                if (chkZaVoz.Checked == true)
                {

                    ins.DelUvozDokumentaCeoVoz(Convert.ToInt32(txtSifra.Text));
                    obrisano++;
                    RefreshDataGridCeoVoz();

                }
                else if (chkKontejner.Checked == true)
                {
                    foreach (DataGridViewRow row in dataGridView1.Rows)
                    {
                        if (row.Selected)
                        {
                            ins.DelUvozDokumenta(Convert.ToInt32(Convert.ToInt32(row.Cells[0].Value.ToString())));
                            obrisano++;
                        }
                    }
                    RefreshDataGrid();
                }
                else if (chkUsluge.Checked == true)
                {
                    foreach (DataGridViewRow row in dataGridView3.Rows)
                    {
                        if (row.Selected)
                        {
                            ins.DelUvozDokumentaUsluga(Convert.ToInt32(row.Cells[0].Value.ToString()));
                            obrisano++;
                        }
                    }

                    RefreshDataGridUsluga();
                }




                status = true;
                MessageBox.Show("Izbrisano dokumenata: " + obrisano + ".", "Izbriši", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Izbriši", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        private void toolStripButton1_Click(object sender, EventArgs e)
        {

        }

        private void dataGridView2_SelectionChanged(object sender, EventArgs e)
        {
            try
            {
                foreach (DataGridViewRow row in dataGridView2.Rows)
                {
                    if (row.Selected)
                    {
                        txtSifra.Text = row.Cells[0].Value.ToString();
                        txtPutanja.Text = row.Cells[2].Value.ToString();
                        cboTipDokumenta.SelectedValue = Convert.ToInt32(row.Cells[3].Value.ToString());
                    }
                }


            }
            catch
            {
                MessageBox.Show("Nije uspela selekcija stavki");
            }
        }

        private void chkKontejner_CheckedChanged(object sender, EventArgs e)
        {

            if (chkKontejner.Checked == true)
            {
                chkZaVoz.Checked = false;
                chkUsluge.Checked = false;
                RefreshDataGridKontejnere();

            }

          
        }

        private void dataGridView4_SelectionChanged(object sender, EventArgs e)
        {
            foreach (DataGridViewRow row in dataGridView4.Rows)
            {
                if (row.Selected )
                {
                    var cell = row.Cells[0].Value;
                    if (cell != null)
                    { PozoviUslugu(row.Cells[0].Value.ToString()); }
                }
            }
          
        }

        private void dataGridView5_SelectionChanged(object sender, EventArgs e)
        {
            foreach (DataGridViewRow row in dataGridView5.Rows)
            {
                if (row.Selected)
                {
                   txtSifraUsluge.Text = row.Cells[0].Value.ToString();
                    RefreshDataGridUsluga();
                }
            }
        }

        private void chkZaVoz_CheckedChanged(object sender, EventArgs e)
        {
            if (chkZaVoz.Checked == true)
            {
                chkKontejner.Checked = false;
                chkUsluge.Checked = false;
            
            }
        }

        private void chkUsluge_CheckedChanged(object sender, EventArgs e)
        {
            if (chkUsluge.Checked == true)
            {
                chkZaVoz.Checked = false;
                chkKontejner.Checked = false;
              //  RefreshDataGridKontejnere();

            }
        }

        private void UvozDokumenta_Load(object sender, EventArgs e)
        {
            txtSifraUvoza.Text = pomSifra;
            txtPlanID.Text = pomNadredjeni;
            chkZaVoz.Checked = true;
            if (pomNadredjeni == "0")
            {
                RefreshDataGridUsluga();
                chkKontejner.Checked = true;
                chkZaVoz.Checked=false;
                chkZaVoz.Enabled = false;
            }
            else
            {
                RefreshDataGridCeoVoz();
                RefreshDataGridUslugaSvePoVozu();
                RefreshDataGridUsluga();
                chkKontejner.Checked = false;
                chkZaVoz.Checked = true;
            }
            if (pomUsluga == "1")
            {
                chkUsluge.Checked = true;
                txtSifraUvoza.Text = pomNadredjeni;
                txtPlanID.Text = "0";
                txtSifraUsluge.Text = pomSifra;

            
                PozoviUslugu(txtSifraUvoza.Text);
                RefreshDataGridUslugaWindows();
                dataGridView5.SelectAll();
            }
          
           // RefreshDataGridCeoVoz();
            RefreshDataGrid();
            RefreshDataGridKontejnere();
        }

        private void chkZaVoz_CheckedChanged_1(object sender, EventArgs e)
        {
            if (chkZaVoz.Checked == true)
            {
                chkKontejner.Checked = false;
                chkUsluge.Checked=false;

            }
            if (chkKontejner.Checked == true)
            {
                chkZaVoz.Checked = false;
                chkUsluge.Checked = false;

            }

            if (chkUsluge.Checked == true)
            {
                chkZaVoz.Checked = false;
                chkKontejner.Checked = false;

            }
        }

        private void dataGridView3_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
           
        }

        private void dataGridView3_SelectionChanged(object sender, EventArgs e)
        {
            try
            {
                foreach (DataGridViewRow row in dataGridView3.Rows)
                {
                    if (row.Selected)
                    {
                        txtSifra.Text = row.Cells[0].Value.ToString();
                        txtPutanja.Text = row.Cells[2].Value.ToString();

                    }
                }


            }
            catch
            {
                MessageBox.Show("Nije uspela selekcija stavki");
            }
        }
    }
}
