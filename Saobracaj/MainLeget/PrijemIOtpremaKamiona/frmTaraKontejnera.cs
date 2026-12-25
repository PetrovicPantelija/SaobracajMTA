using Org.BouncyCastle.Asn1.Cmp;
using Saobracaj.Dokumenta.TrainListItem;
using Saobracaj.Izvoz;
using Saobracaj.Skladista_main;
using Syncfusion.Windows.Forms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    public partial class frmTaraKontejnera: Form
    {
        int brUsluge = 0;
        public frmTaraKontejnera(int Usluga)
        {
            brUsluge = Usluga;
            InitializeComponent();
            txtTaraKontejnera.Maximum = decimal.MaxValue;
            txtTaraKontejnera.Minimum = 0; // ili decimal.MinValue ako su dozvoljeni negativni brojevi
            txtTaraKontejnera.DecimalPlaces = 2;
            txtNovaTaraKontejnera.Maximum = decimal.MaxValue;
            txtNovaTaraKontejnera.Minimum = 0; // ili decimal.MinValue ako su dozvoljeni negativni brojevi
            txtNovaTaraKontejnera.DecimalPlaces = 2;
            txtTaraKontejnera.Controls[0].Enabled = false;
            txtTaraKontejnera.InterceptArrowKeys = false;
            txtTaraKontejnera.KeyPress += (s, e) => e.Handled = true;
            ChangeTextBox();
            VratiPodatke();
            PrimeniSava();
        }

        private void ChangeTextBox()
        {
            this.BackColor = Color.White;
            this.commandBarController1.Style = Syncfusion.Windows.Forms.VisualStyle.Office2010;
            this.commandBarController1.Office2010Theme = Office2010Theme.Managed;
            Office2010Colors.ApplyManagedColors(this, Color.White);
            //  toolStripHeader.BackColor = Color.FromArgb(240, 240, 248);
            //  toolStripHeader.ForeColor = Color.FromArgb(51, 51, 54);
            // meniHeader.Visible = false;
            this.ControlBox = true;
            // this.FormBorderStyle = FormBorderStyle.FixedSingle;

            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                // toolStripHeader.Visible = false;
                //meniHeader.Visible = true;
                //meniHeader.Visible = false;
                this.Icon = Saobracaj.Properties.Resources.LegetIconPNG;
                // this.FormBorderStyle = FormBorderStyle.None;
                this.BackColor = Color.White;
                Office2010Colors.ApplyManagedColors(this, Color.White);

                //foreach (Control control in groupBox1.Controls)
                //{
                //    if (control is System.Windows.Forms.Button buttons)
                //    {

                //        buttons.BackColor = Color.FromArgb(90, 199, 249); // Example: Change background color  -- Svetlo plava
                //        buttons.ForeColor = Color.White;  //51; 51; 54  - Pozadina Bela
                //        buttons.Font = new System.Drawing.Font("Helvetica", 9);  // Example: Change font
                //        buttons.FlatStyle = FlatStyle.Flat;
                //    }
                //}


                foreach (System.Windows.Forms.Control control in this.Controls)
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
                //meniHeader.Visible = false;
                //meniHeader.Visible = true;
                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
                //  this.BackColor = Color.White;
                // toolStripHeader.Visible = true;
            }
        }
        private void VratiPodatke()
        {

            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();
            //i.Brodar, BookingBrodara, VrstaKontejnera, i.Izvoznik, VrstaBrodskePlombe, BrodskaPlomba," +
            //                                "NaslovSlanjaStatusa, ADR, NacinPakovanja, Inspekcija, CutOffPort," +
            //                                "Vaganje, Tara,  DatumKreiranja, BrojStavkePorudzbenice, i.Scenario , " +
            //                                " Klijent2, Napomena2REf, Klijent3, Napomena3REf, i.OpisPosla, i.Link, KvalitetKontejnera,i. Korisnik, ADR, Vaganje, NacinPakovanja " +
            SqlCommand cmd = new SqlCommand(
             "SELECT ik.ID , ik.BrojKontejnera, ik.Tara  " +
             "FROM  IzvozKonacna ik " +
             " INNER JOIN RadniNalogInterni rni ON ik.ID= rni.BrojOsnov " +
             "where rni.ID = " + brUsluge, con);

            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {

                txtID.Text = dr["ID"].ToString();
                txtBrKontejnera.Text = dr["BrojKontejnera"].ToString();
                txtTaraKontejnera.Text = dr["Tara"].ToString();
                txtNovaTaraKontejnera.Text = dr["Tara"].ToString();



            }
            con.Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            decimal staraTara = txtTaraKontejnera.Value;
            decimal novaTara = txtNovaTaraKontejnera.Value;

            if (novaTara == staraTara)
            {
                MessageBox.Show(
                    "Nije izvršeno snimanje jer je nova vrednost ista kao stara.",
                    "Obaveštenje",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                return;
            }

            InsertIzvoz ins = new InsertIzvoz();
            try
            {
                ins.UpdateTaraKontejnera(brUsluge, novaTara);
                staraTara = novaTara; // ažuriraj staru vrednost posle uspešnog snimanja
                MessageBox.Show("Uspešno snimljena nova tara kontejnera.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri čuvanju tara vrednosti: " + ex.Message);
            }
        }
    }
}
