using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Saobracaj.Dokumenta
{
    public partial class frmKontejneriNaPrijemnici : Form
    {
        string uKontejner;
        public frmKontejneriNaPrijemnici()
        {
            InitializeComponent();
            PrimeniSava();
        }

        public frmKontejneriNaPrijemnici(string ulazkontejner)
        {
            InitializeComponent();
            uKontejner = ulazkontejner;
            RefreshDataGridPoKontejneru();
            PrimeniSava();
        }


        private void RefreshDataGridPoKontejneru()
        {
            var select = " SELECT top 20 n1.[ID],  DatumPrijema as ETA,  CASE WHEN n1.StatusPrijema = 0 " +
" THEN '1-Najava' ELSE '2-Prijem' END as Status,  n1.VremeDolaska as VremeDolaska   " +
"  FROM[dbo].[PrijemKontejneraVoz] as n1 inner join PrijemKontejneraVozStavke as vs on n1.ID = vs.IDNadredjenog" +
  " where  vs.BrojKontejnera = @Kontejner order by n1.[ID] desc"; // OPR-25: poslednjih 20 prijema, ne najstarijih
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);
            dataAdapter.SelectCommand.Parameters.AddWithValue("@Kontejner", uKontejner ?? ""); // OPR-26: parametar umesto spajanja teksta

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new DataSet();
            dataAdapter.Fill(ds);
            dataGridView1.ReadOnly = true;
            dataGridView1.DataSource = ds.Tables[0];

            DataGridViewColumn column = dataGridView1.Columns[0];
            dataGridView1.Columns[0].HeaderText = "ID";
            dataGridView1.Columns[0].Width = 50;

            DataGridViewColumn column2 = dataGridView1.Columns[1];
            dataGridView1.Columns[1].HeaderText = "ETA";
            dataGridView1.Columns[1].Width = 100;

            DataGridViewColumn column3 = dataGridView1.Columns[2];
            dataGridView1.Columns[2].HeaderText = "Status prijema";
            dataGridView1.Columns[2].Width = 80;


            DataGridViewColumn column4 = dataGridView1.Columns[3];
            dataGridView1.Columns[3].HeaderText = "ATA";
            dataGridView1.Columns[3].Width = 80;

        }


        private void frmKontejneriNaPrijemnici_Load(object sender, EventArgs e)
        {

        }
    }
}
