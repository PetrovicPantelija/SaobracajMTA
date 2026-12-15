using Bunifu.UI.WinForms.Helpers.Transitions;
using Microsoft.Ajax.Utilities;
using Microsoft.IdentityModel.Tokens;
using Saobracaj.MainLeget.LegNew;
using Syncfusion.Grouping;
using Syncfusion.Windows.Forms;
using Syncfusion.Windows.Forms.Chart;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Testiranje.Sifarnici;
using System.Diagnostics;

namespace Saobracaj.Izvoz
{
    public partial class frmGrupniUnosPoljaIzvoz : Form
    {

        public string connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
        string tKorisnik = Saobracaj.Sifarnici.frmLogovanje.user;
        int brojStavkePorudzbenice = 0;
        int grupID = 0;
        int statusizmene = 0; // 0 je nova grupa ; 0 je update podataka postojece grupe
        List<int> noviIDs = new List<int>();
        int drumski = 0;
        int scenarioID = 0;
        bool redJePromijenjen = false;
        string ScenarioNaziv = "";
        List<PrivremeniNHM> privremenaListaNHM = new List<PrivremeniNHM>();
        List<PrivremeniNapomena> privremenaListaNapomena= new List<PrivremeniNapomena>();
        int kontejnerID = 0;
        int vrstaKamiona = 0;
        int bescarinski = 0;
        int vratiNaDopunuPodataka = 0;
        int potrebnaValidacijaPriSnimanju = 0; // samo ako smo pokusali da prebacimo nalog u fazu I i nalog nije popunjen potrebnim podacima
                                               //nakon snimanja treba pokrenuti opet validaciju kako bi uklonili crvene opomene ya uspesno popunjena polja

        public frmGrupniUnosPoljaIzvoz(int BrojStavkePorudzbenice, int scenario, int _drumski, int VrstaKamiona)
        {
            InitializeComponent();
            Saobracaj.Pomocni.ComboPretraga.UkljuciNaFormi(this);
            ChangeTextBox();
            brojStavkePorudzbenice = BrojStavkePorudzbenice;
            scenarioID = scenario;
            drumski = _drumski;
            vrstaKamiona = VrstaKamiona;

            dataGridView1.ColumnHeadersHeightChanged += (s, e) =>
            {
                int maxHeight = 100; // Tvoj limit
                if (dataGridView1.ColumnHeadersHeight > maxHeight)
                {
                    // Isključi AutoSize da bi se moglo ručno vratiti na Max
                    dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
                    dataGridView1.ColumnHeadersHeight = maxHeight;
                }
            };
        }

        public frmGrupniUnosPoljaIzvoz(int ID, int BrojStavkePorudzbenice, int scenario, int _drumski , int GrupID)
        {
            InitializeComponent();
            Saobracaj.Pomocni.ComboPretraga.UkljuciNaFormi(this);
            ChangeTextBox();
            brojStavkePorudzbenice = BrojStavkePorudzbenice;
            grupID = GrupID;
            scenarioID = scenario;
            drumski = _drumski;
            kontejnerID = ID;
            txtBrojKontejnera.ReadOnly = true;

            dataGridView1.ColumnHeadersHeightChanged += (s, e) => {
                int maxHeight = 100; // Tvoj limit
                if (dataGridView1.ColumnHeadersHeight > maxHeight)
                {
                    // Isključi AutoSize da bi se moglo ručno vratiti na Max
                    dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
                    dataGridView1.ColumnHeadersHeight = maxHeight;
                }
            };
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

        private void FillCombo()
        {
            this.SuspendLayout();
            try
            {
                using (var conn = new SqlConnection(connection))
                {
                    conn.Open();

                    // 1. Svi partneri - jedno učitavanje
                    var dtSviPartneri = new DataTable();
                    using (var daPart = new SqlDataAdapter(
                        "SELECT PaSifra, PaNaziv, Brodar, Spediter FROM Partnerji ORDER BY PaNaziv", conn))
                    {
                        daPart.Fill(dtSviPartneri);
                    }

                    cboIzvoznik.DataSource = dtSviPartneri.Copy();
                    cboIzvoznik.DisplayMember = "PaNaziv";
                    cboIzvoznik.ValueMember = "PaSifra";
                    cboIzvoznik.SelectedIndex = -1;

                    cboNalogodavacZaUsluge.DataSource = dtSviPartneri.Copy();
                    cboNalogodavacZaUsluge.DisplayMember = "PaNaziv";
                    cboNalogodavacZaUsluge.ValueMember = "PaSifra";

                    cboNalogodavac.DataSource = dtSviPartneri.Copy();
                    cboNalogodavac.DisplayMember = "PaNaziv";
                    cboNalogodavac.ValueMember = "PaSifra";

                    cboNalogodavacZaDrumski.DataSource = dtSviPartneri.Copy();
                    cboNalogodavacZaDrumski.DisplayMember = "PaNaziv";
                    cboNalogodavacZaDrumski.ValueMember = "PaSifra";

                    // Filtriranje u memoriji za brodare
                    var dvBrodari = new DataView(dtSviPartneri) { RowFilter = "Brodar = 1" };
                    var dtBrodari = dvBrodari.ToTable();

                    cboBrodar.DataSource = dtBrodari.Copy();
                    cboBrodar.DisplayMember = "PaNaziv";
                    cboBrodar.ValueMember = "PaSifra";

                    cboVrstaPlombe.DataSource = dtBrodari.Copy();
                    cboVrstaPlombe.DisplayMember = "PaNaziv";
                    cboVrstaPlombe.ValueMember = "PaSifra";

                    // 2. Ostali šifarnici preko iste konekcije
                    var dtTretman = new DataTable();
                    using (var da = new SqlDataAdapter("SELECT ID, Naziv FROM InspekciskiTretman ORDER BY Naziv", conn))
                    {
                        da.Fill(dtTretman);
                    }
                    cboInspekciskiTretman.DataSource = dtTretman;
                    cboInspekciskiTretman.DisplayMember = "Naziv";
                    cboInspekciskiTretman.ValueMember = "ID";
                    cboInspekciskiTretman.SelectedIndex = -1;

                    var dtAdr = new DataTable();
                    using (var da = new SqlDataAdapter(
                        "SELECT ID, (UNKod + ' - ' + Klasa + ' - ' + Naziv) AS Naziv FROM VrstaRobeADR ORDER BY UNKod", conn))
                    {
                        da.Fill(dtAdr);
                    }
                    cboADR.DataSource = dtAdr;
                    cboADR.DisplayMember = "Naziv";
                    cboADR.ValueMember = "ID";
                    cboADR.SelectedIndex = -1;

                    var dtKvalitet = new DataTable();
                    using (var da = new SqlDataAdapter(
                        "SELECT ID, LTRIM(RTRIM(Naziv)) AS Naziv FROM uvKvalitetKontejnera ORDER BY ID", conn))
                    {
                        da.Fill(dtKvalitet);
                    }
                    cboKvalitetKontejnera.DataSource = dtKvalitet;
                    cboKvalitetKontejnera.DisplayMember = "Naziv";
                    cboKvalitetKontejnera.ValueMember = "ID";
                    cboKvalitetKontejnera.Width = 150;
                    cboKvalitetKontejnera.SelectedIndex = -1;

                    var dtTip = new DataTable();
                    using (var da = new SqlDataAdapter("SELECT ID, SkNaziv FROM TipKontenjera ORDER BY SkNaziv", conn))
                    {
                        da.Fill(dtTip);
                    }
                    cboVrstaKontejnera.DataSource = dtTip;
                    cboVrstaKontejnera.DisplayMember = "SkNaziv";
                    cboVrstaKontejnera.ValueMember = "ID";

                    var dtNhm = new DataTable();
                    using (var da = new SqlDataAdapter(
                        "SELECT TOP 100 ID, (RTRIM(Naziv) + '-' + RTRIM(Broj)) AS Naziv FROM NHM ORDER BY Naziv", conn))
                    {
                        da.Fill(dtNhm);
                    }
                    cboVrstaRobe.DataSource = dtNhm;
                    cboVrstaRobe.DisplayMember = "Naziv";
                    cboVrstaRobe.ValueMember = "ID";

                    var dtPakovanje = new DataTable();
                    using (var da = new SqlDataAdapter(
                        "SELECT ID, (Oznaka + ' ' + Naziv) AS Naziv FROM uvNacinPakovanja ORDER BY Naziv", conn))
                    {
                        da.Fill(dtPakovanje);
                    }
                    cboNacinPakovanja.DataSource = dtPakovanje;
                    cboNacinPakovanja.DisplayMember = "Naziv";
                    cboNacinPakovanja.ValueMember = "ID";

                    var dtPoz = new DataTable();
                    using (var da = new SqlDataAdapter(
                        "SELECT CAST(ISNULL(ID, 0) AS INT) AS ID, Naziv FROM NapomenaZaPozicioniranje ORDER BY Naziv", conn))
                    {
                        da.Fill(dtPoz);
                    }
                    cbNapomenaPoz.DataSource = dtPoz;
                    cbNapomenaPoz.DisplayMember = "Naziv";
                    cbNapomenaPoz.ValueMember = "ID";
                }
            }
            finally
            {
                this.ResumeLayout();
            }
        }
        //private void FillCombo()
        //{
        //    SqlConnection conn = new SqlConnection(connection);
        //    this.SuspendLayout();
        //    // 1. UČITAJ SVE PARTNERE SAMO JEDNOM
        //    var sqlPartneri = "Select PaSifra, PaNaziv, Brodar, Spediter From Partnerji order by PaNaziv";
        //    SqlDataAdapter daPart = new SqlDataAdapter(sqlPartneri, conn);
        //    System.Data.DataTable dtSviPartneri = new System.Data.DataTable();
        //    daPart.Fill(dtSviPartneri);

        //    // --- POPUNJAVANJE IZ MEMORIJE ---

        //    // Partneri (Svi)
        //    cboIzvoznik.DataSource = dtSviPartneri.Copy();
        //    cboIzvoznik.DisplayMember = "PaNaziv";
        //    cboIzvoznik.ValueMember = "PaSifra";
        //    cboIzvoznik.SelectedIndex = -1;

        //    cboNalogodavacZaUsluge.DataSource = dtSviPartneri.Copy();
        //    cboNalogodavacZaUsluge.DisplayMember = "PaNaziv";
        //    cboNalogodavacZaUsluge.ValueMember = "PaSifra";

        //    cboNalogodavac.DataSource = dtSviPartneri.Copy();
        //    cboNalogodavac.DisplayMember = "PaNaziv";
        //    cboNalogodavac.ValueMember = "PaSifra";

        //    // Nalogodavac za drumski
        //    cboNalogodavacZaDrumski.DataSource = dtSviPartneri.Copy();
        //    cboNalogodavacZaDrumski.DisplayMember = "PaNaziv";
        //    cboNalogodavacZaDrumski.ValueMember = "PaSifra";

        //    // --- FILTRIRANJE U MEMORIJI (Bez odlaska na bazu) ---

        //    // Brodar (Filtriramo već učitane partnere gde je Brodar = 1)
        //    DataView dvBrodari = new DataView(dtSviPartneri);
        //    dvBrodari.RowFilter = "Brodar = 1";

        //    cboBrodar.DataSource = dvBrodari.ToTable(); // Kreira novu tabelu samo sa brodarima
        //    cboBrodar.DisplayMember = "PaNaziv";
        //    cboBrodar.ValueMember = "PaSifra";

        //    cboVrstaPlombe.DataSource = dvBrodari.ToTable();
        //    cboVrstaPlombe.DisplayMember = "PaNaziv";
        //    cboVrstaPlombe.ValueMember = "PaSifra";


        //    //Novi sifarnik Inpekciski tretman
        //    var dir4 = "Select ID,Naziv from InspekciskiTretman order by Naziv";
        //    var dirAD4 = new SqlDataAdapter(dir4, conn);
        //    var dirDS4 = new DataSet();
        //    dirAD4.Fill(dirDS4);
        //    cboInspekciskiTretman.DataSource = dirDS4.Tables[0];
        //    cboInspekciskiTretman.DisplayMember = "Naziv";
        //    cboInspekciskiTretman.ValueMember = "ID";
        //    cboInspekciskiTretman.SelectedIndex = -1;

        //    var adr = "Select ID, (  UNKod +' - '+ Klasa + ' - ' + Naziv  ) as Naziv From VrstaRobeADR order by UNKod";
        //    var adrSAD = new SqlDataAdapter(adr, conn);
        //    var adrSDS = new DataSet();
        //    adrSAD.Fill(adrSDS);
        //    cboADR.DataSource = adrSDS.Tables[0];
        //    cboADR.DisplayMember = "Naziv";
        //    cboADR.ValueMember = "ID";
        //    cboADR.SelectedIndex = -1;
        //    ;

        //    var kvalitetKontejnera = "select ID, LTRIM(LTRIM(Naziv)) AS Naziv from uvKvalitetKontejnera order by ID";
        //    var kkAD = new SqlDataAdapter(kvalitetKontejnera, conn);
        //    var kkDS = new DataSet();
        //    kkAD.Fill(kkDS);

        //    cboKvalitetKontejnera.DataSource = kkDS.Tables[0];
        //    cboKvalitetKontejnera.DisplayMember = "Naziv";
        //    cboKvalitetKontejnera.ValueMember = "ID";
        //    cboKvalitetKontejnera.Width = 150;
        //    cboKvalitetKontejnera.SelectedIndex = -1;

        //    var tipkontejnera = "Select ID, SkNaziv From TipKontenjera order by SkNaziv";
        //    var tkAD = new SqlDataAdapter(tipkontejnera, conn);
        //    var tkDS = new DataSet();
        //    tkAD.Fill(tkDS);
        //    cboVrstaKontejnera.DataSource = tkDS.Tables[0];
        //    cboVrstaKontejnera.DisplayMember = "SkNaziv";
        //    cboVrstaKontejnera.ValueMember = "ID";


        //    var nhm = "Select top 100 ID,(RTRIM(Naziv) + '-' + Rtrim(Broj)) as Naziv from NHM order by Naziv";

        //    var nhmSAD = new SqlDataAdapter(nhm, conn);
        //    var nhmSDS = new DataSet();
        //    nhmSAD.Fill(nhmSDS);
        //    cboVrstaRobe.DataSource = nhmSDS.Tables[0];
        //    cboVrstaRobe.DisplayMember = "Naziv";
        //    cboVrstaRobe.ValueMember = "ID";

        //    var np4 = "Select ID,(Oznaka + ' ' + Naziv) as Naziv from uvNacinPakovanja order by Naziv";
        //    var npAD4 = new SqlDataAdapter(np4, conn);
        //    var npDS4 = new DataSet();
        //    npAD4.Fill(npDS4);
        //    cboNacinPakovanja.DataSource = npDS4.Tables[0];
        //    cboNacinPakovanja.DisplayMember = "Naziv";
        //    cboNacinPakovanja.ValueMember = "ID";

        //    var npoz4 = "Select CAST(ISNULL(ID,0) AS INT) AS ID,Naziv from NapomenaZaPozicioniranje order by Naziv";
        //    var npozAD4 = new SqlDataAdapter(npoz4, conn);
        //    var npozDS4 = new DataSet();
        //    npozAD4.Fill(npozDS4);
        //    cbNapomenaPoz.DataSource = npozDS4.Tables[0];
        //    cbNapomenaPoz.DisplayMember = "Naziv";
        //    cbNapomenaPoz.ValueMember = "ID";



        //    this.ResumeLayout();
        //}


        private void OsveziGridNHM(System.Data.DataTable dt)
        {
            //// Ako txtID nije prazan, znači da gledamo postojeći kontejner u bazi
            //// Novi unos, čitamo iz privremene liste u memoriji
            //    DataTable dtPrivremeni = new DataTable();
            //    //dtPrivremeni.Columns.Add("ID"); // Ovde će biti 0 ili onaj negativni ID
            //    //dtPrivremeni.Columns.Add("Broj");
            //    dtPrivremeni.Columns.Add("IDNHM");
            //    dtPrivremeni.Columns.Add("Naziv");

            //    foreach (var stavka in privremenaListaNHM)
            //    {
            //        dtPrivremeni.Rows.Add(/*stavka.PrivremeniID, stavka.Broj,*/ stavka.IDNHM, stavka.Naziv);
            //    }
            //    dataGridView2.DataSource = dtPrivremeni;

            //    dataGridView2.Columns["IDNHM"].Width = 70; // dovoljno za 4 cifre
            //    dataGridView2.Columns["IDNHM"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;

            //    dataGridView2.Columns["Naziv"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

            //    PodesiDatagridView(dataGridView2);
            //    //FormatirajKoloneNHM();

            dataGridView2.DataSource = dt;

            // Provera da li kolone postoje pre formatiranja (zbog sigurnosti)
            if (dataGridView2.Columns.Contains("IDNHM"))
            {
                dataGridView2.Columns["IDNHM"].Width = 70;
                dataGridView2.Columns["IDNHM"].HeaderText = "ID";
            }

            if (dataGridView2.Columns.Contains("Naziv"))
            {
                dataGridView2.Columns["Naziv"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }

            PodesiDatagridView(dataGridView2);
        
        }

        private void OsveziGridNapomena(System.Data.DataTable dt)
        {
      

            dataGridView4.DataSource = dt;

            // Provera da li kolone postoje pre formatiranja (zbog sigurnosti)
            if (dataGridView4.Columns.Contains("IDNapomene"))
            {
                dataGridView4.Columns["IDNapomene"].Width = 70;
                dataGridView4.Columns["IDNapomene"].HeaderText = "ID";
            }

            if (dataGridView4.Columns.Contains("Naziv"))
            {
                dataGridView4.Columns["Naziv"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }

            PodesiDatagridView(dataGridView4);

        }

        //private void frmGrupniUnosPoljaIzvoz_Load(object sender, EventArgs e)
        //{
        //    FillCombo();
        //    PostaviVidljivostPoljaADR();
        //    PostaviVidljivostGrupa4Specificna();
        //    PostaviVidljivostFakturisabnjeDrumski();
        //    PostaviVidljivostNapomenePoz();
        //    PostaviVidljivostNacinPakovanja();
        //   // PostaviVidljivostBrodskaPlomba();
        //    dtpCutOffPort.Value = DateTime.Now;
        //    if (grupID == 0)
        //        VratiPodatkeSelect();
        //    else
        //    {
        //        VratiPodatkeGrupeSelect();

        //        VratiListuKontejnera(brojStavkePorudzbenice, grupID);
        //        System.Data.DataTable dtIzBaze = VratiPodatkeIzBazeNHM();
        //        System.Data.DataTable dtIzBazeN = VratiPodatkeIzBazeNapomene();
        //        OsveziGridNHM(dtIzBaze);
        //        OsveziGridNapomena(dtIzBazeN);
        //        OsveziGridZaEditovanje();
        //    }
        //    //InitializeDataGrid();
        //    //DGVCombo();
        //    PodesiDatagridView(dataGridView1);

        //    errorProvider1.BlinkStyle = ErrorBlinkStyle.NeverBlink;

        //    // 1. Automatsko određivanje visine prema sadržaju
        //    dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;


        //}

        private bool _isLoaded = false;

        private void frmGrupniUnosPoljaIzvoz_Load(object sender, EventArgs e)
        {
            dtpCutOffPort.Value = DateTime.Now;
            errorProvider1.BlinkStyle = ErrorBlinkStyle.NeverBlink;
            dataGridView1.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;

            PostaviVidljivostPoljaADR();
            PostaviVidljivostGrupa4Specificna();
            PostaviVidljivostFakturisabnjeDrumski();
            PostaviVidljivostNapomenePoz();
            PostaviVidljivostNacinPakovanja();

            PodesiDatagridView(dataGridView1);
        }

        private bool _isShownHandled = false;

        private async void frmGrupniUnosPoljaIzvoz_Shown(object sender, EventArgs e)
        {
            if (_isShownHandled) return;
            _isShownHandled = true;

            this.UseWaitCursor = true;
            try
            {
                if (grupID == 0)
                {
                    await Task.Run(() =>
                    {
                        // Ovde samo čitanje iz baze za novi unos ako treba
                    });
                    FillCombo();
                    VratiPodatkeSelect();
                }
                else
                {
                    // Prvo učitaj šifarnike pa podatke za grupu
                    FillCombo();
                    VratiPodatkeGrupeSelect();
                    VratiListuKontejnera(brojStavkePorudzbenice, grupID);

                    var dtIzBaze = await Task.Run(() => VratiPodatkeIzBazeNHM());
                    var dtIzBazeN = await Task.Run(() => VratiPodatkeIzBazeNapomene());

                    OsveziGridNHM(dtIzBaze);
                    OsveziGridNapomena(dtIzBazeN);
                    OsveziGridZaEditovanje();
                }
            }
            finally
            {
                this.UseWaitCursor = false;
            }
        }

        //private async void frmGrupniUnosPoljaIzvoz_Shown(object sender, EventArgs e)
        //{
        //    if (_isShownHandled) return;
        //    _isShownHandled = true;

        //    this.UseWaitCursor = true;
        //    try
        //    {
        //        if (grupID == 0)
        //        {
        //            FillCombo();
        //            VratiPodatkeSelect();
        //        }
        //        else
        //        {
        //            var swTotal = System.Diagnostics.Stopwatch.StartNew();
        //            var sw = System.Diagnostics.Stopwatch.StartNew();

        //            FillCombo();
        //            long tCombo = sw.ElapsedMilliseconds;

        //            sw.Restart();
        //            VratiPodatkeGrupeSelect();
        //            long tGrupa = sw.ElapsedMilliseconds;

        //            sw.Restart();
        //            VratiListuKontejnera(brojStavkePorudzbenice, grupID);
        //            long tKont = sw.ElapsedMilliseconds;

        //            sw.Restart();
        //            var dtIzBaze = await Task.Run(() => VratiPodatkeIzBazeNHM());
        //            var dtIzBazeN = await Task.Run(() => VratiPodatkeIzBazeNapomene());
        //            long tUpiti = sw.ElapsedMilliseconds;

        //            sw.Restart();
        //            OsveziGridNHM(dtIzBaze);
        //            OsveziGridNapomena(dtIzBazeN);
        //            OsveziGridZaEditovanje();
        //            long tGrid = sw.ElapsedMilliseconds;

        //            this.Text = $"Combo:{tCombo}ms | Grupa:{tGrupa}ms | Kont:{tKont}ms | Upiti:{tUpiti}ms | Grid:{tGrid}ms | Uk:{swTotal.ElapsedMilliseconds}ms";
        //        }
        //    }
        //    finally
        //    {
        //        this.UseWaitCursor = false;
        //    }
        //}


        private void VratiPodatkeSelect()
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand("SELECT [KvalitetKontejnera] ,[Brodar], [Link], [BukingNumber], [CuttOfPort], [Izvoznik],[Nalogodavac], [OpisPosla], ProdajniNalogIzvoz.ID, TipKontenjera.Tara, ProdajniNalogIzvozStavke.TipKontejnera, (Scenario.Naziv) as ScenarioNaziv " +
                                            " FROM [dbo].[ProdajniNalogIzvozStavke] " +
                                            " INNER JOIN ProdajniNalogIzvoz on ProdajniNalogIzvozStavke.IDNAdredjenog = ProdajniNalogIzvoz.ID" +
                                            " LEFT join TipKontenjera on TipKontenjera.ID = ProdajniNalogIzvozStavke.TipKontejnera" +
                                            " LEFT join Scenario on ProdajniNalogIzvozStavke.Scenario =  Scenario.ID " +
                                            " where ProdajniNalogIzvozStavke.ID =" + brojStavkePorudzbenice, con);

            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {

                txtBrojDokumenta.Text = dr["ID"].ToString();

                if (dr["KvalitetKontejnera"] != DBNull.Value)
                    cboKvalitetKontejnera.SelectedValue = Convert.ToInt32(dr["KvalitetKontejnera"].ToString());

                txtLink.Text = dr["Link"].ToString();

                if (dr["Brodar"] != DBNull.Value)
                    cboBrodar.SelectedValue = Convert.ToInt32(dr["Brodar"].ToString());

                if (dr["Izvoznik"] != DBNull.Value)
                    cboIzvoznik.SelectedValue = Convert.ToInt32(dr["Izvoznik"].ToString());

                txtBoking.Text = dr["BukingNumber"].ToString();

                if (dr["CuttOfPort"] != DBNull.Value)
                {
                    dtpCutOffPort.Value = Convert.ToDateTime(dr["CuttOfPort"].ToString());
                    dtpCutOffPort.Tag = "IZMENJEN";
                }

                txtKorisnik.Text = tKorisnik;
                if (dr["Nalogodavac"] != DBNull.Value)
                    cboNalogodavac.SelectedValue = Convert.ToInt32(dr["Nalogodavac"].ToString());
                txtopisPosla.Text = dr["OpisPosla"].ToString();

                if (dr["Tara"] != DBNull.Value)
                {
                    txtTaraKontejnera.Value = Convert.ToDecimal(dr["Tara"].ToString());
                }

                if (dr["TipKontejnera"] != DBNull.Value)
                {
                    cboVrstaKontejnera.SelectedValue = Convert.ToInt32(dr["TipKontejnera"].ToString());
                }

                if (dr["BukingNumber"] != DBNull.Value)
                {
                    txtBoking.Text = dr["BukingNumber"].ToString().Trim();
                }

                ScenarioNaziv = dr["ScenarioNaziv"].ToString().Trim();

            }
        }
        private void VratiPodatkeGrupeSelect()
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

   
            SqlCommand cmd = new SqlCommand("SELECT pn.ID AS BrojDokumenta,i.Scenario, Klijent1, i.Brodar, BookingBrodara, VrstaKontejnera, i.Izvoznik, VrstaBrodskePlombe, BrodskaPlomba," +
                                            "NaslovSlanjaStatusa, ADR, NacinPakovanja, Inspekcija, CutOffPort," +
                                            "Vaganje, Tara,  DatumKreiranja, BrojStavkePorudzbenice, i.Scenario , " +
                                            " Klijent2, Napomena2REf, Klijent3, Napomena3REf, i.OpisPosla, i.Link, KvalitetKontejnera,i. Korisnik, ADR, Vaganje, NacinPakovanja " +
                                            " FROM Izvoz  i " +
                                            // BrojStavkePorudzbenice je ID stavke porudžbenice; zaglavlje se nalazi preko stavke
                                            // (ranije je spajano direktno sa ID zaglavlja, pa se učitavao tuđi ili nijedan zapis)
                                            " LEFT JOIN (SELECT ID AS StavkaPorudzbeniceID, IDNAdredjenog AS PorudzbenicaID FROM ProdajniNalogIzvozStavke) sp ON sp.StavkaPorudzbeniceID = i.BrojStavkePorudzbenice " +
                                            " LEFT JOIN ProdajniNalogIzvoz pn on pn.ID = sp.PorudzbenicaID  " +
                                            " where i.ID =  " + kontejnerID, con);

            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {

                txtBrojDokumenta.Text = dr["BrojDokumenta"].ToString();
                //txtKorisnik.Text = dr["Korisnik"].ToString();

                if (dr["KvalitetKontejnera"] != DBNull.Value)
                    cboKvalitetKontejnera.SelectedValue = Convert.ToInt32(dr["KvalitetKontejnera"].ToString());

                txtLink.Text = dr["Link"].ToString();

                if (dr["Brodar"] != DBNull.Value)
                    cboBrodar.SelectedValue = Convert.ToInt32(dr["Brodar"].ToString());

                if (dr["Izvoznik"] != DBNull.Value)
                    cboIzvoznik.SelectedValue = Convert.ToInt32(dr["Izvoznik"].ToString());

                if (dr["VrstaBrodskePlombe"] != DBNull.Value)
                    cboVrstaPlombe.SelectedValue = Convert.ToInt32(dr["VrstaBrodskePlombe"].ToString());

                //txtBrodskaPlombaBroj.Text = dr["BrodskaPlomba"].ToString().Trim();           

                if (dr["CutOffPort"] != DBNull.Value)
                {
                    dtpCutOffPort.Value = Convert.ToDateTime(dr["CutOffPort"].ToString());
                    dtpCutOffPort.Tag = "IZMENJEN";
                }

                txtKorisnik.Text = tKorisnik;
                if (dr["Klijent1"] != DBNull.Value)
                    cboNalogodavac.SelectedValue = Convert.ToInt32(dr["Klijent1"].ToString());

                txtopisPosla.Text = dr["OpisPosla"].ToString();

                if (dr["Tara"] != DBNull.Value)
                {
                    txtTaraKontejnera.Value = Convert.ToDecimal(dr["Tara"].ToString());
                }
                if (dr["ADR"] != DBNull.Value)
                    cboADR.SelectedValue = Convert.ToInt32(dr["ADR"].ToString());

                if (dr["VrstaKontejnera"] != DBNull.Value)
                {
                    cboVrstaKontejnera.SelectedValue = Convert.ToInt32(dr["VrstaKontejnera"].ToString());
                }
  
                if (dr["Inspekcija"] != DBNull.Value)
                {
                    cboInspekciskiTretman.SelectedValue = Convert.ToInt32(dr["Inspekcija"].ToString());
                }
                if (dr["BookingBrodara"] != DBNull.Value)
                {
                    txtBoking.Text = dr["BookingBrodara"].ToString().Trim();
                }
                
                if (dr["NaslovSlanjaStatusa"] != DBNull.Value)
                {
                    txtNapomena.Text = dr["NaslovSlanjaStatusa"].ToString().Trim();
                }
                
                if (dr["Vaganje"] != DBNull.Value && Convert.ToInt32(dr["Vaganje"]) == 1)
                    chkVaganje.Checked = true;

                if (dr["NacinPakovanja"] != DBNull.Value)
                    cboNacinPakovanja.SelectedValue = Convert.ToInt32(dr["NacinPakovanja"].ToString());


                if (dr["Klijent2"] != DBNull.Value)
                    cboNalogodavacZaUsluge.SelectedValue = Convert.ToInt32(dr["Klijent2"].ToString());
                txtRef2.Text = dr["Napomena2REf"].ToString().Trim();

                if (dr["Klijent3"] != DBNull.Value)
                    cboNalogodavacZaDrumski.SelectedValue = Convert.ToInt32(dr["Klijent3"].ToString());
                txtRef3.Text = dr["Napomena3REf"].ToString().Trim();

                ScenarioNaziv = dr["Scenario"].ToString().Trim();

            }
        }


        private void PodesiDatagridView(DataGridView dgv)
        {

            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(90, 199, 249); // Selektovana boja
            dgv.DefaultCellStyle.SelectionForeColor = Color.White;
            dgv.BackgroundColor = Color.White;

            dgv.DefaultCellStyle.Font = new System.Drawing.Font("Helvetica", 12F, GraphicsUnit.Pixel);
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
            // dgv.ColumnHeadersHeight = 30;


        }

        private void AddTextColumn(string name, string header, int width, bool visible = true)
        {
            var col = new DataGridViewTextBoxColumn();
            col.Name = name;
            col.HeaderText = header;
            col.Width = width;
            col.Visible = visible;

            dataGridView1.Columns.Add(col);
        }

        public void AddDateColumn(string name, string header, int width, bool visible = true)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.Name = name;
            col.DataPropertyName = name;
            col.HeaderText = header;
            col.Width = width;
            col.Visible = visible;
            col.ValueType = typeof(DateTime);
            if (name == "SpustanjePunogDtRealizacije")
            {
                col.ReadOnly = true;
            }
           
            // Postavljamo format prikaza 
            col.DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";

            dataGridView1.Columns.Add(col);
        }

        private void DGVCombo()
        {
            dataGridView1.Columns.Clear(); // Čistimo stare kolone
            dataGridView1.AutoGenerateColumns = false;
            dataGridView1.AllowUserToAddRows = false;    // Isključuje prazan red na dnu za novi unos
            dataGridView1.AllowUserToDeleteRows = false; // Sprečava korisnika da briše redove tasterom Delete
            dataGridView1.ReadOnly = false;              // Dozvoljava editovanje ćelija 
            dataGridView1.EditMode = DataGridViewEditMode.EditOnEnter;
            //Panta

            // Skrivena ID kolona (bitna za update)
            DataGridViewTextBoxColumn id = new DataGridViewTextBoxColumn();
            id.DataPropertyName = "ID"; // Iz baze
            id.Name = "ID";
          //  id.Visible = false;
            dataGridView1.Columns.Add(id);

            if (!(scenarioID == 9 || scenarioID == 25))
            {
                // Tekstualne kolone
                AddTextColumn("BrojKontejnera", "Broj kontejnera", 120);
                AddTextColumn("OstalePlombe", "Ostale plombe", 120);
                AddTextColumnReadonly("BrodskaPlomba", "Brodska plomba broj", 120, true);

            }
            
                // DateTime kolone

                //grupa I
                if (scenarioID == 13)
            {
                if (drumski == 0)
                {
                    AddDateColumn("SpustanjePunogNoviPlaniraniDt", "MESTO SPUSTANJA PUNOG Novi plan.Datum/Vreme", 200);
                    AddDateColumn("SpustanjePunogDtRealizacije", "MESTO SPUSTANJA PUNOG Datum/Vreme realizacije", 200);
                    //  Vozilo, Vozač...
                    AddTextColumn("Vozilo", "Vozilo", 100);
                    AddTextColumn("Vozac", "Vozač", 120);
                    AddTextColumn("BrojLK", "Broj LK", 100);
                    AddTextColumn("BrojTelefona", "Telefon", 100);


                }

                else if (drumski == 1)
                {

                    AddDateColumn("PreuzimanjePunogPlaniraniDt", "MESTO PREUZIMANJA PUNOG Plan. Datum/Vreme", 200);
                    AddDateColumn("PreuzimanjePunogNoviPlaniraniDt", "MESTO PREUZIMANJA PUNOG Novi planiran datum/Vreme", 200, false); // AUTO POPUNJAVANJE skrivena kolona
                    AddDateColumn("PreuzimanjePunogDtRealizacije", "MESTO PREUZIMANJA PUNOG Datum/Vreme realizacije", 200);
                    AddDateColumn("SpustanjePunogDtRealizacije", "MESTO SPUSTANJA PUNOG Datum/Vreme realizacije", 200);
                }

                // Numeričke kolone
                AddTextColumn("BTTRobe", "BTTO Robe (FAKTURA)", 80);
                AddTextColumn("NTTORobe", "NTTO Robe (FAKTURA)", 80);
                AddTextColumn("KoletaFakture", "Koleta (FAKTURA)", 80);
                AddTextColumn("CBMFaktura", "CBM (FAKTURA)", 80);
                AddTextColumn("VrednostRobe", "Vrednost Robe - FAKTURA", 80);

            }

            else if (scenarioID == 26)
            {
                if (drumski == 0)
                {
                    AddDateColumn("SpustanjePunogNoviPlaniraniDt", "MESTO SPUSTANJA PUNOG Novi plan. Datum/Vreme", 200);
                    AddDateColumn("SpustanjePunogDtRealizacije", "MESTO SPUSTANJA PUNOG Datum/Vreme realizacije", 200);
                    //  Vozilo, Vozač...
                    AddTextColumn("Vozilo", "Vozilo", 100);
                    AddTextColumn("Vozac", "Vozač", 120);
                    AddTextColumn("BrojLK", "Broj LK", 100);
                    AddTextColumn("BrojTelefona", "Telefon", 100);
                }

                else if (drumski == 1)
                {
                    AddDateColumn("PreuzimanjePunogPlaniraniDt", "MESTO PREUZIMANJA PUNOG Plan. Datum/Vreme", 200);
                    AddDateColumn("PreuzimanjePunogNoviPlaniraniDt", "MESTO PREUZIMANJA PUNOG Novi plan. Datum/Vreme", 200, false);
                    AddDateColumn("PreuzimanjePunogDtRealizacije", "MESTO PREUZIMANJA PUNOG Datum/Vreme realizacij", 200, false);
                    AddDateColumn("SpustanjePunogDtRealizacije", "MESTO SPUSTANJA PUNOG Datum/Vreme realizacije", 200);


                }
                // Numeričke kolone
                AddTextColumn("BTTRobe", "BTTO Robe (FAKTURA)", 80);
                AddTextColumn("NTTORobe", "NTTO Robe (FAKTURA)", 80);
                AddTextColumn("KoletaFakture", "Koleta (FAKTURA)", 80);
                AddTextColumn("CBMFaktura", "CBM (FAKTURA)", 80);
                AddTextColumn("VrednostRobe", "Vrednost Robe - FAKTURA", 80);
                //AddTextColumn("BrodskaPlomba", "Brodska plomba broj", 120);

            }

            else if ((scenarioID == 7 || scenarioID == 23))
            {
                if (drumski == 0)
                {
                    AddDateColumn("PreuzimanjePraznogNoviPlaniraniDt", "MESTO PREUZIMANJA PRAZNOG Novi plan. Datum/Vreme", 220);
                    AddDateColumn("PreuzimanjePraznogDtRealizacije", "MESTO PREUZIMANJA PRAZNOG Datum/Vreme realizacije", 220);
                    AddDateColumn("MestoUtovaraNoviPlaniraniDt", "MESTO UTOVARA KON. Novi plan. Datum/Vreme", 200);
                    AddDateColumn("SpustanjePunogNoviPlaniraniDt", "MESTO SPUSTANJA PUNOG Novi plan. Datum/Vreme", 200);
                    AddDateColumn("SpustanjePunogDtRealizacije", "MESTO SPUSTANJA PUNOG Datum/Vreme realizacije", 200);
                    //  Vozilo, Vozač...
                    AddTextColumn("Vozilo", "Vozilo", 100);
                    AddTextColumn("Vozac", "Vozač", 120);
                    AddTextColumn("BrojLK", "Broj LK", 100);
                    AddTextColumn("BrojTelefona", "Telefon", 100);
                }

                else if (drumski == 1)
                {
                    AddDateColumn("PreuzimanjePraznogPlaniraniDt", "MESTO PREUZIMANJA PRAZNOG Plan. Datum/Vreme", 220);
                    if (scenarioID != 23)
                    {
                        AddDateColumn("PreuzimanjePraznogNoviPlaniraniDt", "MESTO PREUZIMANJA PRAZNOG Novi plan. Datum/Vreme", 220, false);// AUTO POPUNJAVANJE skrivena kolona

                    }

                    AddDateColumn("PreuzimanjePraznogDtRealizacije", "MESTO PREUZIMANJA PRAZNOG Datum/Vreme realizacije", 220, false);// AUTO POPUNJAVANJE skrivena kolona
                    AddDateColumn("MestoUtovaraNoviPlaniraniDt", "MESTO UTOVARA KON. Novi plan. Datum/Vreme", 200, false);// AUTO POPUNJAVANJE skrivena kolona
                    AddDateColumn("MestoUtovaraDtRealizacije", "MESTO UTOVARA KON. Datum/Vreme realizacije", 200, false);// AUTO POPUNJAVANJE skrivena kolona
                    AddDateColumn("SpustanjePunogDtRealizacije", "MESTO SPUŠTANjA PUNOG Datum/Vreme realizacije", 200);


                }
                AddTextColumn("BTTRobe", "BTTO Robe (FAKTURA)", 80);
                if (!(scenarioID == 7 && drumski == 1))
                {
                    AddTextColumn("NTTORobe", "NTTO Robe (FAKTURA)", 80);
                    AddTextColumn("KoletaFakture", "Koleta (FAKTURA)", 80);
                    AddTextColumn("CBMFaktura", "CBM (FAKTURA)", 80);
                    AddTextColumn("VrednostRobe", "Vrednost Robe - FAKTURA", 80);
                    //AddTextColumn("BrodskaPlomba", "Brodska plomba broj", 120);

                }
                

            }

            else if (scenarioID == 8)
            {

                if (drumski == 0)
                {
                    AddDateColumn("PreuzimanjePraznogNoviPlaniraniDt", "MESTO PREUZIMANJA PRAZNOG Novi plan. Datum/Vreme", 220);
                    AddDateColumn("PreuzimanjePraznogDtRealizacije", "MESTO PREUZIMANJA PRAZNOG Datum/Vreme realizacije", 220);
                    AddDateColumn("IstovarCeradeNoviPlaniraniDt", "MESTO ISTOVARA CERADE Novi plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeDtRealizacije", "MESTO ISTOVARA CERADE Datum/Vreme realizacije", 200);
                    AddDateColumn("MestoUtovaraNoviPlaniraniDt", "MESTO UTOVARA KON. Novi plan. Datum/Vreme", 200);
                    AddDateColumn("MestoUtovaraDtRealizacije", "MESTO UTOVARA KON. Datum/Vreme realizacije", 200);
                    AddDateColumn("SpustanjePunogNoviPlaniraniDt", "MESTO SPUSTANJA PUNOG Novi plan. Datum/Vreme", 200);
                    AddDateColumn("SpustanjePunogDtRealizacije", "MESTO SPUSTANJA PUNOG Datum/Vreme realizacije", 200);
                    //  Vozilo, Vozač...
                    AddTextColumn("Vozilo", "Vozilo", 100);
                    AddTextColumn("Vozac", "Vozač", 120);
                    AddTextColumn("BrojLK", "Broj LK", 100);
                    AddTextColumn("BrojTelefona", "Telefon", 100);
                }
                else if (drumski == 1)
                {
                    AddDateColumn("PreuzimanjePraznogDtRealizacije", "MESTO PREUZIMANJA PRAZNOG Datum/Vreme realizacije", 220);
                    AddDateColumn("UtovarCeradeNoviPlaniraniDt", "MESTO UTOVARA CERADE Novi plan. Datum/Vreme", 200, false); // AUTO POPUNJAVANJE skrivena kolona
                    AddDateColumn("UtovarCeradeDtRealizacije", "MESTO UTOVARA CERADE Datum/Vreme realizacije", 200);
                    AddDateColumn("IstovarCeradePlaniraniDt", "MESTO ISTOVARA CERADE Plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeNoviPlaniraniDt", "MESTO ISTOVARA CERADE Novi plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeDtRealizacije", "MESTO ISTOVARA CERADE Datum/Vreme realizacije", 200);
                    AddDateColumn("MestoUtovaraNoviPlaniraniDt", "MESTO UTOVARA KON. Novi plan. Datum/Vreme", 200);
                    AddDateColumn("MestoUtovaraDtRealizacije", "MESTO UTOVARA KON. Datum/Vreme realizacije", 200);
                    AddDateColumn("SpustanjePunogNoviPlaniraniDt", "MESTO SPUSTANJA PUNOG Novi plan. Datum/Vreme", 200);
                    AddDateColumn("SpustanjePunogDtRealizacije", "MESTO SPUSTANJA PUNOG Datum/Vreme realizacije", 200);
                }

                // Numeričke kolone
                AddTextColumn("BTTRobe", "BTTO Robe (FAKTURA)", 80);
                AddTextColumn("NTTORobe", "NTTO Robe (FAKTURA)", 80);
                AddTextColumn("KoletaFakture", "Koleta (FAKTURA)", 80);
                AddTextColumn("CBMFaktura", "CBM (FAKTURA)", 80);
                AddTextColumn("VrednostRobe", "Vrednost Robe - FAKTURA", 80);
                //AddTextColumn("BrodskaPlomba", "Brodska plomba broj", 120);

            }

            else if (scenarioID == 24)
            {
                AddDateColumn("PreuzimanjePraznogNoviPlaniraniDt", "MESTO PREUZIMANJA PRAZNOG Novi plan. Datum/Vreme", 220);
                AddDateColumn("PreuzimanjePraznogDtRealizacije", "MESTO PREUZIMANJA PRAZNOG Datum/Vreme realizacije", 220);
                if (drumski == 1)
                {
                    AddDateColumn("UtovarCeradeNoviPlaniraniDt", "MESTO UTOVARA CERADE Novi plan. Datum/Vreme", 200, false); // AUTO POPUNJAVANJE skrivena kolona ima ih jos u ovom scenariju
                    AddDateColumn("UtovarCeradeDtRealizacije", "MESTO UTOVARA CERADE Datum/Vreme realizacije", 200);
                    AddDateColumn("IstovarCeradePlaniraniDt", "MESTO ISTOVARA CERADE Plan. Datum/Vreme", 200, false);
                    AddDateColumn("IstovarCeradeNoviPlaniraniDt", "MESTO ISTOVARA CERADE Novi plan. Datum/Vreme", 200, false);
                }
                else
                {
                    AddDateColumn("IstovarCeradeNoviPlaniraniDt", "MESTO ISTOVARA CERADE Novi plan. Datum/Vreme", 200);
                }
                AddDateColumn("IstovarCeradeDtRealizacije", "MESTO ISTOVARA CERADE Datum/Vreme realizacije", 200);
                AddDateColumn("MestoUtovaraNoviPlaniraniDt", "MESTO UTOVARA KONTEJNERA Novi plan. Datum/Vreme", 200);
                AddDateColumn("MestoUtovaraDtRealizacije", "MESTO UTOVARA KONTEJNERA Datum/Vreme realizacije", 200);
                AddDateColumn("SpustanjePunogNoviPlaniraniDt", "MESTO SPUSTANJA PUNOG Novi plan. Datum/Vreme", 200);
                AddDateColumn("SpustanjePunogDtRealizacije", "MESTO SPUSTANJA PUNOG Datum/Vreme realizacije", 200);

                if (drumski == 0)
                {

                    //  Vozilo, Vozač...
                    AddTextColumn("Vozilo", "Vozilo", 100);
                    AddTextColumn("Vozac", "Vozač", 120);
                    AddTextColumn("BrojLK", "Broj LK", 100);
                    AddTextColumn("BrojTelefona", "Telefon", 100);
                }

                // Numeričke kolone
                AddTextColumn("BTTRobe", "BTTO Robe (FAKTURA)", 80);
                AddTextColumn("NTTORobe", "NTTO Robe (FAKTURA)", 80);
                AddTextColumn("KoletaFakture", "Koleta (FAKTURA)", 80);
                AddTextColumn("CBMFaktura", "CBM (FAKTURA)", 80);
                AddTextColumn("VrednostRobe", "Vrednost Robe - FAKTURA", 80);

            }
            else if (scenarioID == 9)
            {
                if (drumski == 0)
                {

                    AddDateColumn("UtovarCeradeNoviPlaniraniDt", "MESTO UTOVARA CERADE Novi plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeNoviPlaniraniDt", "MESTO ISTOVARA CERADE Novi plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeDtRealizacije", "MESTO ISTOVARA CERADE Datum/Vreme realizacije", 200);
                    //  Vozilo, Vozač...
                    AddTextColumn("Vozilo", "Vozilo", 100);
                    AddTextColumn("Vozac", "Vozač", 120);
                    AddTextColumn("BrojLK", "Broj LK", 100);
                    AddTextColumn("BrojTelefona", "Telefon", 100);
                }
                else if (drumski == 1)
                {
                    AddDateColumn("UtovarCeradeNoviPlaniraniDt", "MESTO UTOVARA CERADE Novi plan. Datum/Vreme", 200, false);
                    AddDateColumn("UtovarCeradeDtRealizacije", "MESTO UTOVARA CERADE Datum/Vreme realizacije", 200);
                    AddDateColumn("IstovarCeradePlaniraniDt", "MESTO ISTOVARA CERADE Plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeNoviPlaniraniDt", "MESTO ISTOVARA CERADE  Novi plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeDtRealizacije", "MESTO ISTOVARA CERADE Datum/Vreme realizacije", 200);
                 
                }

                AddTextColumn("BTTRobe", "BTTO Robe (FAKTURA)", 80);
                AddTextColumn("NTTORobe", "NTTO Robe (FAKTURA)", 80);
                AddTextColumn("KoletaFakture", "Koleta (FAKTURA)", 80);
                AddTextColumn("CBMFaktura", "CBM (FAKTURA)", 80);
                AddTextColumn("VrednostRobe", "Vrednost Robe - FAKTURA", 80);

            }

            else if (scenarioID == 25)
            {
                if (drumski == 0)
                {

                    AddDateColumn("UtovarCeradeNoviPlaniraniDt", "MESTO UTOVARA CERADE Novi plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeNoviPlaniraniDt", "MESTO ISTOVARA CERADE Novi plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeDtRealizacije", "MESTO ISTOVARA CERADE Datum/Vreme realizacije", 200);

                    AddTextColumn("Vozilo", "Vozilo", 100);
                    AddTextColumn("Vozac", "Vozač", 120);
                    AddTextColumn("BrojLK", "Broj LK", 100);
                    AddTextColumn("BrojTelefona", "Telefon", 100);
                }
                else if (drumski == 1)
                {
                    AddDateColumn("UtovarCeradeNoviPlaniraniDt", "MESTO UTOVARA CERADE Novi plan. Datum/Vreme", 200, false);
                    AddDateColumn("UtovarCeradeDtRealizacije", "MESTO UTOVARA CERADE Datum/Vreme realizacije", 200);
                    AddDateColumn("IstovarCeradePlaniraniDt", "MESTO ISTOVARA CERADE Plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeNoviPlaniraniDt", "MESTO ISTOVARA CERADE  Novi plan. Datum/Vreme", 200);
                    AddDateColumn("IstovarCeradeDtRealizacije", "MESTO ISTOVARA CERADE Datum/Vreme realizacije", 200);
                }
                AddTextColumn("BTTRobe", "BTTO Robe", 80);
                AddTextColumn("NTTORobe", "NTTO Robe (FAKTURA)", 80);
                AddTextColumn("KoletaFakture", "Koleta (FAKTURA)", 80);
                AddTextColumn("CBMFaktura", "CBM (FAKTURA)", 80);
                AddTextColumn("VrednostRobe", "Vrednost Robe - FAKTURA", 80);


            }

            //if (drumski == 1)
            //{
            //    DataGridViewComboBoxColumn napomena = new DataGridViewComboBoxColumn();
            //    napomena.HeaderText = "Napomena za pozicioniranje";
            //    napomena.DataPropertyName = "NapomenaZaPozicioniranje";
            //    napomena.Name = "NapomenaZaPozicioniranje";
            //    var query212 = "Select CAST(ISNULL(ID,0) AS INT) AS ID,Naziv from NapomenaZaPozicioniranje order by Naziv";
            //    SqlConnection conn212 = new SqlConnection(connection);
            //    SqlDataAdapter da212 = new SqlDataAdapter(query212, conn212);
            //    System.Data.DataSet ds212 = new System.Data.DataSet();
            //    da212.Fill(ds212);
            //    napomena.DataSource = ds212.Tables[0];
            //    napomena.DisplayMember = "Naziv";
            //    napomena.ValueMember = "ID";
            //    napomena.Width = 150;
            //    napomena.ReadOnly = false;
            //    napomena.DisplayStyle = DataGridViewComboBoxDisplayStyle.ComboBox; // Forsira izgled padajućeg menija uvek
            //    napomena.AutoComplete = true; // Pomaže kod editovanja
            //    napomena.FlatStyle = FlatStyle.Popup;
            //    dataGridView1.Columns.Add(napomena);
            //}


        }

        private void OsveziGridZaEditovanje()
        {
            dataGridView1.DataSource = null; // Resetuj izvor
            dataGridView1.Columns.Clear();   // Obriši kolone
            dataGridView1.AutoGenerateColumns = false; // Isključi automatiku
            
            DGVCombo();
            System.Data.DataTable dt = VratiPodatkeIzBazePojedinacni();

            //if (dt.Columns.Contains("NapomenaZaPozicioniranje"))
            //{
            //    dt.Columns["NapomenaZaPozicioniranje"].ReadOnly = false;
            //}

            dataGridView1.DataSource = dt;

            // Provera za svaki slučaj 
            //if (dataGridView1.Columns.Contains("NapomenaZaPozicioniranje"))
            //{
            //    dataGridView1.Columns["NapomenaZaPozicioniranje"].ReadOnly = false;
            //}
        }

        private System.Data.DataTable VratiPodatkeIzBazePojedinacni()
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            System.Data.DataTable dt = new System.Data.DataTable();

         
            string idsZaUpit = string.Join(",", noviIDs);

            using (SqlConnection con = new SqlConnection(s_connection))
            {
            
                string query = @"SELECT ID, BrojKontejnera, OstalePlombe, BrutoRobe as BTTRobe, NetoRobe as NTTORobe, 
                        BrojKoleta as KoletaFakture, CBM as CBMFaktura, VrednostRobeFaktura as VrednostRobe, 
                        BrojLK, BrojTelefona, Vozilo, Vozac, 
                        PlaniranDtSpustanjaPunog as SpustanjePunogNoviPlaniraniDt, 
		                DtRealizacijeSpustanjaPunog as SpustanjePunogDtRealizacije,  
		                PlaniranDtPreuzimanjaPraznog as PreuzimanjePraznogNoviPlaniraniDt, 
		                PlaniraniDtPreuzimanja as PreuzimanjePraznogPlaniraniDt, 
		                DtRealizacijePreuzimanjaPraznog  as PreuzimanjePraznogDtRealizacije,  
		                DtPreuzimanjaPunog  as PreuzimanjePunogPlaniraniDt,  
		                PlaniranDtPreuzimanjaPunog  as PreuzimanjePunogNoviPlaniraniDt, 
		                DtRealizacijePreuzimanjaPunog  as PreuzimanjePunogDtRealizacije, 
		                PlaniranDtIstovaraCerade as IstovarCeradeNoviPlaniraniDt,  
		                PlaniraniDtIstovaraCerade  as IstovarCeradePlaniraniDt, 
		                DtRealizacijeIstovaraCerade  as IstovarCeradeDtRealizacije,  
		                PlaniranDtUtovaraKontejnera  as MestoUtovaraNoviPlaniraniDt,  
		                DtRealizacijeUtovaraKontejnera  as MestoUtovaraDtRealizacije, 
		                PlaniranDtUtovaraCerade  as UtovarCeradeNoviPlaniraniDt, 
		                DtRealizacijeUtovaraCerade  as UtovarCeradeDtRealizacije,
                        BrodskaPlomba  
                        FROM Izvoz 
                        WHERE ID in ( " + idsZaUpit + " )"; 

                SqlCommand cmd = new SqlCommand(query, con);
             
                try
                {
                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();

                    dt.Load(dr);

                    foreach (DataColumn col in dt.Columns)
                    {
                        Console.WriteLine("Kolona: " + col.ColumnName + " | Tip: " + col.DataType);
                    }
                    dr.Close();
                }
                catch (Exception ex)
                {
                  
                }
            } 

            return dt;


        }

        private System.Data.DataTable VratiPodatkeIzBazeNHM()
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            System.Data.DataTable dt = new System.Data.DataTable();

            // Provera da li lista ima članova 
            if (noviIDs.Count == 0) return dt;

            string idsZaUpit = string.Join(",", noviIDs);

            using (SqlConnection con = new SqlConnection(s_connection))
            {
       
                string query = $@"SELECT DISTINCT  nm.ID as IDNHM, (RTRIM(nm.Naziv) + ' - ' + RTRIM(nm.Broj)) as Naziv
                          FROM IzvozNHM inhm 
                          INNER JOIN NHM nm on inhm.IDNHM = nm.ID
                          WHERE inhm.IDNadredjena IN ({idsZaUpit})";

                SqlCommand cmd = new SqlCommand(query, con);
                try
                {
                    con.Open();
                    dt.Load(cmd.ExecuteReader());
                }
                catch (Exception ex) { /* log error */ }
            }
            return dt;

        }

        private System.Data.DataTable VratiPodatkeIzBazeNapomene()
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            System.Data.DataTable dt = new System.Data.DataTable();

            // Provera da li lista ima članova 
            if (noviIDs.Count == 0) return dt;

            string idsZaUpit = string.Join(",", noviIDs);

            using (SqlConnection con = new SqlConnection(s_connection))
            {

                string query = $@"SELECT DISTINCT  np.ID as IDNapomene, (RTRIM(np.Naziv) ) as Naziv
                          FROM IzvozNapomenePozicioniranja inap
                          INNER JOIN NapomenaZaPozicioniranje np on inap.IDNapomene = np.ID
                          WHERE inap.IDNadredjena IN ({idsZaUpit})";

                SqlCommand cmd = new SqlCommand(query, con);
                try
                {
                    con.Open();
                    dt.Load(cmd.ExecuteReader());
                }
                catch (Exception ex) { /* log error */ }
            }
            return dt;

        }

        private void InitializeDataGrid(List<int> noviIDs)
        {
            if (noviIDs.Count == 0) return;

            string idsZaUpit = string.Join(",", noviIDs);

            string query = $@"SELECT ID FROM Izvoz 
                     WHERE ID IN ({idsZaUpit}) ";

            SqlConnection conn = new SqlConnection(connection);
            SqlDataAdapter da = new SqlDataAdapter(query, conn);
            System.Data.DataTable dt = new System.Data.DataTable();
            da.Fill(dt);

            dataGridView1.DataSource = dt;
            dataGridView1.AllowUserToAddRows = false; // Ne damo da dodaju nove, samo edit 
        }

        private void AddTextColumn(string propName, string header, int width)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.DataPropertyName = propName;
            col.HeaderText = header;
            col.Name = propName;
            col.Width = width;

            dataGridView1.Columns.Add(col);
        }

        private void AddTextColumnReadonly(string propName, string header, int width, bool isReadOnly = false)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.DataPropertyName = propName;
            col.HeaderText = header;
            col.Name = propName;
            col.Width = width;
            col.ReadOnly = isReadOnly;
            dataGridView1.Columns.Add(col);
        }
        // validacija da se upisuje datum u datumsku kolonu
        private void dataGridView1_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
           
            string colName = dataGridView1.Columns[e.ColumnIndex].Name;
            if (colName.EndsWith("Dt") || colName.EndsWith("DtRealizacije"))
            {
                // 2. Uzmi ono što je trenutno u ćeliji
                string input = e.FormattedValue.ToString().Trim();

                // 3. SPREČAVANJE: Ako je polje prazno, dozvoli izlaz 
                if (string.IsNullOrEmpty(input))
                {
                    return;
                }
                DateTime temp;
                if (!DateTime.TryParse(input, out temp))
                {
                    // Dodatni osigurač: Validacija se okida samo ako korisnik pokuša da 
                    // klikne na drugu ćeliju ili pritisne Enter.

                    MessageBox.Show($"Unesite kompletan datum {DateTime.Now:dd-MM-yyyy HH:mm}", "Nepotpun unos");
                    e.Cancel = true;
                }
            }
        }


        private void dataGridView1_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            // Provera da li je trenutna kolona numerička (npr. BTTRobe)
            System.Windows.Forms.TextBox tb = e.Control as System.Windows.Forms.TextBox;
            string columnName = dataGridView1.CurrentCell.OwningColumn.Name;

            if (columnName == "BTTRobe" || columnName == "NTTORobe" || columnName == "KoletaFakture" || columnName == "CBMFaktura" || columnName == "VrednostRobe")
            {

                if (tb != null)
                {
                    tb.KeyPress -= new KeyPressEventHandler(NumericColumn_KeyPress);
                    tb.KeyPress += new KeyPressEventHandler(NumericColumn_KeyPress);
                }
            }
            else if (columnName.EndsWith("Dt") || columnName.EndsWith("DtRealizacije") || columnName.EndsWith("Dt1"))
            {
                // Skidamo numerički handler ako je ostao
                tb.KeyPress -= NumericColumn_KeyPress;

                // Validacija će se okinuti TEK kad korisnik napusti TextBox (TAB/Enter)
                tb.CausesValidation = false;
            }
            else
            {
                // Ako NIJE numerička kolona, skidamo handler da bi obična polja radila normalno
           
                if (tb != null)
                {
                    tb.KeyPress -= NumericColumn_KeyPress;
                }
            }
        }

        private void NumericColumn_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Dozvoli samo brojeve, kontrolne tastere (BackSpace) i zarez/tačku
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && (e.KeyChar != ','))
            {
                e.Handled = true;
            }
        }
        private bool ValidacijaSaIkonama()
        {
            bool uspesno = true;
            errorProvider1.Clear(); //  prvo očistimo stare greške

            var allowedScenarios = new HashSet<int> { 13, 26, 7, 23, 8, 24 }; // grupa I, II, III

            if (allowedScenarios.Contains(scenarioID))
            {
                if (grupID == 0) // to znaci da je u pitanju insert i tada broj kontejnera ne sme biti prazan
                {
                    if (string.IsNullOrWhiteSpace(txtBrojKontejnera.Text) || !int.TryParse(txtBrojKontejnera.Text, out _))
                    {
                        errorProvider1.SetError(txtBrojKontejnera, "Polje je obavezno i očekuje broj!");
                        uspesno = false;
                    }
                }
                if (string.IsNullOrWhiteSpace(txtBoking.Text) || txtBoking.Text.Trim() == "0")
                {
                    errorProvider1.SetError(txtBoking, "Polje je obavezno!");
                    uspesno = false;
                }

                if (txtTaraKontejnera.Value <= 0)
                {
                    errorProvider1.SetError(txtTaraKontejnera, "Vrednost mora biti veća od 0!");
                    uspesno = false;
                }

                if (cboNalogodavacZaUsluge.SelectedIndex < 1)
                {
                    errorProvider1.SetError(cboNalogodavacZaUsluge, "Morate izabrati neku vrednost!");
                    uspesno = false;
                }
                if (string.IsNullOrEmpty(txtRef2.Text) || txtRef2.Text.Trim() == "0")
                {
                    errorProvider1.SetError(txtRef2, "Polje je obavezno!");
                    uspesno = false;
                }
                if (scenarioID == 23 || scenarioID == 24 || scenarioID == 26)
                {


                    if (cboADR.SelectedIndex < 1)
                    {
                        errorProvider1.SetError(cboADR, "Morate izabrati neku vrednost!");
                        uspesno = false;
                    }
                }
                if (drumski == 1)
                {
                    if (cboNalogodavacZaDrumski.SelectedIndex < 1)
                    {
                        errorProvider1.SetError(cboNalogodavacZaDrumski, "Morate izabrati neku vrednost!");
                        uspesno = false;
                    }
                    if (string.IsNullOrEmpty(txtRef3.Text) || txtRef3.Text.Trim() == "0")
                    {
                        errorProvider1.SetError(txtRef3, "Ovo polje je obavezno!");
                        uspesno = false;
                    }
                }

            }

            //grupa IV
            else
            {
                if (scenarioID == 25) // IVA,IVLA
                {
                    if (cboADR.SelectedIndex < 1)
                    {
                        errorProvider1.SetError(cboADR, "Morate izabrati neku vrednost!");
                        uspesno = false;
                    }
                }
                if ((scenarioID == 9 && drumski == 1) || (scenarioID == 25)) // IVA,IVLA
                {
                    if (cboNalogodavacZaUsluge.SelectedIndex < 1)
                    {
                        errorProvider1.SetError(cboNalogodavacZaUsluge, "Morate izabrati neku vrednost!");
                        uspesno = false;
                    }
                    if (string.IsNullOrEmpty(txtRef2.Text) || txtRef2.Text.Trim() == "0")
                    {
                        errorProvider1.SetError(txtRef2, "Polje je obavezno!");
                        uspesno = false;
                    }

                    if (drumski == 1)
                    {
                        if (cboNalogodavacZaDrumski.SelectedIndex < 1)
                        {
                            errorProvider1.SetError(cboNalogodavacZaDrumski, "Morate izabrati neku vrednost!");
                            uspesno = false;
                        }
                        if (string.IsNullOrEmpty(txtRef3.Text) || txtRef3.Text.Trim() == "0")
                        {
                            errorProvider1.SetError(txtRef3, "Ovo polje je obavezno!");
                            uspesno = false;
                        }
                    }

                }

            }

            return uspesno;
        }


        private bool ValidacijaKolicinaKontejnera()
        {
            bool uspesno = true;
            errorProvider1.Clear(); //  prvo očistimo stare greške

          
            if (string.IsNullOrWhiteSpace(txtBrojKontejnera.Text) || !int.TryParse(txtBrojKontejnera.Text, out _))
            {
                errorProvider1.SetError(txtBrojKontejnera, "Polje je obavezno i očekuje broj!");
                uspesno = false;
            }
              

            return uspesno;
        }


        private bool ValidacijaGrida(DataGridViewRow row, bool uTokuSnimanjaReda = false)
        {
            bool uspesno = true;

            if (!uTokuSnimanjaReda)
            {
                dataGridView1.EndEdit();
                dataGridView1.ClearSelection();
            }

            row.ErrorText = ""; // očisti stare greške
            foreach (DataGridViewCell cell in row.Cells)
                cell.ErrorText = "";


            if (scenarioID != 9 && scenarioID != 25)
            {
                if (!ValidirajObaveznuKolonu(dataGridView1, row, "BrojKontejnera", "Broj kontejnera je obavezno polje!"))
                {
                    uspesno = false;
                }
                
                if (drumski == 0)
                {

                    if (!ValidirajObaveznuKolonu(dataGridView1, row, "Vozac", "Vozač je obavezno polje!"))
                    {
                        uspesno = false;
                    }

                    if (!ValidirajObaveznuKolonu(dataGridView1, row, "Vozilo", "Vozilo je obavezno polje!"))
                    {
                        uspesno = false;
                    }
                 
                    if (!ValidirajObaveznuKolonu(dataGridView1, row, "BrojLK", "Broj lične karte je obavezno polje!"))
                    {
                        uspesno = false;
                    }
                }
            }
            else if (scenarioID == 9 && drumski == 0)

            {
             
                if (!ValidirajObaveznuKolonu(dataGridView1, row, "Vozac", "Vozač je obavezno polje!"))
                {
                    uspesno = false;
                }

                if (!ValidirajObaveznuKolonu(dataGridView1, row, "Vozilo", "Vozilo je obavezno polje!"))
                {
                    uspesno = false;
                }

            }
            else if (scenarioID == 25 && drumski == 0)

            {
                if (!ValidirajObaveznuKolonu(dataGridView1, row, "Vozac", "Vozač je obavezno polje!"))
                {
                    uspesno = false;
                }

                if (!ValidirajObaveznuKolonu(dataGridView1, row, "Vozilo", "Vozilo je obavezno polje!"))
                {
                    uspesno = false;
                }
                if (!ValidirajObaveznuKolonu(dataGridView1, row, "BrojLK", "Broj lične karte je obavezno polje!"))
                {
                    uspesno = false;
                }

            }
            if ((scenarioID == 13 || scenarioID == 26)  )  //|| (scenarioID == 9 && drumski == 1)  IL i ILA
            {
                if (drumski == 1)
                {
                    if (!ValidirajObaveznuKolonu(dataGridView1, row, "PreuzimanjePunogPlaniraniDt", "Ovo polje je obavezno polje!"))
                    {
                        uspesno = false;
                    }
                }
                else if(drumski == 0)
                {
                    if (!ValidirajObaveznuKolonu(dataGridView1, row, "Vozac", "Vozač je obavezno polje!"))
                    {

                        uspesno = false;
                    }

                    if (!ValidirajObaveznuKolonu(dataGridView1, row, "Vozilo", "Vozilo je obavezno polje!"))
                    {
                        uspesno = false;
                    }
                    if (scenarioID == 26)
                    {
                        if (!ValidirajObaveznuKolonu(dataGridView1, row, "BrojLK", "Broj lične karte je obavezno polje!"))
                        {
                            uspesno = false;
                        }
                    }
                }


            }


            if ((scenarioID == 7 && drumski == 0) ) //|| (scenarioID == 9 && drumski == 1)
            {
                if (!ValidirajObaveznuKolonu(dataGridView1, row, "PreuzimanjePraznogDtRealizacije", "Ovo polje je obavezno polje!"))
                    {
                        uspesno = false;
                    }

                //if (!ValidirajObaveznuKolonu(dataGridView1, row, "SpustanjePunogDtRealizacije", "Ovo polje je obavezno polje!"))
                //{
                //    uspesno = false;
                //}
            }

            if ((scenarioID == 7 || scenarioID == 23) && drumski == 1) //
            {
                if (!ValidirajObaveznuKolonu(dataGridView1, row, "PreuzimanjePraznogPlaniraniDt", "Ovo polje je obavezno polje!"))
            {
                    uspesno = false;
                }
            }

            return uspesno;
        }
        private bool ValidirajObaveznuKolonu(DataGridView grid,
                                     DataGridViewRow row,
                                     string nazivKolone,
                                     string poruka)
        {
            // Proveri da li kolona postoji
            if (!grid.Columns.Contains(nazivKolone))
                return true; // ako ne postoji, preskoči validaciju

            var cell = row.Cells[nazivKolone];

            if (cell.Value == null ||
                string.IsNullOrWhiteSpace(cell.Value.ToString()))
            {
                cell.ErrorText = poruka;
                return false;
            }

            return true;
        }

        private void dptDatum_ValueChanged(object sender, EventArgs e)
        {
            DateTimePicker dtp = (DateTimePicker)sender;
            dtp.Tag = "IZMENJEN";
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            //if (!ValidacijaSaIkonama())
            //{
            //    MessageBox.Show("Molimo popunite označena polja.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
            //    return; // Prekida se izvršavanje ako nije validno
            //}


            InsertIzvoz ins = new InsertIzvoz();
            DateTime? cutOffPort = null;
            decimal? bttRobe = null;
            decimal? nttoRobe = null;
            decimal? koleta = null;
            decimal? cbm = null;
            decimal? vrednostRobe = null;
            int novi = 0;


            decimal taraKontejnera = Convert.ToDecimal(txtTaraKontejnera.Value);

          
            int? brodskaPlomba = null; /*string.IsNullOrWhiteSpace(txtBrodskaPlomba.Text) ? null : txtBrodskaPlomba.Text.Trim();*/
            if (cboBrodar.SelectedValue != null)
            {
                brodskaPlomba = Convert.ToInt32(cboVrstaPlombe.SelectedValue);
            }

            string booking = string.IsNullOrWhiteSpace(txtBoking.Text) ? null : txtBoking.Text.Trim();
            int? bookingInt = null;
            if (!string.IsNullOrWhiteSpace(booking))
            {
                // Kolona je za sada broj; tekst bi se tiho snimio kao 0
                if (!int.TryParse(booking, out var _btmp))
                {
                    MessageBox.Show("Booking mora biti broj (uneto je \"" + booking + "\"). Podaci nisu sačuvani.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtBoking.Focus();
                    return;
                }
                bookingInt = _btmp;
            }

            int? brodar = null;
            if (cboBrodar.SelectedValue != null)
            {
                brodar = Convert.ToInt32(cboBrodar.SelectedValue);
            }

            int? izvoznik = null;
            if (cboIzvoznik.SelectedValue != null)
            {
                izvoznik = Convert.ToInt32(cboIzvoznik.SelectedValue);
            }

            int? pomVaganje = null;
            if (chkVaganje.Checked == true)
            {
                pomVaganje = 1;
            }
            int? adr = null;
            if (cboADR.SelectedValue != null)
            {
                adr = Convert.ToInt32(cboADR.SelectedValue);
            }
            string Napomena = string.IsNullOrWhiteSpace(txtNapomena.Text) ? null : txtNapomena.Text.Trim();


            int? inspekcijskiTretman = null;
            if (cboInspekciskiTretman.SelectedValue != null)
            {
                inspekcijskiTretman = Convert.ToInt32(cboInspekciskiTretman.SelectedValue);
            }
            int? vrstaKontejnera = null;
            if (cboVrstaKontejnera.SelectedValue != null)
            {
                vrstaKontejnera = Convert.ToInt32(cboVrstaKontejnera.SelectedValue);
            }

            int? nalogodavacZaUsluge = null;
            if (cboNalogodavacZaUsluge.SelectedValue != null)
            {
                nalogodavacZaUsluge = Convert.ToInt32(cboNalogodavacZaUsluge.SelectedValue);
            }

            int? referencaFakturisanje = null;

            if (!string.IsNullOrWhiteSpace(txtRef2.Text))
            {
                if (int.TryParse(txtRef2.Text.Trim(), out int rezultat))
                {
                    referencaFakturisanje = rezultat;
                }
                else
                {
                    MessageBox.Show("Referenca za fakturisanje usluga mora biti broj (uneto je \"" + txtRef2.Text.Trim() + "\"). Podaci nisu sačuvani.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtRef2.Focus();
                    return;
                }
            }

            int? nalogodavacZaDrumski = null;
            if (cboNalogodavacZaDrumski.SelectedValue != null)
            {
                nalogodavacZaDrumski = Convert.ToInt32(cboNalogodavacZaDrumski.SelectedValue);
            }

            int? porucilac = null;
            if (cboNalogodavac.SelectedValue != null)
            {
                porucilac = Convert.ToInt32(cboNalogodavac.SelectedValue);
            }

            int? referencaDrumski = null;

            if (!string.IsNullOrWhiteSpace(txtRef3.Text))
            {
                if (int.TryParse(txtRef3.Text.Trim(), out int rezultat))
                {
                    referencaDrumski = rezultat;
                }
                else
                {
                    MessageBox.Show("Referenca za fakturisanje drumskog mora biti broj (uneto je \"" + txtRef3.Text.Trim() + "\"). Podaci nisu sačuvani.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtRef3.Focus();
                    return;
                }
            }

            int? nacinPakovanja = null;
            if (cboNacinPakovanja.SelectedValue != null)
            {
                nacinPakovanja = Convert.ToInt32(cboNacinPakovanja.SelectedValue);
            }
            if (dtpCutOffPort.Tag == "IZMENJEN")
                cutOffPort = GetVisibleDateTimeValue(dtpCutOffPort);


            int brojKontejnera = 0;
            if (noviIDs == null || noviIDs.Count == 0)
            {
                if (!string.IsNullOrWhiteSpace(txtBrojKontejnera.Text))
                {
                    if (int.TryParse(txtBrojKontejnera.Text.Trim(), out int rezultat))
                    {
                        brojKontejnera = rezultat;
                    }
                    else
                    {
                        MessageBox.Show("Pogrešno unet podatak za broj kontejnera! ");
                        return;
                    }
                }
                else
                {
                    ValidacijaKolicinaKontejnera();
                    return;
                }
            }



            int vrstaRobe = 0;
            if (cboVrstaRobe.SelectedValue != null)
            {
                vrstaRobe = Convert.ToInt32(cboVrstaRobe.SelectedValue);
            }
            string opisPosla = string.IsNullOrWhiteSpace(txtopisPosla.Text) ? null : txtopisPosla.Text.Trim();
            string link = string.IsNullOrWhiteSpace(txtLink.Text) ? null : txtLink.Text.Trim();

            int? kvalitetKontejnera = null;
            if (cboKvalitetKontejnera.SelectedValue != null)
            {
                kvalitetKontejnera = Convert.ToInt32(cboKvalitetKontejnera.SelectedValue);
            }

            // Normalize parameters: ints -> 0 if null, strings -> single space if null/empty
            int safePorucilac = porucilac ?? 0;
            int safeBrojKontejnera = brojKontejnera;
            int safeBrodar = brodar ?? 0;
            int safeBooking = bookingInt ?? 0;
            int safeVrstaKontejnera = vrstaKontejnera ?? 0;
            int safeIzvoznik = izvoznik ?? 0;
            int safeBrodskaPlomba = brodskaPlomba ?? 0;
           
            string safeNapomena = string.IsNullOrWhiteSpace(Napomena) ? " " : Napomena;
            int safeAdr = adr ?? 0;
            int safeNacinPakovanja = nacinPakovanja ?? 0;
            int safeInspekcija = inspekcijskiTretman ?? 0;
            DateTime? safeCutOffPort = cutOffPort; // keep nullable
            decimal safeTaraKontejnera = taraKontejnera;
            int safeVaganje = pomVaganje ?? 0;
            int safeKlijent2 = nalogodavacZaUsluge ?? 0;
            int safeNapomena2Ref = referencaFakturisanje ?? 0;
            int safeKlijent3 = nalogodavacZaDrumski ?? 0;
            int safeNapomena3Ref = referencaDrumski ?? 0;
            string safeOpisPosla = string.IsNullOrWhiteSpace(opisPosla) ? " " : opisPosla;
            string safeLink = string.IsNullOrWhiteSpace(link) ? " " : link;
            int safeKvalitet = kvalitetKontejnera ?? 0;
            int safeVrstaRobe = vrstaRobe;

            if (noviIDs != null && noviIDs.Count > 0)
            {
                
                ins.UpdateIzvozPorudzbenica(noviIDs,
                                            safePorucilac,
                                            safeBrodar,
                                            safeBooking,
                                            safeVrstaKontejnera,
                                            safeIzvoznik,
                                            safeBrodskaPlomba,
                                           
                                            safeNapomena,
                                            safeAdr,
                                            safeNacinPakovanja,
                                            safeInspekcija,
                                            safeCutOffPort,
                                            safeTaraKontejnera,
                                            safeVaganje,
                                            safeKlijent2,
                                            safeNapomena2Ref,
                                            safeKlijent3,
                                            safeNapomena3Ref,
                                            safeOpisPosla,
                                            safeLink,
                                            safeKvalitet,
                                            safeVrstaRobe);
                InsertIzvoz uvK = new InsertIzvoz();
                InsertIzvozKonacna izk = new InsertIzvozKonacna();
                foreach (int kontejnerID in noviIDs)
                {

                    foreach (var stavka in privremenaListaNapomena)
                    {
                        izk.InsIzvozNapomenePozicioniranja(kontejnerID, stavka.IDNapomene, stavka.Naziv);
                    }
                }

                foreach (int kontejnerID in noviIDs)
                {

                    foreach (var stavka in privremenaListaNHM)
                    {
                        uvK.InsIzvozNHM(kontejnerID, stavka.IDNHM);
                    }
                }
                if (potrebnaValidacijaPriSnimanju == 1)
                    ValidacijaSaIkonama();

                /*  foreach (int kontejnerID in noviIDs)
                  {
                      int sc = VratiScenarioSelektovanog(kontejnerID);
                      UnosManipulacija(kontejnerID, sc);
                  }*/
            }
            else  // insert
            {
                try
                {
                    

                    noviIDs = ins.InsIzvozPorudzbenica(brojStavkePorudzbenice,
                                                       scenarioID,
                                                       tKorisnik,
                                                       safePorucilac,
                                                       safeBrojKontejnera,
                                                       safeBrodar,
                                                       safeBooking,
                                                       safeVrstaKontejnera,
                                                       safeIzvoznik,
                                                       safeBrodskaPlomba,
                                                       safeNapomena,
                                                       safeAdr,
                                                       safeNacinPakovanja,
                                                       safeInspekcija,
                                                       safeCutOffPort,
                                                       safeTaraKontejnera,
                                                       safeVaganje,
                                                       safeKlijent2,
                                                       safeNapomena2Ref,
                                                       safeKlijent3,
                                                       safeNapomena3Ref,
                                                       safeOpisPosla,
                                                       safeLink,
                                                       safeKvalitet,
                                                       safeVrstaRobe,
                                                       drumski,
                                                       vrstaKamiona);
                    novi = 1; // fleg za prikazivanje/ neprikazivanje poruke;

                    InsertIzvoz uvK = new InsertIzvoz();

                    foreach (int kontejnerID in noviIDs)
                    {

                        foreach (var stavka in privremenaListaNHM)
                        {
                            uvK.InsIzvozNHM(kontejnerID, stavka.IDNHM);
                        }
                    }

                    InsertIzvozKonacna izk = new InsertIzvozKonacna();
                    foreach (int kontejnerID in noviIDs)
                    {

                        foreach (var stavka in privremenaListaNapomena)
                        {
                            izk.InsIzvozNapomenePozicioniranja(kontejnerID, stavka.IDNapomene, stavka.Naziv);
                        }
                    }

                    //Unos manipulacija terminalskih
                    //Za Svaki kontejner - Vrati scenario i insertuj manipulacije koje su vezane za taj scenario
                    foreach (int kontejnerID in noviIDs)
                    {
                        int sc = VratiScenarioSelektovanog(kontejnerID);
                        UnosManipulacija(kontejnerID, sc);
                    }

                    MessageBox.Show("Uspešno formirano!");
                    InitializeDataGrid(noviIDs);
                    DGVCombo();

                    ValidacijaKolicinaKontejnera();

                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Pažnja", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            if (novi == 0)
                MessageBox.Show("Podaci su uspešno sačuvani.");

        }

        private void UnosManipulacija(int kontejnerID, int sc)
        {
            int pomID = 0;
            int pomManupulacija = 0;
            double pomCena = 0;
            double pomkolicina = 1;
            string pomPokret = "";
            int pomStatusKontejnera = 0;
            int pomPlatilac = 0;
            string pomForma = "";
            try
            {


                var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
                SqlConnection con = new SqlConnection(s_connection);

                con.Open();

                SqlCommand cmd = new SqlCommand("Select Usluga, Pokret, Forma, Statuskontejnera from Scenario where ID = " + sc + " order by RB", con);
                SqlDataReader dr = cmd.ExecuteReader();



                while (dr.Read())
                {
                    pomManupulacija = Convert.ToInt32(dr["Usluga"].ToString());
                    pomPokret = dr["Pokret"].ToString();
                    pomStatusKontejnera = Convert.ToInt32(dr["Statuskontejnera"].ToString());
                    pomForma = dr["Forma"].ToString();
                    pomCena = 0;
                    pomkolicina = 1;
                    pomPlatilac = 0;
                    // pomOrgJed = VratiOrgJed(pomManupulacija);
                    UbaciStavkuUsluge(kontejnerID, pomManupulacija, pomCena, pomkolicina, 4, pomPlatilac, pomPokret, pomStatusKontejnera, pomForma);
                }           
            }
            catch
            {
                MessageBox.Show("Nije uspela selekcija stavki");
            }



        }

        private void UbaciStavkuUsluge(int ID, int Manipulacija, double Cena, double Kolicina, int OrgJed, int Platilac, string PomPokret, int PomStatusKOntejnera, string PomForma)
        {
            // if (txtNadredjeni.Text != "0")
            // {
            //  InsertIzvoz uvK = new InsertIzvoz();
            // uvK.InsUbaciUsluguKonacna(ID, Manipulacija, Cena, Kolicina, OrgJed, Platilac, 0, PomPokret, PomStatusKOntejnera, PomForma);

            // }
            // else
            // {

            InsertIzvoz uvK = new InsertIzvoz();
            uvK.InsUbaciUslugu(ID, Manipulacija, Cena, Kolicina, OrgJed, Platilac, 0, PomPokret, PomStatusKOntejnera, PomForma);


            // }


        }

        private DateTime? GetVisibleDateTimeValue(DateTimePicker dtp)
        {
            // Ako panel uopšte nije vidljiv, ili je vidljiv ali ništa nije izabrano
            if (!dtp.Visible)
            {
                return null;
            }

            if (DateTime.TryParse(dtp.Value.ToString(), out DateTime rezultat))
            {
                return rezultat;
            }

            return null;
        }
        private void PostaviVidljivostPoljaADR()
        {
            bool isADR = (scenarioID == 23 || scenarioID == 24 || scenarioID == 25 || scenarioID == 26); // II ili II-A
            {
                cboADR.Visible = isADR;
                lblAdr.Visible = isADR;
            }
            if (isADR == false)
            {
                cboADR.SelectedValue = -1;
            }
        }

        private void PostaviVidljivostNapomenePoz()
        {
            bool isVisibleNapomena =((scenarioID == 13 || scenarioID == 26 || scenarioID == 7 || scenarioID == 23) && drumski == 1); // IL , ILA, IIL,IILA
            {
                lblNapomenaPoz.Visible = isVisibleNapomena;
                cbNapomenaPoz.Visible = isVisibleNapomena;
                dataGridView4.Visible = isVisibleNapomena;
                button3.Visible = isVisibleNapomena;
            }
            
        }
        private void PostaviVidljivostFakturisabnjeDrumski()
        {
            if (scenarioID == 9 && drumski == 0)
            {

                lblNalogodavacZaDrumski.Visible = cboNalogodavacZaDrumski.Visible = false;
                lblRef3.Visible = txtRef3.Visible = false;
                //lblNalogodavacZaUsluge.Visible = cboNalogodavacZaUsluge.Visible = false;
                //lblRef2.Visible = txtRef2.Visible = false;

            }
            else
            {
                if (drumski == 1)
                {
                    cboNalogodavacZaDrumski.Visible = true;
                    lblNalogodavacZaDrumski.Visible = true;
                    txtRef3.Visible = true;
                    lblRef3.Visible = true;
                }
                else
                {
                    cboNalogodavacZaDrumski.Visible = false;
                    lblNalogodavacZaDrumski.Visible = false;
                    txtRef3.Visible = false;
                    lblRef3.Visible = false;
                }
            }
        }

        private void PostaviVidljivostGrupa4Specificna()
        {
            if (scenarioID == 9 || scenarioID == 25)
            {
                lblKvalitetKontejnera.Visible = cboKvalitetKontejnera.Visible = false;
                lblTaraKontejnera.Visible = txtTaraKontejnera.Visible = false;
                lblVrstaPlombe.Visible = cboVrstaPlombe.Visible = false;
            }

            //if (scenarioID == 9 && drumski == 0) // dodatno samo za Scenario IV -ako nema ni adr ni drumski
            //{
            //    lblLink.Visible = txtLink.Visible = false;
            //    lblCutOffPort.Visible = dtpCutOffPort.Visible = false;
            //}
            //else if (scenarioID == 9 && drumski == 1)
            //{
            //    lblLink.Visible = txtLink.Visible = true;
            //    lblCutOffPort.Visible = dtpCutOffPort.Visible = true;
            //}
        }


        private void PostaviVidljivostBrodskaPlomba()
        {

            //if ((scenarioID == 7 && drumski == 1) || scenarioID == 9 || scenarioID == 25)
            //{
            //    lblBrodskaPlombaBroj.Visible = false;
            //    txtBrodskaPlombaBroj.Visible = false;
            //}

        }
        private void PostaviVidljivostNacinPakovanja()
        {

            bool isGrupa3 = (scenarioID == 8 || scenarioID == 24 || scenarioID == 9 || scenarioID == 25);
            lblNacinPakovanja.Visible = isGrupa3;
            cboNacinPakovanja.Visible = isGrupa3;

        }
        private void PodesiUnutrasnjostGrupe2(int scenarioID)
        {
            // 
            bool isOsnovniIliA = ((scenarioID == 7 || scenarioID == 23) && drumski == 0); // II ili II-A

            lblNalogodavacZaDrumski.Visible = cboNalogodavacZaDrumski.Visible = isOsnovniIliA;
            lblRef3.Visible = txtRef3.Visible = isOsnovniIliA;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (noviIDs.Count == 0)
            {
                MessageBox.Show("Morate prvo snimiti grupne podatke za kontejnere!");
                return;
            }

            var postojeciPostupak = Application.OpenForms.OfType<frmCarinskiPostupak>().FirstOrDefault();
            if (postojeciPostupak != null)
            {
                if (postojeciPostupak.WindowState == FormWindowState.Minimized)
                {
                    postojeciPostupak.WindowState = FormWindowState.Normal;
                }

                postojeciPostupak.BringToFront();
                postojeciPostupak.Activate();
                postojeciPostupak.Focus();
                return;
            }

            frmCarinskiPostupak cpo = new frmCarinskiPostupak(noviIDs, drumski, scenarioID, potrebnaValidacijaPriSnimanju);
            cpo.Show(this);
            cpo.BringToFront();
            cpo.Activate();
        }

        private void button27_Click(object sender, EventArgs e)
        {
            //if (noviIDs.Count == 0)
            //{
            //    MessageBox.Show("Morate prvo snimiti grupne podatke za kontejnere!");
            //    return;
            //}
            //frmRelacija cpo = new frmRelacija(noviIDs, drumski, scenarioID, potrebnaValidacijaPriSnimanju);
            //cpo.Show();
            if (noviIDs.Count == 0)
            {
                MessageBox.Show("Morate prvo snimiti grupne podatke za kontejnere!");
                return;
            }

            var postojecaForma = Application.OpenForms.OfType<frmRelacija>().FirstOrDefault();
            if (postojecaForma != null)
            {
                if (postojecaForma.WindowState == FormWindowState.Minimized)
                {
                    postojecaForma.WindowState = FormWindowState.Normal;
                }

                postojecaForma.BringToFront();
                postojecaForma.Activate();
                postojecaForma.Focus();
                return;
            }

            frmRelacija cpo = new frmRelacija(noviIDs, drumski, scenarioID, potrebnaValidacijaPriSnimanju);
            cpo.Show(this);
            cpo.BringToFront();
            cpo.Activate();
        }

        private void dataGridView1_RowValidated(object sender, DataGridViewCellEventArgs e)
        {
            if (redJePromijenjen)
            {
                DataGridViewRow row = dataGridView1.Rows[e.RowIndex];

                // Preskoči ako je u pitanju prazni red na dnu za novi unos
                if (row.IsNewRow) return;

                SnimiIzmeneReda(row);
                redJePromijenjen = false;
            }
        }
        private void SnimiIzmeneReda(DataGridViewRow row)
        {


            InsertIzvoz ins = new InsertIzvoz();
            //  Provera da li je red nov ili prazan (opciono)
            if (row.IsNewRow) return;

            if (row.Cells["ID"].Value == null || row.Cells["ID"].Value == DBNull.Value) return;

            //if (!ValidacijaGrida(row))
            //    return;


            int id = Convert.ToInt32(row.Cells["ID"].Value);
            decimal? bTTRobe = null;
            decimal? nTTORobe = null;
            int? koletaFakture = null;
            decimal? cBMFaktura = null;
            decimal? vrednostRobe = null;
            string brojKontejnera = null;
            string ostalePlombe = null;

            // Izvlačenje ostalih vrednosti iz ćelija

            if (row.DataGridView.Columns.Contains("BrojKontejnera") && row.Cells["BrojKontejnera"].Value != null && row.Cells["BrojKontejnera"].Value != DBNull.Value)
            {
                brojKontejnera = (row.Cells["BrojKontejnera"].Value == null || row.Cells["BrojKontejnera"].Value == DBNull.Value || string.IsNullOrWhiteSpace(row.Cells["BrojKontejnera"].Value.ToString())) ? null : row.Cells["BrojKontejnera"].Value.ToString().Trim();

            }
            if (row.DataGridView.Columns.Contains("OstalePlombe") && row.Cells["OstalePlombe"].Value != null && row.Cells["OstalePlombe"].Value != DBNull.Value)
            {
                ostalePlombe = (row.Cells["OstalePlombe"].Value == null || row.Cells["OstalePlombe"].Value == DBNull.Value || string.IsNullOrWhiteSpace(row.Cells["OstalePlombe"].Value.ToString())) ? null : row.Cells["OstalePlombe"].Value.ToString().Trim();

            }
            decimal? koletaDec;
            if (!ProcitajBrojIzReda(row, "BTTRobe", "BTTO robe", out bTTRobe)
                || !ProcitajBrojIzReda(row, "NTTORobe", "NTTO robe", out nTTORobe)
                || !ProcitajBrojIzReda(row, "KoletaFakture", "Koleta", out koletaDec)
                || !ProcitajBrojIzReda(row, "CBMFaktura", "CBM", out cBMFaktura)
                || !ProcitajBrojIzReda(row, "VrednostRobe", "Vrednost robe", out vrednostRobe))
            {
                row.DefaultCellStyle.BackColor = Color.Salmon;
                return;
            }
            if (koletaDec.HasValue)
            {
                if (koletaDec.Value != Math.Truncate(koletaDec.Value))
                {
                    MessageBox.Show("Koleta mora biti ceo broj. Red nije sačuvan.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    row.DefaultCellStyle.BackColor = Color.Salmon;
                    return;
                }
                koletaFakture = (int)koletaDec.Value;
            }
            int napomenaPozicioniranje = -1;
            string napomeneZaPozTekst = null;
            if (row.DataGridView.Columns.Contains("NapomenaZaPozicioniranje") && row.Cells["NapomenaZaPozicioniranje"].Value != null && row.Cells["NapomenaZaPozicioniranje"].Value != DBNull.Value)
            {
                napomenaPozicioniranje = Convert.ToInt32(row.Cells["NapomenaZaPozicioniranje"].Value);
                napomeneZaPozTekst = row.Cells["NapomenaZaPozicioniranje"].FormattedValue?.ToString();
            }

            bool autoValue = false;
            if ((scenarioID == 9 || scenarioID == 8 || scenarioID == 25) && drumski == 1) // u ovim slucajevima automatski popuni vrednost dt polja ako nije upisana vrednost
            {
                autoValue = true;
            }
            DateTime? planiranDtSpustanjaPunog = GetDateValue(row, "SpustanjePunogNoviPlaniraniDt", false);
            DateTime? dtRealizacijeSpustanjaPunog = GetDateValue(row, "SpustanjePunogDtRealizacije", true);
            DateTime? planiranDtPreuzimanjaPraznog = GetDateValue(row, "PreuzimanjePraznogNoviPlaniraniDt", false);
            DateTime? dtPreuzimanjaPraznog = GetDateValue(row, "PreuzimanjePraznogPlaniraniDt", false);
            DateTime? dtRealizacijePreuzimanjaPraznog = GetDateValue(row, "PreuzimanjePraznogDtRealizacije", true);
            DateTime? dtPreuzimanjaPunog = GetDateValue(row, "PreuzimanjePunogPlaniraniDt", false);
            DateTime? planiranDtPreuzimanjaPunog = GetDateValue(row, "PreuzimanjePunogNoviPlaniraniDt", false);
            DateTime? dtRealizacijePreuzimanjaPunog = GetDateValue(row, "PreuzimanjePunogDtRealizacije", true);
            DateTime? planiranDtIstovaraCerade = GetDateValue(row, "IstovarCeradeNoviPlaniraniDt", autoValue);
            DateTime? dtIstovaraCerade = GetDateValue(row, "IstovarCeradePlaniraniDt", autoValue);
            DateTime? dtRealizacijeIstovaraCerade = GetDateValue(row, "IstovarCeradeDtRealizacije", true);
            DateTime? planiranDtUtovaraKontejnera = GetDateValue(row, "MestoUtovaraNoviPlaniraniDt", false);
            DateTime? dtRealizacijeUtovaraKontejnera = GetDateValue(row, "MestoUtovaraDtRealizacije", true);
            DateTime? planiranDtUtovaraCerade = GetDateValue(row, "UtovarCeradeNoviPlaniraniDt", false);
            DateTime? dtRealizacijeUtovaraCerade = GetDateValue(row, "UtovarCeradeDtRealizacije", true);


            string vozilo = null;

            if (row.DataGridView.Columns.Contains("Vozilo"))
            {
                var cellValue = row.Cells["Vozilo"].Value;
                vozilo = cellValue?.ToString().Trim();

                if (string.IsNullOrWhiteSpace(vozilo))
                    vozilo = null;
            }


            string vozac = null;
            if (row.DataGridView.Columns.Contains("Vozac"))
            {
                var cellValue = row.Cells["Vozac"].Value;
                vozac = cellValue?.ToString().Trim();

                if (string.IsNullOrWhiteSpace(vozac))
                    vozac = null;
            }

            string brojLK = null;
            if (row.DataGridView.Columns.Contains("brojLK"))
            {
                var cellValue = row.Cells["brojLK"].Value;
                brojLK = cellValue?.ToString().Trim();

                if (string.IsNullOrWhiteSpace(brojLK))
                    brojLK = null;
            }

            string telefon = null;
            if (row.DataGridView.Columns.Contains("BrojTelefona"))
            {
                var cellValue = row.Cells["BrojTelefona"].Value;
                telefon = cellValue?.ToString().Trim();

                if (string.IsNullOrWhiteSpace(telefon))
                    telefon = null;
            }



            InsertIzvozKonacna uvK = new InsertIzvozKonacna();

            try
            {
                ins.UpdateIzvozPorudzbenicaPojedinacna(id, brojKontejnera, ostalePlombe, bTTRobe, nTTORobe, koletaFakture, cBMFaktura, vrednostRobe, vozilo, vozac, brojLK, telefon,
                     planiranDtSpustanjaPunog, dtRealizacijeSpustanjaPunog, planiranDtPreuzimanjaPraznog, dtPreuzimanjaPraznog, dtRealizacijePreuzimanjaPraznog, dtPreuzimanjaPunog, planiranDtPreuzimanjaPunog, dtRealizacijePreuzimanjaPunog,
                     planiranDtIstovaraCerade, dtIstovaraCerade, dtRealizacijeIstovaraCerade, planiranDtUtovaraKontejnera, dtRealizacijeUtovaraKontejnera, planiranDtUtovaraCerade, dtRealizacijeUtovaraCerade);

                if (napomenaPozicioniranje > -1)
                    uvK.InsIzvozNapomenePozicioniranja(id, napomenaPozicioniranje, napomeneZaPozTekst);

                if (potrebnaValidacijaPriSnimanju == 1)
                    ValidacijaGrida(row, true);

            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri čuvanju reda: " + ex.Message);
                row.DefaultCellStyle.BackColor = Color.Salmon;
            }
        }

        // Prazna ćelija daje null; vrednost koja nije broj daje poruku i false
        private bool ProcitajBrojIzReda(DataGridViewRow row, string columnName, string naziv, out decimal? vrednost)
        {
            vrednost = null;
            if (!row.DataGridView.Columns.Contains(columnName))
                return true;

            var value = row.Cells[columnName].Value;
            if (value == null || value == DBNull.Value || string.IsNullOrWhiteSpace(value.ToString()))
                return true;

            if (value is decimal || value is double || value is float || value is int || value is long)
            {
                vrednost = Convert.ToDecimal(value);
                return true;
            }

            if (decimal.TryParse(value.ToString().Trim(), out decimal parsed))
            {
                vrednost = parsed;
                return true;
            }

            MessageBox.Show(naziv + ": \"" + value + "\" nije broj. Red nije sačuvan.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private DateTime? GetDateValue(DataGridViewRow row, string columnName, bool autoValue)
        {
            if (!row.DataGridView.Columns.Contains(columnName))
                return null;

            var column = row.DataGridView.Columns[columnName];

            var value = row.Cells[columnName].Value;

            // Skrivena kolona: zadržati vrednost iz baze; današnji datum samo kad je prazna
            if (!column.Visible)
            {
                if (value != null && value != DBNull.Value && DateTime.TryParse(value.ToString(), out DateTime postojeci))
                    return postojeci;
                return DateTime.Today;
            }

            if (value != null && value != DBNull.Value && DateTime.TryParse(value.ToString(), out DateTime parsed))
                return parsed;

            return autoValue ? DateTime.Today : (DateTime?)null;
        }

        private void dataGridView1_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            redJePromijenjen = true;
           
        }

        private void dataGridView1_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            string colName = dataGridView1.Columns[dataGridView1.CurrentCell.ColumnIndex].Name;

            // Ako NIJE datumska kolona, radi CommitEdit
            if (!colName.EndsWith("Dt") && !colName.EndsWith("DtRealizacije") && !colName.EndsWith("Dt1"))
            {
                if (dataGridView1.IsCurrentCellDirty)
                {
                    // Ovo prisiljava Grid da odmah registruje promjenu (i okine CellValueChanged)
                    dataGridView1.CommitEdit(DataGridViewDataErrorContexts.Commit);
                }
                // Ako JESTE datum, čekamo da korisnik završi (izađe iz ćelije)
                // Ne zovemo CommitEdit ovde za datume!
            }
        }
        string pickUp = "";
        string pickUp2 = "";
        string pickUp3 = "";
        int pickupValue = 0;
        int pickupValue2 = 0;
        int pickupValue3 = 0;

        int pp = 0;

        private void btnUsluge_Click(object sender, EventArgs e)
        {
            try
            {
                ///Ovde se mora proveriti

                // IZV-07: pre snimanja nema kontejnera, a upit „IN ()“ je padao
                if (noviIDs == null || noviIDs.Count == 0)
                {
                    MessageBox.Show("Prvo sačuvajte kontejnere (Sačuvaj), pa dodajte usluge.");
                    return;
                }

                if (drumski == 1 || chkVaganje.Checked)
                {
                    string idsZaUpit = string.Join(", ", noviIDs);

                    string query = $"SELECT * FROM IzvozVrstaManipulacije WHERE IDNadredjena IN ({idsZaUpit})";
                    SqlConnection conn = new SqlConnection(connection);
                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    System.Data.DataTable dtManipulacije = new System.Data.DataTable();
                    da.Fill(dtManipulacije);

                    InsertIzvoz uvK = new InsertIzvoz();

                    string pomPokret = "/";
                    int pomStatusKontejnera = Convert.ToInt32(0);
                    string pomForma = "/";
                    double pomCena = 0;
                    double pomkolicina = 1;
                    int pomPlatilac = 0;
                    int pomOrgJed84 = 0;
                    int pomOrgJed102 = 0;

                    bool drumskiAktivan = (drumski == 1);

                    pomOrgJed84 = VratiOrgJed(84);
                    pomOrgJed102 = VratiOrgJed(102);

                    foreach (int trenutniID in noviIDs)
                    {
                        // ---USLOV 1: PROVERA ZA DRUMSKI (84) ---
                        if (drumski == 1)
                        {
                            // Proveravamo da li u izvučenim podacima postoji red sa ovim ID-jem i manipulacijom 84
                            bool postoji84 = dtManipulacije.AsEnumerable().Any(r =>
                                r.Field<int>("IDNadredjena") == trenutniID &&
                                r.Field<int>("idVrstaManipulacije") == 84);

                            if (!postoji84)
                            {

                                uvK.InsUbaciUslugu(trenutniID, 84, pomCena, pomkolicina, pomOrgJed84, pomPlatilac, 0, pomPokret, pomStatusKontejnera, pomForma);
                            }
                      
                            upisiLogKontejnera(trenutniID, true);
                                           
                        }

                        // // --- USLOV 2: Vaganje i manipulacija 102 ---
                        if (chkVaganje.Checked)
                        {
                            // Proveravamo da li postoji red sa ovim ID-jem i manipulacijom 102
                            bool postoji102 = dtManipulacije.AsEnumerable().Any(r =>
                                r.Field<int>("IDNadredjena") == trenutniID &&
                                r.Field<int>("idVrstaManipulacije") == 102);

                            if (!postoji102)
                            {

                                uvK.InsUbaciUslugu(trenutniID, 102, pomCena, pomkolicina, pomOrgJed102, pomPlatilac, 0, pomPokret, pomStatusKontejnera, pomForma);
                            }
                        }
                    }
                }

                if (dataGridView1.SelectedRows.Count < 1)
                {
                    MessageBox.Show("Morate izabrati / označiti red u gridu!", "Obaveštenje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DataGridViewRow selectedRow = dataGridView1.SelectedRows[0];
                txtID.Text = selectedRow.Cells[0].Value?.ToString();
                int Scenario = VratiScenarioSelektovanog(Convert.ToInt32(txtID.Text));

                int terminal = 0;
                if (txtID.Text == "")
                { txtID.Text = "0"; }
                //if (chkTerminal.Checked) { terminal = 1; }
                //string pickUp = cboPPCNT.Text.ToString().TrimEnd();
                //string pickUp2 = cboPPCNT2.Text.ToString().TrimEnd();
                //string pickUp3 = cboPPCNT3.Text.ToString().TrimEnd();
                VratiPikup(Convert.ToInt32(txtID.Text));

                pp = ProveriPrazanPun();

                if (cboVrstaKontejnera.Text.Length > 3)
                {
                    if (pp == 0)
                    {
                        //PRAZAN
                        VratiRepoziciju(pickupValue, pickupValue2, pickupValue3, cboVrstaKontejnera.Text.Substring(0, 3));
                    }
                    else
                    {
                        //PUN
                        VratiZelezninu(pickupValue, pickupValue2, pickupValue3, cboVrstaKontejnera.Text.Substring(0, 3));

                    }
                }


                int ADR = Convert.ToInt32(cboADR.SelectedValue);

                MoguciScenario();

                //

                // Forma dobija sve kontejnere naloga: usluge se dodaju kontejnerima koje korisnik tamo označi
                var um = new frmIzvozUslugeNaloga(Convert.ToInt32(txtID.Text), noviIDs, Convert.ToInt32(cboIzvoznik.SelectedValue),
                    terminal, ScenarioGL, ADR, pp, Zeleznina, Repozicija, Scenario);
                um.Show();

            }
            catch (Exception ex)
            {
                MessageBox.Show("Dodavanje usluga nije završeno: " + ex.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        int VratiScenarioSelektovanog(int Kont)
        {
            int SC = 0;
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand("select Scenario from Izvoz " +
                " where ID = " + Kont, con);
            SqlDataReader dr = cmd.ExecuteReader();




            while (dr.Read())
            {

                SC = Convert.ToInt32(dr["Scenario"].ToString());

            }
            con.Close();

            return SC;

        }

        int VratiOrgJed(int Manipulacija)
        {
            int pomOJ = 0;
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand("select OrgJed from VrstaManipulacije  where ID= " + Manipulacija, con);
            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {
                //Izmenjeno
                // txtSopstvenaMasa2.Value = Convert.ToDecimal(dr["SopM"].ToString());
                pomOJ = Convert.ToInt32(dr["OrgJed"].ToString());
            }
            con.Close();
            return pomOJ;

        }

        List<int> VratiListuKontejnera(int BrojStavkePorudzbenice, int GrupID)
        {
      
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand("select ID from Izvoz  where ISNULL(Status,'')<> 'STORNIRAN' AND  BrojStavkePorudzbenice= " + BrojStavkePorudzbenice + " AND GrupID = " + GrupID, con);
            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {
                //Izmenjeno
                // txtSopstvenaMasa2.Value = Convert.ToDecimal(dr["SopM"].ToString());
                noviIDs.Add(Convert.ToInt32(dr["ID"].ToString()));
            }
            con.Close();
            return noviIDs;

        }

        int Repozicija = 0;
        int ProveriPrazanPun()
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);
            int idnhm = 0;
            con.Open();

            SqlCommand cmd = new SqlCommand("select top 1 IDNHM from IzvozNHM where IDNadredjena = " + Convert.ToInt32(txtID.Text), con);
            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {
                idnhm = Convert.ToInt32(dr["IDNHM"].ToString());

            }

            con.Close();

            return idnhm;
        }

        private void VratiPikup(int ID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand("select i.ID, i.MestoPreuzimanja, (kt.Naziv + ' - ' + kt.Oznaka) as MestoPreuzimanjaNaziv,i.MestoPreuzimanja2, (kt2.Naziv + ' - ' + kt2.Oznaka) as MestoPreuzimanjaNaziv2," +
                "i.MestoPreuzimanja3,(kt3.Naziv + ' - ' + kt3.Oznaka) as MestoPreuzimanjaNaziv3  " +
                "from Izvoz i  " +
                " LEFT JOIN KontejnerskiTerminali kt on kt.ID = i.MestoPreuzimanja " +
                " LEFT JOIN KontejnerskiTerminali kt2 on kt2.ID = i.MestoPreuzimanja2 " +
                " LEFT JOIN KontejnerskiTerminali kt3 on kt3.ID = i.MestoPreuzimanja3 " +
                " where i.ID = " + ID, con);
            SqlDataReader dr = cmd.ExecuteReader();




            while (dr.Read())
            {
                pickUp = dr["MestoPreuzimanja"].ToString();
                pickUp2 = dr["MestoPreuzimanja2"].ToString();
                pickUp3 = dr["MestoPreuzimanja3"].ToString();
                pickupValue = (dr["MestoPreuzimanja"] == DBNull.Value) ? 0 : Convert.ToInt32(dr["MestoPreuzimanja"]);
                pickupValue2 = (dr["MestoPreuzimanja2"] == DBNull.Value) ? 0 : Convert.ToInt32(dr["MestoPreuzimanja2"]);
                pickupValue3 = (dr["MestoPreuzimanja3"] == DBNull.Value) ? 0 : Convert.ToInt32(dr["MestoPreuzimanja3"]);


            }
            con.Close();


        }

        private void VratiRepoziciju(int pickUp, int pickUp2, int pickUp3, string TipKOntejnera)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand("select VrstaManipulacije.ID, Relacija from VrstaManipulacije  " +
                " inner join TipKontenjera on VrstaManipulacije.TipKontejnera = TipKontenjera.ID " +
                " where GrupaVrsteManipulacijeID = 2 and Substring(TipKontenjera.SkNaziv,1,3) = @Tip AND RLTerminali = " +
                pickUp + " and RLTerminali2 = " + pickUp2 + " AND RLTerminali3 = " + pickUp3, con);
                cmd.Parameters.AddWithValue("@Tip", TipKOntejnera ?? "");   // IZV-07: šifra tipa kao parametar (ranije je radila samo kad se završava apostrofom, npr. 40')
            SqlDataReader dr = cmd.ExecuteReader();




            while (dr.Read())
            {

                Repozicija = Convert.ToInt32(dr["ID"].ToString());
                //  relacija = dr["Relacija"].ToString();
            }
            con.Close();


        }
        int Zeleznina = 0;
        string relacija = "";
        private void VratiZelezninu(int pickUp, int pickUp2, int pickUp3, string TipKOntejnera)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand("select VrstaManipulacije.ID, Relacija from VrstaManipulacije  " +
                " inner join TipKontenjera on VrstaManipulacije.TipKontejnera = TipKontenjera.ID" +
                " where GrupaVrsteManipulacijeID = 1 and Substring(TipKontenjera.SkNaziv,1,3) = @Tip AND RLTerminali = " +
                pickUp + " and RLTerminali2 = " + pickUp2 + " AND RLTerminali3 = " + pickUp3, con);
                cmd.Parameters.AddWithValue("@Tip", TipKOntejnera ?? "");   // IZV-07: šifra tipa kao parametar (ranije je radila samo kad se završava apostrofom, npr. 40')
            SqlDataReader dr = cmd.ExecuteReader();




            while (dr.Read())
            {

                Zeleznina = Convert.ToInt32(dr["ID"].ToString());
                relacija = dr["Relacija"].ToString();
            }
            con.Close();


        }


        int ScenarioGL = 0;
        private void MoguciScenario()
        {
            if (pickUp == "Leget -" && pickUp2 == "Leget -" && pickUp3 != "Leget -")
            {
                ScenarioGL = 1; ///Leget - Leget - Krajnja destinacija

            }
            else if (pickUp != "Leget -" && pickUp3 != "Leget -")
            {
                ScenarioGL = 2; //Drugi terminal - Leget - Krajnja destinacija
            }
            else if (pickUp != "Leget -" && pickUp3 == "Leget -")
            {
                ScenarioGL = 3; //Drugi terminal - Leget - Krajnja destinacija
            }

            else
            {
                MessageBox.Show("Relacije ne pripadaju ni jednom scenariju");
                return;
            }


            // Mogući scenariji (7,8,9 / 23,24,25 / 13 / 12,29 / 25,26 / 14 po ScenarioGL, ADR i pun/prazan) su se ovde poredili sa
            // scenarijom kontejnera, pa je pitanje 'Trenutni scenario je ... mogući scenariji ... se ne poklapaju sa njim, da li
            // želite brisanje terminalskih usluga?' nudilo brisanje. Pitanje je ukinuto (zahtev 25.11.2026): terminalske usluge
            // ostaju, a brišu se na formi Dodaj usluge (Obriši selektovane) kad je potrebno. Ponuda scenarija na toj formi
            // (FillCombo u frmIzvozUnosManipulacije) koristi ScenarioGL i dalje.
        }
        int ProveriImaUsluga(string UvozID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand("SELECT Count(*)  as Broj" +
        "  FROM [IzvozVrstaManipulacije] where IDNAdredjena=" + UvozID, con);
            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {
                return Convert.ToInt32(dr["Broj"].ToString());
            }
            con.Close();
            return 0;

        }

        private void btnUnesiNHM_Click(object sender, EventArgs e)
        {
            if (cboVrstaRobe.SelectedValue == null) return;

            // Kreiramo novi objekat 
            PrivremeniNHM novaStavka = new PrivremeniNHM
            {
                IDNHM = Convert.ToInt32(cboVrstaRobe.SelectedValue),
                Naziv = cboVrstaRobe.Text
            };

            // Dodajemo u listu
            privremenaListaNHM.Add(novaStavka);


            //OsveziGridNHM();
            System.Data.DataTable dtPrivremeni = new System.Data.DataTable();
            dtPrivremeni.Columns.Add("IDNHM");
            dtPrivremeni.Columns.Add("Naziv");

            foreach (var stavka in privremenaListaNHM)
            {
                dtPrivremeni.Rows.Add(stavka.IDNHM, stavka.Naziv);
            }

            OsveziGridNHM(dtPrivremeni);

        }

        // IZV-05: sa ID-jem kontejnera čita baš taj kontejner (ranije TOP 1 iz cele grupe za svaki red)
        private PodaciIzvoza VratiPodatkeIzvoza(int kontejnerID = 0)
        {
            PodaciIzvoza podaci = null;

            string idsZaUpit = kontejnerID > 0 ? kontejnerID.ToString() : string.Join(",", noviIDs);
            using (SqlConnection con = new SqlConnection(connection)) // Koristi using za konekciju
            {
                con.Open();
                SqlCommand cmd = new SqlCommand($@"
                                            SELECT TOP 1 
                                                MestoPreuzimanja3 AS OdlaznaMorskaLuka, 
                                                MestoPreuzimanja2 AS MestoSpustanjaPunogKontejnera, 
                                                PlaniraniDtSpustanjaKontejnera AS PlaniranDatSpustanjaKontejnera, 
                                                PlaniraniDtPreuzimanja, 
                                                MestoPreuzimanja AS MestoPreuzimanjaPunogPraznog, 
                                                PlaniraniDatumUtovara AS PlaniranDatUtovaraKontejnera, 
                                                MesoUtovara AS MestoUtovaraKontejnera, -- Ispravljeno: MestoUtovara AS
                                                KontaktOsoba AS KontaktOUtovaraKontejnera, 
                                                MestoUtovaraCerade AS MestoUtovaraCerade, 
                                                KontaktOsobaUtovaraCerade AS KontaktOUtovaraCerade, 
                                                PlaniraniDtUtovaraCerade AS PlaniraniDatumUtovaraCerade, 
                                                MestoIstovaraCerade AS MestoIstovaraCerade, 
                                                KontaktOsobaIstovaraCerade AS KontaktOIstovaraCerade, 
                                                PlaniraniDtIstovaraCerade AS PlaniraniDatumIstovaraCerade, -- Ispravljeno: PlaniraniDt
                                                RealizacijaDtUtovara AS RealizacijaDatUtovaraKontejnera, 
                                                DodatneNapomeneDrumski AS DodatnaNapomenaDrumski,
                                                CarinskiPostupakUnutrasnji, 
                                                MestoCarinjenja, 
                                                Spedicija, 
                                                KontaktSpeditera,
                                                OdredisnaCarinarnica, 
                                                SpediterOdredisna, 
                                                KontaktSpediteraOdredisna,
                                                Brodar,
                                                BrojKontejnera
                                            FROM [dbo].[Izvoz] 
                                            WHERE ID IN ({idsZaUpit})", con);
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        podaci = new PodaciIzvoza();
                        podaci.OdlaznaMorskaLuka = dr["OdlaznaMorskaLuka"].ToString();
                        podaci.MestoSpustanjaPunogKontejnera = dr["MestoSpustanjaPunogKontejnera"] != DBNull.Value ? Convert.ToInt32(dr["MestoSpustanjaPunogKontejnera"]) : (int?)null; 
                        // Za datume koristi proveru na DBNull
                        podaci.PlaniranDatSpustanjaKontejnera = dr["PlaniranDatSpustanjaKontejnera"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(dr["PlaniranDatSpustanjaKontejnera"]) : null;
                        podaci.PlaniraniDtPreuzimanja = dr["PlaniraniDtPreuzimanja"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(dr["PlaniraniDtPreuzimanja"]) : null;
                        podaci.MestoPreuzimanjaPunogPraznog = dr["MestoPreuzimanjaPunogPraznog"] != DBNull.Value ? Convert.ToInt32(dr["MestoPreuzimanjaPunogPraznog"]) : (int?)null; 
                        podaci.PlaniranDatUtovaraKontejnera = dr["PlaniranDatUtovaraKontejnera"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(dr["PlaniranDatUtovaraKontejnera"]) : null;
                        podaci.MestoUtovaraKontejnera = dr["MestoUtovaraKontejnera"] != DBNull.Value ? Convert.ToInt32(dr["MestoUtovaraKontejnera"]) : (int?)null;
                        podaci.KontaktOUtovaraKontejnera = dr["KontaktOUtovaraKontejnera"] != DBNull.Value ? Convert.ToInt32(dr["KontaktOUtovaraKontejnera"]) : (int?)null;
                        podaci.MestoUtovaraCerade = dr["MestoUtovaraCerade"] != DBNull.Value ? Convert.ToInt32(dr["MestoUtovaraCerade"]) : (int?)null; 
                        podaci.KontaktOUtovaraCerade = dr["KontaktOUtovaraCerade"] != DBNull.Value ? Convert.ToInt32(dr["KontaktOUtovaraCerade"]) : (int?)null;
                        podaci.PlaniraniDatumUtovaraCerade = dr["PlaniraniDatumUtovaraCerade"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(dr["PlaniraniDatumUtovaraCerade"]) : null;
                        podaci.MestoIstovaraCerade = dr["MestoIstovaraCerade"] != DBNull.Value ? Convert.ToInt32(dr["MestoIstovaraCerade"]) : (int?)null;  
                        podaci.KontaktOIstovaraCerade = dr["KontaktOIstovaraCerade"] != DBNull.Value ? Convert.ToInt32(dr["KontaktOIstovaraCerade"]) : (int?)null;
                        podaci.PlaniraniDatumIstovaraCerade = dr["PlaniraniDatumIstovaraCerade"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(dr["PlaniraniDatumIstovaraCerade"]) : null;
                        podaci.RealizacijaDatUtovaraKontejnera = dr["RealizacijaDatUtovaraKontejnera"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(dr["RealizacijaDatUtovaraKontejnera"]) : null;
                        podaci.DodatnaNapomenaDrumski = dr["DodatnaNapomenaDrumski"].ToString();
                        podaci.CarinskiPostupakUnutrasnji = dr["CarinskiPostupakUnutrasnji"] != DBNull.Value ? Convert.ToInt32(dr["CarinskiPostupakUnutrasnji"]) : (int?)null;
                        podaci.MestoCarinjenja = dr["MestoCarinjenja"] != DBNull.Value ? Convert.ToInt32(dr["MestoCarinjenja"]) : (int?)null;
                        podaci.Spedicija = dr["Spedicija"] != DBNull.Value ? Convert.ToInt32(dr["Spedicija"]) : (int?)null;
                        podaci.KontaktSpeditera = dr["KontaktSpeditera"].ToString();
                        podaci.OdredisnaCarinarnica = dr["OdredisnaCarinarnica"] != DBNull.Value ? Convert.ToInt32(dr["OdredisnaCarinarnica"]) : (int?)null;
                        podaci.SpediterOdredisna = dr["SpediterOdredisna"] != DBNull.Value ? Convert.ToInt32(dr["SpediterOdredisna"]) : (int?)null;
                        podaci.KontaktSpediteraOdredisna = dr["KontaktSpediteraOdredisna"].ToString();
                        podaci.Brodar = dr["Brodar"] != DBNull.Value ? Convert.ToInt32(dr["Brodar"]) : (int?)null;
                        podaci.BrojKontejnera = dr["BrojKontejnera"].ToString();
                    }
                }
            }
            return podaci;
        }

        private int ProveriBrojKontejnera(PodaciIzvoza p)
        {
            int uspesno = 1;
            if (string.IsNullOrWhiteSpace(p.BrojKontejnera))
            {
                // Alarmiraj korisnika ili setuj boju polja
                uspesno = 0;
            }
           

            return uspesno;
        }
        private int ProveriRelacijuGrupe1(int scenarioID, PodaciIzvoza p)
        {
            int uspesno = 1;
            if (p.MestoSpustanjaPunogKontejnera == null || p.MestoSpustanjaPunogKontejnera < 1)
            {
                // Alarmiraj korisnika ili setuj boju polja
                uspesno = 0;
            }
            if(scenarioID == 26)
            {
                if (drumski == 0)
                {
                    if (p.PlaniranDatSpustanjaKontejnera == null)
                    {
                        uspesno = 0;
                    }
                }
                else if (drumski == 1)
                {
                    if (p.MestoPreuzimanjaPunogPraznog == null || p.MestoPreuzimanjaPunogPraznog < 1) 
                    {
                        uspesno = 0;
                    }
                }
            }

            return uspesno;
        }

        private int ProveriRelacijuGrupe2(int scenario, PodaciIzvoza p)
        {
            int uspesno = 1;
            if (p.MestoSpustanjaPunogKontejnera == null || p.MestoSpustanjaPunogKontejnera < 1) 
            {
                // Alarmiraj korisnika 
                uspesno = 0;
            }

            if (p.MestoPreuzimanjaPunogPraznog == null || p.MestoPreuzimanjaPunogPraznog < 1) 
            {
                uspesno = 0;
            }

            if ((scenario == 7 || scenario == 23))
            {
                if (drumski == 0)
                {
                    if (p.PlaniraniDtPreuzimanja == null)
                    {
                        uspesno = 0;
                    }

                    if (p.PlaniranDatSpustanjaKontejnera == null)
                    {
                        uspesno = 0;
                    }
                }
                else if (drumski == 1)
                {
                    if (p.MestoUtovaraKontejnera == null || p.MestoUtovaraKontejnera < 1) 
                    {
                        uspesno = 0;
                    }


                    //if (cboAdresaUtovaraKontejnera2.SelectedIndex < 0)
                    //if (cboAdresaUtovaraKontejnera2.SelectedValue == null || !int.TryParse(cboAdresaUtovaraKontejnera2.SelectedValue.ToString(), out int val) || val <= 0 || string.IsNullOrWhiteSpace(cboAdresaUtovaraKontejnera2.Text))
                    //{
                    //    if (string.IsNullOrWhiteSpace(cboAdresaUtovaraKontejnera2.Text))
                    //    {
                    //        errorProvider1.SetError(cboAdresaUtovaraKontejnera2, "Morate izabrati neku vrednost!");
                    //        uspesno = false;
                    //    }
                    //}

                    //if (cboKontaktUtovaraKontejnera2.SelectedIndex < 0)
                    if (p.KontaktOUtovaraKontejnera == null )
                    {
                        uspesno = 0;
                    }
                    if (p.PlaniranDatUtovaraKontejnera == null)
                    {
                        uspesno = 0;
                    }
                }
            }
            return uspesno;
        }

        private int ProveriRelacijuGrupe3(int scenario, PodaciIzvoza p)
        {
            int uspesno = 1;
            if (p.MestoSpustanjaPunogKontejnera == null || p.MestoSpustanjaPunogKontejnera < 1)
            {
                // Alarmiraj korisnika 
                uspesno = 0;
            }

            if (p.PlaniranDatSpustanjaKontejnera == null)
            {
                uspesno = 0;
            }

            if (p.MestoPreuzimanjaPunogPraznog == null || p.MestoPreuzimanjaPunogPraznog < 1) 
            {
                uspesno = 0;
            }
            if (p.PlaniraniDtPreuzimanja == null)
            {
                uspesno = 0;
            }
            if (scenario == 8 && drumski == 0) //III
            {
                if (p.MestoUtovaraKontejnera == null || p.MestoUtovaraKontejnera < 1) 
                {
                    uspesno = 0;
                }
                //if (cboAdresaUtovaraKontejnera3.SelectedIndex < 0)
                //if (cboAdresaUtovaraKontejnera3.SelectedValue == null || !int.TryParse(cboAdresaUtovaraKontejnera3.SelectedValue.ToString(), out int val1) || val1 <= 0 || string.IsNullOrWhiteSpace(cboAdresaUtovaraKontejnera3.Text))
                //{

                //    errorProvider1.SetError(cboAdresaUtovaraKontejnera3, "Morate izabrati neku vrednost!");
                //    uspesno = false;

                //}
                //if (cboKontaktUtovaraKontejnera3.SelectedIndex < 0)
                if (p.KontaktOUtovaraKontejnera == null)
                {
                    uspesno = 0;
                }
                if (p.MestoIstovaraCerade == null || p.MestoIstovaraCerade < 1)
                {
                    // Alarmiraj korisnika
                    uspesno = 0;
                }

                //if (cboAdresaIstovaraCerade3.SelectedIndex < 0)
                //if (cboAdresaIstovaraCerade3.SelectedValue == null || !int.TryParse(cboAdresaIstovaraCerade3.SelectedValue.ToString(), out int val2) || val2 <= 0 || string.IsNullOrWhiteSpace(cboAdresaIstovaraCerade3.Text))
                //{
                //    errorProvider1.SetError(cboAdresaIstovaraCerade3, "Morate izabrati neku vrednost!");
                //    uspesno = false;

                //}
                if (p.KontaktOIstovaraCerade == null)
                {
                    uspesno = 0;
                }
               

            }
            if (((scenario == 8 || scenario == 24) && drumski == 1) || (scenario == 24 && drumski == 0))
            {
                if (!(scenario == 24 && drumski == 0))
                {
                    if (p.MestoUtovaraCerade == null || p.MestoUtovaraCerade < 1)
                    {
                        uspesno = 0;
                    }

                    //if (cboAdresaUtovaraCerade3.SelectedValue == null || !int.TryParse(cboAdresaUtovaraCerade3.SelectedValue.ToString(), out int val2) || val2 <= 0 || string.IsNullOrWhiteSpace(cboAdresaUtovaraCerade3.Text))
                    //{
                    //    errorProvider1.SetError(cboAdresaUtovaraCerade3, "Morate izabrati neku vrednost!");
                    //    uspesno = false;

                    //}
                    if (p.KontaktOUtovaraCerade == null)
                    {
                        uspesno = 0;
                    }
                }

                if (p.MestoIstovaraCerade == null || p.MestoIstovaraCerade < 1)
                {
                    uspesno = 0;
                }

                //if (cboAdresaIstovaraCerade3.SelectedValue == null || !int.TryParse(cboAdresaIstovaraCerade3.SelectedValue.ToString(), out int val5) || val5 <= 0 || string.IsNullOrWhiteSpace(cboAdresaIstovaraCerade3.Text))
                //{
                //    errorProvider1.SetError(cboAdresaIstovaraCerade3, "Morate izabrati neku vrednost!");
                //    uspesno = false;

                //}
                if (p.KontaktOIstovaraCerade == null)
                {
                    uspesno = 0;
                }

                if (p.MestoUtovaraKontejnera == null || p.MestoUtovaraKontejnera < 1) 
                {
                    uspesno = 0;
                }

                //if (cboAdresaUtovaraKontejnera3.SelectedValue == null || !int.TryParse(cboAdresaUtovaraKontejnera3.SelectedValue.ToString(), out int val4) || val4 <= 0 || string.IsNullOrWhiteSpace(cboAdresaUtovaraKontejnera3.Text))
                //{
                //    errorProvider1.SetError(cboAdresaUtovaraKontejnera3, "Morate izabrati neku vrednost!");
                //    uspesno = false;

                //}
                if (p.KontaktOUtovaraKontejnera == null)
                {
                    uspesno = 0;
                }
                
            }
            return uspesno;
        }


        private int ProveriRelacijuGrupe4(int scenario, PodaciIzvoza p)
        {
           int uspesno = 1;
            if ((scenario == 9 || scenario == 25))
            {

                if (p.MestoUtovaraCerade == null || p.MestoUtovaraCerade < 1) 
                {
                    uspesno = 0;
                }

                if (p.MestoIstovaraCerade == null || p.MestoIstovaraCerade < 1) 
                {
                    uspesno = 0;
                }




                //if (cboAdresaIstovaraCerade4.SelectedValue == null || !int.TryParse(cboAdresaIstovaraCerade4.SelectedValue.ToString(), out int val) || val <= 0 || string.IsNullOrWhiteSpace(cboAdresaIstovaraCerade4.Text))
                //{

                //    errorProvider1.SetError(cboAdresaIstovaraCerade4, "Morate izabrati neku vrednost!");
                //    uspesno = false;

                //}

                if (p.KontaktOIstovaraCerade == null)
                {
                    uspesno = 0;
                }
                
                if (drumski == 0)
                {
                    //if (cboKontaktUtovaraCerade4.SelectedValue == null || !int.TryParse(cboKontaktUtovaraCerade4.SelectedValue.ToString(), out int val2) || val2 <= 0 || string.IsNullOrWhiteSpace(cboKontaktUtovaraCerade4.Text))
                    //{

                    //        errorProvider1.SetError(cboKontaktUtovaraCerade4, "Morate izabrati neku vrednost!");
                    //        uspesno = false;

                    //}
                    if (p.PlaniraniDatumUtovaraCerade == null)
                    {
                        uspesno = 0;
                    }


                    if (scenario == 9)
                    {
                        //if (cboAdresaUtovaraCerade4.SelectedValue == null || !int.TryParse(cboAdresaUtovaraCerade4.SelectedValue.ToString(), out int val4) || val4 <= 0 || string.IsNullOrWhiteSpace(cboAdresaUtovaraCerade4.Text))
                        //{

                        //    errorProvider1.SetError(cboAdresaUtovaraCerade4, "Morate izabrati neku vrednost!");
                        //    uspesno = false;

                        //}

                    }
                }
                else if (drumski == 1)
                {
                    //if (cboAdresaUtovaraCerade4.SelectedValue == null || !int.TryParse(cboAdresaUtovaraCerade4.SelectedValue.ToString(), out int val3) || val3 <= 0 || string.IsNullOrWhiteSpace(cboAdresaUtovaraCerade4.Text))
                    //{

                    //    errorProvider1.SetError(cboAdresaUtovaraCerade4, "Morate izabrati neku vrednost!");
                    //    uspesno = false;

                    //}

                    if (p.KontaktOUtovaraCerade == null)
                    {
                        uspesno = 0;
                    }
                    

                }
            }
            return uspesno;
        }

        private int ProveriCarinsko( PodaciIzvoza p)
        {
            int uspesno = 1;
            //if (p.CarinskiPostupakUnutrasnji == null )
            //{   
            //    uspesno = 0;
            //}
            if (p.CarinskiPostupakUnutrasnji == 0 || p.CarinskiPostupakUnutrasnji == null)
            {
                bescarinski = 1;
            }
            else
            {
                bescarinski = 0;
            }

            if ((p.MestoCarinjenja == null || p.MestoCarinjenja < 1) && p.CarinskiPostupakUnutrasnji > 0)
            {
                uspesno = 0;
            }
            if ((p.Spedicija == null || p.Spedicija < 1) && p.CarinskiPostupakUnutrasnji > 0)
            {
                uspesno = 0;
            }
            if ((p.OdredisnaCarinarnica == null || p.OdredisnaCarinarnica < 1) && p.CarinskiPostupakUnutrasnji > 0)
            {
               uspesno = 0;
            }
            if ((p.SpediterOdredisna == null || p.SpediterOdredisna < 1) && p.CarinskiPostupakUnutrasnji > 0)
            {
                uspesno = 0;
            }          

            return uspesno;
        }
        private int relacijaPopunjena = 1;   //uspesno 0-neuspesno
        private int carinskoPopunjeno = 1;   //uspesno 0-neuspesno
        private int brodarPopunjeno = 1;   //uspesno 0-neuspesno
        private int brojKontejneraPopunjeno = 1;   //uspesno 0-neuspesno
        private void ProveriPodatkeDaLiSuPripreljeni(int KontejnerID)
        {
            var podaci = VratiPodatkeIzvoza(KontejnerID);


            if (podaci == null) return; // Nema podataka
                                        //Proveri Carinsko
            carinskoPopunjeno = ProveriCarinsko(podaci);

            if (bescarinski == 1 && !pitanBescarinski)   // pita se jednom po kliku, ne za svaki kontejner
            {
                pitanBescarinski = true;
                DialogResult rezultat = MessageBox.Show(
                    "Izabrali ste bescarinski postupak. Da li želite da nastavite kao bescarinski postupak? \n\n(Kliknite 'No' ako želite da se vratite i popunite podatke)",
                    "Obaveštenje o postupku",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                );

                if (rezultat == DialogResult.No)
                {
                    // Korisnik želi da popuni podatke -> izlazimo iz cele metode
                    vratiNaDopunuPodataka = 1;
                    return;
                }  
            }

            // proveri brodara
            if (podaci.Brodar == null || podaci.Brodar < 1)
            {
                brodarPopunjeno = 0;
            }
            else
            {
                brodarPopunjeno = 1;
            }

            //Proveri relacije
            switch (scenarioID)
                {
                    // GRUPA I
                    case 13: // Scenario I
                             // Podesi šta treba za čist I
                        relacijaPopunjena = ProveriRelacijuGrupe1(scenarioID, podaci);
                        brojKontejneraPopunjeno  = ProveriBrojKontejnera ( podaci);
                    break;
                    case 26: // Scenario I-L
                        relacijaPopunjena = ProveriRelacijuGrupe1(scenarioID, podaci);
                    brojKontejneraPopunjeno = ProveriBrojKontejnera(podaci);
                    break;
                    // GRUPA II
                    case 7: // Scenario II
                            // Specifičnosti za II
                        relacijaPopunjena = ProveriRelacijuGrupe2(scenarioID, podaci);
                        brojKontejneraPopunjeno = ProveriBrojKontejnera(podaci);
                    break;
                    case 23: // Scenario I-L
                             //  AktivirajLukaPolja();
                        relacijaPopunjena = ProveriRelacijuGrupe2(scenarioID, podaci);
                        brojKontejneraPopunjeno = ProveriBrojKontejnera(podaci);
                    break;

                    // GRUPA III
                    case 8: // Scenario II
                            // Specifičnosti za II
                        relacijaPopunjena = ProveriRelacijuGrupe3(scenarioID, podaci);
                        brojKontejneraPopunjeno = ProveriBrojKontejnera(podaci);
                    break;
                    case 24: // Scenario I-L
                             //  AktivirajLukaPolja();
                        relacijaPopunjena = ProveriRelacijuGrupe3(scenarioID, podaci);
                        brojKontejneraPopunjeno = ProveriBrojKontejnera(podaci);
                    break;
                    // GRUPA IV
                    case 9: // Scenario II
                            // Specifičnosti za II
                        relacijaPopunjena = ProveriRelacijuGrupe4(scenarioID, podaci);
                    break;
                    case 25: // Scenario I-L
                             //  AktivirajLukaPolja();
                        relacijaPopunjena = ProveriRelacijuGrupe4(scenarioID, podaci);
                    break;


                    default:
                        // Neki default ako ID nije prepoznat
                        break;

                }
        }

        bool pitanBescarinski;

        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                InsertIzvozKonacna ins = new InsertIzvozKonacna();

                // IZV-05: zastavice se vraćaju na početku svakog klika (ranije je posle „No“ dugme prestajalo da radi),
                // svi kontejneri se proveravaju PRE ijednog prenosa, a bez kontejnera nema ni radnih naloga
                bescarinski = 0;
                vratiNaDopunuPodataka = 0;
                pitanBescarinski = false;
                var kontejneri = new List<int>();
                bool validacijaRedovaGrida = true;
                foreach (DataGridViewRow r in dataGridView1.Rows)
                {
                    int idK;
                    if (!r.IsNewRow && r.Cells[0].Value != null && int.TryParse(r.Cells[0].Value.ToString(), out idK))
                        kontejneri.Add(idK);
                    if (!ValidacijaGrida(r, false))
                        validacijaRedovaGrida = false;
                }
                if (kontejneri.Count == 0)
                {
                    MessageBox.Show("Nema kontejnera. Prvo sačuvajte grupu (Sačuvaj).");
                    return;
                }

                potrebnaValidacijaPriSnimanju = 1;
                if(!ValidacijaSaIkonama())
                {
                    MessageBox.Show("Molimo popunite označena polja.");
                    return;
                }
                dataGridView1.EndEdit();
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    // if (row.Selected)
                    // {

                    if (!ValidacijaGrida(row, false))
                        return;
                }


                foreach (int kontejnerZaProveru in kontejneri)
                {
                    // if (row.Selected)
                    // {
                    relacijaPopunjena = 1;          // za scenarije bez provere relacije / broja kontejnera
                    brojKontejneraPopunjeno = 1;    // ne sme ostati vrednost prethodnog kontejnera
                    ProveriPodatkeDaLiSuPripreljeni(kontejnerZaProveru);

                    // koristimo samo ako je carinski postupak izabran kao / a korisnik se izjasnio da zeli ipak da popuni podatke
                    if (vratiNaDopunuPodataka == 1)
                    {
                        return;
                    }
                    //List<string> nedostaje = new List<string>();

                    //bool faliBrodar;

                    //if (brodarPopunjeno == 0)
                    //{
                    //    faliBrodar = true;  // Nije popunjeno
                    //}
                    //else
                    //{
                    //    faliBrodar = false; // Popunjeno je
                    //}
                    //bool faliKontejner;
                    //if (brojKontejneraPopunjeno == 0)
                    //{
                    //    faliKontejner = true;  // Nije popunjeno
                    //}
                    //else
                    //{
                    //    faliKontejner = false; // Popunjeno je
                    //}

                    //if (relacijaPopunjena == 0)
                    //    nedostaje.Add("relacijama");

                    //if (carinskoPopunjeno == 0)
                    //    nedostaje.Add("carinskom postupku");


                    ////if (nedostaje.Count > 0)
                    ////{
                    ////    // String.Join će spojiti elemente liste sa " i " samo ako ih ima više
                    ////    string detalji = string.Join(" i ", nedostaje);

                    ////    MessageBox.Show($"Nije moguće formirati komercijalni nalog, jer nisu popunjena obavezna polja u {detalji}!");
                    ////    return;
                    ////}
                    //if (faliBrodar || nedostaje.Count > 0)
                    //{
                    //    string poruka = "Nije moguće formirati komercijalni nalog, jer ";

                    //    // 1. Deo za grupe polja (relacije, carinsko)
                    //    if (nedostaje.Count > 0)
                    //    {
                    //        string spisakGrupa = string.Join(" i ", nedostaje);
                    //        poruka += $"nisu popunjena obavezna polja u {spisakGrupa}";
                    //    }

                    //    // 2. Veznik "i" ako fali i jedno i drugo
                    //    if (nedostaje.Count > 0 && faliBrodar)
                    //    {
                    //        poruka += " i ";
                    //    }

                    //    // 3. Deo za pojedinačno polje (Brodar)
                    //    if (faliBrodar)
                    //    {
                    //        poruka += "nije popunjeno polje Brodar";
                    //    }

                    //    poruka += "!";
                    //    MessageBox.Show(poruka);
                    //    return;
                    //}

                    List<string> nedostajeGrupe = new List<string>();
                    List<string> nedostajePolja = new List<string>();


                if (vratiNaDopunuPodataka == 1)
                {
                    return;
                }
                // 1. Provera grupa (množina)
                if (relacijaPopunjena == 0)
                    nedostajeGrupe.Add("relacijama");

                    if (carinskoPopunjeno == 0)
                        nedostajeGrupe.Add("carinskom postupku");

                    // 2. Provera pojedinačnih polja (jednina)
                    if (brodarPopunjeno == 0)
                        nedostajePolja.Add("Brodar");

                    if (brojKontejneraPopunjeno == 0)
                        nedostajePolja.Add("Broj kontejnera");

                    // 3. Formiranje poruke ako bilo šta fali
                    if (nedostajeGrupe.Count > 0 || nedostajePolja.Count > 0)
                    {
                        string poruka = "Nije moguće formirati komercijalni nalog, jer ";

                        // Deo za grupe (relacije, carinsko)
                        if (nedostajeGrupe.Count > 0)
                        {
                            string spisakGrupa = string.Join(" i ", nedostajeGrupe);
                            poruka += $"nisu popunjena obavezna polja u {spisakGrupa}";
                        }

                        // Veznik "i" između grupa i pojedinačnih polja
                        if (nedostajeGrupe.Count > 0 && nedostajePolja.Count > 0)
                        {
                            poruka += " i ";
                        }

                        // Deo za pojedinačna polja (Brodar, Broj kontejnera)
                        if (nedostajePolja.Count > 0)
                        {
                            string spisakPolja = string.Join(" i ", nedostajePolja);
                            string glagol = nedostajePolja.Count > 1 ? "nisu popunjena polja" : "nije popunjeno polje";
                            poruka += $"{glagol} {spisakPolja}";
                        }

                        poruka += " (kontejner ID " + kontejnerZaProveru + "). Ništa nije preneto u plan.";
                        MessageBox.Show(poruka);
                        return;
                    }
                }

                // svi kontejneri su ispravni: tek sada se prenose
                // LI-02: prenos cele grupe i oba interna naloga su jedna transakcija; log se piše tek posle uspešnog upisa
                string kor = Sifarnici.frmLogovanje.user;
                Uvoz.InsertRadniNalogInterni rn = new Uvoz.InsertRadniNalogInterni();
                using (SqlConnection conn = new SqlConnection(Sifarnici.frmLogovanje.connectionString))
                {
                    conn.Open();
                    using (SqlTransaction tr = conn.BeginTransaction())
                    {
                        foreach (int kontejnerID in kontejneri)
                            ins.PrenesiUPlanUtovaraIzvoz(tr, kontejnerID, Convert.ToInt32(40));
                        rn.InsRadniNalogInterniIzvoz(tr, Convert.ToInt32(2), Convert.ToInt32(4), Convert.ToDateTime(DateTime.Now), new DateTime(1900, 1, 1), " ", Convert.ToInt32(0), "PlanUtovaraIZ", Convert.ToInt32(40), kor, " ");
                        rn.InsRadniNalogInterniIzvozDodatne(tr, Convert.ToInt32(2), Convert.ToInt32(4), Convert.ToDateTime(DateTime.Now), new DateTime(1900, 1, 1), " ", Convert.ToInt32(0), "PlanUtovaraIZ", Convert.ToInt32(40), kor, " ");
                        tr.Commit();
                    }
                }
                foreach (int kontejnerID in kontejneri)
                    upisiLogKontejnera(kontejnerID, false);

                MessageBox.Show("Uspešno kreiran komercijalni nalog!");
                button2.Enabled = false;
                // Izvoz.frmFormiranjePlanaIzvoz fpi = new Izvoz.frmFormiranjePlanaIzvoz();
                // fpi.Show();

            }
            catch (Exception ex)
            {
                MessageBox.Show("Formiranje KN I faze nije završeno: " + ex.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void upisiLogKontejnera(int ID, bool izvrsi) // izvrsi je rezervisana da ako je drumski u trenutku kreiranja uluga upise log, onda je true
        {                                                    // dok kod dugmeta faza 1 treba da preskoci taj deo jer je vec kreiran log
            string poruka = "";
            DateTime? datum = null;
            InsertIzvoz ins = new InsertIzvoz();

            System.Data.DataTable dtPodaci = VratiPodatkeZaLog(ID);

            if (dtPodaci == null || dtPodaci.Rows.Count == 0)
            {
                return;
            }

            switch (scenarioID)
            {
                // GRUPA I/
                case 13:
                case 26:
                    if (izvrsi || drumski == 0)
                    {
                        foreach (System.Data.DataRow row in dtPodaci.Rows)
                        {
                           
                            DateTime? vreme1 = null;
                            DateTime? vreme2 = null;
                            string poruka1 = string.Empty;
                            string poruka2 = string.Empty;
                            string lokacija = string.Empty;
                            int drumski = Convert.ToInt32(row["Drumski"].ToString());
                            int kontejnerID = Convert.ToInt32(row["ID"].ToString());

                            if (drumski == 1)
                            {
                                poruka1 = "Očekivano vreme preuzimanja punog kontejnera";

                                // Čitanje lokacije
                                if (row["MestoPreuzimanjaKontejnera"] != DBNull.Value)
                                {
                                    lokacija = row["MestoPreuzimanjaKontejnera"].ToString();
                                }
                                if (row["DtPreuzimanjaPunog"] != DBNull.Value)
                                {
                                    vreme1 = Convert.ToDateTime(row["DtPreuzimanjaPunog"]);
                                }      
                            }
                            else
                            {
                                poruka1 = "Očekivano vreme spuštanja punog kontejnera";
                                poruka2 = "Novo očekivano vreme spuštanja punog kontejnera";
                                // Čitanje prvog vremena (SpustanjePunogPlaniraniDt)
                                if (row["SpustanjePunogPlaniraniDt"] != DBNull.Value)
                                {
                                    vreme1 = Convert.ToDateTime(row["SpustanjePunogPlaniraniDt"]);
                                }

                                // Čitanje novog vremena (SpustanjePunogNoviPlaniraniDt)
                                if (row["SpustanjePunogNoviPlaniraniDt"] != DBNull.Value)
                                {
                                    vreme2 = Convert.ToDateTime(row["SpustanjePunogNoviPlaniraniDt"]);
                                }

                                // Čitanje lokacije
                                if (row["MestoSpustanjaPunogKontejnera"] != DBNull.Value)
                                {
                                    lokacija = row["MestoSpustanjaPunogKontejnera"].ToString();
                                }

                            }

                            ins.InsertKontejnerLog(kontejnerID, poruka1, vreme1, lokacija, tKorisnik);

                            // 4. DRUGI INSERT
                            if (vreme2 != null && drumski == 0)
                                ins.InsertKontejnerLog(kontejnerID, poruka2, vreme2, lokacija, tKorisnik);
                        }
                    }
                    break;
                    //    case 26: // Scenario I-L
                    //        if (izvrsi)
                    //        {
                    //            foreach (System.Data.DataRow row in dtPodaci.Rows)
                    //            {

                    //                string poruka1 = "Očekivano vreme spuštanja punog kontejnera";

                    //                DateTime? vreme1 = null;
                    //                string lokacija = string.Empty;

                    //                int kontejnerID = Convert.ToInt32(row["ID"].ToString());
                    //                int drumski = Convert.ToInt32(row["Drumski"].ToString());
                    //                // Čitanje lokacije
                    //                if (row["MestoSpustanjaPunogKontejnera"] != DBNull.Value)
                    //                {
                    //                    lokacija = row["MestoSpustanjaPunogKontejnera"].ToString();
                    //                }

                    //                // Čitanje prvog vremena (SpustanjePunogPlaniraniDt)
                    //                if (row["SpustanjePunogPlaniraniDt"] != DBNull.Value)
                    //                {
                    //                    vreme1 = Convert.ToDateTime(row["SpustanjePunogPlaniraniDt"]);
                    //                }

                    //                // 3. PRVI INSERT (ako vreme postoji, ili šalješ null u metodu zavisno kako ti je definisana)
                    //                // Ako tvoja metoda InsertILog prima DateTime, a ne DateTime?, proveri da li je vreme1 != null pre poziva

                    //                ins.InsertKontejnerLog(kontejnerID, poruka1, vreme1, lokacija, tKorisnik);

                    //            }
                    //        }
                    //        break;
            }
        }

        private System.Data.DataTable VratiPodatkeZaLog(int ID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            System.Data.DataTable dt = new System.Data.DataTable();


            string idsZaUpit = string.Join(",", noviIDs);

            using (SqlConnection con = new SqlConnection(s_connection))
            {

                string query = $@"
                        SELECT i.ID, 
                        PlaniranDtSpustanjaPunog as SpustanjePunogNoviPlaniraniDt, 
		                PlaniraniDtSpustanjaKontejnera as SpustanjePunogPlaniraniDt,
                        LTRIM(RTRIM(mu.Naziv)) AS MestoSpustanjaPunogKontejnera,
                        LTRIM(RTRIM(mp.Naziv)) AS MestoPreuzimanjaKontejnera,
                        DtPreuzimanjaPunog,
                        IsNull(Drumski, 0) AS Drumski
                        FROM Izvoz i
                             LEFT JOIN MestaUtovara mu ON i.MestoPreuzimanja2 = mu.ID
                             LEFT JOIN MestaUtovara mp ON i.MestoPreuzimanja = mp.ID
                        WHERE i.ID = {ID}
                        UNION
                        SELECT i.ID, 
                        PlaniranDtSpustanjaPunog as SpustanjePunogNoviPlaniraniDt, 
		                PlaniraniDtSpustanjaKontejnera as SpustanjePunogPlaniraniDt,
                        LTRIM(RTRIM(mu.Naziv)) AS MestoSpustanjaPunogKontejnera,
                        LTRIM(RTRIM(mp.Naziv)) AS MestoPreuzimanjaKontejnera,
                        DtPreuzimanjaPunog,
                        IsNull(Drumski, 0) AS Drumski
                        FROM IzvozKonacna i
                             LEFT JOIN MestaUtovara mu ON i.MestoPreuzimanja2 = mu.ID
                             LEFT JOIN MestaUtovara mp ON i.MestoPreuzimanja = mp.ID
                        WHERE i.ID in ( {ID} )";

                SqlCommand cmd = new SqlCommand(query, con);

                try
                {
                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();

                    dt.Load(dr);

                    foreach (DataColumn col in dt.Columns)
                    {
                        Console.WriteLine("Kolona: " + col.ColumnName + " | Tip: " + col.DataType);
                    }
                    dr.Close();
                }
                catch (Exception ex)
                {

                }
            }

            return dt;


        }


        public class PrivremeniNHM
        {
            //public int PrivremeniID { get; set; } 
            public int IDNHM { get; set; }
            //public string Broj { get; set; }
            public string Naziv { get; set; }
        }

        public class PrivremeniNapomena
        {
            //public int PrivremeniID { get; set; } 
            public int IDNapomene { get; set; }
            //public string Broj { get; set; }
            public string Naziv { get; set; }
        }

        private void button3_Click(object sender, EventArgs e)
        {

            if (cbNapomenaPoz.SelectedValue == null) return;

            // Kreiramo novi objekat 

             PrivremeniNapomena  novaStavka = new PrivremeniNapomena
             {

                 IDNapomene = Convert.ToInt32(cbNapomenaPoz.SelectedValue),
                Naziv = cbNapomenaPoz.Text
            };

            // Dodajemo u listu
            privremenaListaNapomena.Add(novaStavka);
 


            //OsveziGridNHM();
            System.Data.DataTable dtPrivremeni = new System.Data.DataTable();
            dtPrivremeni.Columns.Add("IDNapomene");
            dtPrivremeni.Columns.Add("Naziv");

            foreach (var stavka in privremenaListaNapomena)
            {
                dtPrivremeni.Rows.Add(stavka.IDNapomene, stavka.Naziv);
            }
            //PPP
            OsveziGridNapomena(dtPrivremeni);



            /*
            InsertIzvozKonacna uvK = new InsertIzvozKonacna();

            uvK.InsIzvozNapomenePozicioniranja(Convert.ToInt32(txtID.Text), Convert.ToInt32(cbNapomenaPoz.SelectedValue), cbNapomenaPoz.Text);
            FillDG4();
            */
        }

        private void FillDG4()
        {
            var select = "select IzvozNapomenePozicioniranja.ID, IDNapomene, stNapomene from IzvozNapomenePozicioniranja " +
             "  where IzvozNapomenePozicioniranja.IdNadredjena = " + Convert.ToInt32(txtID.Text) + " order by IzvozNapomenePozicioniranja.ID desc ";
            SqlConnection conn = new SqlConnection(connection);
            var da = new SqlDataAdapter(select, conn);
            var ds = new DataSet();
            da.Fill(ds);
            dataGridView4.ReadOnly = true;
            dataGridView4.DataSource = ds.Tables[0];

            PodesiDatagridView(dataGridView4);

            //string value = dataGridView3.Rows[0].Cells[0].Value.ToString();
            DataGridViewColumn column = dataGridView4.Columns[0];
            dataGridView4.Columns[0].HeaderText = "ID";
            dataGridView4.Columns[0].Width = 20;

            DataGridViewColumn column2 = dataGridView4.Columns[1];
            dataGridView4.Columns[1].HeaderText = "NapomenaID";
            dataGridView4.Columns[1].Width = 20;

            DataGridViewColumn column3 = dataGridView4.Columns[2];
            dataGridView4.Columns[2].HeaderText = "Napomena";
            dataGridView4.Columns[2].Width = 160;

        }

        // LI-01: KN II faza traži potvrdu, javlja rezultat i ne može se ponoviti dok je forma otvorena
        private void button4_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Formirati komercijalni nalog II faze?", "KN II faza", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            string kor = Sifarnici.frmLogovanje.user;
            Uvoz.InsertRadniNalogInterni rn = new Uvoz.InsertRadniNalogInterni();
            try
            {
                rn.InsRadniNalogInterniIzvoz2(Convert.ToInt32(2), Convert.ToInt32(4), Convert.ToDateTime(DateTime.Now), new DateTime(1900, 1, 1), " ", Convert.ToInt32(0), "PlanUtovaraIZ", Convert.ToInt32(40), kor, " ");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Komercijalni nalog II faze nije formiran: " + ex.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            MessageBox.Show("Uspešno kreiran komercijalni nalog II faze!");
            button4.Enabled = false;
        }

        private void button5_Click(object sender, EventArgs e)
        {
            string Selektovani = "";
            if (dataGridView1.SelectedRows.Count > 0)
            {
                DataGridViewRow selectedRow = dataGridView1.SelectedRows[0];
                Selektovani = selectedRow.Cells[0].Value?.ToString();
                int selektovani = Convert.ToInt32(Selektovani);
                Saobracaj.NewMain.OtvoriIzForme(this, () => new frmIzvozPregledKontejneraDrumskeUsluge(0, selektovani));
            }
            else
            {
                // Poruka korisniku ako ništa nije kliknuo
                MessageBox.Show("Molimo vas da prvo selektujete ceo red u tabeli.", "Obaveštenje", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void cbo_TextUpdate(object sender, EventArgs e)
        {
            ComboBox cb = sender as ComboBox;
            if (cb == null) return;

            if (cb.DroppedDown)
            {
                // 1. Zapamti tačnu poziciju kursora i trenutno ukucan tekst
                int caretPosition = cb.SelectionStart;
                string typedText = cb.Text;

                // Ako je ComboBox automatski selektovao ceo/preostali tekst (SuggestAppend ponašanje)
                // uzimamo samo deo teksta do kursora koji je korisnik zaista ukucao
                if (cb.SelectionLength > 0 && caretPosition > 0 && caretPosition <= typedText.Length)
                {
                    typedText = typedText.Substring(0, caretPosition);
                }

                // 2. Zatvori veliki padajući meni
                cb.DroppedDown = false;

                // 3. Vrati samo ukucani tekst bez auto-completed dodatka
                cb.Text = typedText;

                // 4. Resetuj selekciju - postavi kursor na kraj bez plave selekcije (highlights)
                cb.SelectionStart = typedText.Length;
                cb.SelectionLength = 0;
            }
        }


      
    }


    public class PodaciIzvoza
    {
        public string OdlaznaMorskaLuka { get; set; }
        public int? MestoSpustanjaPunogKontejnera { get; set; }
        public DateTime? PlaniranDatSpustanjaKontejnera { get; set; }
        public DateTime? PlaniraniDtPreuzimanja { get; set; }
        public int? MestoPreuzimanjaPunogPraznog { get; set; }
        public DateTime? PlaniranDatUtovaraKontejnera { get; set; }
        
        public int? MestoUtovaraKontejnera { get; set; }
        public int? KontaktOUtovaraKontejnera { get; set; }
        public int? MestoUtovaraCerade { get; set; }
        public int? KontaktOUtovaraCerade { get; set; }
        public DateTime? PlaniraniDatumUtovaraCerade { get; set; }
        public int? MestoIstovaraCerade { get; set; }
        public int? KontaktOIstovaraCerade { get; set; }
        public DateTime? PlaniraniDatumIstovaraCerade { get; set; }
        public DateTime? RealizacijaDatUtovaraKontejnera { get; set; }
        public string DodatnaNapomenaDrumski { get; set; }
        public int? CarinskiPostupakUnutrasnji { get; set; }
        public int? MestoCarinjenja { get; set; }
        public int? Spedicija { get; set; }
        public string KontaktSpeditera { get; set; }
        public int? OdredisnaCarinarnica { get; set; }
        public int? SpediterOdredisna { get; set; }
        public string KontaktSpediteraOdredisna { get; set; }
        public int? Brodar { get; set; }
        public string BrojKontejnera { get; set; }

    }
}


