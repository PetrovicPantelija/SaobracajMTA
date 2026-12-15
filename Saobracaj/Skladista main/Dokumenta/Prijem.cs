using Microsoft.ReportingServices.Diagnostics.Internal;
using Saobracaj.Skladista;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace Saobracaj.Skladista_main.Dokumenta
{
    public partial class Prijem : Form
    {
        public string connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;

        string Tip = "Prijem";
        int IDInterni;
        string Ulaz;
        string Vrsta;
        string Korisnik = Saobracaj.Sifarnici.frmLogovanje.user;

        public Prijem(int iDInterni, string ulaz, string vrsta, string korisnik)
        {
            InitializeComponent();
            IDInterni = iDInterni;
            Ulaz = ulaz;
            Vrsta = vrsta;
            Korisnik = korisnik;

            btnStorno.Text = "";
            btnStorno.Enabled = false;
            btnIspravka.Text = "";
            btnIspravka.Enabled = false;
            btnSaglasnost.Text = "";
            btnSaglasnost.Enabled = false;
            btnPrijemnica.Text = "";
            btnPrijemnica.Enabled = false;
            panel5.Visible = false;

            cboMagacinskiBroj.Visible = false;
            btnMagacinskiBroj.Visible = false;
            label3.Visible = false;

            if (Vrsta == "Carinsko")
            {
                textBox1.Text = Saobracaj.Administracija.Podesavanja.CarinskoSkladiste(); // OSK-34: Leget 1008
            }
        }
        public Prijem(int iDInterni, string ulaz, string vrsta, string korisnik,int brojRN)
        {
            InitializeComponent();
            IDInterni = iDInterni;
            Ulaz = ulaz;
            Vrsta = vrsta;
            Korisnik = korisnik;
            txtID.Text = brojRN.ToString();

            btnStorno.Text = "";
            btnStorno.Enabled = false;
            btnIspravka.Text = "";
            btnIspravka.Enabled = false;
            btnSaglasnost.Text = "";
            btnSaglasnost.Enabled = false;
            btnPrijemnica.Text = "";
            btnPrijemnica.Enabled = false;
            panel5.Visible = false;

            cboMagacinskiBroj.Visible = false;
            btnMagacinskiBroj.Visible = false;
            label3.Visible = false; 

            if (Vrsta == "Carinsko")
            {
                textBox1.Text = Saobracaj.Administracija.Podesavanja.CarinskoSkladiste(); // OSK-34: Leget 1008
            }
        }
        public Prijem(int id, string ulaz,string vrsta)
        {
            InitializeComponent();
            txtID.Text = id.ToString();

            Ulaz = ulaz;
            Vrsta = vrsta;
            panel5.Visible = false;
            VratiMagacinskiPredmet();
        }
        private void Prijem_Load(object sender, EventArgs e)
        {
            FillCombo();
            InitTable();
            FillMagacinskiBroj();
            FillDodatneUsluge(txtID.Text);
            if (txtID.Text != "")
            {
                VratiPodatke(Convert.ToInt32(txtID.Text));
            }
            txtMbID.Enabled = true;
            txtMbNaziv.Enabled = true;
        }
        private void VratiPodatke(int id)
        {
            var conn = new SqlConnection(connection);
            conn.Open();
            var cmd = new SqlCommand(@"SELECT [ID]
      ,[Status]
      ,[Datum]
      ,[Korisnik]
      ,[VrstaRN]
      ,[TipRN]
      ,[CarinskoSkladiste]
      ,[MagacinskiBroj]
      ,[Nalogodavac]
      ,[CarinskiPostupak]
      ,[OpisPosla]
      ,[VlasnikRobe]
      ,[VrstaRobe]
      ,[NacinPakovanja]
      ,[OstalaSkladista]
      ,[PIB]
      ,[VrstaPrevoznogSredstvaOtprema]
      ,[VrstaKamionaOtprema]
      ,[VoziloOtprema]
      ,[VozacOtprema]
      ,[BrojLKOtprema]
      ,[BrojTelefonaOtprema]
      ,[OdredisnaCarinarnicaOtpremaOtprema]
      ,[SpediterOtprema]
      ,[KontakOsobaSpediteraOtprema]
      ,[MestoIstovaraOtprema]
      ,[AdresaOtprema]
      ,[KontaktOsobaIstovarOtprema]
      ,[PlaniraniDatumOtpema]
      ,[PlaniraniDatum2Otprema]
      ,[BrojKontejneraOtprema]
      ,[VrstaPrevoznogSredstvaPrijem]
      ,[VrstaKamionaPrijem]
      ,[VoziloPrijem]
      ,[VozacPrijem]
      ,[BrojLKPrijem]
      ,[BrojTelefonaPrijem]
      ,[OdredisnaCarinarnicaPrijem]
      ,[SpediterPrijem]
      ,[KontakOsobaSpediteraPrijem]
      ,[MestoIstovaraPrijem]
      ,[AdresaPrijem]
      ,[KontaktOsobaIstovarPrijem]
      ,[PlaniraniDatumPrijem]
      ,[PlaniraniDatum2Prijem]
      ,[BrojKontejneraPrijem]
      ,[PosebniUslovi]
      ,[DodatneUslugeID]
      ,[Napomena]
      ,[Aktivan]
      ,[Formiran]
    FROM RadniNalogSkladista
    Where ID=" + id, conn);
            SqlDataReader dr = cmd.ExecuteReader();
            while (dr.Read())
            {
                txtID.Text = dr["ID"].ToString();
                Vrsta = dr["VrstaRN"].ToString();
                Tip = dr["TipRN"].ToString();
                textBox1.Text = dr["CarinskoSkladiste"].ToString();
                cboNalogodavac.SelectedValue = Convert.ToInt32(dr["Nalogodavac"].ToString());
                cboCarinskiPostupak.SelectedValue = Convert.ToInt32(dr["CarinskiPostupak"].ToString());
                txtOpisPosla.Text = dr["OpisPosla"].ToString();
                cboVlasnikRobe.SelectedValue = Convert.ToInt32(dr["VlasnikRobe"].ToString());
                txtNacinPakovanja.Text = dr["NacinPakovanja"].ToString();
                txtVrstaRobe.Text = dr["VrstaRobe"].ToString();
                cboADR.SelectedValue = Convert.ToInt32(dr["OstalaSkladista"].ToString());
                txtPIB.Text = dr["PIB"].ToString();
                cboTipTransportaPrijem.SelectedValue = Convert.ToInt32(dr["VrstaPrevoznogSredstvaPrijem"].ToString());
                cboVrstaKamionaPrijem.SelectedValue = Convert.ToInt32(dr["VrstaKamionaPrijem"].ToString());
                txtVoziloPrijem.Text = dr["VoziloPrijem"].ToString();
                txtVozacPrijem.Text = dr["VozacPrijem"].ToString();
                txtLKPrijem.Text = dr["BrojLKPrijem"].ToString();
                txtTelefonPrijem.Text = dr["BrojTelefonaPrijem"].ToString();
                cboCarinarnicaPrijem.SelectedValue = Convert.ToInt32(dr["OdredisnaCarinarnicaPrijem"].ToString());
                cboSpediterPrijem.SelectedValue = Convert.ToInt32(dr["SpediterPrijem"].ToString());
                txtKontakOsobaSpediterPrijem.Text = dr["KontakOsobaSpediteraPrijem"].ToString();
                cboMestoIstovaraPrijem.SelectedValue = Convert.ToInt32(dr["MestoIstovaraPrijem"].ToString());
                txtAdresaPrijem.Text = dr["AdresaPrijem"].ToString();
                txtKontaktOsobaPrijem.Text = dr["KontaktOsobaIstovarPrijem"].ToString();
                planiranoVremePrijem.Value = Convert.ToDateTime(dr["PlaniraniDatumPrijem"].ToString());
                novoVremePrijem.Value = Convert.ToDateTime(dr["PlaniraniDatum2Prijem"].ToString());
                txtKontejnerPrijem.Text = dr["BrojKontejneraPrijem"].ToString();
                txtPosebniUslovi.Text = dr["PosebniUslovi"].ToString();
                txtNapomena.Text = dr["Napomena"].ToString();
                Aktivan = Convert.ToInt32(dr["Aktivan"].ToString());
                Formiran = Convert.ToInt32(dr["Formiran"].ToString());
                MagacinskiBroj = Convert.ToInt32(dr["MagacinskiBroj"].ToString());
                if (MagacinskiBroj != 0)
                {
                    cboMagacinskiBroj.SelectedValue = MagacinskiBroj;
                }
            }
            conn.Close();
        }
        private void FillCombo()
        {
            SqlConnection conn = new SqlConnection(connection);

            var dodatneUsluge = "SELECT ID, RTRIM(Naziv) AS Naziv FROM VrstaManipulacije ORDER BY ID ASC";
            var daDodatneUsluge = new SqlDataAdapter(dodatneUsluge, conn);
            var dsDodatneUsluge = new System.Data.DataSet();
            daDodatneUsluge.Fill(dsDodatneUsluge);
            cboDodatneUsluge.DataSource = dsDodatneUsluge.Tables[0];
            cboDodatneUsluge.DisplayMember = "Naziv";
            cboDodatneUsluge.ValueMember = "ID";

            var nalogodava = "Select PaSifra,PaNaziv From Partnerji order by PaNaziv";
            var daNalogodava = new SqlDataAdapter(nalogodava, conn);
            var dsNalogodava = new System.Data.DataSet();
            daNalogodava.Fill(dsNalogodava);
            cboNalogodavac.DataSource = dsNalogodava.Tables[0];
            cboNalogodavac.DisplayMember = "PaNaziv";
            cboNalogodavac.ValueMember = "PaSifra";

            var partner = "Select PaSifra,PaNaziv From Partnerji order by PaNaziv";
            var partAD = new SqlDataAdapter(partner, conn);
            var partDS = new System.Data.DataSet();
            partAD.Fill(partDS);
            cboVlasnikRobe.DataSource = partDS.Tables[0];
            cboVlasnikRobe.DisplayMember = "PaNaziv";
            cboVlasnikRobe.ValueMember = "PaSifra";

            var carinskiPostupak = "Select id,Naziv from VrstaCarinskogPostupka order by id asc";
            var carinskiPostupakDa = new SqlDataAdapter(carinskiPostupak, conn);
            var carinskiPostupakDs = new System.Data.DataSet();
            carinskiPostupakDa.Fill(carinskiPostupakDs);
            cboCarinskiPostupak.DataSource = carinskiPostupakDs.Tables[0];
            cboCarinskiPostupak.DisplayMember = "Naziv";
            cboCarinskiPostupak.ValueMember = "id";

            var spediter = "Select PaSifra,PaNaziv From Partnerji Where Spediter=1 order by PaSifra desc";
            var daSpediter = new SqlDataAdapter(spediter, conn);
            var dsSpediter = new System.Data.DataSet();
            daSpediter.Fill(dsSpediter);
            cboSpediterPrijem.DataSource = dsSpediter.Tables[0];
            cboSpediterPrijem.DisplayMember = "PaNaziv";
            cboSpediterPrijem.ValueMember = "PaSifra";
            Saobracaj.Pomocni.ComboPretraga.Ukljuci(cboSpediterPrijem);


            var vrstaVozila = "Select ID,Naziv From VrstePrevoznogSredstva order by ID asc";
            var daVrstaVozila = new SqlDataAdapter(vrstaVozila, conn);
            var dsVrstaVozila = new System.Data.DataSet();
            daVrstaVozila.Fill(dsVrstaVozila);
            cboTipTransportaPrijem.DataSource = dsVrstaVozila.Tables[0];
            cboTipTransportaPrijem.DisplayMember = "Naziv";
            cboTipTransportaPrijem.ValueMember = "ID";



            var vrstaKamiona = "Select ID,Naziv From VrstaVozila order by ID asc";
            var daVrstaKamiona = new SqlDataAdapter(vrstaKamiona, conn);
            var dsVrstaKamiona = new System.Data.DataSet();
            daVrstaKamiona.Fill(dsVrstaKamiona);
            cboVrstaKamionaPrijem.DataSource = dsVrstaKamiona.Tables[0];
            cboVrstaKamionaPrijem.DisplayMember = "Naziv";
            cboVrstaKamionaPrijem.ValueMember = "ID";


            var carinarnica = "Select ID,Naziv From Carinarnice order by ID asc";
            var daCarinarnica = new SqlDataAdapter(carinarnica, conn);
            var dsCarinarnica = new System.Data.DataSet();
            daCarinarnica.Fill(dsCarinarnica);
            cboCarinarnicaPrijem.DataSource = dsCarinarnica.Tables[0];
            cboCarinarnicaPrijem.DisplayMember = "Naziv";
            cboCarinarnicaPrijem.ValueMember = "ID";
            cboCarinarnicaPrijem.SelectedValue = 140;



            var mu = "select ID, Naziv from MestaUtovara order by Naziv";
            var muAD = new SqlDataAdapter(mu, conn);
            var muDS = new System.Data.DataSet();
            muAD.Fill(muDS);
            cboMestoIstovaraPrijem.DataSource = muDS.Tables[0];
            cboMestoIstovaraPrijem.DisplayMember = "Naziv";
            cboMestoIstovaraPrijem.ValueMember = "ID";
            cboMestoIstovaraPrijem.SelectedValue = 2;
        }
        DataTable dtUsluge = new DataTable();
        private void InitTable()
        {
            dtUsluge = new DataTable();
            dtUsluge.Columns.Add("UslugaID", typeof(int));
            dtUsluge.Columns.Add("Naziv", typeof(string));

            dgvUsluge.AutoGenerateColumns = true;
            dgvUsluge.DataSource = dtUsluge;
        }
        private void FillDodatneUsluge(string rn)
        {
            dtUsluge.Rows.Clear();

            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();

                string query = @"SELECT d.Usluga, RTRIM(v.Naziv) Naziv
                         FROM RNCarinskoSkladisteDodatneUsluge d
                         INNER JOIN VrstaManipulacije v ON d.Usluga = v.ID
                         WHERE d.RN = @RN";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@RN", rn);

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            dtUsluge.Rows.Add(
                                Convert.ToInt32(dr["Usluga"]),
                                dr["Naziv"].ToString()
                            );
                        }
                    }
                }
            }
        }
        private void FillMagacinskiBroj()
        {
            SqlConnection conn = new SqlConnection(connection);

            if (Vrsta == "Carinsko")
            {
                var partner5 = "Select ID, " + MagacinskiBrojOznaka.IzrazSaNazivom(connection, "ID", "Naziv") + " as Naziv from MagacinskiBrojCarinski order by ID Desc";
                var partAD5 = new SqlDataAdapter(partner5, conn);
                var partDS5 = new System.Data.DataSet();
                partAD5.Fill(partDS5);
                cboMagacinskiBroj.DataSource = partDS5.Tables[0];
                cboMagacinskiBroj.DisplayMember = "Naziv";
                cboMagacinskiBroj.ValueMember = "ID";

                var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
                SqlConnection myConnection = new SqlConnection(s_connection);
                var c = new SqlConnection(s_connection);
                var dataAdapter = new SqlDataAdapter(partner5, c);

                var commandBuilder = new SqlCommandBuilder(dataAdapter);
                var ds = new System.Data.DataSet();
                dataAdapter.Fill(ds);
                dataGridView1.ReadOnly = true;
                dataGridView1.DataSource = ds.Tables[0];

                conn.Open();

                int id;

                using (SqlCommand cmd = new SqlCommand(
                    "SELECT ISNULL(MIN(ID), 0) FROM MagacinskiBrojCarinski WHERE Naziv = ''", conn))
                {
                    id = Convert.ToInt32(cmd.ExecuteScalar());
                }

                if (id != 0)
                {
                    txtMbID.Text = id.ToString();
                    txtMbID.Enabled = false;
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(
                        "SELECT ISNULL(MAX(ID), 0) + 1 FROM MagacinskiBrojCarinski", conn))
                    {
                        id = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    txtMbID.Text = id.ToString();
                    txtMbID.Enabled = false;
                }

                conn.Close();
            }
        }

        private void btnMagacinskiBroj_Click(object sender, EventArgs e)
        {
            FillMagacinskiBroj();
            panel5.Visible = true;
            btnMbSave.Enabled = true;
            btnMbNazad.Enabled= true;
        }
        int MagacinskiBroj;
        int Aktivan;
        private void cboMagacinskiBroj_SelectionChangeCommitted(object sender, EventArgs e)
        {
            MagacinskiBroj = Convert.ToInt32(cboMagacinskiBroj.SelectedValue);
            if (MagacinskiBroj != 0)
            {
                Aktivan = 1;
            }
        }
        private void btnMbSave_Click(object sender, EventArgs e)
        {
            try
            {
                InsertCarinskoSkladiste ins = new InsertCarinskoSkladiste();

                if (Vrsta == "Carinsko")
                {
                    int magacinskiBroj;

                    if (!int.TryParse(txtMbID.Text, out magacinskiBroj))
                    {
                        MessageBox.Show("ID magacinskog broja nije ispravan.");
                        return;
                    }

                    string naziv = txtMbNaziv.Text.Trim();

                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();

                        bool postoji;

                        using (SqlCommand cmd = new SqlCommand(
                            "SELECT COUNT(*) FROM MagacinskiBrojCarinski WHERE ID = @ID", conn))
                        {
                            cmd.Parameters.AddWithValue("@ID", magacinskiBroj);

                            int brojRedova = Convert.ToInt32(cmd.ExecuteScalar());
                            postoji = brojRedova > 0;
                        }

                        if (postoji)
                        {
                            ins.UpdateMagacinskiBrojCarinski(magacinskiBroj, naziv);
                        }
                        else
                        {
                            ins.InsertMagacinskiBrojCarinski(magacinskiBroj, naziv);
                        }
                    }

                    MagacinskiBroj = magacinskiBroj;

                    FillMagacinskiBroj();

                    cboMagacinskiBroj.SelectedValue = MagacinskiBroj;

                    Aktivan = 1;
                    panel5.Visible = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Snimi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        private void btnMbNazad_Click(object sender, EventArgs e)
        {
            panel5.Visible = false;
        }

        private void btnDodaj_Click(object sender, EventArgs e)
        {

            int id = Convert.ToInt32(cboDodatneUsluge.SelectedValue);
            string naziv = cboDodatneUsluge.Text;

            foreach (DataRow row in dtUsluge.Rows)
            {
                if ((int)row["UslugaID"] == id)
                {
                    MessageBox.Show("Usluga je već dodata.");
                    return;
                }
            }

            dtUsluge.Rows.Add(id, naziv);
        }

        private void btnIzbaci_Click(object sender, EventArgs e)
        {
            if (dgvUsluge.CurrentRow == null)
                return;

            dgvUsluge.Rows.Remove(dgvUsluge.CurrentRow);
        }
        int PIB;
        private void cboVlasnikRobe_SelectionChangeCommitted(object sender, EventArgs e)
        {
            var conn = new SqlConnection(connection);
            conn.Open();
            var cmd = new SqlCommand("SELECT PaEMatSt1 from Partnerji Where PaSifra=" + Convert.ToInt32(cboVlasnikRobe.SelectedValue), conn);
            SqlDataReader dr = cmd.ExecuteReader();
            while (dr.Read())
            {
                PIB = Convert.ToInt32(dr[0].ToString());
                txtPIB.Text = PIB.ToString();
            }
            conn.Close();
        }
        int Formiran = 0;

        // OS-03: dodatne usluge naloga se brišu i ponovo upisuju u jednoj transakciji (iste procedure kao
        // InsertSkladista.DeleteDodatneUsluge i InsertDodatneUsluge); greška u sredini vraća usluge kakve su bile pre snimanja.
        // idPoStavci: svaka usluga dobija sledeći ID (kao petlja sa idUsluge++); vraća ID posle poslednje usluge.
        private int SnimiDodatneUslugeTransakcijom(int idUsluge, int rn, bool idPoStavci = false)
        {
            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    using (SqlCommand cmd = new SqlCommand("DeleteRnCarinskoSkladisteDodatneUsluge", conn, tran))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@RN", SqlDbType.Int).Value = rn;
                        cmd.ExecuteNonQuery();
                    }
                    foreach (DataRow row in dtUsluge.Rows)
                    {
                        using (SqlCommand cmd = new SqlCommand("InsertRnCarinskoSkladisteDodatneUsluge", conn, tran))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.Parameters.Add("@ID", SqlDbType.Int).Value = idUsluge;
                            cmd.Parameters.Add("@RN", SqlDbType.Int).Value = rn;
                            cmd.Parameters.Add("@Usluga", SqlDbType.Int).Value = Convert.ToInt32(row["UslugaID"]);
                            cmd.ExecuteNonQuery();
                        }
                        if (idPoStavci)
                            idUsluge++;
                    }
                    tran.Commit();
                }
            }
            return idUsluge;
        }

        private void btnSnimi_Click(object sender, EventArgs e)
        {
            InsertSkladista ins = new InsertSkladista();
            if (txtID.Text != "")
            {
                try
                {
                    int idUsluge = 0;
                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("Select Max(ID)+1 From RNCarinskoSkladisteDodatneUsluge", conn))
                        {
                            SqlDataReader dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {

                                    idUsluge = Convert.ToInt32(dr[0].ToString());
                            }
                        }
                    }
                    // OS-03: brisanje i ponovni upis dodatnih usluga u jednoj transakciji
                    idUsluge = SnimiDodatneUslugeTransakcijom(idUsluge, Convert.ToInt32(txtID.Text), true);

                    ins.UpdateRadniNalog(Convert.ToInt32(txtID.Text), "Kreiran", DateTime.Now, Korisnik, Vrsta, Tip, textBox1.Text.ToString().TrimEnd(), MagacinskiBroj, Convert.ToInt32(cboNalogodavac.SelectedValue),
                        Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtOpisPosla.Text.ToString().TrimEnd(), Convert.ToInt32(cboVlasnikRobe.SelectedValue), txtVrstaRobe.Text.ToString().TrimEnd(),
                        txtNacinPakovanja.Text.ToString().TrimEnd(), Convert.ToInt32(cboADR.SelectedValue), Convert.ToInt32(txtPIB.Text),

                        // Polja za OTPREMU: ova forma ih nema, zato se u helper šalje null,
                        // a helper ih u SQL šalje kao DBNull.Value.
                        null, null, null, null, null, null,
                        null, null, null,
                        null, null, null,
                        null, null, null,
                        Convert.ToInt32(cboTipTransportaPrijem.SelectedValue), Convert.ToInt32(cboVrstaKamionaPrijem.SelectedValue),
                        txtVoziloPrijem.Text.ToString().TrimEnd(), txtVozacPrijem.Text.ToString().TrimEnd(), txtLKPrijem.Text.ToString().TrimEnd(), txtTelefonPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboCarinarnicaPrijem.SelectedValue),
                        Convert.ToInt32(cboSpediterPrijem.SelectedValue), txtKontakOsobaSpediterPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboMestoIstovaraPrijem.SelectedValue), txtAdresaPrijem.Text.ToString().TrimEnd(), txtKontaktOsobaPrijem.Text.ToString().TrimEnd(),
                        Convert.ToDateTime(planiranoVremePrijem.Value), Convert.ToDateTime(novoVremePrijem.Value), txtKontejnerPrijem.Text.ToString().TrimEnd(), txtPosebniUslovi.Text.ToString().TrimEnd(), idUsluge,
                        txtNapomena.Text.ToString().TrimEnd(), Aktivan, Formiran);

                    if (Ulaz == "")
                    {
                        ins.InsertRNInterni(3, Korisnik);
                    }
                    else
                    {
                        //Ovaj update nije potreban samo u direktnim a videcemo i tu
                       // ins.UpdateRNInterni(IDInterni, Convert.ToInt32(txtID.Text));
                    }

                    MessageBox.Show("RADNI NALOG SAČUVAN");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("ERROR Update \n:" + ex.ToString());
                    return;
                }
            }
            else
            {
                try
                {
                    int rn = 0;

                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();

                        using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(MAX(ID),0)+1 FROM RadniNalogSkladista", conn))
                        {
                            object result = cmd.ExecuteScalar();
                            rn = Convert.ToInt32(result);
                        }
                    }

                    int IdUsluge = 0;

                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();

                        using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(MAX(ID),0)+1 FROM RNCarinskoSkladisteDodatneUsluge", conn))
                        {
                            object result = cmd.ExecuteScalar();
                            IdUsluge = Convert.ToInt32(result);
                        }
                    }

                    foreach (DataRow row in dtUsluge.Rows)
                    {
                        int valueMember = Convert.ToInt32(row["UslugaID"]);
                        ins.InsertDodatneUsluge(IdUsluge, rn, valueMember);
                        IdUsluge++;
                    }

                    ins.InsertRadniNalog("Kreiran", DateTime.Now, Korisnik, Vrsta, Tip, textBox1.Text.ToString().TrimEnd(), MagacinskiBroj, Convert.ToInt32(cboNalogodavac.SelectedValue),
                        Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtOpisPosla.Text.ToString().TrimEnd(), Convert.ToInt32(cboVlasnikRobe.SelectedValue), txtVrstaRobe.Text.ToString().TrimEnd(),
                        txtNacinPakovanja.Text.ToString().TrimEnd(), Convert.ToInt32(cboADR.SelectedValue), Convert.ToInt32(txtPIB.Text),

                        // Polja za OTPREMU: ova forma ih nema, zato se u helper šalje null,
                        // a helper ih u SQL šalje kao DBNull.Value.
                        null, null, null, null, null, null,
                        null, null, null,
                        null, null, null,
                        null, null, null,
                        Convert.ToInt32(cboTipTransportaPrijem.SelectedValue), Convert.ToInt32(cboVrstaKamionaPrijem.SelectedValue),
                        txtVoziloPrijem.Text.ToString().TrimEnd(), txtVozacPrijem.Text.ToString().TrimEnd(), txtLKPrijem.Text.ToString().TrimEnd(), txtTelefonPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboCarinarnicaPrijem.SelectedValue),
                        Convert.ToInt32(cboSpediterPrijem.SelectedValue), txtKontakOsobaSpediterPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboMestoIstovaraPrijem.SelectedValue), txtAdresaPrijem.Text.ToString().TrimEnd(), txtKontaktOsobaPrijem.Text.ToString().TrimEnd(),
                        Convert.ToDateTime(planiranoVremePrijem.Value), Convert.ToDateTime(novoVremePrijem.Value), txtKontejnerPrijem.Text.ToString().TrimEnd(), txtPosebniUslovi.Text.ToString().TrimEnd(), IdUsluge,
                        txtNapomena.Text.ToString().TrimEnd(), Aktivan, Formiran);


                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("select Max(ID) as ID from RadniNalogSkladista", conn))
                        {
                            SqlDataReader dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                txtID.Text = dr["ID"].ToString();
                            }
                        }
                        conn.Close();
                    }

                    if (Ulaz == "")
                    {
                        ins.InsertRNInterni(3, Korisnik);
                    }
                    else
                    {
                        ins.UpdateRNInterni(IDInterni, Convert.ToInt32(txtID.Text));
                    }

                    MessageBox.Show("RADNI NALOG KREIRAN");

                }
                catch (Exception ex)
                {
                    MessageBox.Show("ERROR Insert \n:" + ex.ToString());
                    return;
                }
            }
        }

        private void btnFormiranRN_Click(object sender, EventArgs e)
        {
            InsertSkladista ins = new InsertSkladista();
            if (Formiran == 1)
            {
                MessageBox.Show("RADNI NALOG JE VEĆ FORMIRAN");
                return;
            }
            else
            {
                Formiran = 1;
                try
                {
                    int idUsluge = 0;
                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("Select top 1 ID From RNCarinskoSkladisteDodatneUsluge Where RN=" + Convert.ToInt32(txtID.Text), conn))
                        {
                            SqlDataReader dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                idUsluge = Convert.ToInt32(dr[0].ToString());
                            }
                        }
                    }
                    // OS-03: brisanje i ponovni upis dodatnih usluga u jednoj transakciji
                    SnimiDodatneUslugeTransakcijom(idUsluge, Convert.ToInt32(txtID.Text));

                    ins.UpdateRadniNalog(Convert.ToInt32(txtID.Text), "Kreiran", DateTime.Now, Korisnik, Vrsta, Tip, textBox1.Text.ToString().TrimEnd(), MagacinskiBroj, Convert.ToInt32(cboNalogodavac.SelectedValue),
                        Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtOpisPosla.Text.ToString().TrimEnd(), Convert.ToInt32(cboVlasnikRobe.SelectedValue), txtVrstaRobe.Text.ToString().TrimEnd(),
                        txtNacinPakovanja.Text.ToString().TrimEnd(), Convert.ToInt32(cboADR.SelectedValue), Convert.ToInt32(txtPIB.Text),

                        // Polja za OTPREMU: ova forma ih nema, zato se u helper šalje null,
                        // a helper ih u SQL šalje kao DBNull.Value.
                        null, null, null, null, null, null,
                        null, null, null,
                        null, null, null,
                        null, null, null,
                        Convert.ToInt32(cboTipTransportaPrijem.SelectedValue), Convert.ToInt32(cboVrstaKamionaPrijem.SelectedValue),
                        txtVoziloPrijem.Text.ToString().TrimEnd(), txtVozacPrijem.Text.ToString().TrimEnd(), txtLKPrijem.Text.ToString().TrimEnd(), txtTelefonPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboCarinarnicaPrijem.SelectedValue),
                        Convert.ToInt32(cboSpediterPrijem.SelectedValue), txtKontakOsobaSpediterPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboMestoIstovaraPrijem.SelectedValue), txtAdresaPrijem.Text.ToString().TrimEnd(), txtKontaktOsobaPrijem.Text.ToString().TrimEnd(),
                        Convert.ToDateTime(planiranoVremePrijem.Value), Convert.ToDateTime(novoVremePrijem.Value), txtKontejnerPrijem.Text.ToString().TrimEnd(), txtPosebniUslovi.Text.ToString().TrimEnd(), idUsluge,
                        txtNapomena.Text.ToString().TrimEnd(), Aktivan, Formiran);

                    MessageBox.Show("RADNI NALOG SAČUVAN");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("ERROR Update \n:" + ex.ToString());
                    return;
                }
            }
        }

        private void btnStorno_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Da li ste sigurni da želite stornirati ovaj RN?", "Storno RN", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                InsertSkladista ins = new InsertSkladista();
                try
                {
                    int idUsluge = 0;
                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("Select top 1 ID From RNCarinskoSkladisteDodatneUsluge Where RN=" + Convert.ToInt32(txtID.Text), conn))
                        {
                            SqlDataReader dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                idUsluge = Convert.ToInt32(dr[0].ToString());
                            }
                        }
                        conn.Close();
                    }

                    ins.UpdateRadniNalog(Convert.ToInt32(txtID.Text), "Storniran", DateTime.Now, Korisnik, Vrsta, Tip, textBox1.Text.ToString().TrimEnd(), MagacinskiBroj, Convert.ToInt32(cboNalogodavac.SelectedValue),
                        Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtOpisPosla.Text.ToString().TrimEnd(), Convert.ToInt32(cboVlasnikRobe.SelectedValue), txtVrstaRobe.Text.ToString().TrimEnd(),
                        txtNacinPakovanja.Text.ToString().TrimEnd(), Convert.ToInt32(cboADR.SelectedValue), Convert.ToInt32(txtPIB.Text),
                        null, null, null, null, null, null,
                        null, null, null,
                        null, null, null,
                        null, null, null,
                        Convert.ToInt32(cboTipTransportaPrijem.SelectedValue), Convert.ToInt32(cboVrstaKamionaPrijem.SelectedValue),
                        txtVoziloPrijem.Text.ToString().TrimEnd(), txtVozacPrijem.Text.ToString().TrimEnd(), txtLKPrijem.Text.ToString().TrimEnd(), txtTelefonPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboCarinarnicaPrijem.SelectedValue),
                        Convert.ToInt32(cboSpediterPrijem.SelectedValue), txtKontakOsobaSpediterPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboMestoIstovaraPrijem.SelectedValue), txtAdresaPrijem.Text.ToString().TrimEnd(), txtKontaktOsobaPrijem.Text.ToString().TrimEnd(),
                        Convert.ToDateTime(planiranoVremePrijem.Value), Convert.ToDateTime(novoVremePrijem.Value), txtKontejnerPrijem.Text.ToString().TrimEnd(), txtPosebniUslovi.Text.ToString().TrimEnd(), idUsluge,
                        txtNapomena.Text.ToString().TrimEnd(), Aktivan, Formiran);

                    if (MagacinskiBroj != 0)
                    {
                        ins.DeleteMagacinskiBrojCarinski(MagacinskiBroj);
                    }
                    if (IDInterni != 0)
                    {
                        using (SqlConnection conn = new SqlConnection(connection))
                        {
                            conn.Open();
                            using (SqlCommand cmd = new SqlCommand("Select ID From RadniNalogInterni Where TipRN='RN20' and BrojRN=" + Convert.ToInt32(txtID.Text), conn))
                            {
                                using (SqlDataReader dr = cmd.ExecuteReader())
                                {
                                    if (dr.HasRows)
                                    {
                                        while (dr.Read())
                                        {
                                            int idInterni = Convert.ToInt32(dr["ID"].ToString());
                                            ins.RadniNalogStorniranInterni(idInterni, Convert.ToInt32(txtID.Text));
                                        }
                                    }

                                }
                            }
                        }
                    }
                    MessageBox.Show("RN je storniran!");

                }
                catch (Exception ex)
                {
                    MessageBox.Show("ERROR Storno:\n" + ex.ToString());
                }
            }
            else
            {
                return;
            }
        }

        private void btnIspravka_Click(object sender, EventArgs e)
        {
            InsertSkladista ins = new InsertSkladista();
            if (txtID.Text != "")
            {
                try
                {
                    int idUsluge = 0;
                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("Select top 1 ID From RNCarinskoSkladisteDodatneUsluge Where RN=" + Convert.ToInt32(txtID.Text), conn))
                        {
                            SqlDataReader dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                idUsluge = Convert.ToInt32(dr[0].ToString());
                            }
                        }
                    }
                    // OS-03: brisanje i ponovni upis dodatnih usluga u jednoj transakciji
                    SnimiDodatneUslugeTransakcijom(idUsluge, Convert.ToInt32(txtID.Text));

                    ins.UpdateRadniNalog(Convert.ToInt32(txtID.Text), "Kreiran", DateTime.Now, Korisnik, Vrsta, Tip, textBox1.Text.ToString().TrimEnd(), MagacinskiBroj, Convert.ToInt32(cboNalogodavac.SelectedValue),
                        Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtOpisPosla.Text.ToString().TrimEnd(), Convert.ToInt32(cboVlasnikRobe.SelectedValue), txtVrstaRobe.Text.ToString().TrimEnd(),
                        txtNacinPakovanja.Text.ToString().TrimEnd(), Convert.ToInt32(cboADR.SelectedValue), Convert.ToInt32(txtPIB.Text),
                        null, null, null, null, null, null,
                        null, null, null,
                        null, null, null,
                        null, null, null,
                        Convert.ToInt32(cboTipTransportaPrijem.SelectedValue), Convert.ToInt32(cboVrstaKamionaPrijem.SelectedValue),
                        txtVoziloPrijem.Text.ToString().TrimEnd(), txtVozacPrijem.Text.ToString().TrimEnd(), txtLKPrijem.Text.ToString().TrimEnd(), txtTelefonPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboCarinarnicaPrijem.SelectedValue),
                        Convert.ToInt32(cboSpediterPrijem.SelectedValue), txtKontakOsobaSpediterPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboMestoIstovaraPrijem.SelectedValue), txtAdresaPrijem.Text.ToString().TrimEnd(), txtKontaktOsobaPrijem.Text.ToString().TrimEnd(),
                        Convert.ToDateTime(planiranoVremePrijem.Value), Convert.ToDateTime(novoVremePrijem.Value), txtKontejnerPrijem.Text.ToString().TrimEnd(), txtPosebniUslovi.Text.ToString().TrimEnd(), idUsluge,
                        txtNapomena.Text.ToString().TrimEnd(), Aktivan, Formiran);

                    if (Ulaz != "")
                    {
                        ins.InsertRNInterni(3, Korisnik);
                    }
                    else
                    {
                        ins.UpdateRNInterni(IDInterni, Convert.ToInt32(txtID.Text));
                    }

                    MessageBox.Show("RADNI NALOG SAČUVAN");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("ERROR Update \n:" + ex.ToString());
                    return;
                }
            }
        }

        private void btnPrijemnica_Click(object sender, EventArgs e)
        {
            if (Aktivan == 0)
            {
                MessageBox.Show("RN nije aktivan!");
                return;
            }

            if (Formiran == 0)
            {
                MessageBox.Show("RN nije formiran!");
                return;
            }

            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuBezPrava(() => new Prijemnica(Tip,Vrsta,Convert.ToInt32(txtID.Text)));
        }

        private void dataGridView1_SelectionChanged(object sender, EventArgs e)
        {
            foreach(DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.Selected)
                {
                    txtMbID.Text = row.Cells[0].Value.ToString();
                    txtMbNaziv.Text = row.Cells[1].Value.ToString();
                }
            }
        }

        private void button24_Click(object sender, EventArgs e)
        {
            InsertSkladista ins = new InsertSkladista();
            if (txtID.Text != "")
            {
                try
                {
                    int idUsluge = 0;
                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("Select Max(ID)+1 From RNCarinskoSkladisteDodatneUsluge", conn))
                        {
                            SqlDataReader dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {

                                idUsluge = Convert.ToInt32(dr[0].ToString());
                            }
                        }
                    }
                    // OS-03: brisanje i ponovni upis dodatnih usluga u jednoj transakciji
                    idUsluge = SnimiDodatneUslugeTransakcijom(idUsluge, Convert.ToInt32(txtID.Text), true);

                    ins.UpdateRadniNalog(Convert.ToInt32(txtID.Text), "Kreiran", DateTime.Now, Korisnik, Vrsta, Tip, textBox1.Text.ToString().TrimEnd(), MagacinskiBroj, Convert.ToInt32(cboNalogodavac.SelectedValue),
                        Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtOpisPosla.Text.ToString().TrimEnd(), Convert.ToInt32(cboVlasnikRobe.SelectedValue), txtVrstaRobe.Text.ToString().TrimEnd(),
                        txtNacinPakovanja.Text.ToString().TrimEnd(), Convert.ToInt32(cboADR.SelectedValue), Convert.ToInt32(txtPIB.Text),

                        // Polja za OTPREMU: ova forma ih nema, zato se u helper šalje null,
                        // a helper ih u SQL šalje kao DBNull.Value.
                        null, null, null, null, null, null,
                        null, null, null,
                        null, null, null,
                        null, null, null,
                        Convert.ToInt32(cboTipTransportaPrijem.SelectedValue), Convert.ToInt32(cboVrstaKamionaPrijem.SelectedValue),
                        txtVoziloPrijem.Text.ToString().TrimEnd(), txtVozacPrijem.Text.ToString().TrimEnd(), txtLKPrijem.Text.ToString().TrimEnd(), txtTelefonPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboCarinarnicaPrijem.SelectedValue),
                        Convert.ToInt32(cboSpediterPrijem.SelectedValue), txtKontakOsobaSpediterPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboMestoIstovaraPrijem.SelectedValue), txtAdresaPrijem.Text.ToString().TrimEnd(), txtKontaktOsobaPrijem.Text.ToString().TrimEnd(),
                        Convert.ToDateTime(planiranoVremePrijem.Value), Convert.ToDateTime(novoVremePrijem.Value), txtKontejnerPrijem.Text.ToString().TrimEnd(), txtPosebniUslovi.Text.ToString().TrimEnd(), idUsluge,
                        txtNapomena.Text.ToString().TrimEnd(), Aktivan, Formiran);

                    if (Ulaz == "")
                    {
                        ins.InsertRNInterni(3, Korisnik);
                    }
                    else
                    {
                        //Ovaj update nije potreban samo u direktnim a videcemo i tu
                        // ins.UpdateRNInterni(IDInterni, Convert.ToInt32(txtID.Text));
                    }

                    MessageBox.Show("RADNI NALOG SAČUVAN");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("ERROR Update \n:" + ex.ToString());
                    return;
                }
            }
            else
            {
                try
                {
                    int rn = 0;

                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();

                        using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(MAX(ID),0)+1 FROM RadniNalogSkladista", conn))
                        {
                            object result = cmd.ExecuteScalar();
                            rn = Convert.ToInt32(result);
                        }
                    }

                    int IdUsluge = 0;

                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();

                        using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(MAX(ID),0)+1 FROM RNCarinskoSkladisteDodatneUsluge", conn))
                        {
                            object result = cmd.ExecuteScalar();
                            IdUsluge = Convert.ToInt32(result);
                        }
                    }

                    foreach (DataRow row in dtUsluge.Rows)
                    {
                        int valueMember = Convert.ToInt32(row["UslugaID"]);
                        ins.InsertDodatneUsluge(IdUsluge, rn, valueMember);
                        IdUsluge++;
                    }

                    ins.InsertRadniNalog("Kreiran", DateTime.Now, Korisnik, Vrsta, Tip, textBox1.Text.ToString().TrimEnd(), MagacinskiBroj, Convert.ToInt32(cboNalogodavac.SelectedValue),
                        Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtOpisPosla.Text.ToString().TrimEnd(), Convert.ToInt32(cboVlasnikRobe.SelectedValue), txtVrstaRobe.Text.ToString().TrimEnd(),
                        txtNacinPakovanja.Text.ToString().TrimEnd(), Convert.ToInt32(cboADR.SelectedValue), Convert.ToInt32(txtPIB.Text),

                        // Polja za OTPREMU: ova forma ih nema, zato se u helper šalje null,
                        // a helper ih u SQL šalje kao DBNull.Value.
                        null, null, null, null, null, null,
                        null, null, null,
                        null, null, null,
                        null, null, null,
                        Convert.ToInt32(cboTipTransportaPrijem.SelectedValue), Convert.ToInt32(cboVrstaKamionaPrijem.SelectedValue),
                        txtVoziloPrijem.Text.ToString().TrimEnd(), txtVozacPrijem.Text.ToString().TrimEnd(), txtLKPrijem.Text.ToString().TrimEnd(), txtTelefonPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboCarinarnicaPrijem.SelectedValue),
                        Convert.ToInt32(cboSpediterPrijem.SelectedValue), txtKontakOsobaSpediterPrijem.Text.ToString().TrimEnd(), Convert.ToInt32(cboMestoIstovaraPrijem.SelectedValue), txtAdresaPrijem.Text.ToString().TrimEnd(), txtKontaktOsobaPrijem.Text.ToString().TrimEnd(),
                        Convert.ToDateTime(planiranoVremePrijem.Value), Convert.ToDateTime(novoVremePrijem.Value), txtKontejnerPrijem.Text.ToString().TrimEnd(), txtPosebniUslovi.Text.ToString().TrimEnd(), IdUsluge,
                        txtNapomena.Text.ToString().TrimEnd(), Aktivan, Formiran);


                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("select Max(ID) as ID from RadniNalogSkladista", conn))
                        {
                            SqlDataReader dr = cmd.ExecuteReader();
                            while (dr.Read())
                            {
                                txtID.Text = dr["ID"].ToString();
                            }
                        }
                        conn.Close();
                    }

                    if (Ulaz == "")
                    {
                        ins.InsertRNInterni(3, Korisnik);
                    }
                    else
                    {
                        ins.UpdateRNInterni(IDInterni, Convert.ToInt32(txtID.Text));
                    }

                    MessageBox.Show("RADNI NALOG KREIRAN");

                }
                catch (Exception ex)
                {
                    MessageBox.Show("ERROR Insert \n:" + ex.ToString());
                    return;
                }
            }
        }

        private void button25_Click(object sender, EventArgs e)
        {
            try
            {
                int VratiNalogID = VratiNalogIDF();
                Saobracaj.Uvoz.InsertRadniNalogInterni ins1 = new Saobracaj.Uvoz.InsertRadniNalogInterni();
                ins1.UpdRadniNalogInterniIzvozSkladistePotvrdjen(Convert.ToInt32(VratiNalogID));

                MessageBox.Show("LO nalog potvrdjen");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Potvrda LO naloga nije završena: " + ex.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        int VratiNalogIDF()
        {
            int nalogID = 0;
            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("select ID from RadniNalogInterni where TipRN = 'RN20' and BrojRN =" + txtID.Text, conn))
                {
                    SqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        nalogID = Convert.ToInt32(dr["ID"].ToString());
                    }
                }
                conn.Close();
            }

            return nalogID;
        }

        private void btnNazad_Click(object sender, EventArgs e)
        {

        }

        private void txtIDMP_Paint(object sender, PaintEventArgs e)
        {

        }

        private void VratiMagacinskiPredmet()
        {
            SqlConnection conn = new SqlConnection(connection);

            var tipSklad = "Select ID,RTrim(Naziv) as Naziv from TipSkladista order by id asc";
            var daTipSkladista = new SqlDataAdapter(tipSklad, conn);
            var dsTipSkladista = new System.Data.DataSet();
            daTipSkladista.Fill(dsTipSkladista);
            cboTipSkladista.DataSource = dsTipSkladista.Tables[0];
            cboTipSkladista.DisplayMember = "Naziv";
            cboTipSkladista.ValueMember = "ID";

            var sklad = "Select ID,RTrim(Naziv) as Naziv From Skladista order by id asc";
            var da = new SqlDataAdapter(sklad, conn);
            var ds = new System.Data.DataSet();
            da.Fill(ds);
            cboSklad.DataSource = ds.Tables[0];
            cboSklad.DisplayMember = "Naziv";
            cboSklad.ValueMember = "ID";

            var valute = "Select VaSifra,VaNaziv From Valute";
            var daValuta = new SqlDataAdapter(valute, conn);
            var dsValuta = new System.Data.DataSet();
            daValuta.Fill(dsValuta);
            cboValutaMP.DataSource = dsValuta.Tables[0];
            cboValutaMP.DisplayMember = "VaNaziv";
            cboValutaMP.ValueMember = "VaSifra";

            conn.Open();
            var cmd = new SqlCommand(@"SELECT ID,TipSkladista,CI,SifraSkladista,VrstaCP,BrojJCI,Datum,OpisRobe,Koleta,Neto,Bruto,Valuta,Vrednost,Spedicija
    FROM MagacinskiPredmet
    Where RN=" + Convert.ToInt32(txtID.Text), conn);
            SqlDataReader dr = cmd.ExecuteReader();
            while (dr.Read())
            {
                txtIDMP.Text = dr["ID"].ToString();
                cboTipSkladista.SelectedValue = Convert.ToInt32(dr["TipSkladista"].ToString());
                textBox3.Text = dr["CI"].ToString();
                cboSklad.SelectedValue = Convert.ToInt32(dr["SifraSkladista"].ToString());
                txtVrstaCP.Text = dr["VrstaCP"].ToString();
                textBox4.Text = dr["BrojJCI"].ToString();
                dateTimePicker1.Value = Convert.ToDateTime(dr["Datum"].ToString());
                txtKoleta.Text = dr["Koleta"].ToString();
                txtNeto.Text = dr["Neto"].ToString();
                txtBruto.Text = dr["Bruto"].ToString();
                txtVrednost.Text = dr["Vrednost"].ToString();
                cboValutaMP.SelectedValue = dr["Valuta"].ToString();
                txtSpedicija.Text = dr["Spedicija"].ToString();
                txtOpisRobe.Text = dr["OpisRobe"].ToString();
            }
            conn.Close();
        }

        private void btnNoviMP_Click(object sender, EventArgs e)
        {
            try
            {
                InsertCarinskoSkladiste ins = new InsertCarinskoSkladiste();
                bool ima = false;
                using (SqlConnection conn = new SqlConnection(connection))
                {
                
                    conn.Open();
                    var cmd = new SqlCommand(@"SELECT IsNull(ID,0) From MagacinskiPredmet Where RN=" + Convert.ToInt32(txtID.Text), conn);
                    SqlDataReader dr = cmd.ExecuteReader();
                    if (!dr.HasRows)
                    {

                        ima = true;
                    }
                }
                if (ima == true)
                {
                    ins.InsertMagacinskiPredmet(Convert.ToInt32(txtID.Text), MagacinskiBroj, DateTime.Now, Convert.ToInt32(cboVlasnikRobe.SelectedValue),
                        Convert.ToInt32(cboTipSkladista.SelectedValue), textBox3.Text.ToString(), cboSklad.SelectedValue.ToString(), txtVrstaCP.Text.ToString(),
                        textBox4.Text.ToString(), Convert.ToDateTime(dateTimePicker1.Value), txtOpisRobe.Text.ToString(), Convert.ToDecimal(txtKoleta.Text), Convert.ToDecimal(txtNeto.Text),
                        Convert.ToDecimal(txtBruto.Text), cboValutaMP.SelectedValue.ToString(), Convert.ToDecimal(txtVrednost.Text), txtSpedicija.Text);

                    MessageBox.Show("Upisan magacinski predmet!");
                }
                else
                {
                    MessageBox.Show("Za ovaj RN vec postoji magacinski predmet!");
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Novi MP", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        private void btnUpdateMP_Click(object sender, EventArgs e)
        {
            try
            {
                if (txtIDMP.Text != "")
                {
                    InsertCarinskoSkladiste ins = new InsertCarinskoSkladiste();
                    ins.UpdateMagacinskiPredmet(Convert.ToInt32(txtIDMP.Text),Convert.ToInt32(txtID.Text), MagacinskiBroj, DateTime.Now, Convert.ToInt32(cboVlasnikRobe.SelectedValue),
                        Convert.ToInt32(cboTipSkladista.SelectedValue), textBox3.Text.ToString(), cboSklad.SelectedValue.ToString(), txtVrstaCP.Text.ToString(),
                        textBox4.Text.ToString(), Convert.ToDateTime(dateTimePicker1.Value), txtOpisRobe.Text.ToString(), Convert.ToDecimal(txtKoleta.Text), Convert.ToDecimal(txtNeto.Text),
                        Convert.ToDecimal(txtBruto.Text), cboValutaMP.SelectedValue.ToString(), Convert.ToDecimal(txtVrednost.Text), txtSpedicija.Text);

                    MessageBox.Show("Upisan magacinski predmet!");

                }
                else
                {
                    MessageBox.Show("Za ovaj RN nije kreiran magacinski predmet!");
                    return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Izmeni MP", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }
    }
}
