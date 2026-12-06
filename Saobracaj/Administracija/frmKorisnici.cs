using Saobracaj.Sifarnici;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.Administracija
{
    public partial class frmKorisnici : Syncfusion.Windows.Forms.Office2010Form
    {
        private string Kor = Sifarnici.frmLogovanje.user.ToString();
        private bool status = false;

        public frmKorisnici()
        {
            InitializeComponent();

        }
        private void RefreshDataGrid()
        {
            var select = " Select Korisnik, DeSifra from Korisnici";
            // var select = "SELECT RkShippingItemPak.ShippingItemPakId as ID, RkShipping.ShippingNo as BarkodUtovara, RkShipping.BrojIstovara as BrojUtovara, RkShipping.DatumIstovara as DatumUtovara, RkShipping.BrojUtovara as BrojIstovara,  RkShipping.DatumUtovara as DatumIstovara , Saloni.MestoIsporuke, RkShippingItemPak.PaketName, RkShippingItemPak.LargoPakId, RkShippingItemPak.LargoNaziv, RkShippingItemPak.Paleta, RkShippingItemPak.Tezina,  RkShippingItemPak.LargoDimenzija  FROM [dbo].RkShippingItemPak inner join RkShipping on [dbo].RkShippingItemPak.ShipingIDz = RkShipping.[ShippingID] inner join SysKomitenti on RkShipping.KupacIDz = SysKomitenti.KomintentID inner join Saloni on RkShipping.SalonIDz = Saloni.SifraKomintentaMestoIsporuke where RkShipping.Vozilo  = '" + cboVozila.Text + "' and RkShipping.DatumUtovara = '" + cboDatumUtovara.Text + "' and RkShipping.DatumUtovara = '" + cboDatumUtovara.Text + "'";
            var s_connection =Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new DataSet();
            dataAdapter.Fill(ds);
            dataGridView1.ReadOnly = true;
            dataGridView1.DataSource = ds.Tables[0];

            dataGridView1.BorderStyle = BorderStyle.None;
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(238, 239, 249);
            dataGridView1.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dataGridView1.DefaultCellStyle.SelectionBackColor = Color.DarkTurquoise;
            dataGridView1.DefaultCellStyle.SelectionForeColor = Color.WhiteSmoke;
            dataGridView1.BackgroundColor = Color.White;

            dataGridView1.EnableHeadersVisualStyles = false;
            dataGridView1.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(20, 25, 72);
            dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            //string value = dataGridView3.Rows[0].Cells[0].Value.ToString();

            DataGridViewColumn column = dataGridView1.Columns[0];
            dataGridView1.Columns[0].HeaderText = "Korisnik";
            dataGridView1.Columns[0].Width = 150;

            DataGridViewColumn column2 = dataGridView1.Columns[1];
            dataGridView1.Columns[1].HeaderText = "Largo";
            dataGridView1.Columns[1].Width = 100;
        }

        private void frmKorisnici_Load(object sender, EventArgs e)
        {
            var select3 = "  Select DeSifra, (Rtrim(DeIme) + ' ' +Rtrim(DePriimek)) as Naziv from Delavci where DeSifStat = 'A' order by DeIme";
            var s_connection3 = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection3 = new SqlConnection(s_connection3);
            var c3 = new SqlConnection(s_connection3);
            var dataAdapter3 = new SqlDataAdapter(select3, c3);

            var commandBuilder3 = new SqlCommandBuilder(dataAdapter3);
            var ds3 = new DataSet();
            dataAdapter3.Fill(ds3);
            cboLargoKorisnik.DataSource = ds3.Tables[0];
            cboLargoKorisnik.DisplayMember = "Naziv";
            cboLargoKorisnik.ValueMember = "DeSifra";

            RefreshDataGrid();
        }

        private void tsNew_Click(object sender, EventArgs e)
        {
            txtSifra.Text = "";
            txtOpis.Text = "";
            status = true;
        }

        private void tsSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSifra.Text))
            {
                MessageBox.Show("Izaberite korisnika u tabeli ili kliknite Novi.", "Korisnici", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                InsertKorisnici ins = new InsertKorisnici();
                if (status == true)
                {
                    ins.InsKorisnici(txtSifra.Text, txtOpis.Text, 0, Convert.ToInt32(cboLargoKorisnik.SelectedValue));
                    status = false;
                }
                else
                {
                    int izmenjeno = ins.UpdateKorisnici(txtSifra.Text, txtOpis.Text, Convert.ToInt32(cboLargoKorisnik.SelectedValue));
                    if (izmenjeno == 0)
                    {
                        MessageBox.Show("Korisnik „" + txtSifra.Text.Trim() + "“ ne postoji. Za novog korisnika kliknite Novi.", "Korisnici", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
                RefreshDataGrid();
                MessageBox.Show("Sačuvano.", "Korisnici", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Korisnici", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void tsDelete_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Obrisati izabrani zapis?", "Brisanje", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            InsertKorisnici ins = new InsertKorisnici();
            ins.DeleteKorisnici(txtSifra.Text);
            RefreshDataGrid();
            status = false;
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
                        txtOpis.Text = row.Cells[1].Value.ToString();
                        cboLargoKorisnik.SelectedValue = row.Cells[2].Value.ToString();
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