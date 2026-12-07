using Microsoft.ReportingServices.Diagnostics.Internal;
using Saobracaj.MainLeget.Pretovari;
using Syncfusion.Windows.Forms;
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
using Testiranje.Sifarnici;

namespace Saobracaj.Izvoz
{
    public partial class Vaganje : Form
    {
        public string connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
        string tKorisnik = Saobracaj.Sifarnici.frmLogovanje.user;

        string brojKontejnera;
        string  Vozilo, Vozac;
        int kontID, vrsta;
        bool status = false;
        bool zavrsenoVaganje = false;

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
              //  meniHeader.Visible = false;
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
              //  meniHeader.Visible = true;
                panelHeader.Visible = false;
                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
                //  this.BackColor = Color.White;
                // toolStripHeader.Visible = true;
            }
        }
        public Vaganje()
        {
            InitializeComponent();
            ChangeTextBox();
        }
        public Vaganje(string kontejner,int KontID, string VoziloK, string Vozac)
        {
            InitializeComponent();
            ChangeTextBox();
            brojKontejnera = kontejner;
           
            kontID = KontID;
            Vozilo = VoziloK;
        }
        

        private void Vaganje_Load(object sender, EventArgs e)
        {
            txtKontejner.Text = brojKontejnera;
            cbovrstakontejnera.SelectedValue = vrsta;
            txtKontID.Text = kontID.ToString();

            SqlConnection conn = new SqlConnection(connection);

            var TipKontenjera = "Select ID,SkNaziv from TipKontenjera order by ID";
            var daTK = new SqlDataAdapter(TipKontenjera, conn);
            var daDS = new System.Data.DataSet();
            daTK.Fill(daDS);
            cbovrstakontejnera.DataSource = daDS.Tables[0];
            cbovrstakontejnera.DisplayMember = "SkNaziv";
            cbovrstakontejnera.ValueMember = "ID";


            VratiVrstuKontejnera(txtKontID.Text);

            FillGV();
        }

        private void VratiVrstuKontejnera(string KontID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand(" select VrstaKontejnera, BrojKontejnera, Vozilo, Cirada from IzvozKonacna " +
             " where IzvozKonacna.ID = " + KontID, con);

            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {

                cbovrstakontejnera.SelectedValue = Convert.ToInt32(dr["VrstaKontejnera"].ToString());
                txtKontejner.Text = dr["BrojKontejnera"].ToString();
                txtVozilo.Text = dr["Vozilo"].ToString();
                // Cerada/platforma iz kontejnera, ne iz dizajnera: bira proceduru za upis neta i šablon izveštaja
                // (isto kao VratiPodatke, Cirada = 2 je cerada)
                bool cerada = dr["Cirada"].ToString() == "2";
                chkCirada.Checked = cerada;
                chkPlatforma.Checked = !cerada;
            }

            con.Close();

        }

        private void button1_Click(object sender, EventArgs e)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand("Select ID From Vaganje Where IzvozKonacnaID='" + txtKontID.Text+"'", con);

            SqlDataReader dr = cmd.ExecuteReader();
            if (dr.HasRows)
            {
                MessageBox.Show("Kontejner je već vagan!");
                return;
            }
            else
            {
                InsertIzvoz ins = new InsertIzvoz();
                ins.InsVaganje(Convert.ToInt32(txtKontID.Text), txtVozilo.Text, txtKontejner.Text.ToString().TrimEnd(),  txtVagarskaPotvrda.Text.ToString().TrimEnd(), Convert.ToDecimal(txtBruto.Text),
                    Convert.ToDecimal(txtTara.Text), Convert.ToDecimal(txtNeto.Text), Convert.ToDateTime(dtpDatumMerenja.Value), Sifarnici.frmLogovanje.user, txtRoba.Text);
            }
            con.Close();
            FillGV();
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


        }
        private void FillGV()
        {
            
            // Forma je otvorena za jedan kontejner: prikazuju se samo njegova vaganja, inače izbor reda
            // (prvi red se bira sam) prepiše kontejner u formi i vaganje se snimi na drugi kontejner.
            var select = "select Vaganje.ID, Kamion, VagarskaPotvrdaBroj, Bruto, Vaganje.Tara, Neto, DatumMerenja, IzvozKonacnaID,  IZvozKonacna.BrojKontejnera, IzvozKonacna.VrstaKontejnera, IzvozKonacna.Cirada, Roba from Vaganje inner join IzvozKonacna on IzvozKonacna.ID = IzvozKonacnaID " +
                (kontID > 0 ? "where Vaganje.IzvozKonacnaID = @KontID " : "") +
                "order by Vaganje.ID desc";
            SqlConnection conn = new SqlConnection(connection);
            var da = new SqlDataAdapter(select, conn);
            if (kontID > 0)
                da.SelectCommand.Parameters.AddWithValue("@KontID", kontID);
            var ds = new System.Data.DataSet();
            da.Fill(ds);
            dataGridView1.ReadOnly = true;
            dataGridView1.DataSource = ds.Tables[0];

            PodesiDatagridView(dataGridView1);
            /*
            dataGridView1.BorderStyle = BorderStyle.None;
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(238, 239, 249);
            dataGridView1.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dataGridView1.DefaultCellStyle.SelectionBackColor = Color.DarkGray;
            dataGridView1.DefaultCellStyle.SelectionForeColor = Color.WhiteSmoke;
            dataGridView1.BackgroundColor = Color.White;

            dataGridView1.EnableHeadersVisualStyles = false;
            dataGridView1.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(51, 51, 54);
            dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(240, 240, 248); ;

            */
        }


        private void txtNeto_MouseEnter(object sender, EventArgs e)
        {
            if(txtBruto.Text!="" && txtTara.Text != "")
            {
                decimal neto;
                neto = Convert.ToDecimal(txtBruto.Text) - Convert.ToDecimal(txtTara.Text);
                txtNeto.Text = neto.ToString();
            }
        }
        int ID;
        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            foreach(DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Selected)
                {
                    ID = Convert.ToInt32(row.Cells["ID"].Value.ToString());
                    txtID.Text = row.Cells["ID"].Value.ToString();
                    // Izabran postojeći red: Sačuvaj menja to vaganje
                    status = false;
                    VratiPodatke(txtID.Text);

                }
            }
        }

        private void button21_Click(object sender, EventArgs e)
        {
            try
            {
           
                if (zavrsenoVaganje == true || PoveriDaLiJeUradjena() == 1)
                {
                    MessageBox.Show("Nije dozvoljeno snimanje kada je usluga vaganja završena!");
                    return;
                }

                if (txtTara.Value > txtBruto.Value)
                {
                    MessageBox.Show("Tara ne može biti veća od bruto težine.");
                    return;
                }
                PreracunajNeto();

                int kontIDProvera;
                if (!int.TryParse(txtKontID.Text, out kontIDProvera) || kontIDProvera <= 0)
                {
                    MessageBox.Show("Kontejner nije izabran.");
                    return;
                }

                // Prazan ID (Sačuvaj bez Novi, kontejner još nije vagan) znači novo vaganje
                if (status == true || txtID.Text.Trim() == "")
                {
                    // Jedan kontejner se vaga samo jednom: postojeće vaganje se menja, ne dodaje se novo
                    if (VratiPostojeceVaganje(Convert.ToInt32(txtKontID.Text)) > 0)
                    {
                        MessageBox.Show("Kontejner je već vagan! Izaberite postojeće vaganje i izmenite ga.");
                        return;
                    }

                    InsertIzvoz ins = new InsertIzvoz();
                    ins.InsVaganje(Convert.ToInt32(txtKontID.Text), txtVozilo.Text, txtKontejner.Text.ToString().TrimEnd(), txtVagarskaPotvrda.Text.ToString().TrimEnd(), Convert.ToDecimal(txtBruto.Text),
                        Convert.ToDecimal(txtTara.Text), Convert.ToDecimal(txtNeto.Text), Convert.ToDateTime(dtpDatumMerenja.Value), Sifarnici.frmLogovanje.user, txtRoba.Text);
                    status = false;

                    // Posle prvog upisa forma prelazi u režim izmene upravo upisanog vaganja
                    int noviID = VratiPostojeceVaganje(Convert.ToInt32(txtKontID.Text));
                    if (noviID > 0)
                    {
                        ID = noviID;
                        txtID.Text = noviID.ToString();
                    }
                }
                else
                {
                    //int TipCenovnika ,int Komitent, double Cena , int VrstaManipulacije ,DateTime  Datum , string Korisnik
                    InsertIzvoz upd = new InsertIzvoz();
                    upd.UpdVaganje(Convert.ToInt32(txtID.Text), Convert.ToInt32(txtKontID.Text), txtVozilo.Text, txtKontejner.Text.ToString().TrimEnd(), txtVagarskaPotvrda.Text.ToString().TrimEnd(), Convert.ToDecimal(txtBruto.Text),
                        Convert.ToDecimal(txtTara.Text), Convert.ToDecimal(txtNeto.Text), Convert.ToDateTime(dtpDatumMerenja.Value), Sifarnici.frmLogovanje.user, txtRoba.Text);
                }
                if (chkCirada.Checked == true)
                {
                    InsertIzvoz upd = new InsertIzvoz();
                    upd.UpdateIzvozKonacnaCirada(Convert.ToInt32(txtKontID.Text), Convert.ToDecimal(txtNeto.Text));
                }
                else
                {
                    InsertIzvoz upd = new InsertIzvoz();
                    upd.UpdateIzvozKonacnaPlatforma(Convert.ToInt32(txtKontID.Text), Convert.ToDecimal(txtNeto.Text));
                }


                UpisiLog(Convert.ToInt32(txtKontID.Text));
                FillGV();


                /*
                var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
                SqlConnection con = new SqlConnection(s_connection);

                con.Open();

                SqlCommand cmd = new SqlCommand("Select ID From Vaganje Where IzvozKonacnaID='" + txtKontID.Text + "'", con);

                SqlDataReader dr = cmd.ExecuteReader();
                if (dr.HasRows)
                {
                    MessageBox.Show("Kontejner je već vagan!");
                    return;
                }
                else
                {
               
                }
                con.Close();
               */
            }
            catch (Exception ex)
            {
                MessageBox.Show("Vaganje nije sačuvano: " + ex.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        // Vraća ID poslednjeg vaganja za kontejner (IzvozKonacna.ID), 0 ako vaganja nema
        private int VratiPostojeceVaganje(int izvozKonacnaID)
        {
            using (SqlConnection con = new SqlConnection(connection))
            using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 ID FROM Vaganje WHERE IzvozKonacnaID = @KontID ORDER BY ID DESC", con))
            {
                cmd.Parameters.AddWithValue("@KontID", izvozKonacnaID);
                con.Open();
                object result = cmd.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                    return 0;
                return Convert.ToInt32(result);
            }
        }

        private void UpisiLog(int uslugaidID)
        {

            InsertIzvoz ink = new InsertIzvoz();



            System.Data.DataTable dtPodaci = VratiPodatkeZaLog(uslugaidID);
            // ink.InsertKontejnerLog(Convert.ToInt32(textBox1.Text), poruka1, vreme1, lokacija, tKorisnik);

            if (dtPodaci == null || dtPodaci.Rows.Count == 0)
            {
                return;
            }

            int scenario;
            int.TryParse(dtPodaci.Rows[0]["Scenario"].ToString(), out scenario);
            switch (scenario)
            {
                // GRUPA I
                case 13:
                case 26:
                    string poruka = "Izvršeno je vaganje";

                    DateTime? vreme = null;
                    string lokacija = string.Empty;

                    int kontejnerID = Convert.ToInt32(dtPodaci.Rows[0]["ID"].ToString());

                    // Čitanje lokacije
                    if (dtPodaci.Rows[0]["MestoSpustanjaPunogKontejnera"] != DBNull.Value)
                    {
                        lokacija = dtPodaci.Rows[0]["MestoSpustanjaPunogKontejnera"].ToString();
                    }


                    // Datum dolaska kamiona na kapiju
                    if (dtPodaci.Rows[0]["DatumMerenja"] != DBNull.Value)
                    {
                        vreme = Convert.ToDateTime(dtPodaci.Rows[0]["DatumMerenja"]);
                    }

                 

                   ink.InsertKontejnerLog(kontejnerID, poruka, vreme, lokacija, tKorisnik);
                       
                   break;
            }


        }

        private System.Data.DataTable VratiPodatkeZaLog(int? kontejnerID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            System.Data.DataTable dt = new System.Data.DataTable();


            using (SqlConnection con = new SqlConnection(s_connection))
            {

                // Jedan red: poslednje vaganje kontejnera (spoj sa RadniNalogInterni je davao više redova
                // pa je Rows[0] bio proizvoljan, a nijedna njegova kolona se ne koristi)
                string query = @"SELECT TOP 1 i.ID, i.Scenario,
                        LTRIM(RTRIM(mu.Naziv)) AS MestoSpustanjaPunogKontejnera, vg.DatumMerenja
                        FROM IzvozKonacna i
                             LEFT JOIN MestaUtovara mu ON i.MestoPreuzimanja2 = mu.ID
                             LEFT JOIN Vaganje vg on vg.IzvozKonacnaID =  i.ID
                        WHERE i.ID = @KontID
                        ORDER BY vg.ID DESC";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@KontID", (object)kontejnerID ?? DBNull.Value);

                try
                {
                    con.Open();
                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        dt.Load(dr);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Vaganje je sačuvano, ali upis u istoriju kontejnera nije uspeo: " + ex.Message, "Upozorenje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            return dt;


        }


        private void button23_Click(object sender, EventArgs e)
        {
            int tip = 0;
            if (chkCirada.Checked == true)
            { tip = 1; }
            IzvestajVaganja frm = new IzvestajVaganja(ID,tip);
            frm.Show();
        }

        private void button22_Click(object sender, EventArgs e)
        {
            status = true;
            txtID.Text = "";
            txtID.Enabled = false;
           // txtNaziv.Text = "";
        }

        private void txtBruto_Leave(object sender, EventArgs e)
        {
            PreracunajNeto();
        }

        private void txtTara_Leave(object sender, EventArgs e)
        {
            PreracunajNeto();
        }

        // Dok tara nije manja od bruto (npr. tara se unosi prva), neto ostaje 0; polje ne prima negativan broj.
        private void PreracunajNeto()
        {
            decimal neto = txtBruto.Value - txtTara.Value;
            if (neto < txtNeto.Minimum)
                neto = txtNeto.Minimum;
            if (neto > txtNeto.Maximum)
                neto = txtNeto.Maximum;
            txtNeto.Value = neto;
        }

        private void btnZavrsenoVaganje_Click(object sender, EventArgs e)
        {

            if ( PoveriDaLiJeUradjena() == 1)
            {
                MessageBox.Show("Vaganje je već završeno!");
                return;
            }

            InsertPretovari ins1 = new InsertPretovari();
            if (!string.IsNullOrWhiteSpace(txtKontID.Text))
            {
                ins1.PromeniStatusVaganje(Convert.ToInt32(txtKontID.Text));
                zavrsenoVaganje = true;

                MessageBox.Show("Vaganje je završeno.");
            }
        }

        private int PoveriDaLiJeUradjena()
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;

            int jeUradjen = 0;

            if (string.IsNullOrWhiteSpace(txtKontID.Text))
            {
                return 0;
            }

            // Upit proverava da li postoji zapis za zadati id (ili idSelektovaneUsluge) sa IDManipulacijaJed = 102
            // i direktno vraća vrednost kolone Uradjen (1 ili 0)
            string query = @"SELECT TOP 1 ISNULL(Uradjen, 0)
                     FROM RadniNalogInterni  
                     WHERE BrojOsnov = @ID 
                       AND IDManipulacijaJed IN (102)
                     ORDER BY ID DESC";

            using (SqlConnection con = new SqlConnection(s_connection))
            {
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    // Napomena: Ako treba da koristite parametar metode umesto txtID.Text, 
                    // zamenite 'Convert.ToInt32(txtID.Text)' sa 'idSelektovaneUsluge'
                    cmd.Parameters.AddWithValue("@ID", Convert.ToInt32(txtKontID.Text));

                    con.Open();
                    object result = cmd.ExecuteScalar();

                    if (result != null && result != DBNull.Value)
                    {
                        jeUradjen = Convert.ToInt32(result) == 1 ? 1 : 0;
                    }
                }
            }

            return jeUradjen;
        }


        // Vrednost iz baze za NumericUpDown: NULL daje 0, a broj se drži u granicama polja
        private decimal DecimalIliNula(object vrednost, System.Windows.Forms.NumericUpDown polje)
        {
            decimal broj = 0;
            if (vrednost != null && vrednost != DBNull.Value)
                broj = Convert.ToDecimal(vrednost);
            if (broj < polje.Minimum)
                broj = polje.Minimum;
            if (broj > polje.Maximum)
                broj = polje.Maximum;
            return broj;
        }

        private void VratiPodatke(string ID)
        {
         
                var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
                SqlConnection con = new SqlConnection(s_connection);

                con.Open();

                SqlCommand cmd = new SqlCommand(" select Vaganje.ID, Kamion, VagarskaPotvrdaBroj, Vaganje.Bruto as Bruto, Vaganje.Tara, Neto, DatumMerenja, IzvozKonacnaID, IZvozKonacna.BrojKontejnera, IzvozKonacna.VrstaKontejnera, IzvozKonacna.Cirada, IzvozKonacna.Taraz, Vaganje.Roba from Vaganje inner join IzvozKonacna on IzvozKonacna.ID = IzvozKonacnaID " +
                 " where Vaganje.ID = " + ID, con);

                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {

                    // NULL vrednosti (npr. prazan IzvozKonacna.Taraz) ne obaraju izbor reda
                    if (dr["VrstaKontejnera"] != DBNull.Value)
                        cbovrstakontejnera.SelectedValue = Convert.ToInt32(dr["VrstaKontejnera"].ToString());
                    txtKontID.Text = dr["IzvozKonacnaID"].ToString();
                    txtKontejner.Text = dr["BrojKontejnera"].ToString();
                    txtVagarskaPotvrda.Text = dr["VagarskaPotvrdaBroj"].ToString();
                    txtVozilo.Text = dr["Kamion"].ToString();
                    txtBruto.Value = DecimalIliNula(dr["Bruto"], txtBruto);
                    txtNeto.Value = DecimalIliNula(dr["Neto"], txtNeto);
                    txtTara.Value = DecimalIliNula(dr["Tara"], txtTara);
                    if (dr["DatumMerenja"] != DBNull.Value)
                        dtpDatumMerenja.Value = Convert.ToDateTime(dr["DatumMerenja"]);
                    txtTaraZ.Value = DecimalIliNula(dr["TaraZ"], txtTaraZ);
                    txtRoba.Text = dr["Roba"].ToString();
                if (dr["Cirada"].ToString() == "2")
                {
                    chkCirada.Checked = true;
                    chkPlatforma.Checked = false;
                }
                else
                {
                    chkCirada.Checked = false;
                    chkPlatforma.Checked = true;
                }
            }

                con.Close();

        }

        private void button2_Click(object sender, EventArgs e)
        {
            int tip = 0;
            if (chkCirada.Checked == true)
            { tip = 1; }
            IzvestajVaganja frm = new IzvestajVaganja(ID, tip);
            frm.Show();
        }
    }
    
}
