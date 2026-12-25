using Microsoft.Office.Interop.Excel;
using Saobracaj.Dokumenta;
using Saobracaj.Izvoz;
using Saobracaj.RadniNalozi;
using Saobracaj.Skladista_main;
using Saobracaj.Skladista_main.Dokumenta;
using Saobracaj.Uvoz;
using Syncfusion.GridHelperClasses;
using Syncfusion.Grouping;
using Syncfusion.Windows.Forms;
using Syncfusion.Windows.Forms.Grid;
using Syncfusion.Windows.Forms.Grid.Grouping;
using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Net;
using System.Security.Cryptography;
using System.Web.UI.WebControls;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    public partial class Pregledac : Form
    {
        private const string KljucKolona = "PrijemIOtpremaKamionaPregledac";
        public Pregledac()
        {
            InitializeComponent();
            ChangeTextBox();
            PrimeniSava();
        }

        private void button2_Click(object sender, EventArgs e)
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
            select RadniNalogInterni.ID as KomNalogID, 'Izvoz' as Izvor, 'DOLAZAK' as Smer,  KorisnikIzdao, IZvozKonacna.BrojKontejnera,
TipKontenjera.SkNaziv as VrstaKontejnera, 
(Select Top 1 Scenario.Naziv from Scenario where Scenario.ID = IzvozKonacna.Scenario) as SC, 
CASE Drumski  WHEN 0 THEN ' '  WHEN 1 THEN 'L'  END AS Drumski,   
CASE Cirada
 WHEN 0 THEN 'PLATFORMA'
WHEN 1 THEN 'CIRADA'
 END AS TipNaloga, 
 Vozilo, Vozac, BrojLK, BrojTelefona, PlaniranDtSpustanjaPunog as PlaniraniDatum, PlaniraniDtSpustanjaKontejnera as NoviDatum, GETDATE() as Datum, 
 BrojStavkePorudzbenice, KapijaUlaz from RadniNalogInterni
inner join RadniNalogInterniPotvrda on RadniNalogInterni.ID = RadniNalogInterniPotvrda.IDNaloga
inner join IzvozKonacna on IzvozKonacna.ID = RadniNalogInterni.BrojOsnov
inner join TipKontenjera on TipKontenjera.ID = IzvozKonacna.VrstaKontejnera
            */
            select = "    select RadniNalogInterni.ID as KomNalogID, RadniNalogInterniPotvrda.FazaUsluge,ProdajniNalogIzvozStavke.IDNAdredjenog as Porudz,'Izvoz' as Izvor, 'DOLAZAK' as Smer,  KorisnikIzdao, IZvozKonacna.OpisPosla, IZvozKonacna.BrojKontejnera, " +
" TipKontenjera.SkNaziv as VrstaKontejnera, " +
" (Select Top 1 Scenario.Naziv from Scenario where Scenario.ID = IzvozKonacna.Scenario) as SC,  " +
" CASE IzvozKonacna.Drumski  WHEN 0 THEN ' '  WHEN 1 THEN 'L'  END AS DrumskiIma,  " +
" CASE Cirada " +
" WHEN 1 THEN 'PLATFORMA' " +
" WHEN 2 THEN 'CIRADA' " +
" END AS TipNaloga, IzvozKonacna.ID AS IzvozID, " +
" Partnerji.PANaziv as Brodar, IzvozKonacna.Tara, p1.PaNaziv as VlasnikBrodskaPlomba, BrodskaPlomba as BrojBrodskePlombe, OstalePlombe , " +
" PlaniranDtSpustanjaPunog as PlaniraniDatum, PlaniraniDtSpustanjaKontejnera as NoviDatum, Kapija.DatumDolaska as KapijaDolazak, BrojStavkePorudzbenice, KapijaUlaz, RadniNalogInterniPotvrda.Scenario, " +
"RadniNalogInterni.IDManipulacijaJed, RadniNalogInterniPotvrda.Pregledac ,  RadniNalogInterniPotvrda.Kalmar" +
" from RadniNalogInterni " +
" inner join RadniNalogInterniPotvrda on RadniNalogInterni.ID = RadniNalogInterniPotvrda.IDNaloga " +
" inner join IzvozKonacna on IzvozKonacna.ID = RadniNalogInterni.BrojOsnov " +
            // LEFT JOIN: nalog bez porudžbenice, brodara ili vrste brodske plombe (npr. prazan kontejner, manipulacija 69) i dalje se vidi
" left join ProdajniNalogIzvozStavke on ProdajniNalogIzvozStavke.ID = IzvozKonacna.BrojStavkePorudzbenice " +
" inner join TipKontenjera on TipKontenjera.ID = IzvozKonacna.VrstaKontejnera " +
" left join Partnerji on PArtnerji.PaSifra = IzvozKonacna.Brodar " +
" left join Partnerji p1 on p1.PaSifra = IzvozKonacna.VrstaBrodskePlombe " +
            // Samo poslednji zapis na kapiji, da se red ne duplira kad nalog ima više ulaza
" outer apply (select top 1 k.DatumDolaska from Kapija k where k.NalogID = RadniNalogInterni.ID order by k.ID desc) Kapija " +
            /*" where  (KapijaUlaz = 0 or KapijaUlaz = 1) and Pregledac = 0 "; */
            "WHERE RadniNalogInterniPotvrda.FazaUsluge = 1 " +
            " AND ( " +
            //--Za sve standardne naloge (Scenario 1 i Druga faza Scenarija 2): Važi STARI uslov bez izmena
            " (/*(KapijaUlaz = 0 OR KapijaUlaz = 1)  AND */ RadniNalogInterni.IDManipulacijaJed <> 69 AND  RadniNalogInterniPotvrda.Pregledac = 0 )" +
            "  OR " +

           //Samo za Prvu fazu Scenarija 2 (ID manipulacije 69): Mora dodatno da sačekati Kalmara
           "(/*KapijaUlaz >= 1 AND */RadniNalogInterni.IDManipulacijaJed = 69  AND RadniNalogInterniPotvrda.Pregledac < 2 ) " +
   ")";


            var s_connection = Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new DataSet();
            dataAdapter.Fill(ds);
            this.gridGroupingControl2.Table.Records.DeleteAll();

            gridGroupingControl2.DataSource = ds.Tables[0];
            this.gridGroupingControl2.TableDescriptor.VisibleColumns.Remove("IzvozID");
            this.gridGroupingControl2.TableDescriptor.VisibleColumns.Remove("Scenario");
            this.gridGroupingControl2.TableDescriptor.VisibleColumns.Remove("IDManipulacijaJed");
            this.gridGroupingControl2.TableDescriptor.VisibleColumns.Remove("Pregledac");
            this.gridGroupingControl2.TableDescriptor.VisibleColumns.Remove("Kalmar");
            KoloneGrida.Primeni(gridGroupingControl2, KljucKolona);
            gridGroupingControl2.ShowGroupDropArea = true;
            this.gridGroupingControl2.TopLevelGroupOptions.ShowFilterBar = true;

            foreach (GridColumnDescriptor column in this.gridGroupingControl2.TableDescriptor.Columns)
            {
                column.AllowFilter = true;

            }




            //GridConditionalFormatDescriptor gcfd3 = new GridConditionalFormatDescriptor();
            //gcfd3.Appearance.AnyRecordFieldCell.BackColor = Color.Yellow;
            //gcfd3.Appearance.AnyRecordFieldCell.TextColor = Color.Black;

            //gcfd3.Expression = "[KapijaUlaz] = 1";
            //this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Add(gcfd3);

            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Clear();

            // 1a. Pun (70)
            GridConditionalFormatDescriptor gcfdPun70 = new GridConditionalFormatDescriptor();
            gcfdPun70.Appearance.AnyRecordFieldCell.BackColor = Color.Yellow;
            gcfdPun70.Appearance.AnyRecordFieldCell.TextColor = Color.Black;
            gcfdPun70.Expression = "[IDManipulacijaJed] = 70 AND [KapijaUlaz] = 1 AND [Pregledac] = 0";

            // 1b. Pun (71)
            GridConditionalFormatDescriptor gcfdPun71 = new GridConditionalFormatDescriptor();
            gcfdPun71.Appearance.AnyRecordFieldCell.BackColor = Color.Yellow;
            gcfdPun71.Appearance.AnyRecordFieldCell.TextColor = Color.Black;
            gcfdPun71.Expression = "[IDManipulacijaJed] = 71 AND [KapijaUlaz] = 1 AND [Pregledac] = 0";

            // 2. Prazan (69) scenario 2
            GridConditionalFormatDescriptor gcfdPrazan2 = new GridConditionalFormatDescriptor();
            gcfdPrazan2.Appearance.AnyRecordFieldCell.BackColor = Color.Yellow;
            gcfdPrazan2.Appearance.AnyRecordFieldCell.TextColor = Color.Black;
            gcfdPrazan2.Expression = "[IDManipulacijaJed] = 69 AND [KapijaUlaz] = 2 AND [Kalmar] = 1 AND [Pregledac] = 1 AND [Scenario] = 2";


            // 2. Prazan (69) scenario 1
            GridConditionalFormatDescriptor gcfdPrazan1 = new GridConditionalFormatDescriptor();
            gcfdPrazan1.Appearance.AnyRecordFieldCell.BackColor = Color.Yellow;
            gcfdPrazan1.Appearance.AnyRecordFieldCell.TextColor = Color.Black;
            gcfdPrazan1.Expression = "[IDManipulacijaJed] = 69 AND [KapijaUlaz] = 2 AND [Kalmar] = 1 AND [Pregledac] = 0 AND [Scenario] = 1";

            // Dodavanje pravila
            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Add(gcfdPun70);
            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Add(gcfdPun71);
            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Add(gcfdPrazan2);
            this.gridGroupingControl2.TableDescriptor.ConditionalFormats.Add(gcfdPrazan1);

            GridDynamicFilter dynamicFilter = new GridDynamicFilter();
            dynamicFilter.WireGrid(this.gridGroupingControl2);
        }

        int VratiBrojOsnov(int NajavaID)
        {
            int pom = 0;
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();

            SqlCommand cmd = new SqlCommand(" select BrojOsnov from RadniNalogInterni where ID = " + Convert.ToInt32(NajavaID), con);
            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {
                pom = Convert.ToInt32(dr["BrojOsnov"].ToString());

            }
            con.Close();

            return pom;


        }

        int VratiRN(int NajavaID, int Scenario, int fazaUsluge, int idManipulacija)
        {
            int pom = 0;
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();
            SqlCommand cmd = new SqlCommand();
            if (Scenario == 2 && fazaUsluge == 1 && idManipulacija == 69)
            {
                 cmd = new SqlCommand(" select ID from RNOtpremaPlatforme where NalogID = " + Convert.ToInt32(NajavaID), con);
            }
            else 
            {
                 cmd = new SqlCommand(" select ID from RNPrijemPlatforme where NalogID = " + Convert.ToInt32(NajavaID), con);
            }

               
            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {
               pom = Convert.ToInt32(dr["ID"].ToString());

            }
            con.Close();

            return pom;


        }
        private void button1_Click(object sender, EventArgs e)
        {
            string Kor = Sifarnici.frmLogovanje.user;


            InsertRN up = new InsertRN();

            if (this.gridGroupingControl2.Table.SelectedRecords.Count == 0)
            {
                MessageBox.Show("Izaberite nalog u tabeli.");
                return;
            }

            int potvrdjeno = 0;
            string bezRN = "";
            foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
            {
                int scenario = Convert.ToInt32(selectedRecord.Record.GetValue("Scenario"));
                int fazaUsluge = Convert.ToInt32(selectedRecord.Record.GetValue("FazaUsluge"));
                int idManipulacija = Convert.ToInt32(selectedRecord.Record.GetValue("IDManipulacijaJed"));
                string komNalogID = selectedRecord.Record.GetValue("KomNalogID").ToString();

                int BrojRN = VratiRN(Convert.ToInt32(komNalogID), scenario, fazaUsluge, idManipulacija);
                // Bez radnog naloga update ne menja ništa, pa se nalog prijavljuje umesto lažne potvrde
                if (BrojRN == 0)
                {
                    bezRN += (bezRN == "" ? "" : ", ") + komNalogID;
                    continue;
                }

                //   up.UpdateRN4UradjeneVizuelni(BrojRN, Kor);
                if (scenario == 2 && fazaUsluge == 1 && idManipulacija == 69)
                {
                    up.UpdateRN6UradjeneVizuelni(BrojRN, Kor);
                }
                else
                {
                    up.UpdateRN4UradjeneVizuelni(BrojRN, Kor);
                }
                potvrdjeno++;
            }

            if (bezRN != "")
            {
                MessageBox.Show("Za nalog(e) " + bezRN + " ne postoji radni nalog prijema/otpreme platforme, pa vizuelni pregled nije potvrđen.");
            }
            if (potvrdjeno > 0)
            {
                MessageBox.Show("Uspešno potvrđen vizuelni pregled!");
            }
            VratiPodatke();


        }

        // Evidencija nepravilnosti (Pregledac-zahtevi.md, zadatak 1): BrojOsnov = IzvozKonacna.ID (kolona IzvozID), KomNalogID iz reda
        private void button8_Click(object sender, EventArgs e)
        {
            int broj = this.gridGroupingControl2.Table.SelectedRecords.Count;
            if (broj != 1)
            {
                MessageBox.Show(broj == 0 ? "Izaberite nalog u tabeli." : "Izaberite samo jedan nalog u tabeli.");
                return;
            }

            var rec = this.gridGroupingControl2.Table.SelectedRecords[0].Record;
            int izvozID, komNalogID;
            if (!int.TryParse(Convert.ToString(rec.GetValue("IzvozID")), out izvozID) || izvozID <= 0
                || !int.TryParse(Convert.ToString(rec.GetValue("KomNalogID")), out komNalogID))
            {
                MessageBox.Show("Za izabrani nalog nije pronađen kontejner.");
                return;
            }

            frmNepravilnostPregledac zon = new frmNepravilnostPregledac(izvozID, komNalogID);
            zon.FormClosed += (s, a) => VratiPodatke();
            zon.Show();
        }
        int VratiPrijemID(int NajavaID, int Scenario, int fazaUsluge, int idManipulacija)
        {
            int pom = 0;
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection con = new SqlConnection(s_connection);

            con.Open();
            SqlCommand cmd = new SqlCommand("", con);
            if (Scenario == 2 && fazaUsluge == 1 && idManipulacija == 69)
            {
                cmd = new SqlCommand(" Select ID from OtpremaKontejneraVozStavke where NAjavaID = " + Convert.ToInt32(NajavaID), con);
            }
            else
            {
                cmd = new SqlCommand(" Select ID from PrijemKontejneraVozStavke where NAjavaID = " + Convert.ToInt32(NajavaID), con);
            }
         
            SqlDataReader dr = cmd.ExecuteReader();

            while (dr.Read())
            {
                pom = Convert.ToInt32(dr["ID"].ToString());

            }
            con.Close();

            return pom;


        }

        private void button3_Click(object sender, EventArgs e)
        {
            string Kor = Sifarnici.frmLogovanje.user;
            string NalogID = "";
            if (this.gridGroupingControl2.Table.SelectedRecords.Count > 0)
            {  
         
                foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
                {
                   InsertRN rn = new InsertRN();
                        NalogID = selectedRecord.Record.GetValue("KomNalogID").ToString();
                    
                    int idManipulacija = Convert.ToInt32(selectedRecord.Record.GetValue("IDManipulacijaJed"));
                    int scenario = Convert.ToInt32(selectedRecord.Record.GetValue("Scenario"));
                    string tipRN = "";
                    if (scenario == 2 && idManipulacija == 69)
                    {
                        rn.UpdateRN6PotrebanCIR(Convert.ToInt32(selectedRecord.Record.GetValue("KomNalogID").ToString()), Kor);
                        tipRN = "RN6";
                    }
                    else
                    {
                        rn.UpdateRN4PotrebanCIR(Convert.ToInt32(selectedRecord.Record.GetValue("KomNalogID").ToString()), Kor);
                        tipRN = "RN4";
                    }

                    DialogResult dialogResult = Saobracaj.Servis.SERDijalog.Potvrdi(this, "Da li želite da napravite CIR u app?", "Izraditi CIR") ? DialogResult.Yes : DialogResult.No;
                    if (dialogResult == DialogResult.Yes)
                    {
                        
                        int fazaUsluge = Convert.ToInt32(selectedRecord.Record.GetValue("FazaUsluge"));
                        int BrojRN = VratiRN(Convert.ToInt32(NalogID), scenario, fazaUsluge, idManipulacija);
                        int PrijemID = VratiPrijemID(Convert.ToInt32(NalogID), scenario, fazaUsluge, idManipulacija);
                        frmCIR cir = new frmCIR(PrijemID, 1, tipRN, BrojRN, Convert.ToInt32(NalogID));
                        cir.Show();
                    }


                }
            }
            //DialogResult dialogResult = MessageBox.Show("Da li želite da napravite CIR u app?", "Izraditi CIR", MessageBoxButtons.YesNo);
            //if (dialogResult == DialogResult.Yes)
            //{
            //    int scenario = Convert.ToInt32(selectedRecord.Record.GetValue("Scenario"));
            //    int BrojRN = VratiRN(Convert.ToInt32(NalogID));
            //    int PrijemID = VratiPrijemID(Convert.ToInt32(NalogID));
            //    frmCIR cir = new frmCIR(PrijemID,1,"RN4", BrojRN, Convert.ToInt32(NalogID));
            //    cir.Show();
            //}
           
           
        }

        // Osnov (IzvozKonacna.ID) jedinog izabranog naloga; 0 uz poruku ako nije izabran tačno jedan red
        private int VratiIzabraniBrojOsnov()
        {
            int broj = this.gridGroupingControl2.Table.SelectedRecords.Count;
            if (broj == 0)
            {
                MessageBox.Show("Izaberite nalog u tabeli.");
                return 0;
            }
            if (broj > 1)
            {
                MessageBox.Show("Izaberite samo jedan nalog u tabeli.");
                return 0;
            }

            int brojosnov = VratiBrojOsnov(Convert.ToInt32(this.gridGroupingControl2.Table.SelectedRecords[0].Record.GetValue("KomNalogID").ToString()));
            if (brojosnov == 0)
            {
                MessageBox.Show("Za izabrani nalog nije pronađen kontejner.");
            }
            return brojosnov;
        }

        // Dodatne usluge (Pregledac-zahtevi.md, zadatak 2): kontejner izabranog reda, upis iz Pregledača
        private void button4_Click(object sender, EventArgs e)
        {
            int brojosnov = VratiIzabraniBrojOsnov();
            if (brojosnov == 0)
                return;
            string brojKontejnera = Convert.ToString(this.gridGroupingControl2.Table.SelectedRecords[0].Record.GetValue("BrojKontejnera"));
            frmDodatneUsluge dd = new frmDodatneUsluge(brojosnov, brojKontejnera);
            dd.Show();
        }

        private void Pregledac_Load(object sender, EventArgs e)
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

        private void button5_Click(object sender, EventArgs e)
        {
            int brojosnov = VratiIzabraniBrojOsnov();
            if (brojosnov == 0)
                return;
            //frmFotografijePregledac gp = new frmFotografijePregledac(brojosnov);
            //gp.Show();
            frmPregledacSlike psl = new frmPregledacSlike(brojosnov);
            psl.Show();
        }

        private void button6_Click(object sender, EventArgs e)
        {
            if (this.gridGroupingControl2.Table.SelectedRecords.Count == 0)
            {
                MessageBox.Show("Izaberite nalog u tabeli.");
                return;
            }

            foreach (SelectedRecord selectedRecord in this.gridGroupingControl2.Table.SelectedRecords)
            {
         
                int komNalogID = Convert.ToInt32(selectedRecord.Record.GetValue("KomNalogID").ToString());

                frmTaraKontejnera gp = new frmTaraKontejnera(komNalogID);
                gp.Show();
            }
           

        }
    }
}
