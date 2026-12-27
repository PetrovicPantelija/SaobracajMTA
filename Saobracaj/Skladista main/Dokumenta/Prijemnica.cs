using Saobracaj.Skladista;
using Saobracaj.TrackModal.Sifarnici;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static Saobracaj.Skladista.PrijemnicaCarinskoSkladiste;

namespace Saobracaj.Skladista_main.Dokumenta
{
    public partial class Prijemnica : Form
    {
        string Tip;
        int RN;
        string Vrsta;

        public string connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
        string Korisnik = Saobracaj.Sifarnici.frmLogovanje.user;
        public Prijemnica(string tip, string vrsta, int rn)
        {
            InitializeComponent();
            Tip = tip;
            RN = rn;
            Vrsta = vrsta;
            FillCombo();
            InitTable();
            InitUvozPL();
            FillDodatneUsluge(RN.ToString());
            VratiPodatke(RN);
            PreuzmiIzNaloga();   // polja naloga koja VratiPodatke ne prenosi (Prijemnica.IzNaloga.cs)

            if (txtPrijemnica.Text != "")
            {
                VratiStavkePrijemnice(Convert.ToInt32(txtPrijemnica.Text));
            }
            PosleUcitavanjaStavki();
            InitRaspored();
            InitNoviArtikal();   // „Novi artikal“ u izboru artikla (Prijemnica.NoviArtikal.cs)

            panel6.Visible = false;
            panel7.Visible = false;
            panel9.Visible = false;
            PrimeniSava();   // redizajn Sava (Prijemnica.Sava.cs)
        }
        DataTable dtUsluge = new DataTable();
        DataTable dtArtikli = new DataTable();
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
        private void FillCombo()
        {
            SqlConnection conn = new SqlConnection(connection);

            if (Vrsta == "Carinsko")
            {
                var partner5 = "Select ID, Naziv from MagacinskiBrojCarinski order by ID Desc";
                var partAD5 = new SqlDataAdapter(partner5, conn);
                var partDS5 = new System.Data.DataSet();
                partAD5.Fill(partDS5);
                cboMagacinskiBroj.DataSource = partDS5.Tables[0];
                cboMagacinskiBroj.DisplayMember = "Naziv";
                cboMagacinskiBroj.ValueMember = "ID";
            }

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

            // RAZ-06: vlasnik robe je iz VlasniciRobe, kao na magacinskom predmetu (RadniNalogSkladista.VlasnikRobe = VlasniciRobe.id)
            var partner = "Select id, Naziv From VlasniciRobe order by Naziv";
            var partAD = new SqlDataAdapter(partner, conn);
            var partDS = new System.Data.DataSet();
            partAD.Fill(partDS);
            cboVlasnikRobe.DataSource = partDS.Tables[0];
            cboVlasnikRobe.DisplayMember = "Naziv";
            cboVlasnikRobe.ValueMember = "id";


            var spediter = "Select PaSifra,PaNaziv From Partnerji Where Spediter=1 order by PaSifra desc";
            var daSpediter = new SqlDataAdapter(spediter, conn);
            var dsSpediter = new System.Data.DataSet();
            daSpediter.Fill(dsSpediter);
            cboSpediterPrijem.DataSource = dsSpediter.Tables[0];
            cboSpediterPrijem.DisplayMember = "PaNaziv";
            cboSpediterPrijem.ValueMember = "PaSifra";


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

            var mu = "select ID, Naziv from MestaUtovara order by Naziv";
            var muAD = new SqlDataAdapter(mu, conn);
            var muDS = new System.Data.DataSet();
            muAD.Fill(muDS);
            cboMestoIstovaraPrijem.DataSource = muDS.Tables[0];
            cboMestoIstovaraPrijem.DisplayMember = "Naziv";
            cboMestoIstovaraPrijem.ValueMember = "ID";

            var jm = "Select MeSifra From MerskeEnote order by MeSifra asc";
            var jmDA = new SqlDataAdapter(jm, conn);
            var jmDS = new System.Data.DataSet();
            jmDA.Fill(jmDS);
            cboJM.DataSource = jmDS.Tables[0];
            cboJM.DisplayMember = "MeSifra";
            cboJM.ValueMember = "MeSifra";

            var valutaS = "Select VaSifra,VaNaziv From Valute Order by VaSifra asc";
            var daValutaS = new SqlDataAdapter(valutaS, conn);
            var dsValutaS = new System.Data.DataSet();
            daValutaS.Fill(dsValutaS);
            cboValutaStavka.DataSource = dsValutaS.Tables[0];
            cboValutaStavka.DisplayMember = "VaNaziv";
            cboValutaStavka.ValueMember = "VaSifra";

            var paleta = "Select ID,Naziv From TipPalete order by ID asc";
            var daPaleta = new SqlDataAdapter(paleta, conn);
            var dsPaleta = new System.Data.DataSet();
            daPaleta.Fill(dsPaleta);
            cboVrstaPaleta.DataSource = dsPaleta.Tables[0];
            cboVrstaPaleta.DisplayMember = "Naziv";
            cboVrstaPaleta.ValueMember = "ID";

            var postupak = "Select Id,Naziv From VrstaCarinskogPostupka order by ID desc";
            var daPostupak = new SqlDataAdapter(postupak, conn);
            var dsPostupak = new System.Data.DataSet();
            daPostupak.Fill(dsPostupak);
            cboCarinskiPostupak.DataSource = dsPostupak.Tables[0];
            cboCarinskiPostupak.DisplayMember = "Naziv";
            cboCarinskiPostupak.ValueMember = "Id";

            var posiljalac = "Select PaSifra,PaNaziv From Partnerji Where Posiljalac=1 order by PaSifra";
            var daPosiljalac = new SqlDataAdapter(posiljalac, conn);
            var dsPosiljalac = new System.Data.DataSet();
            daPosiljalac.Fill(dsPosiljalac);
            cboPosiljalac.DataSource = dsPosiljalac.Tables[0];
            cboPosiljalac.DisplayMember = "PaNaziv";
            cboPosiljalac.ValueMember = "PaSifra";


            var pozicija = "Select ID,Naziv From Skladista Order by id asc";
            var daPozicija = new SqlDataAdapter(pozicija, conn);
            var dsPozicija = new System.Data.DataSet();
            daPozicija.Fill(dsPozicija);
            cboPozicija.DataSource = dsPozicija.Tables[0];
            cboPozicija.DisplayMember = "Naziv";
            cboPozicija.ValueMember = "ID";
        }

        int MagacinskiBroj;
        string tipMB;
        int DodatneUslugeID;
        int Aktivan;
        int Formiran;

        private static int VratiInt(object v)
        {
            int broj;
            return v != null && v != DBNull.Value && int.TryParse(v.ToString(), out broj) ? broj : 0;
        }

        private static void PostaviCombo(ComboBox cbo, object v)
        {
            int broj;
            if (v != null && v != DBNull.Value && int.TryParse(v.ToString(), out broj))
                cbo.SelectedValue = broj;
            else
                cbo.SelectedIndex = -1;
        }

        private static void PostaviDatum(DateTimePicker dtp, object v)
        {
            DateTime datum;
            if (v != null && v != DBNull.Value && DateTime.TryParse(v.ToString(), out datum))
                dtp.Value = datum;
        }

        private void VratiPodatke(int id)
        {
            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("select ID From RNCarinskoSkladistePrijemnica Where RN=" + id, conn))
                {
                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            txtPrijemnica.Text = dr["ID"].ToString();
                        }
                    }
                }
                conn.Close();
            }
            if (txtPrijemnica.Text == "")
            {
                var conn = new SqlConnection(connection);
                conn.Open();
                var cmd = new SqlCommand(@"SELECT RadniNalogSkladista.ID
      ,RadniNalogSkladista.Status
      ,RadniNalogSkladista.Datum
      ,[Korisnik]
      ,[VrstaRN]
      ,[TipRN]
      ,[CarinskoSkladiste]
      ,[MagacinskiBroj]
      ,[Nalogodavac]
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
	  ,RadniNalogSkladista.CarinskiPostupak as CarinskiPostupak
    FROM RadniNalogSkladista
Where RadniNalogSkladista.ID=" + id, conn);
                SqlDataReader dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    txtID.Text = dr["ID"].ToString();
                    Vrsta = dr["VrstaRN"].ToString();
                    Tip = dr["TipRN"].ToString();
                    textBox1.Text = dr["CarinskoSkladiste"].ToString();
                    PostaviCombo(cboNalogodavac, dr["Nalogodavac"]);
                    PostaviCombo(cboCarinskiPostupak, dr["CarinskiPostupak"]);
                    PostaviCombo(cboVlasnikRobe, dr["VlasnikRobe"]);
                    txtNacinPakovanja.Text = dr["NacinPakovanja"].ToString();
                    txtVrstaRobe.Text = dr["VrstaRobe"].ToString();
                    PostaviCombo(cboADR, dr["OstalaSkladista"]);
                    txtPIB.Text = dr["PIB"].ToString();

                    PostaviCombo(cboTipTransportaPrijem, dr["VrstaPrevoznogSredstvaPrijem"]);
                    PostaviCombo(cboVrstaKamionaPrijem, dr["VrstaKamionaPrijem"]);
                    txtVoziloPrijem.Text = dr["VoziloPrijem"].ToString();
                    txtVozacPrijem.Text = dr["VozacPrijem"].ToString();
                    txtLKPrijem.Text = dr["BrojLKPrijem"].ToString();
                    txtTelefonPrijem.Text = dr["BrojTelefonaPrijem"].ToString();
                    PostaviCombo(cboCarinarnicaPrijem, dr["OdredisnaCarinarnicaPrijem"]);
                    PostaviCombo(cboSpediterPrijem, dr["SpediterPrijem"]);
                    txtKontakOsobaSpediterPrijem.Text = dr["KontakOsobaSpediteraPrijem"].ToString();
                    PostaviCombo(cboMestoIstovaraPrijem, dr["MestoIstovaraPrijem"]);
                    txtAdresaPrijem.Text = dr["AdresaPrijem"].ToString();
                    txtKontaktOsobaPrijem.Text = dr["KontaktOsobaIstovarPrijem"].ToString();
                    PostaviDatum(dateTimePicker1, dr["PlaniraniDatumPrijem"]);
                    PostaviDatum(dateTimePicker2, dr["PlaniraniDatum2Prijem"]);
                    txtKontejnerPrijem.Text = dr["BrojKontejneraPrijem"].ToString();
                    txtPosebniUslovi.Text = dr["PosebniUslovi"].ToString();
                    txtNapomena.Text = dr["Napomena"].ToString();
                    Aktivan = VratiInt(dr["Aktivan"]);
                    Formiran = VratiInt(dr["Formiran"]);

                    MagacinskiBroj = VratiInt(dr["MagacinskiBroj"]);
                    if (MagacinskiBroj != 0)
                    {
                        cboMagacinskiBroj.SelectedValue = MagacinskiBroj;
                    }

                    DodatneUslugeID = VratiInt(dr["DodatneUslugeID"]);
                    if (dr["CarinskiPostupak"] != DBNull.Value)
                    {
                        PostaviCombo(cboCarinskiPostupak, dr["CarinskiPostupak"]);
                    }

                }
                conn.Close();
            }
            else
            {
                var conn = new SqlConnection(connection);
                conn.Open();
                var cmd = new SqlCommand(@"SELECT RadniNalogSkladista.ID
      ,RadniNalogSkladista.Status
      ,RadniNalogSkladista.Datum
      ,[Korisnik]
      ,[VrstaRN]
      ,[TipRN]
      ,[CarinskoSkladiste]
      ,[MagacinskiBroj]
      ,[Nalogodavac]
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
	  ,RNCarinskoSkladistePrijemnica.ID as Prijemnica,RadniNalogSkladista.CarinskiPostupak as CarinskiPostupak
	  ,RNCarinskoSkladistePrijemnica.SmestajniDokument as SmestajniDokument,RNCarinskoSkladistePrijemnica.Rok as Rok
	  ,RNCarinskoSkladistePrijemnica.Posiljalac as Posiljalac,RNCarinskoSkladistePrijemnica.Faktura as Faktura
	  ,RNCarinskoSkladistePrijemnica.CRM as CRM,RNCarinskoSkladistePrijemnica.uProcesu as uProcesu
    FROM RadniNalogSkladista
inner join RNCarinskoSkladistePrijemnica on RadniNalogSkladista.ID=RNCarinskoSkladistePrijemnica.RN
Where RadniNalogSkladista.ID=" + id, conn);
                SqlDataReader dr = cmd.ExecuteReader();
                while (dr.Read())
                {
                    txtID.Text = dr["ID"].ToString();
                    Vrsta = dr["VrstaRN"].ToString();
                    Tip = dr["TipRN"].ToString();
                    textBox1.Text = dr["CarinskoSkladiste"].ToString();
                    PostaviCombo(cboNalogodavac, dr["Nalogodavac"]);
                    PostaviCombo(cboCarinskiPostupak, dr["CarinskiPostupak"]);
                    PostaviCombo(cboVlasnikRobe, dr["VlasnikRobe"]);
                    txtNacinPakovanja.Text = dr["NacinPakovanja"].ToString();
                    txtVrstaRobe.Text = dr["VrstaRobe"].ToString();
                    PostaviCombo(cboADR, dr["OstalaSkladista"]);
                    txtPIB.Text = dr["PIB"].ToString();

                    PostaviCombo(cboTipTransportaPrijem, dr["VrstaPrevoznogSredstvaPrijem"]);
                    PostaviCombo(cboVrstaKamionaPrijem, dr["VrstaKamionaPrijem"]);
                    txtVoziloPrijem.Text = dr["VoziloPrijem"].ToString();
                    txtVozacPrijem.Text = dr["VozacPrijem"].ToString();
                    txtLKPrijem.Text = dr["BrojLKPrijem"].ToString();
                    txtTelefonPrijem.Text = dr["BrojTelefonaPrijem"].ToString();
                    PostaviCombo(cboCarinarnicaPrijem, dr["OdredisnaCarinarnicaPrijem"]);
                    PostaviCombo(cboSpediterPrijem, dr["SpediterPrijem"]);
                    txtKontakOsobaSpediterPrijem.Text = dr["KontakOsobaSpediteraPrijem"].ToString();
                    PostaviCombo(cboMestoIstovaraPrijem, dr["MestoIstovaraPrijem"]);
                    txtAdresaPrijem.Text = dr["AdresaPrijem"].ToString();
                    txtKontaktOsobaPrijem.Text = dr["KontaktOsobaIstovarPrijem"].ToString();
                    PostaviDatum(dateTimePicker1, dr["PlaniraniDatumPrijem"]);
                    PostaviDatum(dateTimePicker2, dr["PlaniraniDatum2Prijem"]);
                    txtKontejnerPrijem.Text = dr["BrojKontejneraPrijem"].ToString();
                    txtPosebniUslovi.Text = dr["PosebniUslovi"].ToString();
                    txtNapomena.Text = dr["Napomena"].ToString();
                    Aktivan = VratiInt(dr["Aktivan"]);
                    Formiran = VratiInt(dr["Formiran"]);

                    MagacinskiBroj = VratiInt(dr["MagacinskiBroj"]);
                    if (MagacinskiBroj != 0)
                    {
                        cboMagacinskiBroj.SelectedValue = MagacinskiBroj;
                    }

                    txtPrijemnica.Text = dr["Prijemnica"].ToString();
                    DodatneUslugeID = VratiInt(dr["DodatneUslugeID"]);
                    if (dr["CarinskiPostupak"] != DBNull.Value)
                    {
                        PostaviCombo(cboCarinskiPostupak, dr["CarinskiPostupak"]);
                    }
                    txtSmestajniDokument.Text = dr["SmestajniDokument"].ToString();
                    txtRok.Text = dr["Rok"].ToString();
                    if (dr["Posiljalac"] != DBNull.Value)
                    {
                        PostaviCombo(cboPosiljalac, dr["Posiljalac"]);
                    }
                    txtFaktura.Text = dr["Faktura"].ToString();
                    txtCRM.Text = dr["CRM"].ToString();

                    int proces = VratiInt(dr["uProcesu"]);
                    if (proces == 1)
                    {
                        chkUprocesu.Checked = true;
                    }
                }
                conn.Close();
            }
        }
        public class PrijemnicaStavke
        {
            public int RB { get; set; }
            public string NHM { get; set; } = "";   // RAZ-02: tarifni broj kao tekst
            public int IDArtikla { get; set; }
            public string Naziv { get; set; }
            public string Naimenovanje { get; set; }
            public string JM { get; set; }
            public decimal Koleta { get; set; }
            public decimal Bruto { get; set; }
            public decimal Neto { get; set; }
            public decimal Vrednost { get; set; }
            public string Valuta { get; set; }
            public string Pozicija { get; set; }
            public int Paleta { get; set; }
            public int VrstaPaleta { get; set; }
            public string PaletaOpis { get; set; }
            public string DimenzijePaleta { get; set; }
            public decimal PDV { get; set; }
            public decimal Carina { get; set; }
            public string Napomena { get; set; }
            public string Izvor { get; set; } = "";   // kontejner / vozilo sa naloga (Prijemnica.Izvor.cs)

            // Carinski prijem iz packing liste (Prijemnica.UvozPL.cs)
            public int ID { get; set; }
            public int? IDNaimenovanja { get; set; }
            public decimal? KoletaPL { get; set; }
            public decimal? KolicinaJM { get; set; }
            public decimal? Koeficijent { get; set; }
            public int? IDPLStavke { get; set; }
            public decimal? NetoPL { get; set; }
            public decimal? BrutoPL { get; set; }
            public decimal? VrednostPL { get; set; }
        }
        private List<PrijemnicaStavke> list = new List<PrijemnicaStavke>();
        private int rb = 1;
        private void VratiStavkePrijemnice(int prijemnica)
        {
            list.Clear();

            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();

                string query = @"
        SELECT
            s.RB,
            s.NHM,
            s.IDArtikla,
            s.Naziv as Naziv,
            s.Naimenovanje,
            s.JM,
            s.Koleta,
            s.Bruto,
            s.Neto,
            s.Vrednost,
            s.Valuta,
            s.Pozicija,
            s.Paleta,
            s.VrstaPaleta,
            s.PDV,
            s.Carina,
            s.Napomena,
            TipPalete.Naziv as PaletaOpis,
            TipPalete.Dimenzije as DimenzijePalete"
            + (ImaIzvor ? @",
            s.Izvor" : "")
            + (ImaPLKolone ? @",
            s.ID, s.IDNaimenovanja, s.KoletaPL, s.KolicinaJM, s.IDPLStavke,
            pls.Neto as NetoPL, pls.Bruto as BrutoPL, pls.Vrednost as VrednostPL,
            dbo.fn_PL_Koeficijent(CONVERT(nvarchar(100), art.KoeficijentKoletaJM)) as Koeficijent" : "") + @"
        FROM RNCarinskoPrijemnicaStavke s
        LEFT JOIN TipPalete
            ON TipPalete.ID = s.VrstaPaleta"
            + (ImaPLKolone ? @"
        LEFT JOIN RNCarinskoPackingListaStavka pls ON pls.ID = s.IDPLStavke
        LEFT JOIN Artikli art ON art.ID = s.IDArtikla" : "") + @"
        WHERE s.IDNadredjena = @ID
        ORDER BY s.RB";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ID", prijemnica);

                    using (SqlDataReader dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            var stavka = new PrijemnicaStavke
                            {
                                RB = dr["RB"] == DBNull.Value ? 0 : Convert.ToInt32(dr["RB"]),   // prazan RB ne sme da obori učitavanje (izveštaj 10, nalaz 5)
                                NHM = TarifniBroj.Normalizuj(dr["NHM"]),
                                IDArtikla = dr["IDArtikla"] == DBNull.Value ? 0 : Convert.ToInt32(dr["IDArtikla"]),
                                Naziv = dr["Naziv"] == DBNull.Value ? "" : dr["Naziv"].ToString(),
                                Naimenovanje = dr["Naimenovanje"] == DBNull.Value ? "" : dr["Naimenovanje"].ToString(),
                                JM = dr["JM"] == DBNull.Value ? "" : dr["JM"].ToString(),
                                Koleta = dr["Koleta"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["Koleta"]),
                                Bruto = dr["Bruto"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["Bruto"]),
                                Neto = dr["Neto"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["Neto"]),
                                Vrednost = dr["Vrednost"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["Vrednost"]),
                                Valuta = dr["Valuta"] == DBNull.Value ? "" : dr["Valuta"].ToString(),
                                Pozicija = dr["Pozicija"] == DBNull.Value ? "" : dr["Pozicija"].ToString(),
                                Paleta = dr["Paleta"] == DBNull.Value ? 0 : Convert.ToInt32(dr["Paleta"]),
                                VrstaPaleta = dr["VrstaPaleta"] == DBNull.Value ? 0 : Convert.ToInt32(dr["VrstaPaleta"]),
                                PaletaOpis = dr["PaletaOpis"] == DBNull.Value ? "" : dr["PaletaOpis"].ToString(),
                                DimenzijePaleta = dr["DimenzijePalete"] == DBNull.Value ? "" : dr["DimenzijePalete"].ToString(),
                                PDV = dr["PDV"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["PDV"]),
                                Carina = dr["Carina"] == DBNull.Value ? 0 : Convert.ToDecimal(dr["Carina"]),
                                Napomena = dr["Napomena"] == DBNull.Value ? "" : dr["Napomena"].ToString()
                            };
                            if (ImaIzvor)
                                stavka.Izvor = dr["Izvor"] == DBNull.Value ? "" : dr["Izvor"].ToString().Trim();
                            if (ImaPLKolone)
                                PopuniPLPolja(stavka, dr);

                            list.Add(stavka);
                        }
                    }
                }
            }

            foreach (var s in list.Where(x => x.RB == 0))   // stavka bez RB dobija sledeći broj (snima se na Snimi)
                s.RB = list.Max(x => x.RB) + 1;
            rb = list.Count > 0 ? list.Max(x => x.RB) + 1 : 1;
            OsveziGrid();
        }
        private void OsveziGrid()
        {
            gridGroupingControl1.DataSource = null;
            gridGroupingControl1.DataSource = IzvorStavki();
            SakrijTehnickeKolone();
            PodesiGridZaUnos();
            gridGroupingControl1.Refresh();

            if (list.Count > 0)
                rb = list.Max(x => x.RB) + 1;
            else
                rb = 1;
        }
        private decimal GetDecimal(TextBox tb)
        {
            if (string.IsNullOrWhiteSpace(tb.Text))
                return 0;

            decimal value;
            if (decimal.TryParse(tb.Text.Trim(), out value))
                return value;

            return 0;
        }

        private int GetInt(TextBox tb)
        {
            if (string.IsNullOrWhiteSpace(tb.Text))
                return 0;

            int value;
            if (int.TryParse(tb.Text.Trim(), out value))
                return value;

            decimal decValue;
            if (decimal.TryParse(tb.Text.Trim(), out decValue))
                return Convert.ToInt32(decValue);

            return 0;
        }
        private void OcistiPoljaStavke()
        {
            selektovanaStavka = null;
            selektovaniRB = 0;
            nhm = "";
            idArtikla = 0;

            txtArtikal.Text = "";
            txtNaimenovanje.Text = "";
            txtKoleta.Text = "";
            txtBruto.Text = "";
            txtNeto.Text = "";
            txtVrednost.Text = "";
            txtPaleta.Text = "";
            txtPDV.Text = "";
            txtCarina.Text = "";
            txtNapomenaStavke.Text = "";

            if (cboJM.Items.Count > 0) cboJM.SelectedIndex = 0;
            if (cboValutaStavka.Items.Count > 0) cboValutaStavka.SelectedIndex = 0;
            if (cboPozicija.Items.Count > 0) cboPozicija.SelectedIndex = 0;
            if (cboVrstaPaleta.Items.Count > 0) cboVrstaPaleta.SelectedIndex = 0;
        }
        private PrijemnicaStavke selektovanaStavka = null;
        private int selektovaniRB = 0;
        string nhm = "";   // tarifni broj (NHM.Broj), ne ID iz šifarnika (RAZ-03)
        int idArtikla = 0;
        private void PopuniPoljaIzStavke(PrijemnicaStavke stavka)
        {
            if (stavka == null)
                return;

            selektovanaStavka = stavka;
            selektovaniRB = stavka.RB;
            nhm = stavka.NHM;
            idArtikla = stavka.IDArtikla;

            txtArtikal.Text = stavka.Naziv;
            txtNaimenovanje.Text = stavka.Naimenovanje;
            txtKoleta.Text = stavka.Koleta.ToString();
            txtBruto.Text = stavka.Bruto.ToString();
            txtNeto.Text = stavka.Neto.ToString();
            txtVrednost.Text = stavka.Vrednost.ToString();
            txtPaleta.Text = stavka.Paleta.ToString();
            txtPDV.Text = stavka.PDV.ToString();
            txtCarina.Text = stavka.Carina.ToString();
            txtNapomenaStavke.Text = stavka.Napomena;

            if (!string.IsNullOrWhiteSpace(stavka.JM))
                cboJM.SelectedValue = stavka.JM;

            if (!string.IsNullOrWhiteSpace(stavka.Valuta))
                cboValutaStavka.SelectedValue = stavka.Valuta;

            if (!string.IsNullOrWhiteSpace(stavka.Pozicija))
                cboPozicija.Text = stavka.Pozicija;

            if (stavka.VrstaPaleta != 0)
                cboVrstaPaleta.SelectedValue = stavka.VrstaPaleta;
        }

        private void ReorderRB()
        {
            for (int i = 0; i < list.Count; i++)
            {
                list[i].RB = i + 1;
            }

            rb = list.Count + 1;
        }

        private PrijemnicaStavke VratiSelektovanuStavkuIzGrida()
        {
            try
            {
                if (gridGroupingControl1.Table == null)
                    return null;

                if (gridGroupingControl1.Table.CurrentRecord == null)
                    return null;

                return gridGroupingControl1.Table.CurrentRecord.GetData() as PrijemnicaStavke;
            }
            catch
            {
                return null;
            }
        }
        private void FillNHM()
        {
            SqlConnection conn = new SqlConnection(connection);
            var query = "select ID,Broj,RTRIM(Naziv) as Naziv from NHM order by ID asc";
            var da = new SqlDataAdapter(query, conn);
            var ds = new System.Data.DataSet();

            da.Fill(ds);
            dataGridView1.ReadOnly = true;
            dataGridView1.DataSource = ds.Tables[0];
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCellsExceptHeader;

        }
        private void NHMKod()
        {
            SqlConnection conn = new SqlConnection(connection);
            // tekst pretrage ide kao parametar (apostrof u tekstu je obarao formu)
            var query = "select ID,Broj,RTRIM(Naziv) as Naziv from NHM Where Broj like '%' + @T + '%' order by ID asc";
            var da = new SqlDataAdapter(query, conn);
            da.SelectCommand.Parameters.AddWithValue("@T", TekstZaLike(txtNhm.Text));
            var ds = new System.Data.DataSet();

            da.Fill(ds);
            dataGridView1.ReadOnly = true;
            dataGridView1.DataSource = ds.Tables[0];
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCellsExceptHeader;
        }
        private void NHMNaziv()
        {
            SqlConnection conn = new SqlConnection(connection);
            var query = "select ID,Broj,RTRIM(Naziv) as Naziv from NHM Where Naziv like '%' + @T + '%' order by ID asc";
            var da = new SqlDataAdapter(query, conn);
            da.SelectCommand.Parameters.AddWithValue("@T", TekstZaLike(txtNhmNaziv.Text));
            var ds = new System.Data.DataSet();

            da.Fill(ds);
            dataGridView1.ReadOnly = false;
            dataGridView1.DataSource = ds.Tables[0];
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCellsExceptHeader;

        }
        private void FillArtikli()
        {
            SqlConnection conn = new SqlConnection(connection);
            var query = @"select a.ID as ID,a.Sifra as Sifra,RTRIM(a.Artikal) as Artikal,a.JM,a.KoeficijentKoletaJM,"
            + (ImaPLKolone ? "a.Katalog as Katalog," : "") + @"
            aC.Sifra as [Cetvrti nivo sifra],RTRIM(aC.Naziv) as [Cetvrti nivo naziv],
            aT.Sifra as [Treci nivo sifra],RTRIM(aT.Naziv) as [Treci nivo naziv],
            aD.Sifra as [Drugi nivo sifra],RTRIM(aD.Naziv) as [Drugi nivo naziv],
            aP.Sifra as [Prvi nivo sifra],RTRIM(aP.Naziv) as [Prvi nivo naziv]
            from Artikli a
            inner join ArtikliCetvrtiNivo aC on a.IDNadredjena=aC.ID
            inner join ArtikliTreciNivo aT on aC.IDNadredjena=aT.ID
            inner join ArtikliDrugiNivo aD on aT.IDNadredjena=aD.ID
            inner join ArtikliPrviNivo aP on aD.IDNadredjena=aP.ID
            order by a.ID asc";
            var da = new SqlDataAdapter(query, conn);

            dtArtikli = new DataTable();
            da.Fill(dtArtikli);
            dtArtikli.CaseSensitive = false;

            dataGridView3.ReadOnly = true;
            dataGridView3.DataSource = dtArtikli.DefaultView;
            dataGridView3.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView3.MultiSelect = false;
            dataGridView3.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCellsExceptHeader;
        }

        private string EscapeArtikliFilter(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "";

            return value.Trim()
                .Replace("'", "''")
                .Replace("[", "[[]")
                .Replace("%", "[%]")
                .Replace("*", "[*]");
        }

        private void DodajArtikliFilter(List<string> filteri, string tekst, bool poSifri, string kolonaSifra, string kolonaNaziv)
        {
            if (string.IsNullOrWhiteSpace(tekst))
                return;

            string vrednost = EscapeArtikliFilter(tekst);
            string kolona = poSifri ? kolonaSifra : kolonaNaziv;

            filteri.Add("CONVERT([" + kolona + "], 'System.String') LIKE '%" + vrednost + "%'");
        }

        private void FiltrirajArtikle()
        {
            if (dtArtikli == null || dtArtikli.Columns.Count == 0)
                return;

            try
            {
                List<string> filteri = new List<string>();

                DodajArtikliFilter(filteri, txtArtikalGlavni.Text, chkArtikal.Checked, "Sifra", "Artikal");
                DodajArtikliFilter(filteri, txtPrviNivo.Text, chkPrviNivo.Checked, "Prvi nivo sifra", "Prvi nivo naziv");
                DodajArtikliFilter(filteri, txtDrugiNivo.Text, chkDrugiNivo.Checked, "Drugi nivo sifra", "Drugi nivo naziv");
                DodajArtikliFilter(filteri, txtTreciNivo.Text, chkTreciNivo.Checked, "Treci nivo sifra", "Treci nivo naziv");
                DodajArtikliFilter(filteri, txtCetvrtiNivo.Text, chkCetvrtiNivo.Checked, "Cetvrti nivo sifra", "Cetvrti nivo naziv");

                if (filteri.Count == 0)
                {
                    dtArtikli.DefaultView.RowFilter = "";
                }
                else
                {
                    dtArtikli.DefaultView.RowFilter = string.Join(" AND ", filteri);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri pretrazi artikala: " + ex.Message);
            }
        }

        private void btnIzbaci_Click(object sender, EventArgs e)
        {
            if (dgvUsluge.CurrentRow == null)
                return;

            dgvUsluge.Rows.Remove(dgvUsluge.CurrentRow);
        }

        private void btnDodajUsluge_Click(object sender, EventArgs e)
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

        private void btnMapa_Click(object sender, EventArgs e)
        {
            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuBezPrava(() => new TerminalMap.TerminalMapFRM());
        }
        private void NalogZaViljuskaristu()
        {
            SqlConnection conn = new SqlConnection(connection);
            var query = "SELECT IDNadredjena as Prijemnica,Pozicija,VrstaPaleta,TipPalete.Naziv as Paleta,SUM(Koleta) AS Koleta,SUM(Paleta) AS Paleta,SUM(BRuto) as Bruto,Sum(Neto) as Neto " +
                "FROM RNCarinskoPrijemnicaStavke " +
                "left join TipPalete on RNCarinskoPrijemnicaStavke.VrstaPaleta=TipPalete.ID " +
                "Where IDNadredjena=" + Convert.ToInt32(txtPrijemnica.Text) + " GROUP BY IDNadredjena,Pozicija,VrstaPaleta,TipPalete.Naziv ORDER BY IDNadredjena,Pozicija,VrstaPaleta;";
            var da = new SqlDataAdapter(query, conn);
            var ds = new System.Data.DataSet();

            da.Fill(ds);
            dataGridView2.ReadOnly = false;
            dataGridView2.DataSource = ds.Tables[0];
            dataGridView2.Columns[0].Visible = false;
            dataGridView2.Columns[2].Visible = false;
            dataGridView2.Columns[1].Width = 80;
            dataGridView2.Columns[3].Width = 60;
            dataGridView2.Columns[4].Width = 60;
            dataGridView2.Columns[5].Width = 60;
            dataGridView2.Columns[6].Width = 80;
            dataGridView2.Columns[7].Width = 80;

            label49.Text = "Prijemnica: " + txtPrijemnica.Text.ToString();

            var viljuskarista = "SELECT DeSifra, (RTrim(DeIme)+' '+RTrim(DePriimek)) as Zaposleni from Delavci Where Viljuskarista=1";
            var daViljuskarista = new SqlDataAdapter(viljuskarista, conn);
            var dsViljuskarista = new System.Data.DataSet();
            daViljuskarista.Fill(dsViljuskarista);
            cboRukovalac.DataSource = dsViljuskarista.Tables[0];
            cboRukovalac.DisplayMember = "Zaposleni";
            cboRukovalac.ValueMember = "DeSifra";

        }
        private void btnNalog_Click(object sender, EventArgs e)
        {
            if (txtPrijemnica.Text.Trim() == "")   // OSK-17
            {
                MessageBox.Show("Prvo snimite prijemnicu, pa izdajte nalog rukovaocima.");
                return;
            }
            panel7.Visible = true;
            NalogZaViljuskaristu();
        }

        private void btnSnimi_Click(object sender, EventArgs e)
        {

        }

        private void gridGroupingControl1_TableControlCellClick(object sender, Syncfusion.Windows.Forms.Grid.Grouping.GridTableControlCellClickEventArgs e)
        {
            var stavka = VratiSelektovanuStavkuIzGrida();
            if (stavka != null)
            {
                PopuniPoljaIzStavke(stavka);
            }
        }

        // OSK-35: magacinski broj pripada nalogu (RadniNalogSkladista) i prijemnica ga ne snima
        // (Insert/UpdatePrijemnicaCarinska nemaju taj parametar). Lista je samo za čitanje (Enabled = false u dizajneru);
        // ako se ipak promeni, vraća se broj sa naloga, da izmena ne bi tiho nestala pri snimanju.
        // Isti događaj je vezan i za cboCarinskiPostupak, pa se tada ništa ne menja.
        private void cboMagacinskiBroj_SelectionChangeCommitted(object sender, EventArgs e)
        {
            if (sender != cboMagacinskiBroj)
                return;
            if (MagacinskiBroj != 0)
                cboMagacinskiBroj.SelectedValue = MagacinskiBroj;
            else
                cboMagacinskiBroj.SelectedIndex = -1;
        }

        private void btnPaleta_Click(object sender, EventArgs e)
        {
            frmTipPalete frm = new frmTipPalete();
            frm.Show();
        }

        private void btnNHM_Click(object sender, EventArgs e)
        {
            panel6.Visible = true;
            FillNHM();
            txtNhm.Text = "";
            txtNhmNaziv.Text = "";
        }

        private void btnUkloni_Click(object sender, EventArgs e)
        {
            try
            {
                var stavka = VratiSelektovanuStavkuIzGrida();

                if (stavka == null)
                {
                    MessageBox.Show("Nijedna stavka nije selektovana.");
                    return;
                }

                var rezultat = MessageBox.Show(
                    "Da li ste sigurni da želite da uklonite selektovanu stavku?",
                    "Potvrda brisanja",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (rezultat != DialogResult.Yes)
                    return;

                list.Remove(stavka);

                ReorderRB();
                OsveziGrid();
                OcistiPoljaStavke();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri uklanjanju stavke: " + ex.Message);
            }
        }

        private void btnDodaj_Click(object sender, EventArgs e)
        {
            try
            {
                var postojeca = selektovanaStavka;

                if (postojeca == null && selektovaniRB > 0)
                {
                    postojeca = list.FirstOrDefault(x => x.RB == selektovaniRB);
                }

                if (postojeca == null)
                {
                    var stavka = new PrijemnicaStavke
                    {
                        RB = rb,
                        NHM = nhm,
                        IDArtikla = idArtikla,
                        Naziv = txtArtikal.Text.Trim(),
                        Naimenovanje = txtNaimenovanje.Text.Trim(),
                        JM = cboJM.SelectedValue == null ? "" : cboJM.SelectedValue.ToString(),
                        Koleta = GetDecimal(txtKoleta),
                        Bruto = GetDecimal(txtBruto),
                        Neto = GetDecimal(txtNeto),
                        Vrednost = GetDecimal(txtVrednost),
                        Valuta = cboValutaStavka.SelectedValue == null ? "" : cboValutaStavka.SelectedValue.ToString(),
                        Pozicija = cboPozicija.Text,
                        Paleta = GetInt(txtPaleta),
                        VrstaPaleta = cboVrstaPaleta.SelectedValue == null ? 0 : Convert.ToInt32(cboVrstaPaleta.SelectedValue),
                        PaletaOpis = cboVrstaPaleta.Text,
                        DimenzijePaleta = "",
                        PDV = GetDecimal(txtPDV),
                        Carina = GetDecimal(txtCarina),
                        Napomena = txtNapomenaStavke.Text.Trim()
                    };

                    list.Add(stavka);
                }
                else
                {
                    postojeca.NHM = nhm;
                    postojeca.IDArtikla = idArtikla;
                    postojeca.Naziv = txtArtikal.Text.Trim();
                    postojeca.Naimenovanje = txtNaimenovanje.Text.Trim();
                    postojeca.JM = cboJM.SelectedValue == null ? "" : cboJM.SelectedValue.ToString();
                    postojeca.Koleta = GetDecimal(txtKoleta);
                    postojeca.Bruto = GetDecimal(txtBruto);
                    postojeca.Neto = GetDecimal(txtNeto);
                    postojeca.Vrednost = GetDecimal(txtVrednost);
                    postojeca.Valuta = cboValutaStavka.SelectedValue == null ? "" : cboValutaStavka.SelectedValue.ToString();
                    postojeca.Pozicija = cboPozicija.Text;
                    postojeca.Paleta = GetInt(txtPaleta);
                    postojeca.VrstaPaleta = cboVrstaPaleta.SelectedValue == null ? 0 : Convert.ToInt32(cboVrstaPaleta.SelectedValue);
                    postojeca.PaletaOpis = cboVrstaPaleta.Text;
                    postojeca.PDV = GetDecimal(txtPDV);
                    postojeca.Carina = GetDecimal(txtCarina);
                    postojeca.Napomena = txtNapomenaStavke.Text.Trim();
                }

                ReorderRB();
                OsveziGrid();
                OcistiPoljaStavke();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri unosu/izmeni stavke: " + ex.Message);
            }
        }

        private void btnNHMNazad_Click(object sender, EventArgs e)
        {
            txtNhm.Text = "";
            txtNhmNaziv.Text = "";
            panel6.Visible = false;
        }

        // %, _ i [ u tekstu pretrage traže se kao obični znaci
        private static string TekstZaLike(string tekst)
        {
            return (tekst ?? "").TrimEnd().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        private void btnNHMDodaj_Click(object sender, EventArgs e)
        {
            // izabran red ili red sa kursorom (klik na ćeliju ne označava red); bez izbora panel ostaje otvoren
            DataGridViewRow row = dataGridView1.SelectedRows.Count > 0 ? dataGridView1.SelectedRows[0] : dataGridView1.CurrentRow;
            if (row == null || row.IsNewRow || row.Cells["ID"].Value == null || row.Cells["ID"].Value == DBNull.Value)
            {
                MessageBox.Show("Izaberite NHM u listi.");
                return;
            }
            // RAZ-03: na stavku ide tarifni broj iz šifarnika (Broj), ne ID reda
            nhm = TarifniBroj.Normalizuj(row.Cells["Broj"].Value);
            idArtikla = 0;
            txtArtikal.Text = row.Cells["Naziv"].Value.ToString().TrimEnd();
            panel6.Visible = false;
        }

        private void txtNhmNaziv_KeyUp(object sender, KeyEventArgs e)
        {
            if (txtNhmNaziv.Text != "")
            {
                NHMNaziv();
            }
            else
            {
                FillNHM();
            }
        }

        private void txtNhm_KeyUp(object sender, KeyEventArgs e)
        {
            if (txtNhm.Text != "")
            {
                NHMKod();
            }
            else
            {
                FillNHM();
            }
        }
        int viljuskaristaID;
        private void cboRukovalac_SelectionChangeCommitted(object sender, EventArgs e)
        {
            viljuskaristaID = Convert.ToInt32(cboRukovalac.SelectedValue);
        }

        private void btnVratiNalog_Click(object sender, EventArgs e)
        {
            panel7.Visible = false;
        }

        private void btnIzdajNalog_Click(object sender, EventArgs e)
        {
            var conn = new SqlConnection(connection);
            conn.Open();
            var cmd = new SqlCommand(@"select ID From RNCarinskoSkladisteDodatneUsluge Where RN=" + Convert.ToInt32(txtID.Text), conn);
            SqlDataReader dr = cmd.ExecuteReader();
            while (dr.Read())
            {
                DodatneUslugeID = Convert.ToInt32(dr["ID"].ToString());
            }
            conn.Close();

            InsertSkladista ins = new InsertSkladista();
            try
            {
                foreach (DataGridViewRow row in dataGridView2.Rows)
                {
                    ins.InsertNalogRukovalac(Convert.ToInt32(txtPrijemnica.Text), Convert.ToInt32(cboRukovalac.SelectedValue), row.Cells["Pozicija"].Value.ToString(), Convert.ToDecimal(row.Cells["Koleta"].Value),
                    Convert.ToInt32(row.Cells["Paleta1"].Value), Convert.ToInt32(row.Cells["VrstaPaleta"].Value), Convert.ToDecimal(row.Cells["Bruto"].Value), DodatneUslugeID, "", txtVoziloPrijem.Text.ToString().TrimEnd(),
                    1, Korisnik);
                }
                int rnID = 0;
                conn.Open();
                var cmd2 = new SqlCommand(@"select (ISNULL(Max(ID)+1,0)) from RNCarinskoSkladisteRukovalac", conn);
                SqlDataReader dr2 = cmd2.ExecuteReader();
                while (dr2.Read())
                {
                    rnID = Convert.ToInt32(dr2[0].ToString());
                }
                conn.Close();
                MessageBox.Show("Kreiran nalog za rukovaoca. ID:" + rnID.ToString());

                int VratiNalogID = VratiNalogIDF();
                Saobracaj.Uvoz.InsertRadniNalogInterni ins1 = new Saobracaj.Uvoz.InsertRadniNalogInterni();
                ins1.UpdRadniNalogInterniIzvozSkladistePotvrdjen(Convert.ToInt32(VratiNalogID));

                MessageBox.Show("Nalog rukovaocu potvrdjen");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString());
            }
        }
        private int ToIntExcel(object value)
        {
            if (value == null)
                return 0;

            int intResult;
            if (int.TryParse(value.ToString(), out intResult))
                return intResult;

            decimal decResult;
            if (decimal.TryParse(value.ToString(), out decResult))
                return Convert.ToInt32(decResult);

            return 0;
        }

        private decimal ToDecimalExcel(object value)
        {
            if (value == null)
                return 0;

            decimal result;
            if (decimal.TryParse(value.ToString(), out result))
                return result;

            return 0;
        }

        private string ToStringExcel(object value)
        {
            return value == null ? "" : value.ToString().Trim();
        }
        private void UcitajStavkeIzExcela()
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Title = "Izaberite Excel fajl";
            ofd.Filter = "Excel fajlovi (*.xlsx;*.xls)|*.xlsx;*.xls";
            ofd.Multiselect = false;

            if (ofd.ShowDialog() != DialogResult.OK)
                return;

            Microsoft.Office.Interop.Excel.Application xlApp = null;
            Microsoft.Office.Interop.Excel.Workbook xlWorkbook = null;
            Microsoft.Office.Interop.Excel.Worksheet xlWorksheet = null;
            Microsoft.Office.Interop.Excel.Range xlRange = null;

            try
            {
                xlApp = new Microsoft.Office.Interop.Excel.Application();
                xlWorkbook = xlApp.Workbooks.Open(ofd.FileName);
                xlWorksheet = (Microsoft.Office.Interop.Excel.Worksheet)xlWorkbook.Sheets[1];
                xlRange = xlWorksheet.UsedRange;

                int rowCount = xlRange.Rows.Count;

                // Ako prvi red predstavlja header, kreni od 2
                for (int row = 2; row <= rowCount; row++)
                {
                    object rbObj = (xlRange.Cells[row, 1] as Microsoft.Office.Interop.Excel.Range)?.Value2;
                    object nazivObj = (xlRange.Cells[row, 2] as Microsoft.Office.Interop.Excel.Range)?.Value2;
                    object nhmObj = (xlRange.Cells[row, 3] as Microsoft.Office.Interop.Excel.Range)?.Value2;
                    object koletaObj = (xlRange.Cells[row, 4] as Microsoft.Office.Interop.Excel.Range)?.Value2;
                    object netoObj = (xlRange.Cells[row, 5] as Microsoft.Office.Interop.Excel.Range)?.Value2;
                    object brutoObj = (xlRange.Cells[row, 6] as Microsoft.Office.Interop.Excel.Range)?.Value2;
                    object napomenaObj = (xlRange.Cells[row, 7] as Microsoft.Office.Interop.Excel.Range)?.Value2;

                    bool redJePrazan =
                        rbObj == null &&
                        nazivObj == null &&
                        nhmObj == null &&
                        koletaObj == null &&
                        netoObj == null &&
                        brutoObj == null &&
                        napomenaObj == null;

                    if (redJePrazan)
                        continue;

                    var stavka = new PrijemnicaStavke
                    {
                        RB = ToIntExcel(rbObj),
                        Naziv = ToStringExcel(nazivObj),
                        NHM = TarifniBroj.Normalizuj(nhmObj),
                        IDArtikla = 0,
                        Koleta = ToDecimalExcel(koletaObj),
                        Neto = Kg(ToDecimalExcel(netoObj)),
                        Bruto = Kg(ToDecimalExcel(brutoObj)),
                        Napomena = ToStringExcel(napomenaObj),

                        // ostala polja ostaju prazna / 0, korisnik ih kasnije dopunjava
                        Naimenovanje = "",
                        JM = "",
                        Vrednost = 0,
                        Valuta = "",
                        Pozicija = "",
                        Paleta = 0,
                        VrstaPaleta = 0,
                        PaletaOpis = "",
                        DimenzijePaleta = "",
                        PDV = 0,
                        Carina = 0
                    };

                    list.Add(stavka);
                }

                ReorderRB();
                OsveziGrid();
                OcistiPoljaStavke();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri učitavanju Excel fajla: " + ex.Message);
            }
            finally
            {
                if (xlRange != null) Marshal.ReleaseComObject(xlRange);
                if (xlWorksheet != null) Marshal.ReleaseComObject(xlWorksheet);

                if (xlWorkbook != null)
                {
                    xlWorkbook.Close(false);
                    Marshal.ReleaseComObject(xlWorkbook);
                }

                if (xlApp != null)
                {
                    xlApp.Quit();
                    Marshal.ReleaseComObject(xlApp);
                }

                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }
        private void btnPackingLista_Click(object sender, EventArgs e)
        {
            if (ImaPLKolone)
            {
                OtvoriUvozPL();
                return;
            }
            UcitajStavkeIzExcela();
        }

        private void Prijemnica_Load(object sender, EventArgs e)
        {
            cboDokumenta.SelectedIndex = 0;
            cboStampaj.SelectedIndex = 0;
        }

        int VratiNalogIDF()
        {
            int nalogID = 0;
            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("select ID from RadniNalogInterni where TipRN = 'RN20' and IDManipulacijaJED = 74 and BrojRN =" + txtID.Text, conn))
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

        private void button24_Click(object sender, EventArgs e)
        {
            InsertSkladista ins = new InsertSkladista();
            ZavrsiUnosUGridu();
            try
            {
                int proces;
                if (chkUprocesu.Checked)
                {
                    proces = 1;
                }
                else
                {
                    proces = 0;
                }

                // status iz baze, ne iz trenutka otvaranja forme (potvrda u drugom prozoru)
                if (ImaPLKolone && txtPrijemnica.Text != "" && !StatusNepromenjenUBazi())
                    return;

                if (ImaPLKolone && !ProveriStavkePreSnimanja())
                    return;

                if (!ProveriNetoBrutoPreSnimanja())   // Prijemnica.NetoBruto.cs
                    return;

                bool novaPrijemnica = txtPrijemnica.Text == "";   // OSK-05
                if (txtPrijemnica.Text == "")
                {
                    ins.InsertPrijemnicaCarinska(Korisnik, Convert.ToInt32(txtID.Text), Convert.ToInt32(cboCarinskiPostupak.SelectedValue), txtSmestajniDokument.Text.ToString().TrimEnd(),
                        txtRok.Text.ToString().TrimEnd(), Convert.ToInt32(cboPosiljalac.SelectedValue), txtFaktura.Text.ToString().TrimEnd(), txtCRM.Text.ToString().TrimEnd(), "OD");

                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("SELECT MAX(ID) From RNCarinskoSkladistePrijemnica", conn))
                        {
                            var result = cmd.ExecuteScalar();
                            if (result != null)
                            {
                                txtPrijemnica.Text = result.ToString();
                            }
                        }
                    }
                }
                else
                {
                    ins.UpdatePrijemnicaCarinska(Korisnik, Convert.ToInt32(txtPrijemnica.Text), Convert.ToInt32(txtID.Text), Convert.ToInt32(cboCarinskiPostupak.SelectedValue),
                    txtSmestajniDokument.Text.ToString().TrimEnd(), txtRok.Text.ToString().TrimEnd(), Convert.ToInt32(cboPosiljalac.SelectedValue), txtFaktura.Text.ToString().TrimEnd(),
                    txtCRM.Text.ToString().TrimEnd(), ImaPLKolone && StatusPrijemnice != "" ? StatusPrijemnice : "OD", proces);
                }
                SnimiOpisRobe();   // na nalog i magacinski predmet (Prijemnica.OpisRobe.cs)
                VratiC7NaNalog();  // broj C7 na nalog i magacinski predmet (Prijemnica.C7NaNalog.cs)

                if (ImaPLKolone)
                {
                    // CAR-P07: stavke se ažuriraju po ID-u, ne brišu se (ID stavke koristi Promet)
                    if (!SnimiStavkeBezBrisanja())
                        return;
                    UcitajStatusPrijemnice();
                }
                else
                {
                    // OSK-05: brisanje i upis stavki u jednoj transakciji; greška u sredini vraća stavke kakve su bile
                    using (SqlConnection conn = new SqlConnection(connection))
                    {
                        conn.Open();
                        SqlTransaction tran = conn.BeginTransaction();
                        try
                        {
                            using (SqlCommand cmd = new SqlCommand("DELETE FROM RNCarinskoPrijemnicaStavke Where IDNadredjena=" + Convert.ToInt32(txtPrijemnica.Text), conn, tran))
                            {
                                cmd.ExecuteNonQuery();
                            }

                            foreach (var i in list)
                            {
                                ins.InsertPrijemnicaCarinskaStavke(Convert.ToInt32(txtPrijemnica.Text), i.RB, i.NHM, i.IDArtikla, i.Naziv, i.Naimenovanje, i.JM, i.Koleta, i.Bruto, i.Vrednost, i.Valuta,
                                    i.Pozicija, i.Paleta, i.VrstaPaleta, Convert.ToInt32(i.PDV), Convert.ToInt32(i.Carina), Convert.ToDecimal(i.Neto), i.Napomena, conn, tran);
                            }
                            SnimiIzvorePoRB(conn, tran, Convert.ToInt32(txtPrijemnica.Text));   // Prijemnica.Izvor.cs
                            tran.Commit();
                        }
                        catch (Exception exStavke)
                        {
                            try { tran.Rollback(); } catch { }
                            MessageBox.Show("Prijemnica je snimljena, ali stavke nisu. Stavke su ostale kakve su bile pre snimanja.\n\n" + exStavke.Message);
                            return;
                        }
                    }
                }
                if (ImaPLKolone)
                {
                    // ISP-08: Snimi samo snima; potvrda (interni RN, status ZA, promet) je na dugmetu Potvrdi prijemnicu
                    // tačka 8: potvrđena prijemnica ulazi u magacinsku knjigu kad se dopuni predmet (Prijemnica.Knjiga.cs)
                    MessageBox.Show("Prijemnica snimljena." + UpisiUKnjiguPosleSnimanja());
                    return;
                }

                // OSK-05: interni nalog se potvrđuje samo pri prvom snimanju prijemnice, ne pri svakom Snimi
                if (novaPrijemnica)
                {
                    int VratiNalogID = VratiNalogIDF();
                    if (VratiNalogID > 0)
                    {
                        Saobracaj.Uvoz.InsertRadniNalogInterni ins1 = new Saobracaj.Uvoz.InsertRadniNalogInterni();
                        ins1.UpdRadniNalogInterniIzvozPrijemnicaPotvrdjen(Convert.ToInt32(VratiNalogID));
                    }
                    MessageBox.Show("Prijemnica i stavke su sačuvane, prijemnica je potvrđena.");
                }
                else
                {
                    MessageBox.Show("Sačuvane stavke prijemnice.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("ERROR Insert prijemnica:" + ex.ToString());
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuBezPrava(() => new TerminalMap.TerminalMapFRM());
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (txtPrijemnica.Text.Trim() == "")   // OSK-17
            {
                MessageBox.Show("Prvo snimite prijemnicu, pa izdajte nalog rukovaocima.");
                return;
            }
            panel7.Visible = true;
            NalogZaViljuskaristu();
        }

        private void btnZapisnik_Click(object sender, EventArgs e)
        {

        }

        private void btnArtikli_Click(object sender, EventArgs e)
        {
            txtArtikalGlavni.Text = "";
            txtPrviNivo.Text = "";
            txtDrugiNivo.Text = "";
            txtTreciNivo.Text = "";
            txtCetvrtiNivo.Text = "";

            chkArtikal.Checked = false;
            chkPrviNivo.Checked = false;
            chkDrugiNivo.Checked = false;
            chkTreciNivo.Checked = false;
            chkCetvrtiNivo.Checked = false;

            FillArtikli();
            panel9.Visible = true;
        }

        private void btnNazadArtikal_Click(object sender, EventArgs e)
        {
            panel9.Visible = false;
        }

        private void btnDodajArtikal_Click(object sender, EventArgs e)
        {
            try
            {
                if (dataGridView3.CurrentRow == null)
                {
                    MessageBox.Show("Nijedan artikal nije selektovan.");
                    return;
                }

                DataGridViewRow row = dataGridView3.CurrentRow;

                if (row.Cells["ID"].Value == null || row.Cells["ID"].Value == DBNull.Value)
                {
                    MessageBox.Show("Izabrani artikal nema ID.");
                    return;
                }

                idArtikla = Convert.ToInt32(row.Cells["ID"].Value);
                nhm = "";

                if (row.Cells["Artikal"].Value != null && row.Cells["Artikal"].Value != DBNull.Value)
                {
                    txtArtikal.Text = row.Cells["Artikal"].Value.ToString().TrimEnd();
                }

                if (row.Cells["JM"].Value != null && row.Cells["JM"].Value != DBNull.Value)
                {
                    string jm = row.Cells["JM"].Value.ToString().TrimEnd();
                    if (jm != "")
                    {
                        cboJM.SelectedValue = jm;
                    }
                }

                panel9.Visible = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri izboru artikla: " + ex.Message);
            }
        }

        private void chkPrviNivo_CheckedChanged(object sender, EventArgs e)
        {
            FiltrirajArtikle();
        }

        private void chkDrugiNivo_CheckedChanged(object sender, EventArgs e)
        {
            FiltrirajArtikle();
        }

        private void chkTreciNivo_CheckedChanged(object sender, EventArgs e)
        {
            FiltrirajArtikle();
        }

        private void chkCetvrtiNivo_CheckedChanged(object sender, EventArgs e)
        {
            FiltrirajArtikle();
        }

        private void txtPrviNivo_KeyUp(object sender, KeyEventArgs e)
        {
            FiltrirajArtikle();
        }

        private void txtDrugiNivo_KeyUp(object sender, KeyEventArgs e)
        {
            FiltrirajArtikle();
        }

        private void txtTreciNivo_KeyUp(object sender, KeyEventArgs e)
        {
            FiltrirajArtikle();
        }

        private void txtCetvrtiNivo_KeyUp(object sender, KeyEventArgs e)
        {
            FiltrirajArtikle();
        }

        private void chkArtikal_CheckedChanged(object sender, EventArgs e)
        {
            FiltrirajArtikle();
        }

        private void txtArtikalGlavni_KeyUp(object sender, KeyEventArgs e)
        {
            FiltrirajArtikle();
        }

        private void btnPaleteNovo_Click(object sender, EventArgs e)
        {
            PaletePrebacivanje frm = new PaletePrebacivanje();
            frm.Show();
        }
    }
}