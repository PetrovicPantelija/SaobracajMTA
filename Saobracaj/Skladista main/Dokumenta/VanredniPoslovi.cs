using Saobracaj.Skladista;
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

namespace Saobracaj.Skladista_main.Dokumenta
{
    public partial class VanredniPoslovi : Form
    {
        public string connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;

        string Tip = "Vanredni poslovi";
        int IDInterni;
        string Ulaz;
        string Vrsta;
        string Korisnik = Saobracaj.Sifarnici.frmLogovanje.user;

        public VanredniPoslovi(int idInterni,string ulaz,string vrsta)
        {
            InitializeComponent();
            IDInterni = idInterni;
            Ulaz = ulaz;
            Vrsta = vrsta;


            btnStorno.Text = "";
            btnStorno.Enabled = false;
            btnIspravka.Text = "";
            btnIspravka.Enabled = false;
            btnSaglasnost.Text = "";
            btnSaglasnost.Enabled = false;
            btnPrijemnica.Text = "";
            btnPrijemnica.Enabled = false;
            panel5.Visible= false;
            if (Vrsta == "Carinsko")
            {
                textBox1.Text = Saobracaj.Administracija.Podesavanja.CarinskoSkladiste(); // OSK-34: Leget 1008
            }
            PrimeniSava();   // redizajn Sava (VanredniPoslovi.Sava.cs)
        }

        private void VanredniPoslovi_Load(object sender, EventArgs e)
        {
            FillCombo();
            InitTable();
            FillMagacinskiBroj();
            FillDodatneUsluge(txtID.Text);
            if (txtID.Text != "")
            {
                VratiPodatke(Convert.ToInt32(txtID.Text));
            }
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
                cboTipTransportaOtprema.SelectedValue = Convert.ToInt32(dr["VrstaPrevoznogSredstvaOtprema"].ToString());
                cboVrstaKamionaOtprema.SelectedValue = Convert.ToInt32(dr["VrstaKamionaOtprema"].ToString());
                txtVoziloOtprema.Text = dr["VoziloOtprema"].ToString();
                txtVozacOtprema.Text = dr["VozacOtprema"].ToString();
                txtLKOtprema.Text = dr["BrojLKOtprema"].ToString();
                txtTelefonOtprema.Text = dr["BrojTelefonaOtprema"].ToString();
                cboCarinarnicaOtprema.SelectedValue = Convert.ToInt32(dr["OdredisnaCarinarnicaOtpremaOtprema"].ToString());
                cboSpediterOtprema.SelectedValue = Convert.ToInt32(dr["SpediterOtprema"].ToString());
                txtKontakOsobaSpediterOtprema.Text = dr["KontakOsobaSpediteraOtprema"].ToString();
                cboMestoIstovaraOtprema.SelectedValue = Convert.ToInt32(dr["MestoIstovaraOtprema"].ToString());
                txtAdresaOtprema.Text = dr["AdresaOtprema"].ToString();
                txtKontaktOsobaOtprema.Text = dr["KontaktOsobaIstovarOtprema"].ToString();
                planiranoVremeOtprema.Value = Convert.ToDateTime(dr["PlaniraniDatumOtpema"].ToString());
                novoVremeOtprema.Value = Convert.ToDateTime(dr["PlaniraniDatum2Otprema"].ToString());
                txtKontejnerOtprema.Text = dr["BrojKontejneraOtprema"].ToString();

                txtPosebniUslovi.Text = dr["PosebniUslovi"].ToString();
                txtNapomena.Text = dr["Napomena"].ToString();
                Aktivan = Convert.ToInt32(dr["Aktivan"].ToString());
                Formiran = Convert.ToInt32(dr["Formiran"].ToString());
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
            cboSpediterOtprema.DataSource = dsSpediter.Tables[0];
            cboSpediterOtprema.DisplayMember = "PaNaziv";
            cboSpediterOtprema.ValueMember = "PaSifra";
            Saobracaj.Pomocni.ComboPretraga.Ukljuci(cboSpediterOtprema);

            var vrstaVozila = "Select ID,Naziv From VrstePrevoznogSredstva order by ID asc";
            var daVrstaVozila = new SqlDataAdapter(vrstaVozila, conn);
            var dsVrstaVozila = new System.Data.DataSet();
            daVrstaVozila.Fill(dsVrstaVozila);

            cboTipTransportaOtprema.DataSource = dsVrstaVozila.Tables[0];
            cboTipTransportaOtprema.DisplayMember = "Naziv";
            cboTipTransportaOtprema.ValueMember = "ID";


            var vrstaKamiona = "Select ID,Naziv From VrstaVozila order by ID asc";
            var daVrstaKamiona = new SqlDataAdapter(vrstaKamiona, conn);
            var dsVrstaKamiona = new System.Data.DataSet();
            daVrstaKamiona.Fill(dsVrstaKamiona);

            cboVrstaKamionaOtprema.DataSource = dsVrstaKamiona.Tables[0];
            cboVrstaKamionaOtprema.DisplayMember = "Naziv";
            cboVrstaKamionaOtprema.ValueMember = "ID";

            var carinarnica = "Select ID,Naziv From Carinarnice order by ID asc";
            var daCarinarnica = new SqlDataAdapter(carinarnica, conn);
            var dsCarinarnica = new System.Data.DataSet();
            daCarinarnica.Fill(dsCarinarnica);

            cboCarinarnicaOtprema.DataSource = dsCarinarnica.Tables[0];
            cboCarinarnicaOtprema.DisplayMember = "Naziv";
            cboCarinarnicaOtprema.ValueMember = "ID";
            cboCarinarnicaOtprema.SelectedValue = 140;


            var mu = "select ID, Naziv from MestaUtovara order by Naziv";
            var muAD = new SqlDataAdapter(mu, conn);
            var muDS = new System.Data.DataSet();
            muAD.Fill(muDS);

            cboMestoIstovaraOtprema.DataSource = muDS.Tables[0];
            cboMestoIstovaraOtprema.DisplayMember = "Naziv";
            cboMestoIstovaraOtprema.ValueMember = "ID";
            cboMestoIstovaraOtprema.SelectedValue = 2;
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
                using (SqlCommand cmd = new SqlCommand("select ISNUll(MIN(ID),0) from MagacinskiBrojCarinski Where Naziv=''", conn))
                {
                    SqlDataReader dr = cmd.ExecuteReader();
                    while (dr.Read())
                    {
                        if (Convert.ToInt32(dr[0].ToString()) == 0)
                        {
                            txtMbID.Text = "";
                        }
                        else
                        {
                            txtMbID.Text = dr[0].ToString();
                        }
                    }

                }
            }
        }
        int MagacinskiBroj;
        int Aktivan;

        private void btnMagacinskiBroj_Click(object sender, EventArgs e)
        {
            FillMagacinskiBroj();
            panel5.Visible = true;
        }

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
                InsertSkladista ins = new InsertSkladista();

                if (Vrsta == "Carinsko")
                {
                    if (string.IsNullOrWhiteSpace(txtMbID.Text))
                    {
                        using (SqlConnection conn = new SqlConnection(connection))
                        {
                            conn.Open();
                            using (SqlCommand cmd = new SqlCommand("select Max(ID)+1 from MagacinskiBrojCarinski", conn))
                            {
                                SqlDataReader dr = cmd.ExecuteReader();
                                while (dr.Read())
                                {
                                    MagacinskiBroj = Convert.ToInt32(dr[0].ToString());
                                    if (MagacinskiBroj != 0)
                                    {
                                        Aktivan = 1;
                                    }
                                }
                            }
                        }

                        ins.InsertMagacinskiBrojCarinski(MagacinskiBroj, txtMbNaziv.Text.Trim());
                        FillMagacinskiBroj();
                        cboMagacinskiBroj.SelectedValue = MagacinskiBroj;

                    }
                    else
                    {
                        int mbId = Convert.ToInt32(txtMbID.Text.Trim());

                        ins.UpdateMagacinskiBrojCarinski(mbId, txtMbNaziv.Text.Trim());
                        FillMagacinskiBroj();
                        MagacinskiBroj = mbId;
                        cboMagacinskiBroj.SelectedValue = MagacinskiBroj;
                        if (MagacinskiBroj != 0)
                        {
                            Aktivan = 1;
                        }
                    }

                    panel5.Visible = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Sačuvaj", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

            // OSK-02: strani partner nema numerički matični broj (prazno ili slova); tada je PIB 0 i polje ostaje prazno,
            // umesto FormatException. Snimanje čita polje preko CeoBroj, kao Otprema.
            PIB = 0;
            txtPIB.Text = "";
            int sifra = CeoBroj(cboVlasnikRobe.SelectedValue);
            if (sifra == 0)
                return;
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand("SELECT PaEMatSt1 from Partnerji Where PaSifra = @PaSifra", conn))
                {
                    cmd.Parameters.Add("@PaSifra", SqlDbType.Int).Value = sifra;
                    conn.Open();
                    object v = cmd.ExecuteScalar();
                    PIB = CeoBroj(v);
                    if (PIB != 0)
                        txtPIB.Text = PIB.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Matični broj vlasnika robe nije učitan.\n\n" + ex.Message);
            }
        }

        private static int CeoBroj(object v)
        {
            int n;
            return v != null && v != DBNull.Value && int.TryParse(v.ToString().Trim(), out n) ? n : 0;
        }
        int Formiran = 0;
        int? NULL;
        // OS-03: dodatne usluge naloga se brišu i ponovo upisuju u jednoj transakciji (iste procedure kao
        // InsertSkladista.DeleteDodatneUsluge i InsertDodatneUsluge); greška u sredini vraća usluge kakve su bile pre snimanja.
        // OSK-31: vraća ID grupe usluga. Nalog koji do sada nije imao usluge (ID 0) dobija nov ID iz baze,
        // da se usluge ne upisuju sa ID = 0 kao kod svih takvih naloga.
        private int SnimiDodatneUslugeTransakcijom(int idUsluge, int rn)
        {
            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    if (idUsluge == 0 && dtUsluge.Rows.Count > 0)
                    {
                        using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(MAX(ID),0)+1 FROM RNCarinskoSkladisteDodatneUsluge WITH (UPDLOCK, HOLDLOCK)", conn, tran))
                        {
                            idUsluge = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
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
                    }
                    tran.Commit();
                }
            }
            return idUsluge;
        }

        // OSK-31: status, datum i korisnik koje nalog ima u bazi (pri kreiranju); ako ih nema, kao pri kreiranju
        private void ProcitajZaglavljeNaloga(int rn, out string status, out DateTime datum, out string korisnik)
        {
            status = "Kreiran";
            datum = DateTime.Now;
            korisnik = Korisnik;
            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT Status, Datum, Korisnik FROM RadniNalogSkladista WHERE ID = @ID", conn))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = rn;
                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            if (dr["Status"] != DBNull.Value && dr["Status"].ToString().Trim() != "")
                                status = dr["Status"].ToString().TrimEnd();
                            if (dr["Datum"] != DBNull.Value)
                                datum = Convert.ToDateTime(dr["Datum"]);
                            if (dr["Korisnik"] != DBNull.Value && dr["Korisnik"].ToString().Trim() != "")
                                korisnik = dr["Korisnik"].ToString().TrimEnd();
                        }
                    }
                }
            }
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
                    idUsluge = SnimiDodatneUslugeTransakcijom(idUsluge, Convert.ToInt32(txtID.Text));

                    // OSK-31: izmena ne menja status, datum i autora naloga
                    string stariStatus;
                    DateTime stariDatum;
                    string stariKorisnik;
                    ProcitajZaglavljeNaloga(Convert.ToInt32(txtID.Text), out stariStatus, out stariDatum, out stariKorisnik);

                    ins.UpdateRadniNalog(Convert.ToInt32(txtID.Text), stariStatus, stariDatum, stariKorisnik, Vrsta, Tip, textBox1.Text.ToString().TrimEnd(), MagacinskiBroj, Convert.ToInt32(cboNalogodavac.SelectedValue),
                        Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtOpisPosla.Text.ToString().TrimEnd(), Convert.ToInt32(cboVlasnikRobe.SelectedValue), txtVrstaRobe.Text.ToString().TrimEnd(),
                        txtNacinPakovanja.Text.ToString().TrimEnd(), Convert.ToInt32(cboADR.SelectedValue), CeoBroj(txtPIB.Text), Convert.ToInt32(cboTipTransportaOtprema.SelectedValue),
                        Convert.ToInt32(cboVrstaKamionaOtprema.SelectedValue), txtVoziloOtprema.Text.ToString().TrimEnd(), txtVozacOtprema.Text.ToString().TrimEnd(), txtLKOtprema.Text.ToString().TrimEnd(),
                        txtTelefonOtprema.Text.ToString().TrimEnd(), Convert.ToInt32(cboCarinarnicaOtprema.SelectedValue), Convert.ToInt32(cboSpediterOtprema.SelectedValue), txtKontakOsobaSpediterOtprema.Text.ToString().TrimEnd(),
                        Convert.ToInt32(cboMestoIstovaraOtprema.SelectedValue), txtAdresaOtprema.Text.ToString().TrimEnd(), txtKontaktOsobaOtprema.Text.ToString().TrimEnd(), Convert.ToDateTime(planiranoVremeOtprema.Value),
                        Convert.ToDateTime(novoVremeOtprema.Value), txtKontejnerOtprema.Text.ToString().TrimEnd(), Convert.ToInt32(NULL), Convert.ToInt32(NULL),
                        "", "", "", "", Convert.ToInt32(NULL),
                        Convert.ToInt32(NULL), "", Convert.ToInt32(NULL), "", "",
                        new DateTime(1900, 1, 1), new DateTime(1900, 1, 1), "", txtPosebniUslovi.Text.ToString().TrimEnd(), idUsluge,
                        txtNapomena.Text.ToString().TrimEnd(), Aktivan, Formiran);

                    // Isključeno kao u Otpremi: InsertRNInterni šalje korisničko ime u Int parametar i uvek
                    // pada posle upisanog naloga, pa drugi klik na SNIMI pravi isti nalog još jednom.
                    /*
                    if (Ulaz != "")
                    {
                        ins.InsertRNInterni(3, Korisnik);
                    }
                    else
                    {
                        ins.UpdateRNInterni(IDInterni, Convert.ToInt32(txtID.Text));
                    }
                    */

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
                    }
                    ins.InsertRadniNalog("Kreiran", DateTime.Now, Korisnik, Vrsta, Tip, textBox1.Text.ToString().TrimEnd(), MagacinskiBroj, Convert.ToInt32(cboNalogodavac.SelectedValue),
                        Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtOpisPosla.Text.ToString().TrimEnd(), Convert.ToInt32(cboVlasnikRobe.SelectedValue), txtVrstaRobe.Text.ToString().TrimEnd(),
                        txtNacinPakovanja.Text.ToString().TrimEnd(), Convert.ToInt32(cboADR.SelectedValue), CeoBroj(txtPIB.Text), Convert.ToInt32(cboTipTransportaOtprema.SelectedValue),
                        Convert.ToInt32(cboVrstaKamionaOtprema.SelectedValue), txtVoziloOtprema.Text.ToString().TrimEnd(), txtVozacOtprema.Text.ToString().TrimEnd(), txtLKOtprema.Text.ToString().TrimEnd(),
                        txtTelefonOtprema.Text.ToString().TrimEnd(), Convert.ToInt32(cboCarinarnicaOtprema.SelectedValue), Convert.ToInt32(cboSpediterOtprema.SelectedValue), txtKontakOsobaSpediterOtprema.Text.ToString().TrimEnd(),
                        Convert.ToInt32(cboMestoIstovaraOtprema.SelectedValue), txtAdresaOtprema.Text.ToString().TrimEnd(), txtKontaktOsobaOtprema.Text.ToString().TrimEnd(), Convert.ToDateTime(planiranoVremeOtprema.Value),
                        Convert.ToDateTime(novoVremeOtprema.Value), txtKontejnerOtprema.Text.ToString().TrimEnd(), Convert.ToInt32(NULL), Convert.ToInt32(NULL),
                        "", "", "", "", Convert.ToInt32(NULL),
                        Convert.ToInt32(NULL), "", Convert.ToInt32(NULL), "", "",
                        new DateTime(1900, 1, 1), new DateTime(1900, 1, 1), "", txtPosebniUslovi.Text.ToString().TrimEnd(), IdUsluge,
                        txtNapomena.Text.ToString().TrimEnd(), Aktivan, Formiran);

                    // Isključeno kao u Otpremi: InsertRNInterni šalje korisničko ime u Int parametar i uvek
                    // pada posle upisanog naloga, pa drugi klik na SNIMI pravi isti nalog još jednom.
                    /*
                    if (Ulaz != "")
                    {
                        ins.InsertRNInterni(3, Korisnik);
                    }
                    else
                    {
                        ins.UpdateRNInterni(IDInterni, Convert.ToInt32(txtID.Text));
                    }
                    */

                    MessageBox.Show("RADNI NALOG KREIRAN");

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
                    idUsluge = SnimiDodatneUslugeTransakcijom(idUsluge, Convert.ToInt32(txtID.Text));

                    // OSK-31: izmena ne menja status, datum i autora naloga
                    string stariStatus;
                    DateTime stariDatum;
                    string stariKorisnik;
                    ProcitajZaglavljeNaloga(Convert.ToInt32(txtID.Text), out stariStatus, out stariDatum, out stariKorisnik);

                    ins.UpdateRadniNalog(Convert.ToInt32(txtID.Text), stariStatus, stariDatum, stariKorisnik, Vrsta, Tip, textBox1.Text.ToString().TrimEnd(), MagacinskiBroj, Convert.ToInt32(cboNalogodavac.SelectedValue),
                        Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtOpisPosla.Text.ToString().TrimEnd(), Convert.ToInt32(cboVlasnikRobe.SelectedValue), txtVrstaRobe.Text.ToString().TrimEnd(),
                        txtNacinPakovanja.Text.ToString().TrimEnd(), Convert.ToInt32(cboADR.SelectedValue), CeoBroj(txtPIB.Text), Convert.ToInt32(cboTipTransportaOtprema.SelectedValue),
                        Convert.ToInt32(cboVrstaKamionaOtprema.SelectedValue), txtVoziloOtprema.Text.ToString().TrimEnd(), txtVozacOtprema.Text.ToString().TrimEnd(), txtLKOtprema.Text.ToString().TrimEnd(),
                        txtTelefonOtprema.Text.ToString().TrimEnd(), Convert.ToInt32(cboCarinarnicaOtprema.SelectedValue), Convert.ToInt32(cboSpediterOtprema.SelectedValue), txtKontakOsobaSpediterOtprema.Text.ToString().TrimEnd(),
                        Convert.ToInt32(cboMestoIstovaraOtprema.SelectedValue), txtAdresaOtprema.Text.ToString().TrimEnd(), txtKontaktOsobaOtprema.Text.ToString().TrimEnd(), Convert.ToDateTime(planiranoVremeOtprema.Value),
                        Convert.ToDateTime(novoVremeOtprema.Value), txtKontejnerOtprema.Text.ToString().TrimEnd(), Convert.ToInt32(NULL), Convert.ToInt32(NULL),
                        "", "", "", "", Convert.ToInt32(NULL),
                        Convert.ToInt32(NULL), "", Convert.ToInt32(NULL), "", "",
                        new DateTime(1900, 1, 1), new DateTime(1900, 1, 1), "", txtPosebniUslovi.Text.ToString().TrimEnd(), idUsluge,
                        txtNapomena.Text.ToString().TrimEnd(), Aktivan, Formiran);

                    MessageBox.Show("RADNI NALOG SAČUVAN");
                }
                catch (Exception ex)
                {
                    Formiran = 0;   // OSK-12: nalog nije formiran dok snimanje ne uspe
                    MessageBox.Show("ERROR Update \n:" + ex.ToString());
                    return;
                }
            }
        }
    }
}
