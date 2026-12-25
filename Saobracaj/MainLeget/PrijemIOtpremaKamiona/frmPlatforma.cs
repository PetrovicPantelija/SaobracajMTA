using GMap.NET.MapProviders;
using Microsoft.Office.Interop.Excel;
using Saobracaj.Dokumenta;
using Saobracaj.Drumski;
using Saobracaj.Izvoz;
using Saobracaj.MainLeget.Pretovari;
using Saobracaj.RadniNalozi;
using Saobracaj.Skladista_main;
using Saobracaj.Uvoz;
using Syncfusion.GridHelperClasses;
using Syncfusion.Grouping;
using Syncfusion.Windows.Forms;
using Syncfusion.Windows.Forms.Grid;
using Syncfusion.Windows.Forms.Grid.Grouping;
using Syncfusion.XlsIO.Implementation.XmlSerialization;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Security.Cryptography;
using System.Web.UI.WebControls;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    public partial class frmPlatforma : Form
    {
        string tKorisnik = Saobracaj.Sifarnici.frmLogovanje.user;
        private const string KljucKolona = "PrijemIOtpremaKamionaPlatforma";
        public frmPlatforma()
        {
            InitializeComponent();
            // Štampaj je bio vezan za button8_Click (samo osveži listu); izveštaj za platformu ne postoji, pa se dugme sakriva
            button6.Click -= button8_Click;
            button6.Visible = false;
            // Pregledac-zahtevi.md, zadatak 3: potvrda pregleda i dodatnih usluga ide kroz jedno dugme Pregledač
            button21.Text = "Pregledač";
            button2.Visible = false;
            ChangeTextBox();
            PrimeniSava();
        }

        private void button8_Click(object sender, EventArgs e)
        {
            VratiPodatke();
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
            var select = "";
            /*
                 select = "  select Distinct RadniNalogInterni.PlanID, UvozKonacna.BrojKontejnera, Scenario.Naziv, 'Uvozni' as OJ from RadniNalogInterni " +
               "  inner join UvozKonacna on RadniNalogInterni.BrojOsnov = UvozKonacna.ID inner join Scenario on UvozKonacna.Scenario = Scenario.ID " +
               "  where Uradjen not in (1, 2) " +
                " union " +
               "  select Distinct RadniNalogInterni.PlanID, IzvozKonacna.BrojKontejnera, Scenario.Naziv , 'Izvozni' as OJ  from RadniNalogInterni " +
               "  inner join IzvozKonacna on RadniNalogInterni.BrojOsnov = IzvozKonacna.ID " +
               "  inner   join Scenario on IzvozKonacna.Scenario = Scenario.ID " +
               "  where Uradjen not in (1, 2)";
            */

            select = "     SELECT RadniNalogInterni.[ID] as KomNalID, RadniNalogInterni.BrojOsnov as KontID," +
"  DatumPrijema as DatumPrijema, " +
"  CASE WHEN n1.StatusPrijema = 0 THEN '1-Najava' ELSE '2-Prijem' END as Status,  " +
"  REgBrKamiona, ImeVozaca, " +
"  n1.VremeDolaska as VremeDol,  " +
"  n1.[Datum] ,n1.[Korisnik] ,  RadniNalogInterniPotvrda.KapijaUlaz, RadniNalogInterniPotvrda.Pregledac," +
"  RadniNalogInterniPotvrda.Vaganje, ISNULL(ik.Vaganje, 0) as PotrebnoVaganje, RadniNalogInterniPotvrda.FazaUsluge, RadniNalogInterni.OJIzdavanja, " +

 "  (SELECT  STUFF((SELECT distinct   '/ ' + Cast(ts.BrojKontejnera as nvarchar(20)) " +
 "  FROM PrijemKontejneraVozStavke ts where n1.ID = ts.IDNadredjenog " +
"  FOR XML PATH('')), 1, 1, ''  ) As Skupljen)  " +
 "  as Kontejner , OrganizacioneJedinice.Naziv as Modul,  CASE WHEN n1.Poreklo = 0 THEN 'PLATFORMA' ELSE 'CIRADA' END as POREKLO, RadniNalogInterniPotvrda.Scenario " +
"  FROM[dbo].[PrijemKontejneraVoz] as n1 " +
"  inner join organizacioneJedinice on OrganizacioneJedinice.ID = n1.Modul " +
"  inner join PrijemKontejneraVozStavke on PrijemKontejneraVozStavke.IDNadredjenog = n1.ID " +
"  inner join RadniNalogInterni on RadniNalogInterni.ID = PrijemKontejneraVozStavke.NajavaID " +
"  left join IzvozKonacna ik on RadniNalogInterni.BrojOsnov = ik.ID and RadniNalogInterni.OJIzdavanja = 2 " +
"  inner join RadniNalogInterniPotvrda on RadniNalogInterni.ID = RadniNalogInterniPotvrda.IDNaloga " +
"  where Vozom = 0  and RadniNalogInterniPotvrda.Kamion = 0 and RadniNalogInterniPotvrda.FazaUsluge = 1  And KapijaUlaz < 2 and n1.Poreklo = 0 order by n1.ID desc";


            var s_connection = Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new DataSet();
            dataAdapter.Fill(ds);
            this.gridGroupingControl2.Table.Records.DeleteAll();

            gridGroupingControl2.DataSource = ds.Tables[0];

            this.gridGroupingControl2.TableDescriptor.VisibleColumns.Remove("Scenario");
            this.gridGroupingControl2.TableDescriptor.VisibleColumns.Remove("Vaganje");
            this.gridGroupingControl2.TableDescriptor.VisibleColumns.Remove("PotrebnoVaganje");
            this.gridGroupingControl2.TableDescriptor.VisibleColumns.Remove("FazaUsluge");
            this.gridGroupingControl2.TableDescriptor.VisibleColumns.Remove("OJIzdavanja");
            KoloneGrida.Primeni(gridGroupingControl2, KljucKolona);
            gridGroupingControl2.ShowGroupDropArea = true;

            foreach (GridColumnDescriptor column in this.gridGroupingControl2.TableDescriptor.Columns)
            {
                column.AllowFilter = true;
            }

            // Osveži ponovo puni tabelu, pa se boje redova ne dodaju dvaput
            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Clear();

            // 1. Deo: Scenario = 1 i Pregledac = 0
            GridConditionalFormatDescriptor gcfdPun1 = new GridConditionalFormatDescriptor();
            gcfdPun1.Appearance.AnyRecordFieldCell.BackColor = Color.Yellow;
            gcfdPun1.Appearance.AnyRecordFieldCell.TextColor = Color.Black;
            gcfdPun1.Expression = "[Scenario] = 1 AND [Pregledac] = 1";

            // 2. Deo: Scenario = 2 i Pregledac = 1
            GridConditionalFormatDescriptor gcfdPun2 = new GridConditionalFormatDescriptor();
            gcfdPun2.Appearance.AnyRecordFieldCell.BackColor = Color.Yellow;
            gcfdPun2.Appearance.AnyRecordFieldCell.TextColor = Color.Black;
            gcfdPun2.Expression = "[Scenario] = 2 AND [Pregledac] = 1";

            // Dodavanje u grid
            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Add(gcfdPun1);
            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Add(gcfdPun2);
            PoveziExcelFilter();
        }

        // Filter kao u Excel-u (ikonica u zaglavlju kolone). Grid pri svakom novom DataSource pravi kolone iznova,
        // pa se filter povezuje posle učitavanja; prethodno povezivanje se prvo uklanja da se ne gomila.
        private GridExcelFilter gridExcelFilter;

        private void PoveziExcelFilter()
        {
            if (gridExcelFilter != null)
                gridExcelFilter.UnWireGrid(this.gridGroupingControl2);

            // EnableDateFilter: za datumske kolone lista je drvo godina > mesec > dan
            gridExcelFilter = new GridExcelFilter();
            gridExcelFilter.EnableDateFilter = true;
            gridExcelFilter.WireGrid(this.gridGroupingControl2);
        }

        private void gridGroupingControl2_TableControlCellClick(object sender, GridTableControlCellClickEventArgs e)
        {
            try
            {


                // ČISTO REŠENJE: Sinhronizacija i čišćenje selekcije
                if (gridGroupingControl2.Table.CurrentRecord != null)
                {
                    // 1. Prvo čistimo sve stare redove da se ne bi gomilali u memoriji!
                    gridGroupingControl2.Table.SelectedRecords.Clear();

                    // 2. Dodajemo isključivo i samo ovaj trenutno kliknuti red
                    gridGroupingControl2.Table.SelectedRecords.Add(gridGroupingControl2.Table.CurrentRecord);
                }

            }
            catch (Exception ex) { }
        }
        // RN4 je vezan za zaglavlje prijema (PrijemKontejneraVoz.ID), ne za stavku
        int VratiPrijemnicu(int KomNalID)
        {
            int PrijemID = 0;
            var s_connection = Sifarnici.frmLogovanje.connectionString;
            using (SqlConnection con = new SqlConnection(s_connection))
            using (SqlCommand cmd = new SqlCommand("Select top 1 IDNadredjenog from PrijemKontejneraVozStavke where NajavaID = @NajavaID order by ID desc", con))
            {
                cmd.Parameters.AddWithValue("@NajavaID", KomNalID);
                con.Open();
                object o = cmd.ExecuteScalar();
                if (o != null && o != DBNull.Value)
                {
                    PrijemID = Convert.ToInt32(o);
                }
            }
            return PrijemID;
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (this.gridGroupingControl2.Table.SelectedRecords.Count == 0)
            {
                MessageBox.Show("Izaberite nalog u tabeli.");
                return;
            }

            var rec = this.gridGroupingControl2.Table.SelectedRecords[0].Record;
            int komNalID = Convert.ToInt32(rec.GetValue("KomNalID").ToString());
            int PrijemID = VratiPrijemnicu(komNalID);
            if (PrijemID == 0)
            {
                MessageBox.Show("Za nalog " + komNalID + " nije pronađen prijem kamionom.");
                return;
            }

            // RN4 za uvoz (OJ 1) dodela prikazuje kao tip 22, za izvoz kao tip 2
            int tipRN = Convert.ToString(rec.GetValue("OJIzdavanja")) == "1" ? 22 : 2;
            Saobracaj.RadniNalozi.frmDodelaSkladista ds = new frmDodelaSkladista(PrijemID.ToString(), tipRN);
            ds.ShowDialog();

            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Da li je skladište dodeljeno? Posle potvrde kamion se pušta.", "Radni nalog kalmar"))
            {
                return;
            }

            RadniNalozi.InsertRN ir = new InsertRN();
            ir.UpdRNPrijemPlatformeKamPusti(komNalID);
            UpisiLog(komNalID, "KALMARISTA");
            VratiPodatke();
        }

        private void frmPlatforma_Load(object sender, EventArgs e)
        {
            var meni = KoloneGrida.Ukljuci(gridGroupingControl2, KljucKolona);
            // Tabela se puni pri otvaranju, ne tek na Refresh
            try
            {
                VratiPodatke();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nalozi nisu učitani: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button9_Click(object sender, EventArgs e)
        {
            foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
            {
                // frmPrijemKamionaDetalji čita samo IzvozKonacna; za uvozni nalog bi prikazala tuđi kontejner
                if (Convert.ToString(selectedRecord.Record.GetValue("OJIzdavanja")) != "2")
                {
                    MessageBox.Show("Pregled je dostupan samo za izvozne naloge. Nalog " + selectedRecord.Record.GetValue("KomNalID") + " nije izvozni.");
                    continue;
                }
                frmPrijemKamionaDetalji frm = new frmPrijemKamionaDetalji(Convert.ToInt32(selectedRecord.Record.GetValue("KontID").ToString()));
                frm.Show();
            }
        }

        // Potvrdi RN Vaga (ranije klik na Radni nalog Vaga); poziva je forma Vaga (frmPlatforma.Kapija.cs).
        // Vraća broj naloga za koje je vaganje aktivirano.
        private int AktivirajVaganje()
        {
            // use the selectedRecord variable and Convert.ToString to avoid NRE
            //if (gridGroupingControl2.Table.SelectedRecords.Count > 0)
            //{
            //    var rec = gridGroupingControl2.Table.SelectedRecords[0].Record;
            //    var bkontejnera = Convert.ToString(rec.GetValue("Kontejner"));
            //    var vozilo = Convert.ToString(rec.GetValue("REgBrKamiona")); // or "RegBrKamiona" if SQL fixed
            //    var vozac = Convert.ToString(rec.GetValue("ImeVozaca"));
            //    var kontId = Convert.ToInt32(rec.GetValue("KontID") ?? 0);
            //    var vag = new Vaganje(bkontejnera, kontId, vozilo, vozac);
            //    vag.Show();
            //}
            if (this.gridGroupingControl2.Table.SelectedRecords.Count == 0)
            {
                MessageBox.Show("Izaberite nalog u tabeli.");
                return 0;
            }

            int aktivirano = 0;
            foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
            {
                int uslugaPun = Convert.ToInt32(selectedRecord.Record.GetValue("KomNalID").ToString());
                // NULL (DBNull) ne obara klik: vrednost ostaje 0
                int vaganje, potrebnoVaganje;
                int.TryParse(Convert.ToString(selectedRecord.Record.GetValue("Vaganje")), out vaganje);
                int.TryParse(Convert.ToString(selectedRecord.Record.GetValue("PotrebnoVaganje")), out potrebnoVaganje);
                if (vaganje > 1)
                {
                    MessageBox.Show("Nalog za vaganje je već napravljen za nalog " + uslugaPun + ".");
                    continue;
                }

                // Vaganje nije naručeno na nalogu (IzvozKonacna.Vaganje <> 1): aktivira se samo uz potvrdu
                if (potrebnoVaganje != 1)
                {
                    if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Za nalog " + uslugaPun + " vaganje nije naručeno. Da li ipak želite da aktivirate uslugu vaganja?",
                        "Radni nalog Vaga"))
                    {
                        continue;
                    }
                }

                InsertPretovari ins = new InsertPretovari();
                ins.UpdateStatusUslugeVaganje(uslugaPun);
                aktivirano++;
            }

            if (aktivirano > 0)
            {
                MessageBox.Show("Usluga vaganja je uspešno aktivirana.");
                VratiPodatke();
            }
            return aktivirano;
        }

        // Potvrdi kapiju (ranije klik na Potvrdi kapiju); poziva je forma Kapija (frmPlatforma.Kapija.cs)
        private void PotvrdiKapiju()
        {
            foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
            {
                InsertRadniNalogInterni ir = new InsertRadniNalogInterni();
                ///menja na kapijaUlaz = 2
                ir.PromeniStatusKapija(Convert.ToInt32(selectedRecord.Record.GetValue("KomNalID").ToString()));

                int uslugaID = Convert.ToInt32(selectedRecord.Record.GetValue("KomNalID").ToString());
                UpisiLog(uslugaID, "POTVRDI");
            }
            MessageBox.Show("Uspešno potrdjena kapija!");
            // Osvežavanje liste, da drugi klik ne promeni status i ne upiše log ponovo
            VratiPodatke();
        }

        private void UpisiLog(int uslugaidID, string mestoPoziva)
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
                
                case 13: // GRUPA I
                case 26: // Scenario I-L
                    string poruka1 = "Kamion je na kapiji";
                    string poruka2 = "Izvršen je pregled kontejnera";
                    string poruka3 = "Potvrđeno je spuštanje punog kontejnera";

                    DateTime? vreme1 = null;
                    DateTime? vreme2 = null;
                    DateTime? vreme3 = null;
                    string lokacija = string.Empty;

                    int kontejnerID = Convert.ToInt32(dtPodaci.Rows[0]["ID"].ToString());

                    // Čitanje lokacije
                    if (dtPodaci.Rows[0]["MestoSpustanjaPunogKontejnera"] != DBNull.Value)
                    {
                        lokacija = dtPodaci.Rows[0]["MestoSpustanjaPunogKontejnera"].ToString();
                    }
                    
                    
                    // Datum dolaska kamiona na kapiju
                    if (dtPodaci.Rows[0]["DatumDolaska"] != DBNull.Value)
                    {
                        vreme1 = Convert.ToDateTime(dtPodaci.Rows[0]["DatumDolaska"]);
                    }

                    if (dtPodaci.Rows[0]["VizuelniDatumReal"] != DBNull.Value)
                    {
                        vreme2 = Convert.ToDateTime(dtPodaci.Rows[0]["VizuelniDatumReal"]);
                    }
                    if (dtPodaci.Rows[0]["DatumRealizacije"] != DBNull.Value)
                    {
                        vreme3 = Convert.ToDateTime(dtPodaci.Rows[0]["DatumRealizacije"]);
                    }
                    
                    if (mestoPoziva == "POTVRDI")
                    {
                        ink.InsertKontejnerLog(kontejnerID, poruka1, vreme1, lokacija, tKorisnik);
                        ink.InsertKontejnerLog(kontejnerID, poruka2, vreme2, lokacija, tKorisnik);
                    }
                    else if (mestoPoziva == "KALMARISTA")
                    {
                        ink.InsertKontejnerLog(kontejnerID, poruka3, vreme3, lokacija, tKorisnik);
                    }
                break;
                    
            
            }
            

        }

        private System.Data.DataTable VratiPodatkeZaLog(int? kontejnerID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            System.Data.DataTable dt = new System.Data.DataTable();


            using (SqlConnection con = new SqlConnection(s_connection))
            {

                // Jedan red: poslednji ulaz na kapiju i poslednji RN prijema platforme za nalog
                // (spoj sa Kapija i RNPrijemPlatforme može dati više redova, pa je Rows[0] bio proizvoljan)
                string query = @"SELECT TOP 1 i.ID, i.Scenario,
                        LTRIM(RTRIM(mu.Naziv)) AS MestoSpustanjaPunogKontejnera,
                        ka.DatumDolaska, rnpf.VizuelniDatumReal, rnpf.DatumRealizacije
                        FROM IzvozKonacna i
                             LEFT JOIN MestaUtovara mu ON i.MestoPreuzimanja2 = mu.ID
                             LEFT JOIN RadniNalogInterni rni on rni.BrojOsnov =  i.ID
                             LEFT JOIN Kapija ka on ka.NalogID =  rni.ID
                             LEFT JOIN RNPrijemPlatforme rnpf on rnpf.NalogID = rni.ID
                        WHERE rni.OJIzdavanja = 2 AND rni.ID = @NalogID
                        ORDER BY ka.ID DESC, rnpf.ID DESC";

                SqlCommand cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@NalogID", (object)kontejnerID ?? DBNull.Value);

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
                    MessageBox.Show("Upis u istoriju kontejnera nije uspeo: " + ex.Message, "Upozorenje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }

            return dt;


        }


        private void button1_Click(object sender, EventArgs e)
        {
            foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
            {
                InsertRadniNalogInterni ir = new InsertRadniNalogInterni();
                ir.PromeniStatusPregledac(Convert.ToInt32(selectedRecord.Record.GetValue("KomNalID").ToString()));

            }
            VratiPodatke();
        }

        // Pregledač (Pregledac-zahtevi.md, zadatak 3): nepravilnosti, CIR i dodatne usluge izabranog kontejnera
        private void button21_Click(object sender, EventArgs e)
        {
            if (this.gridGroupingControl2.Table.SelectedRecords.Count == 0)
            {
                MessageBox.Show("Izaberite nalog u tabeli.");
                return;
            }

            var rec = this.gridGroupingControl2.Table.SelectedRecords[0].Record;
            // KontID je IzvozKonacna.ID samo za izvozne naloge
            if (Convert.ToString(rec.GetValue("OJIzdavanja")) != "2")
            {
                MessageBox.Show("Pregledač je dostupan samo za izvozne naloge. Nalog " + rec.GetValue("KomNalID") + " nije izvozni.");
                return;
            }

            int kontID, komNalID;
            if (!int.TryParse(Convert.ToString(rec.GetValue("KontID")), out kontID) || kontID <= 0
                || !int.TryParse(Convert.ToString(rec.GetValue("KomNalID")), out komNalID))
            {
                MessageBox.Show("Za izabrani nalog nije pronađen kontejner.");
                return;
            }

            using (var frm = new frmPregledacPlatforma(kontID, komNalID))
            {
                if (frm.ShowDialog(this) == DialogResult.OK)
                    VratiPodatke();
            }
        }
    }
}
