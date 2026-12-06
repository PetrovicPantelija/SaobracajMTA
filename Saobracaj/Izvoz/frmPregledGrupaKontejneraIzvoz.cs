using Saobracaj.Drumski;
using Saobracaj.MainLeget.LegNew;
using Saobracaj.Skladista_main;
using Saobracaj.Uvoz;
using Syncfusion.GridHelperClasses;
using Syncfusion.Grouping;
using Syncfusion.Windows.Forms;
using Syncfusion.Windows.Forms.Grid.Grouping;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace Saobracaj.Izvoz
{
    public partial class frmPregledGrupaKontejneraIzvoz : Form
    {
        private string connect = Sifarnici.frmLogovanje.connectionString;
        int statusizmene = 0; //  1- Updejt status  -- 2-otkazi
        private GridDynamicFilter dynamicFilter;
        private GridExcelFilter gridExcelFilter;
        private bool filteriInicijalizovani = false; // Zastavica
        private const string KljucGrid = "PregledGrupaKontejneraIzvoz";


        public frmPregledGrupaKontejneraIzvoz(int st)
        {
            InitializeComponent();
            ChangeTextBox();
            statusizmene = st;
            if (st == 2)
            {
                panelHeader.Visible = false;
                gridGroupingControl1.Dock = DockStyle.Fill;

            }
        }

        private void ChangeTextBox()
        {
            this.BackColor = Color.White;
            this.commandBarController1.Style = Syncfusion.Windows.Forms.VisualStyle.Office2010;
            this.commandBarController1.Office2010Theme = Office2010Theme.Managed;
            Office2010Colors.ApplyManagedColors(this, Color.White);
            //  toolStripHeader.BackColor = Color.FromArgb(240, 240, 248);
            //  toolStripHeader.ForeColor = Color.FromArgb(51, 51, 54);
          //  meniHeader.Visible = false;
            this.ControlBox = true;
            // this.FormBorderStyle = FormBorderStyle.FixedSingle;

            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                // toolStripHeader.Visible = false;
             //   meniHeader.Visible = true;
             //   meniHeader.Visible = false;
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


        private void RefreshGridControl()
        {

            var select = "  SELECT Izvoz.ID as ID, ProdajniNalogIzvozStavke.IDNadredjenog as PorID, Izvoz.BrojStavkePorudzbenice AS StavkaPorudzbenice, ISNull(Izvoz.GrupID, 0) AS Grupa, Izvoz.BrojKontejnera,  Izvoz.VrstaKontejnera as Vrk_ID, " +
                            " Partnerji_3.PaNaziv AS Porucilac, Izvoz.OpisPosla, Izvoz.Link, Partnerji.PaNaziv as Brodar, Izvoz.BookingBrodara as Booking, " +
                            " Izvoz.CutOffPort,TipKontenjera.Naziv as VrstaKontejnera,  Partnerji_2.PaNaziv AS Izvoznik,IsNull(Izvoz.Vaganje, 0) AS Vaganje, (  VrstaRobeADR.UNKod + ' - ' + VrstaRobeADR.Klasa + ' - ' + VrstaRobeADR.Naziv  ) as ADR,  Izvoz.Tara, Partnerji_4.PaNaziv AS NalogodavacZaUsluge, Izvoz.Napomena2REf AS RefZaUsluge, " +
                            " Partnerji_5.PaNaziv AS NalogodavacZaDrumski, Izvoz.Napomena3REf AS RefZaDrumski, " +
                            " Izvoz.BrodskaPlomba, Izvoz.OstalePlombe, " +
                            " Izvoz.NetoRobe, Izvoz.BrutoRobe,  Izvoz.BrojKoleta,  Izvoz.CBM, Izvoz.VrednostRobeFaktura, Izvoz.Scenario, ISNull(Izvoz.Drumski, 0) AS Drumski " +
                            " FROM Izvoz " +
                            " inner join ProdajniNalogIzvozStavke on Izvoz.BrojStavkePorudzbenice = ProdajniNalogIzvozStavke.ID " +
                            " Left JOIN TipKontenjera ON Izvoz.VrstaKontejnera = TipKontenjera.ID " +
                            " LEFT JOIN  Partnerji ON Izvoz.Brodar = Partnerji.PaSifra " +
                            " LEFT JOIN  Partnerji AS Partnerji_2 ON Izvoz.Izvoznik = Partnerji_2.PaSifra " +
                            " LEFT JOIN  Partnerji AS Partnerji_3 ON Izvoz.Klijent1 = Partnerji_3.PaSifra " +
                            " LEFT JOIN  Partnerji AS Partnerji_4 ON Izvoz.Klijent2 = Partnerji_4.PaSifra " +
                            " LEFT JOIN  Partnerji AS Partnerji_5 ON Izvoz.Klijent3 = Partnerji_5.PaSifra " +
                            " LEFT JOIN  uvNacinPakovanja ON Izvoz.NacinPakovanja = uvNacinPakovanja.ID " +
                            " LEFT JOIN  VrstaRobeADR on Izvoz.ADR = VrstaRobeADR.ID " + 
                            " WHERE(Izvoz.Status<> 'STORNIRAN' OR  Izvoz.Status IS  NULL)  ";

            if (statusizmene == 3)
            {
                select += " UNION ALL " +
                " SELECT IzvozKonacna.ID as ID, ProdajniNalogIzvozStavke.IDNadredjenog as PorID, IzvozKonacna.BrojStavkePorudzbenice AS StavkaPorudzbenice, ISNull(IzvozKonacna.GrupID, 0) AS Grupa, IzvozKonacna.BrojKontejnera,  IzvozKonacna.VrstaKontejnera as Vrk_ID, " +
                " Partnerji_3.PaNaziv AS Porucilac, IzvozKonacna.OpisPosla, IzvozKonacna.Link, Partnerji.PaNaziv as Brodar, IzvozKonacna.BookingBrodara as Booking, " +
                " IzvozKonacna.CutOffPort,TipKontenjera.Naziv as VrstaKontejnera,  Partnerji_2.PaNaziv AS Izvoznik,IsNull(IzvozKonacna.Vaganje, 0) AS Vaganje, (  VrstaRobeADR.UNKod + ' - ' + VrstaRobeADR.Klasa + ' - ' + VrstaRobeADR.Naziv  ) as ADR,  IzvozKonacna.Tara, Partnerji_4.PaNaziv AS NalogodavacZaUsluge, IzvozKonacna.Napomena2REf AS RefZaUsluge, " +
                " Partnerji_5.PaNaziv AS NalogodavacZaDrumski, IzvozKonacna.Napomena3REf AS RefZaDrumski, " +
                " IzvozKonacna.BrodskaPlomba, IzvozKonacna.OstalePlombe, " +
                " IzvozKonacna.NetoRobe, IzvozKonacna.BrutoRobe,  IzvozKonacna.BrojKoleta,  IzvozKonacna.CBM, IzvozKonacna.VrednostRobeFaktura, IzvozKonacna.Scenario, ISNull(IzvozKonacna.Drumski, 0) AS Drumski " +
                " FROM IzvozKonacna " +
                " inner join ProdajniNalogIzvozStavke on IzvozKonacna.BrojStavkePorudzbenice = ProdajniNalogIzvozStavke.ID " +
                " Left JOIN TipKontenjera ON IzvozKonacna.VrstaKontejnera = TipKontenjera.ID " +
                " LEFT JOIN  Partnerji ON IzvozKonacna.Brodar = Partnerji.PaSifra " +
                " LEFT JOIN  Partnerji AS Partnerji_2 ON IzvozKonacna.Izvoznik = Partnerji_2.PaSifra " +
                " LEFT JOIN  Partnerji AS Partnerji_3 ON IzvozKonacna.Klijent1 = Partnerji_3.PaSifra " +
                " LEFT JOIN  Partnerji AS Partnerji_4 ON IzvozKonacna.Klijent2 = Partnerji_4.PaSifra " +
                " LEFT JOIN  Partnerji AS Partnerji_5 ON IzvozKonacna.Klijent3 = Partnerji_5.PaSifra " +
                " LEFT JOIN  uvNacinPakovanja ON IzvozKonacna.NacinPakovanja = uvNacinPakovanja.ID " +
                " LEFT JOIN  VrstaRobeADR on IzvozKonacna.ADR = VrstaRobeADR.ID " +
                "-- WHERE(IzvozKonacna.Status<> 'STORNIRAN' OR  IzvozKonacna.Status IS  NULL) ";
            }

            // Na samom kraju dodajemo ORDER BY za ceo spojen rezultat
            select += " ORDER BY ID desc ";

            //   var s_connection = Sifarnici.frmLogovanje.connectionString;
            //   SqlConnection myConnection = new SqlConnection(s_connection);
            var s_connection = Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder = new SqlCommandBuilder(dataAdapter);
            var ds = new DataSet();
            dataAdapter.Fill(ds);
            // dataGridView1.ReadOnly = true;
            gridGroupingControl1.DataSource = ds.Tables[0];

            KoloneGrida.Primeni(gridGroupingControl1, KljucGrid);
            gridGroupingControl1.ShowGroupDropArea = true;
            this.gridGroupingControl1.TopLevelGroupOptions.ShowFilterBar = true;
            this.gridGroupingControl1.TableOptions.ListBoxSelectionMode = SelectionMode.One;

            foreach (GridColumnDescriptor column in this.gridGroupingControl1.TableDescriptor.Columns)
            {
                column.AllowFilter = true;
            }

            //GridDynamicFilter dynamicFilter = new GridDynamicFilter();
            ////Wiring the Dynamic Filter to GridGroupingControl
            //dynamicFilter.WireGrid(this.gridGroupingControl1);

            //GridExcelFilter gridExcelFilter = new GridExcelFilter();

            ////Wiring GridExcelFilter to GridGroupingControl
            //gridExcelFilter.WireGrid(this.gridGroupingControl1);
            if (!filteriInicijalizovani)
            {
                dynamicFilter = new GridDynamicFilter();
                dynamicFilter.WireGrid(this.gridGroupingControl1);

                gridExcelFilter = new GridExcelFilter();
                gridExcelFilter.WireGrid(this.gridGroupingControl1);

                filteriInicijalizovani = true;
            }
        }

        private void frmPregledGrupaKontejneraIzvoz_Load(object sender, EventArgs e)
        {
            this.Text = "Lista kontejnera izvoza";
            RefreshGridControl();
            if (statusizmene == 2)
            {
                gridGroupingControl1.ContextMenuStrip = null; 
            }
            else
            {
                gridGroupingControl1.ContextMenuStrip = contextMenuStrip1; 
            }
            var meni = KoloneGrida.Ukljuci(gridGroupingControl1, KljucGrid);

        }

        private void btnOtvori_Click(object sender, EventArgs e)
        {
            if (gridGroupingControl1.Table.SelectedRecords.Count > 0)
            {
                // Uzimamo prvi selektovani red
                Record rec = gridGroupingControl1.Table.SelectedRecords[0].Record;

                if (rec != null)
                {
                    int kontejnerID = Convert.ToInt32(rec.GetValue("ID"));
                    int brojStavkePorudzbenice = Convert.ToInt32(rec.GetValue("StavkaPorudzbenice"));
                    int grupID = Convert.ToInt32(rec.GetValue("Grupa"));
                    int scenario = Convert.ToInt32(rec.GetValue("Scenario"));
                    int drumski = Convert.ToInt32(rec.GetValue("Drumski"));

                    if (statusizmene == 3)
                    {
                        DataTable dt = VratiPodatkeZaLog(kontejnerID);

                        // 2. Proveri da li ima podataka pre nego što kreiraš formu
                        if (dt == null || dt.Rows.Count == 0)
                        {
                            MessageBox.Show("Nema podataka za izabrani kontejner.");
                        }
                        else
                        {
                            // 3. Otvori formu SAMO ako podaci postoje i prosledi joj već učitani DataTable
                            frmLogTokaProcesa pnd = new frmLogTokaProcesa(kontejnerID, dt);
                            pnd.Show();
                        }
                        
                    }
                    else 
                    { 
                        frmGrupniUnosPoljaIzvoz pnd = new frmGrupniUnosPoljaIzvoz(kontejnerID, brojStavkePorudzbenice, scenario, drumski, grupID);
                        pnd.Show();
                    }

                }
            }
        }

        private System.Data.DataTable VratiPodatkeZaLog(int ID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            System.Data.DataTable dt = new System.Data.DataTable();


            using (SqlConnection con = new SqlConnection(s_connection))
            {

                string query = $@"
                        SELECT Poruka, Datum AS DatumVreme , Lokacija
                        FROM KontejnerLog
                        WHERE KontejnetID = {ID} order by ID asc ";

                SqlCommand cmd = new SqlCommand(query, con);

                try
                {
                    con.Open();
                    SqlDataReader dr = cmd.ExecuteReader();

                    dt.Load(dr);


                }
                catch (Exception ex)
                {
                    MessageBox.Show("Učitavanje podataka nije uspelo: " + ex.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

            return dt;


        }

        private void gridGroupingControl1_TableControlMouseDown(object sender, GridTableControlMouseEventArgs e)
        {
            if (e.Inner.Button == MouseButtons.Right && statusizmene!=2)
            {
                // Dobavljanje pozicije kliknutog reda i kolone
                // Pronađi red i kolonu pod mišem
                int rowIndex, colIndex;
                e.TableControl.PointToRowCol(new System.Drawing.Point(e.Inner.X, e.Inner.Y), out rowIndex, out colIndex);

                // Uzmi stil kliknutog polja
                GridTableCellStyleInfo style = e.TableControl.GetTableViewStyleInfo(rowIndex, colIndex);

                // Proveri da li je kliknuto u redu sa podacima
                if (style.TableCellIdentity.DisplayElement.Kind == DisplayElementKind.Record)
                {
                    // Postavi aktivni red
                    this.gridGroupingControl1.Table.CurrentRecord = style.TableCellIdentity.DisplayElement.ParentRecord;

                    // Prikaži context menu na poziciji miša
                    contextMenuStrip1.Show(System.Windows.Forms.Cursor.Position);
                }
            }
        }

        private void gridGroupingControl1_TableControlCellClick_1(object sender, GridTableControlCellClickEventArgs e)
        {
            try
            {
                int id = 0;
                if (statusizmene == 2)
                {
                    InsertIzvoz ins = new InsertIzvoz();
                    if (gridGroupingControl1.Table.CurrentRecord != null)
                    {
                        id = Convert.ToInt32(gridGroupingControl1.Table.CurrentRecord.GetValue("ID"));

                        //InsertProdajniNalogIzvoz ipnk = new InsertProdajniNalogIzvoz();

                        DialogResult result = System.Windows.Forms.MessageBox.Show(
                        "Da li ste sigurni da želite da otkažete stavku?", // Message text
                        "Potvrdite", // Title
                        MessageBoxButtons.YesNoCancel, // Buttons
                        MessageBoxIcon.Question // Icon
                        );

                        // Handle the result based on user selection
                        if (result == DialogResult.Yes)
                        {
                       
                            ins.DelKontejnerIzvoz(id);
                            this.BeginInvoke(new Action(() => {
                                RefreshGridControl();
                            }));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Brisanje kontejnera nije završeno: " + ex.Message, "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void toolStripMenuItemOtvori_Click(object sender, EventArgs e)
        {
            if (gridGroupingControl1.Table.SelectedRecords.Count > 0)
            {
                // Uzimamo prvi selektovani red
                Record rec = gridGroupingControl1.Table.SelectedRecords[0].Record;

                if (rec != null)
                {
                    int kontejnerID = Convert.ToInt32(rec.GetValue("ID"));
                    if (statusizmene == 3)
                    {
                        DataTable dt = VratiPodatkeZaLog(kontejnerID);
                        if (dt == null || dt.Rows.Count == 0)
                        {
                            MessageBox.Show("Nema podataka za izabrani kontejner.");
                        }
                        else
                        {
                            // 3. Otvori formu SAMO ako podaci postoje i prosledi joj već učitani DataTable
                            frmLogTokaProcesa pnd = new frmLogTokaProcesa(kontejnerID, dt);
                            pnd.Show();
                        }
                    }
                    else
                    {
                        
                        int brojStavkePorudzbenice = Convert.ToInt32(rec.GetValue("StavkaPorudzbenice"));
                        int grupID = Convert.ToInt32(rec.GetValue("Grupa"));
                        int scenario = Convert.ToInt32(rec.GetValue("Scenario"));
                        int drumski = Convert.ToInt32(rec.GetValue("Drumski"));

                          frmGrupniUnosPoljaIzvoz pnd = new frmGrupniUnosPoljaIzvoz(kontejnerID, brojStavkePorudzbenice, scenario, drumski, grupID);
                        pnd.Show();
                    }

                  

                }
            }
        }

        private void btnIzmeniKolicinu_Click(object sender, EventArgs e)
        {
           
        }
    }
}
