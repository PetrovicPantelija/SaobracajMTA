using Saobracaj.Izvoz;
using Saobracaj.Uvoz;
using Syncfusion.Styles;
using Syncfusion.Windows.Forms;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity.Core.Common.CommandTrees.ExpressionBuilder;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Windows.Forms;

namespace Saobracaj.Drumski
{
    public partial class PakovanjeKamiona1: Form
    {
        public string connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
        private int? _rightClickedRowIndexDG2 = null;
        private string izabranaRegistracija = null;
        private string izabraniTipTransporta = "";
        private bool cellClickHandlerAttached = false;
        private bool editingControlHandlerAttached = false;
        private Form aktivnaFormaPregleda;
        private DataTable mainTable;
        private string upozorenjeTehnickiNeispravni = "";
        private readonly List<int> _tipoviIn;
        private readonly List<int> _tipoviNotIn;
        private bool _filtersLoaded = false;
        private List<int> _arhivskiStatusi;
        private int _stariStatusID = -1;
        string tKorisnik = Saobracaj.Sifarnici.frmLogovanje.user;

        public PakovanjeKamiona1()
        {
            InitializeComponent();
            ChangeTextBox();
            ChangeTextBoxTable();
            UcitajFiltere();
            //chkDatumD.Checked = true;
            if (cboDani.DataSource != null)
            {
                cboDani.SelectedValue = 0;
            }
            chkR.Checked = true;
            RefreshDataGrid1();
            RefreshDataGrid2();
            RefreshDataGrid3();

            this.Text = "Formiranje transportnog naloga";
            this.dataGridView2.CellMouseDown += new System.Windows.Forms.DataGridViewCellMouseEventHandler(this.dataGridView2_CellMouseDown);
            if (!string.IsNullOrWhiteSpace(upozorenjeTehnickiNeispravni))
            {
                MessageBox.Show(
                    "Upozorenje!\n\n" + upozorenjeTehnickiNeispravni,
                    "Upareni tehnički neispravni kamioni",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }

        }

        public PakovanjeKamiona1(List<int> tipoviIn, List<int> tipoviNotIn)
        {
            InitializeComponent();
            ChangeTextBox();
            ChangeTextBoxTable();
            _tipoviIn = tipoviIn;
            _tipoviNotIn = tipoviNotIn;
            UcitajFiltere();
            //chkDatumD.Checked = true;
            if (cboDani.DataSource != null)
            {
                cboDani.SelectedValue = 0;
            }
            chkR.Checked = true;
            RefreshDataGrid1();
            RefreshDataGrid2();
            RefreshDataGrid3();
          

            this.Text = "Formiranje transportnog naloga";
            this.dataGridView2.CellMouseDown += new System.Windows.Forms.DataGridViewCellMouseEventHandler(this.dataGridView2_CellMouseDown);
            if (!string.IsNullOrWhiteSpace(upozorenjeTehnickiNeispravni))
            {
                MessageBox.Show(
                    "Upozorenje!\n\n" + upozorenjeTehnickiNeispravni,
                    "Upareni tehnički neispravni kamioni",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            }

        }
        private void ChangeTextBox()
        {


            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                // toolStripHeader.Visible = false;

                this.BackColor = Color.White;
                this.commandBarController1.Style = Syncfusion.Windows.Forms.VisualStyle.Office2010;
                this.commandBarController1.Office2010Theme = Office2010Theme.Managed;
                this.ControlBox = true;
                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
                Office2010Colors.ApplyManagedColors(this, Color.White);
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

                //    if (control is System.Windows.Forms.TextBox textBox)
                //    {

                //        textBox.BackColor = Color.White;// Example: Change background color
                //        textBox.ForeColor = Color.FromArgb(51, 51, 54); //Boja slova u kvadratu
                //        textBox.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //        // Example: Change font
                //    }


                //    if (control is System.Windows.Forms.Label label)
                //    {
                //        // Change properties here
                //        label.ForeColor = Color.FromArgb(110, 110, 115); // Example: Change background color
                //        label.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);  // Example: Change font

                //        // textBox.ReadOnly = true;              // Example: Make text boxes read-only
                //    }

                //    if (control is DateTimePicker dtp)
                //    {
                //        dtp.ForeColor = Color.FromArgb(51, 51, 54); // Example: Change background color
                //        dtp.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //    }

                //    if (control is System.Windows.Forms.CheckBdatagridviewox chk)
                //    {
                //        chk.ForeColor = Color.FromArgb(110, 110, 115); // Example: Change background color
                //        chk.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //    }

                //    if (control is System.Windows.Forms.ListBox lb)
                //    {
                //        lb.ForeColor = Color.FromArgb(51, 51, 54); // Example: Change background color
                //        lb.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //    }

                //    if (control is System.Windows.Forms.ComboBox cb)
                //    {
                //        cb.ForeColor = Color.FromArgb(51, 51, 54);
                //        cb.BackColor = Color.White;// Example: Change background color
                //        cb.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //    }

                //    if (control is System.Windows.Forms.NumericUpDown nu)
                //    {
                //        nu.ForeColor = Color.FromArgb(51, 51, 54);
                //        nu.BackColor = Color.White;// Example: Change background color
                //        nu.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //    }
                //}
            }
            else
            {

                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
                //  this.BackColor = Color.White;
                // toolStripHeader.Visible = true;
            }



            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                foreach (System.Windows.Forms.Control control in Controls)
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
                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
            }
        }

        private void ChangeTextBoxTable()
        {


            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                // toolStripHeader.Visible = false;

                this.BackColor = Color.White;
                this.commandBarController1.Style = Syncfusion.Windows.Forms.VisualStyle.Office2010;
                this.commandBarController1.Office2010Theme = Office2010Theme.Managed;
                this.ControlBox = true;
                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
                Office2010Colors.ApplyManagedColors(this, Color.White);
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

                //    if (control is System.Windows.Forms.TextBox textBox)
                //    {

                //        textBox.BackColor = Color.White;// Example: Change background color
                //        textBox.ForeColor = Color.FromArgb(51, 51, 54); //Boja slova u kvadratu
                //        textBox.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //        // Example: Change font
                //    }


                //    if (control is System.Windows.Forms.Label label)
                //    {
                //        // Change properties here
                //        label.ForeColor = Color.FromArgb(110, 110, 115); // Example: Change background color
                //        label.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);  // Example: Change font

                //        // textBox.ReadOnly = true;              // Example: Make text boxes read-only
                //    }

                //    if (control is DateTimePicker dtp)
                //    {
                //        dtp.ForeColor = Color.FromArgb(51, 51, 54); // Example: Change background color
                //        dtp.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //    }

                //    if (control is System.Windows.Forms.CheckBox chk)
                //    {
                //        chk.ForeColor = Color.FromArgb(110, 110, 115); // Example: Change background color
                //        chk.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //    }

                //    if (control is System.Windows.Forms.ListBox lb)
                //    {
                //        lb.ForeColor = Color.FromArgb(51, 51, 54); // Example: Change background color
                //        lb.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //    }

                //    if (control is System.Windows.Forms.ComboBox cb)
                //    {
                //        cb.ForeColor = Color.FromArgb(51, 51, 54);
                //        cb.BackColor = Color.White;// Example: Change background color
                //        cb.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //    }

                //    if (control is System.Windows.Forms.NumericUpDown nu)
                //    {
                //        nu.ForeColor = Color.FromArgb(51, 51, 54);
                //        nu.BackColor = Color.White;// Example: Change background color
                //        nu.Font = new System.Drawing.Font("Helvetica", 9, System.Drawing.FontStyle.Regular);
                //    }
                //}
            }
            else
            {

                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
                //  this.BackColor = Color.White;
                // toolStripHeader.Visible = true;
            }



            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
            {
                foreach (System.Windows.Forms.Control control in tableLayoutPanel1.Controls)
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
                // this.FormBorderStyle = FormBorderStyle.FixedSingle;
            }
        }

        private void UcitajFiltere()
        {
            string uslovTipVozila = "1 = 1 ";
            if (_tipoviIn?.Any() == true)
            {
                string lista = string.Join(",", _tipoviIn);
                uslovTipVozila += $" AND ID IN ({lista}) ";
            }

            if (_tipoviNotIn?.Any() == true)
            {
                string lista = string.Join(",", _tipoviNotIn);
                uslovTipVozila += $" AND ID NOT IN ({lista}) ";
            }
            // ogranici na odredjeni tip vozila u zavisnosti od menija iz kog dolazi
            var select = $" select ID, LTRIM(RTRIM(Naziv)) as Naziv from VrstaVozila WHERE {uslovTipVozila}";
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            SqlConnection myConnection5 = new SqlConnection(s_connection);
            var c = new SqlConnection(s_connection);
            var dataAdapter = new SqlDataAdapter(select, c);

            var commandBuilder5 = new SqlCommandBuilder(dataAdapter);
            var ds = new DataSet();
            dataAdapter.Fill(ds);

            DataTable dt = ds.Tables[0];

            // Kreiraj novi red sa praznim tekstom i ID -1
            if (_tipoviIn?.Any() == null)
            {
                DataRow prazanRed = dt.NewRow();
                prazanRed["Naziv"] = "All";
                prazanRed["ID"] = -1;

                // Ubaci kao prvi red
                dt.Rows.InsertAt(prazanRed, 0);
            }

            cboTipVozila.DataSource = dt;
            cboTipVozila.DisplayMember = "Naziv";
            cboTipVozila.ValueMember = "ID";

            var partner = "Select PaSifra,PaNaziv From Partnerji WHERE DrumskiPrevoz = 1 AND Supplier = 'F' order by PaNaziv";
            var partAD = new SqlDataAdapter(partner, s_connection);
            var partDS = new DataSet();
            partAD.Fill(partDS);

            DataTable dt1 = partDS.Tables[0];

          
            // Kreiraj novi red sa praznim tekstom i ID -1
            DataRow prazanRed1 = dt1.NewRow();
            prazanRed1["PaNaziv"] = "All";
            prazanRed1["PaSifra"] = -1;


            // Ubaci kao prvi red
            dt1.Rows.InsertAt(prazanRed1, 0);
            

            cboPrevoznik.DataSource = dt1;
            cboPrevoznik.DisplayMember = "PaNaziv";
            cboPrevoznik.ValueMember = "PaSifra";

            string reg = "SELECT ID, Marka, RegBr, Vozac " +
                       "FROM Automobili " +
                       "WHERE VoziloDrumskog = 1";


            var regAD = new SqlDataAdapter(reg, s_connection);
            var regDS = new DataSet();
            regAD.Fill(regDS);

            DataTable dt2 = regDS.Tables[0];

            // Kreiraj novi red sa praznim tekstom i ID -1
            DataRow prazanRed2 = dt2.NewRow();
            prazanRed2["RegBr"] = "All";
            prazanRed2["ID"] = -1;

            // Ubaci kao prvi red
            dt2.Rows.InsertAt(prazanRed2, 0);

            cboRegistracija.DataSource = dt2;
            cboRegistracija.DisplayMember = "RegBr";
            cboRegistracija.ValueMember = "ID";

            DataTable dtDan = new DataTable();
            dtDan.Columns.Add("Text", typeof(string));
            dtDan.Columns.Add("Value", typeof(int));

            for (int i = 0; i <= 10; i++)
            {
                string text;

                if (i == 0)
                    text = "Danas";
                else if (i == 1)
                    text = "Za 1 dan";
                else
                    text = $"Za {i} dana";

                dtDan.Rows.Add(text, i);
            }

            cboDani.DataSource = dtDan;
            cboDani.DisplayMember = "Text";
            cboDani.ValueMember = "Value";

            _filtersLoaded = true;
        }


        private void RefreshDataGrid1()
        {
            List<string> statusi = new List<string>();
            SqlConnection conn = new SqlConnection(connection);
            using (conn)
            {
                conn.Open();

                // 1. Učitaj status vrednosti iz SistemskePostavke
                SqlCommand cmd1 = new SqlCommand("SELECT Vrednost FROM SistemskePostavke WHERE Naziv LIKE 'StatusKamiona%'", conn);
                using (SqlDataReader reader = cmd1.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        statusi.Add(reader.GetString(0));
                    }
                }

                // 2. Priprema statusa za upit
                string statusiZaUpit = string.Join(",", statusi
                    .Select(s => s.Trim())
                    .Where(s => int.TryParse(s, out _)));
                string condition = "";


                if (_tipoviIn?.Any() == true)
                {
                    string listaIn = string.Join(",", _tipoviIn);
                    condition += $" AND a.VlasnistvoLegeta IN ({listaIn})";
                }

                if (_tipoviNotIn?.Any() == true)
                {
                    string listaNotIn = string.Join(",", _tipoviNotIn);
                    condition += $" AND a.VlasnistvoLegeta NOT IN ({listaNotIn})";
                }

                // Ako nema _tipoviIn i _tipoviNotIn, koristi selektovani combo box (regularni način)
                if ((_tipoviIn == null || !_tipoviIn.Any()) /*&& (_tipoviNotIn == null || !_tipoviNotIn.Any())*/)
                {
                    if (cboTipVozila.SelectedValue != null && int.TryParse(cboTipVozila.SelectedValue.ToString(), out int parsedTipNaloga) && parsedTipNaloga > -1)
                        condition += " AND a.VlasnistvoLegeta = " + parsedTipNaloga;
                }
     
                if (cboPrevoznik.SelectedValue != null && int.TryParse(cboPrevoznik.SelectedValue.ToString(), out int parsedPrevoznik) && parsedPrevoznik > -1)
                    condition += " AND  a.PartnerID = " + parsedPrevoznik;
                if (cboRegistracija.SelectedValue != null && int.TryParse(cboRegistracija.SelectedValue.ToString(), out int parsedRegistracija) && parsedRegistracija > -1)
                {
                    string regBr = cboRegistracija.Text.Trim();
                    condition += " AND a.RegBr LIKE '" + regBr + "'";
                }


                bool prikaziRaspolozive = chkR.Checked;
                bool prikaziNeraspolozive = chkN.Checked;

                // Ako nije čekiran ni 'Danas' ni 'Sutra', onda se logika raspoloživosti ne primjenjuje.
                int brojDana = Convert.ToInt32(cboDani.SelectedValue);
                DateTime datumZaProveru = DateTime.Today.AddDays(brojDana);

                string joinLogika = "";

                // Logika se primenjuje samo ako je odabran datum (Danas ili Sutra)
                if ((prikaziRaspolozive || prikaziNeraspolozive) )
                {
                    // Baza upita za proveru raspoloživosti/neraspoloživosti PROMENJENO
                    //string subQueryNaloga = $@"
                    //    SELECT DISTINCT ISNULL(KamionID, 0) AS KamionID
                    //    FROM RadniNalogDrumski rn
                    //    WHERE  (CONVERT(date, DatumUtovara) = @DatumZaProveru  AND rn.TipTransporta = 2 ) OR CONVERT(date, DtPreuzimanjaPraznogKontejnera) = @DatumZaProveru  ";

                    int ScenarioID = 1;
                    string subQueryNaloga = $@"
                       SELECT DISTINCT ISNULL(KamionID, 0) AS KamionID
                       FROM RadniNalogDrumski rn
                                OUTER APPLY (
                                        -- Ovaj deo menja JOIN i omogućava nam da dohvatimo datum iz prave tabele
                                        SELECT 
                                            CASE 
                                                -- Ako je Izvoz (Uvoz = 0)
                                                WHEN rn.Uvoz = 0 THEN (
                                                    SELECT 
                                                        CASE 
                                                            WHEN i.Scenario in (13,26) THEN IIF(i.PlaniranDtPreuzimanjaPraznog > '1900-01-01', i.PlaniranDtPreuzimanjaPraznog, i.PlaniraniDtPreuzimanja)
                                                            WHEN i.Scenario in (7,23) THEN IIF(i.PlaniranDtPreuzimanjaPunog> '1900-01-01', i.PlaniranDtPreuzimanjaPunog, i.DtPreuzimanjaPunog)
                                                            WHEN i.Scenario in  (8,24,9,25) THEN IIF(i.PlaniranDtUtovaraCerade > '1900-01-01', i.PlaniranDtUtovaraCerade, i.PlaniraniDtUtovaraCerade)
                                                        END
                                                    FROM (
                                                        SELECT ID, DtPreuzimanjaPunog, PlaniranDtPreuzimanjaPunog, PlaniraniDtPreuzimanja, PlaniranDtPreuzimanjaPraznog, PlaniranDtUtovaraCerade, PlaniraniDtUtovaraCerade, Scenario,PlaniranDtUtovaraKontejnera,PlaniraniDatumUtovara FROM Izvoz WHERE ID = rn.KontejnerID
                                                        UNION ALL
                                                        SELECT ID, DtPreuzimanjaPunog, PlaniranDtPreuzimanjaPunog, PlaniraniDtPreuzimanja, PlaniranDtPreuzimanjaPraznog, PlaniranDtUtovaraCerade, PlaniraniDtUtovaraCerade, Scenario,PlaniranDtUtovaraKontejnera,PlaniraniDatumUtovara FROM IzvozKonacna WHERE ID = rn.KontejnerID
                                                    ) i
                                                )
                                                -- Ako je Uvoz >= 1 (podaci su u samom nalogu)
                                                ELSE (
                                                    CASE 
                                                        WHEN rn.Scenario in (13,26,7,23) THEN IIF(rn.DtNoviPreuzimanjaKontejnera > '1900-01-01', rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera)
                                                        WHEN rn.Scenario in  (8,24,9,25) THEN IIF(rn.DtNoviUtovaraCerade > '1900-01-01', rn.DtNoviUtovaraCerade,  rn.DtUtovaraCerade)
                                                    END
                                                )
                                            END AS RelevantniDatum
                                    ) AS Provera
                                    WHERE CONVERT(date, Provera.RelevantniDatum) = @DatumZaProveru";
                    // Subquery za vozila koja su u tehničkom problemu (neraspoloživa zbog kvara)
                    string subQueryKvarova = $@"
                        SELECT DISTINCT ISNULL(VoziloID, 0) AS VoziloID
                        FROM AutomobiliTehnickiProblem
                        WHERE CAST(Datum AS date) = @DatumZaProveru ";
                    if (prikaziRaspolozive && !prikaziNeraspolozive)
                    {
                        // Samo raspoloživa vozila – koja NISU ni u nalogu ni u kvaru
                         joinLogika = $@"
                            AND a.ID NOT IN ({subQueryNaloga})
                            AND a.ID NOT IN ({subQueryKvarova}) ";
                    }
                    else if (!prikaziRaspolozive && prikaziNeraspolozive)
                    {
                         // Samo neraspoloživa vozila – koja JESU u nalogu ili kvaru
                         joinLogika = $@"
                            AND (
                                a.ID IN ({subQueryNaloga})
                                OR a.ID IN ({subQueryKvarova})
                            ) ";
                    }
                    // 3. Konačan SELECT
                }
                var select = $@" SELECT a.ID,  LTRIM(RTRIM(vv.Naziv)) AS TipVozila, a.VlasnistvoLegeta as TipTransporta, LTRIM(RTRIM(p.PaNaziv)) AS Prevoznik, LTRIM(RTRIM(a.Vozac)) AS Vozac, LTRIM(RTRIM(a.RegBr)) AS RegBr   , LTRIM(RTRIM(BrojTelefona)) as TelefonVozaca
                            FROM Automobili a 
                            LEFT JOIN VrstaVozila vv on a.VlasnistvoLegeta = vv.ID 
                            LEFT JOIN Partnerji p on a.PartnerID = p.PaSifra  
                            LEFT JOIN AutomobiliTehnickiProblem ap ON  a.ID = ap.VoziloID AND CAST(ap.Datum AS date) = @DatumZaProveru 
                            WHERE VoziloDrumskog = 1  {condition}  {joinLogika}" ;

                SqlCommand cmd = new SqlCommand(select, conn);
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                da.SelectCommand.Parameters.Add("@DatumZaProveru", SqlDbType.Date)
                           .Value = datumZaProveru.Date;
         
                DataSet ds = new DataSet();
                da.Fill(ds);
                dataGridView1.ReadOnly = true;
                dataGridView1.DataSource = ds.Tables[0];

            }
            PodesiDatagridView(dataGridView1);

            if (dataGridView1.Columns.Contains("ID"))
            {
                dataGridView1.Columns["ID"].Visible = false;
            }
            if (dataGridView1.Columns.Contains("TipTransporta"))
            {
                dataGridView1.Columns["TipTransporta"].Visible = false;
            }
        }

        private void RefreshDataGrid2()
        {

            int brojDana = Convert.ToInt32(cboDani.SelectedValue);
            DateTime datumZaProveru = DateTime.Today.AddDays(brojDana);

            // 2. Uslov za TipTransporta
            string dodatniUslovTipTransporta = "";
            bool koristiFilterTipa = false;
            int selektovaniTip = 0;
            string lista = "";

            if (cboTipVozila.SelectedValue != null && int.TryParse(cboTipVozila.SelectedValue.ToString(), out selektovaniTip))
            {
                if (selektovaniTip > 0)
                {
                    koristiFilterTipa = true;
                    dodatniUslovTipTransporta = " AND rn.TipTransporta = @TipTransporta ";
                }
                else if (_tipoviNotIn?.Any() == true)
                {                   
                    lista = string.Join(",", _tipoviNotIn);
                    dodatniUslovTipTransporta = $" AND rn.TipTransporta  NOT IN ( {lista}) ";
                }
            }
            var select = $@"
                        SELECT
                           x.ID,
                           LTRIM(RTRIM(x.Nalogodavac)) AS Nalogodavac,
                           x.NalogodavacID,
	                       x.BrojKontejnera,
                              CASE 
                              WHEN x.mestoutovara = 0 OR x.mestoutovara IS NULL 
                                THEN CONCAT(Ltrim(Rtrim(mp.naziv)), ' - ', Ltrim(Rtrim(mi.naziv)))
                              ELSE 
                                CONCAT(Ltrim(Rtrim(mp.naziv)), ' - ', Ltrim(Rtrim(mu.naziv)), ' - ', Ltrim(Rtrim(mi.naziv)))
                           END AS Relacija,
                           CASE 
                                    WHEN Uvoz = 1 THEN 'Uvoz'
                                    WHEN Uvoz = 0 THEN 'Izvoz'
                                    WHEN Uvoz = 2 THEN '3PU'
                                    WHEN Uvoz = 3 THEN '3PI'
                                    ELSE '' 
                                END AS TipNaloga,
                           x.Kamion,
	                       CONVERT(VARCHAR, COALESCE(x.DatumUtovara, x.DtPreuzimanjaPraznogKontejnera), 104) AS DatumUtovara,
                           CONVERT(VARCHAR,x.DatumIstovara,104) AS DatumIstovara,
                           CONVERT(VARCHAR,x.DtPreuzimanjaPraznogKontejnera,104) AS DtPreuzimanjaPraznogKontejnera,
                        
                           x.NalogID,
                           x.TipTransporta,
                           x.RelevantniDatum,
                           x.Scenario
                           
                        FROM
                        (
                             SELECT  pa.PaNaziv AS Nalogodavac, IsNull(rn.OdobrioPlaner,0) AS  OdobrioPlaner,
                                     i.Klijent3 AS NalogodavacID,
			                         i.BrojKontejnera,
                                     rn.NalogID,
                                     '' AS Kamion,
			                         ( CASE 
                                        WHEN i.Scenario in (13,26) THEN IIF(i.PlaniranDtPreuzimanjaPraznog > '1900-01-01', i.PlaniranDtPreuzimanjaPraznog, i.PlaniraniDtPreuzimanja)
                                        WHEN i.Scenario in (7,23)  THEN IIF(i.PlaniranDtPreuzimanjaPunog > '1900-01-01', i.PlaniranDtPreuzimanjaPunog, i.DtPreuzimanjaPunog)
                                       END) AS DatumUtovara,
                                     ( CASE 
                                        WHEN i.Scenario in (13,26,7,23) THEN IIF(i.PlaniranDtSpustanjaPunog > '1900-01-01', i.PlaniranDtSpustanjaPunog, i.PlaniraniDtSpustanjaKontejnera)
                                     END) AS DatumIstovara,
                                     CASE  when rn.DtNoviPreuzimanjaKontejnera > '1900-01-01' THEN rn.DtNoviPreuzimanjaKontejnera ELSE rn.DtPreuzimanjaPraznogKontejnera END AS DtPreuzimanjaPraznogKontejnera,
                                     rn.ID,
                               
                                    rn.TipTransporta,
                                    (
                                     CASE 
                                        WHEN i.Scenario in (7,23) THEN IIF(i.PlaniranDtPreuzimanjaPraznog > '1900-01-01', i.PlaniranDtPreuzimanjaPraznog, i.PlaniraniDtPreuzimanja)
                                        WHEN i.Scenario in (13,26) THEN IIF(i.PlaniranDtPreuzimanjaPunog > '1900-01-01', i.PlaniranDtPreuzimanjaPunog, i.DtPreuzimanjaPunog)
                                       WHEN i.Scenario in  (8,24,9,25) THEN IIF(i.PlaniranDtUtovaraCerade > '1900-01-01', i.PlaniranDtUtovaraCerade, i.PlaniraniDtUtovaraCerade)
                                    END
                                    ) RelevantniDatum,
(
                                     CASE 
                                        WHEN i.Scenario in (13,26,7,23) THEN i.MestoPreuzimanja
                                    END
                                    ) MestoPreuzimanjaKontejnera,
                                     (
                                    CASE 
                                        WHEN i.Scenario in (13,26) THEN 0
                                        WHEN i.Scenario in (7,23) THEN i.MesoUtovara
                                    END
                                    ) MestoUtovara,

                                    (
                                     CASE 
                                        WHEN i.Scenario in (13,26,7,23) THEN i.MestoPreuzimanja2
                                    END
                                    ) MestoIstovara, rn.Uvoz,i.Scenario
                            FROM RadniNalogDrumski rn
                            INNER JOIN Izvoz i ON i.ID = rn.KontejnerID
                            LEFT JOIN MestaUtovara mu ON mu.id = i.MesoUtovara
                            LEFT JOIN MestaUtovara mi ON mi.id = rn.MestoIstovara
                            LEFT JOIN Partnerji pa ON pa.PaSifra = i.Klijent3 AND ISNULL(rn.KamionID,0) = 0
                            WHERE rn.Uvoz = 0 AND ISNULL(rn.RadniNalogOtkazan, 0) <> 1 AND ISNULL(rn.KamionID,0) = 0 {dodatniUslovTipTransporta}

                            UNION ALL
                            SELECT  pa.PaNaziv AS Nalogodavac,IsNull(rn.OdobrioPlaner,0) AS  OdobrioPlaner,
                                     ik.Klijent3 AS NalogodavacID,
			                         ik.BrojKontejnera,
                                     rn.NalogID,
                                     '' AS Kamion,
			                         ( CASE 
                                         WHEN ik.Scenario in (7,23) THEN IIF(ik.PlaniranDtPreuzimanjaPraznog > '1900-01-01', ik.PlaniranDtPreuzimanjaPraznog, ik.PlaniraniDtPreuzimanja)
                                        WHEN ik.Scenario in (13,26)  THEN IIF(ik.PlaniranDtPreuzimanjaPunog > '1900-01-01', ik.PlaniranDtPreuzimanjaPunog, ik.DtPreuzimanjaPunog)
                                       
                                     END) AS DatumUtovara,
                                     ( CASE 
                                        WHEN ik.Scenario in (13,26,7,23) THEN IIF(ik.PlaniranDtSpustanjaPunog > '1900-01-01', ik.PlaniranDtSpustanjaPunog, ik.PlaniraniDtSpustanjaKontejnera)
                                     END) AS DatumIstovara,
                                     CASE  when rn.DtNoviPreuzimanjaKontejnera > '1900-01-01' THEN rn.DtNoviPreuzimanjaKontejnera ELSE rn.DtPreuzimanjaPraznogKontejnera END AS DtPreuzimanjaPraznogKontejnera,
                                     rn.ID ,
                                
                                     rn.TipTransporta,
                                    (CASE 
                                        WHEN ik.Scenario in (7,23) THEN IIF(ik.PlaniranDtPreuzimanjaPraznog > '1900-01-01', ik.PlaniranDtPreuzimanjaPraznog, ik.PlaniraniDtPreuzimanja)
                                        WHEN ik.Scenario in (13,26) THEN IIF(ik.PlaniranDtPreuzimanjaPunog > '1900-01-01', ik.PlaniranDtPreuzimanjaPunog, ik.DtPreuzimanjaPunog)
                                        WHEN ik.Scenario in  (8,24,9,25) THEN IIF(ik.PlaniranDtUtovaraCerade > '1900-01-01', ik.PlaniranDtUtovaraCerade, ik.PlaniraniDtUtovaraCerade)
                                    END) AS RelevantniDatum,
                                       (
                                         CASE 
                                            WHEN ik.Scenario in (13,26,7,23) THEN ik.MestoPreuzimanja
                                        END
                                        ) MestoPreuzimanjaKontejnera,
                                         (
                                        CASE 
                                            WHEN ik.Scenario in (13,26) THEN 0
                                            WHEN ik.Scenario in (7,23) THEN ik.MesoUtovara
                                        END
                                        ) MestoUtovara,
                                        (
                                        CASE 
                                            WHEN ik.Scenario in (13,26,7,23) THEN ik.MestoPreuzimanja2
                                        END) MestoIstovara, rn.Uvoz,ik.Scenario
                            FROM RadniNalogDrumski rn
                            INNER JOIN VrstaManipulacije vm ON vm.ID = rn.IDVrstaManipulacije
                            INNER JOIN IzvozKonacna ik ON ik.ID = rn.KontejnerID
                            LEFT JOIN MestaUtovara mu ON mu.id = ik.MesoUtovara
                            LEFT JOIN MestaUtovara mi ON mi.id = rn.MestoIstovara
                            LEFT JOIN Partnerji pa ON pa.PaSifra = ik.Klijent3
                            WHERE rn.Uvoz = 0 AND ISNULL(rn.RadniNalogOtkazan, 0) <> 1 AND ISNULL(rn.KamionID,0) = 0 {dodatniUslovTipTransporta}

                            UNION ALL
                            SELECT   pa.PaNaziv AS Nalogodavac,IsNull(rn.OdobrioPlaner,0) AS  OdobrioPlaner,
                                     uk.Nalogodavac3 AS NalogodavacID,
			                         uk.BrojKontejnera,
                                     rn.NalogID,
                                     '' AS Kamion,
			                         rn.DatumUtovara,
                                     rn.DatumIstovara,
                                     CASE  when rn.DtNoviPreuzimanjaKontejnera > '1900-01-01' THEN rn.DtNoviPreuzimanjaKontejnera ELSE rn.DtPreuzimanjaPraznogKontejnera END AS DtPreuzimanjaPraznogKontejnera,
                                     rn.ID,
                                  
                                    rn.TipTransporta,
                                    ( CASE 
                                         WHEN rn.Scenario in (13,26) THEN IIF(rn.DtNoviPreuzimanjaKontejnera > '1900-01-01', rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera)
                                         WHEN rn.Scenario in (7,23) THEN IIF(rn.DtNoviUtovaraKontejnera > '1900-01-01', rn.DtNoviUtovaraKontejnera,rn.DatumUtovara)
                                         WHEN rn.Scenario in  (8,24,9,25) THEN IIF(rn.DtNoviUtovaraCerade > '1900-01-01', rn.DtNoviUtovaraCerade,  rn.DtUtovaraCerade)
                                      END) AS RelevantniDatum,
                                     
                                      (
                                      CASE 
                                         WHEN rn.Scenario in (13,26) THEN rn.MestoPreuzimanjaKontejnera
                                         WHEN rn.Scenario in (7,23) THEN rn.MestoPreuzimanjaKontejnera
                                     END
                                     ) MestoPreuzimanjaKontejnera,
                                     (CASE 
                                          WHEN rn.Scenario in (13,26) THEN 0
                                         WHEN rn.Scenario in (7,23) THEN rn.MestoUtovara
                                     END) MestoUtovara,
                                     (
                                     CASE 
                                         WHEN rn.Scenario in (13,26,7,23) THEN rn.MestoSpustanjaPunog
                                     END) MestoIstovara, rn.Uvoz, rn.Scenario
                            FROM RadniNalogDrumski rn
                            INNER JOIN VrstaManipulacije vm ON vm.ID = rn.IDVrstaManipulacije
                            INNER JOIN UvozKonacna uk ON uk.ID = rn.KontejnerID
                            LEFT JOIN MestaUtovara mi ON mi.id = uk.MestoIstovara 
                            LEFT JOIN MestaUtovara mu ON mu.id = rn.MestoUtovara
                            LEFT JOIN Partnerji pa ON pa.PaSifra = uk.Nalogodavac3
                            WHERE rn.Uvoz = 1 AND ISNULL(rn.RadniNalogOtkazan, 0) <> 1 AND ISNULL(rn.KamionID,0) = 0 {dodatniUslovTipTransporta}

                            UNION ALL
                            SELECT  pa.PaNaziv AS Nalogodavac,IsNull(rn.OdobrioPlaner,0) AS  OdobrioPlaner,
                                     u.Nalogodavac3 AS NalogodavacID,
			                         u.BrojKontejnera,
                                     rn.NalogID,
                                     '' AS Kamion,
			                         rn.DatumUtovara,
                                     rn.DatumIstovara,
                                     CASE  when rn.DtNoviPreuzimanjaKontejnera > '1900-01-01' THEN rn.DtNoviPreuzimanjaKontejnera ELSE rn.DtPreuzimanjaPraznogKontejnera END AS DtPreuzimanjaPraznogKontejnera,
                                     rn.ID ,
                                    
                                    rn.TipTransporta,
                                    ( CASE 
                                        WHEN rn.Scenario in (13,26) THEN IIF(rn.DtNoviPreuzimanjaKontejnera > '1900-01-01', rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera)
                                        WHEN rn.Scenario in (7,23) THEN IIF(rn.DtNoviUtovaraKontejnera > '1900-01-01', rn.DtNoviUtovaraKontejnera,rn.DatumUtovara)
                                        WHEN rn.Scenario in  (8,24,9,25) THEN IIF(rn.DtNoviUtovaraCerade > '1900-01-01', rn.DtNoviUtovaraCerade,  rn.DtUtovaraCerade)
                                      END) AS RelevantniDatum,
                                     
                                      (
                                      CASE 
                                         WHEN rn.Scenario in (13,26) THEN rn.MestoPreuzimanjaKontejnera
                                         WHEN rn.Scenario in (7,23) THEN rn.MestoPreuzimanjaKontejnera
                                     END
                                     ) MestoPreuzimanjaKontejnera,
                                     (CASE 
                                          WHEN rn.Scenario in (13,26) THEN 0
                                          WHEN rn.Scenario in (7,23) THEN rn.MestoUtovara
                                     END) MestoUtovara,
                                     (
                                     CASE 
                                         WHEN rn.Scenario in (13,26,7,23) THEN rn.MestoSpustanjaPunog
                                     END) MestoIstovara, rn.Uvoz,rn.Scenario
                            FROM RadniNalogDrumski rn
                            INNER JOIN VrstaManipulacije vm ON vm.ID = rn.IDVrstaManipulacije
                            INNER JOIN Uvoz u ON u.ID = rn.KontejnerID
                            LEFT JOIN MestaUtovara mi ON mi.id = u.MestoIstovara 
                            LEFT JOIN MestaUtovara mu ON mu.id = rn.MestoUtovara
                            LEFT JOIN Partnerji pa ON pa.PaSifra = u.Nalogodavac3
                            WHERE rn.Uvoz = 1 AND ISNULL(rn.RadniNalogOtkazan, 0) <> 1 AND ISNULL(rn.KamionID,0) = 0 {dodatniUslovTipTransporta}
 
                            UNION ALL
                            SELECT   pa.PaNaziv AS Nalogodavac,IsNull(rn.OdobrioPlaner,0) AS  OdobrioPlaner,
                                     rn.Klijent AS NalogodavacID,
			                         rn.BrojKontejnera,
                                     rn.NalogID,
                                     '' AS Kamion,
			                         ( CASE 
                                         WHEN rn.Scenario in (13,26,7,23) THEN IIF(rn.DtNoviPreuzimanjaKontejnera > '1900-01-01', rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera)
                                        --WHEN rn.Scenario in (26) THEN IIF(rn.DtNoviUtovaraKontejnera > '1900-01-01', rn.DtNoviUtovaraKontejnera, rn.DatumUtovara)
                                     END) AS DatumUtovara,
                                     ( CASE 
                                        WHEN rn.Scenario in (13,26,7,23) THEN IIF(rn.DtNoviSpustanja > '1900-01-01', rn.DtNoviSpustanja, rn.DtSpustanja)
                                     END) AS DatumIstovara,
                                     CASE  when rn.DtNoviPreuzimanjaKontejnera > '1900-01-01' THEN rn.DtNoviPreuzimanjaKontejnera ELSE rn.DtPreuzimanjaPraznogKontejnera END AS DtPreuzimanjaPraznogKontejnera,
                                     rn.ID ,
                                     
                                     rn.TipTransporta,
                                    ( CASE 
                                        WHEN rn.Scenario in (13,26,7,23) THEN IIF(rn.DtNoviPreuzimanjaKontejnera > '1900-01-01', rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera)
                                          WHEN rn.Scenario in  (8,24,9,25) THEN IIF(rn.DtNoviUtovaraCerade > '1900-01-01', rn.DtNoviUtovaraCerade,  rn.DtUtovaraCerade)
                                      END) AS RelevantniDatum,
                                        (CASE 
                                            WHEN rn.Scenario in (13,26) THEN rn.MestoPreuzimanjaKontejnera
                                            WHEN rn.Scenario in (7,23) THEN rn.MestoPreuzimanjaKontejnera
                                        END
                                        ) MestoPreuzimanjaKontejnera,
                                        (CASE 
                                            WHEN rn.Scenario in (13,26) THEN 0
                                            WHEN rn.Scenario in (7,23) THEN rn.MestoUtovara
                                        END) MestoUtovara,
                                        (
                                        CASE 
                                            WHEN rn.Scenario in (13,26,7,23) THEN rn.MestoSpustanjaPunog
                                        END) MestoIstovara, rn.Uvoz,rn.Scenario
                            FROM RadniNalogDrumski rn
                            LEFT JOIN Partnerji pa ON pa.PaSifra = rn.Klijent
                          
                            WHERE rn.Uvoz IN (2, 3, 4, 5 ) AND rn.NalogID > 0 AND ISNULL(rn.KamionID,0) = 0 {dodatniUslovTipTransporta} 
                        ) AS x
                            LEFT JOIN MestaUtovara mu ON mu.id = x.MestoUtovara 
                            LEFT JOIN KontejnerskiTerminali mi on  x.MestoIstovara = mi.ID 
                            LEFT JOIN MestaUtovara mp on  x.MestoPreuzimanjaKontejnera = mp.ID 
                        WHERE CONVERT(date, x.RelevantniDatum) = @DatumZaProveru  AND OdobrioPlaner > 0
                     
                        ORDER BY NalogID DESC
                        ";
            using (SqlConnection conn = new SqlConnection(connection))
            using (SqlCommand cmd = new SqlCommand(select, conn))
            {
                if (koristiFilterTipa)
                    cmd.Parameters.AddWithValue("@TipTransporta", selektovaniTip);
                cmd.Parameters.AddWithValue("@DatumZaProveru", SqlDbType.Date).Value = datumZaProveru.Date;
         

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataSet ds = new DataSet();
                da.Fill(ds);

                dataGridView2.ReadOnly = true;
                dataGridView2.DataSource = ds.Tables[0];
            }


            PodesiDatagridView(dataGridView2);
            dataGridView2.RowHeadersWidth = 30;

            if (dataGridView2.Columns.Contains("ID"))
            {
                dataGridView2.Columns["ID"].Visible = false;
            }
            if (dataGridView2.Columns.Contains("KamionID"))
            {
                dataGridView2.Columns["KamionID"].Visible = false;
            }
            if (dataGridView2.Columns.Contains("RadniNalogOtkazan"))
            {
                dataGridView2.Columns["RadniNalogOtkazan"].Visible = false;
            }
            if (dataGridView2.Columns.Contains("Scenario"))
            {
                dataGridView2.Columns["Scenario"].Visible = false;
            }
            if (dataGridView2.Columns.Contains("NalogodavacID"))
            {
                dataGridView2.Columns["NalogodavacID"].Visible = false;
            }

            if (dataGridView2.Columns.Contains("TipTransporta"))
            {
                dataGridView2.Columns["TipTransporta"].Visible = false;
            }
            if (dataGridView2.Columns.Contains("DtPreuzimanjaPraznogKontejnera"))
            {
                dataGridView2.Columns["DtPreuzimanjaPraznogKontejnera"].Visible = false;
            }
            if (dataGridView2.Columns.Contains("RelevantniDatum"))
            {
                dataGridView2.Columns["RelevantniDatum"].Visible = false;
            }
            

            // Postavi proporcije samo za vidljive kolone
            float totalWeight = 100f;
            float relacijaWeight = 20f;
            float nalogodavacWeight = 15f;
            if (dataGridView2.Columns.Contains("NalogID"))
            {
                var col = dataGridView2.Columns["NalogID"];
                col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;  // ključno!
                col.Width = 60;
                col.MinimumWidth = 60;  // opciono
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            // Postavi dve glavne
            if (dataGridView2.Columns.Contains("Relacija"))
                dataGridView2.Columns["Relacija"].FillWeight = relacijaWeight;
            if (dataGridView2.Columns.Contains("Nalogodavac"))
                dataGridView2.Columns["Nalogodavac"].FillWeight = nalogodavacWeight;

            // Izračunaj preostalo za ostale kolone
            var visibleCols = dataGridView2.Columns.Cast<DataGridViewColumn>()
                .Where(c => c.Visible && c.Name != "Relacija" && c.Name != "Nalogodavac" && c.Name != "NalogID")
                .ToList();

            float preostalo = totalWeight - relacijaWeight - nalogodavacWeight ;
            float weightPoKoloni = visibleCols.Count > 0 ? preostalo / visibleCols.Count : 0;

            foreach (var col in visibleCols)
                col.FillWeight = weightPoKoloni;
        }

        private void RefreshDataGrid3()
        {
            SqlConnection conn = new SqlConnection(connection);
            List<string> statusi = new List<string>();
            using (conn)
            {
                conn.Open();

       
                // 2. Priprema statusa za upit
                string statusiZaUpit = string.Join(",", statusi
                    .Select(s => s.Trim())
                    .Where(s => int.TryParse(s, out _)));

                //3.  Određivanje datuma za proveru (DatumIstovara)
                int brojDana = Convert.ToInt32(cboDani.SelectedValue);
                DateTime datumZaProveru = DateTime.Today.AddDays(brojDana);

          
                string uslovTipVozila = "1 = 1 ";

                if (_tipoviIn?.Any() == true)
                {
                    string lista = string.Join(",", _tipoviIn);
                    uslovTipVozila += $" AND x.VlasnistvoLegeta IN ({lista}) ";
                }

                if (_tipoviNotIn?.Any() == true)
                {
                    string lista = string.Join(",", _tipoviNotIn);
                    uslovTipVozila += $" AND x.VlasnistvoLegeta NOT IN ({lista}) ";
                }

                var select = $@"
                            SELECT   
                               x.ID,
                               LTRIM(RTRIM( x.Nalogodavac)) AS Nalogodavac, 
                               CASE 
                                    WHEN x.MestoUtovara = 0  OR x.MestoUtovara IS NULL
                                        THEN CONCAT(Ltrim(Rtrim(mp.naziv)), ' - ', Ltrim(Rtrim(mi.naziv)))
                                    ELSE 
                                         CONCAT(Ltrim(Rtrim(mp.naziv)), ' - ', Ltrim(Rtrim(mu.naziv)), ' - ', Ltrim(Rtrim(mi.naziv)))
                                END AS Relacija,
                                 CONVERT(VARCHAR,x.DatumIstovara,104) AS DatumIstovara, 
                                LTRIM(RTRIM(x.Prevoznik)) AS Prevoznik, 
                                LTRIM(RTRIM(x.Vozac)) AS Vozac,
                                LTRIM(RTRIM(x.Kamion)) AS Kamion, 
                                x.NalogID, 
                                x.PoslataNajava,
                                x.NajavuPoslao, 
                                x.SlanjeNajave, 
                                ISNULL(x.Status, 0) AS Status,
                                ISNULL(x.StatusID, 0) AS StatusID,
                                x.TehnickiNeispravan,
								x.DatumZaSortiranje,
		                        x.Uvoz,
		                        x.PolaznaCarinarnica,
		                        x.OdredisnaCarinarnica,
                                x.VlasnistvoLegeta,
                                x.TipTransporta,
                                x.Scenario,
                                CASE WHEN COUNT(prn.id) > 0 THEN 'True' else 'False' end as Protokol


                            FROM 
                            (
                                -- Deo 1 (Izvoz)
                                SELECT rn.ID, IsNull(rn.OdobrioPlaner,0) AS  OdobrioPlaner, i.Scenario,
                                       LTRIM(RTRIM(pa.PaNaziv)) AS Nalogodavac, 
                                       au.Vozac,
                                       au.RegBr AS Kamion, 
                                       au.VlasnistvoLegeta,
                                      ( CASE 
                                        WHEN i.Scenario in (13,26,7,23) THEN IIF(i.PlaniranDtSpustanjaPunog > '1900-01-01', i.PlaniranDtSpustanjaPunog, i.PlaniraniDtSpustanjaKontejnera)
                                      END) AS DatumIstovara,
                                      
                                       rn.NalogID, p.PaNaziv AS Prevoznik, 
                                       rn.PoslataNajava, Rtrim(dk.DeIme) + ' ' + Rtrim(dk.DePriimek) AS NajavuPoslao, 
                                       CONVERT(VARCHAR,rn.NajavaPoslataDatum,104) AS SlanjeNajave,
                                       rn.Status, rn.Status AS StatusID , CASE WHEN ap.VoziloID IS NOT NULL THEN 1 ELSE 0 END AS TehnickiNeispravan,
                                    (
                                     CASE 
                                        WHEN i.Scenario in (13,26) THEN IIF(i.PlaniranDtPreuzimanjaPunog > '1900-01-01', i.PlaniranDtPreuzimanjaPunog, i.DtPreuzimanjaPunog)
                                        WHEN i.Scenario in (7,23) THEN IIF(i.PlaniranDtUtovaraKontejnera > '1900-01-01', i.PlaniranDtUtovaraKontejnera, i.PlaniraniDatumUtovara)
                                        WHEN i.Scenario in (8,24,9,25) THEN IIF(i.PlaniranDtUtovaraCerade > '1900-01-01', i.PlaniranDtUtovaraCerade, i.PlaniraniDtUtovaraCerade)
                                    END
                                    ) DatumZaSortiranje,
                                    (
                                     CASE 
                                        WHEN i.Scenario in (13,26) THEN i.MestoPreuzimanja
                                        WHEN i.Scenario in (7,23) THEN i.MestoPreuzimanja
                                    END
                                    ) MestoPreuzimanjaKontejnera,
                                     (
                                    CASE 
                                        WHEN i.Scenario in (13,26) THEN 0
                                        WHEN i.Scenario in (7,23) THEN i.MesoUtovara
                                    END
                                    ) MestoUtovara,

                                    (
                                     CASE 
                                        WHEN i.Scenario in (13,26,7,23) THEN i.MestoPreuzimanja2
                                    END
                                    ) MestoIstovara,
									  -- CASE WHEN TipTransporta = 2 THEN (CONVERT(date, rn.DatumUtovara)) ELSE  rn.DtPreuzimanjaPraznogKontejnera END  AS DatumZaSortiranje,
								       rn.Uvoz,i.MestoCarinjenja as polaznaCarinarnica, i.OdredisnaCarinarnica AS OdredisnaCarinarnica, ISNULL(i.Cirada,0) AS TipTransporta
                                FROM RadniNalogDrumski rn 
                                LEFT JOIN Delavci dk ON dk.DeSifra = rn.NajavuPoslaoKorisnik 
                                INNER JOIN Automobili au ON au.ID = rn.KamionID 
                                INNER JOIN Izvoz i ON i.ID = rn.KontejnerID 
                                LEFT JOIN MestaUtovara mu on i.MesoUtovara = mu.ID 
                                LEFT JOIN MestaUtovara mi on rn.MestoIstovara = mi.ID
                                LEFT JOIN Partnerji pa ON pa.PaSifra = i.Klijent3 
                                LEFT JOIN Partnerji p ON au.PartnerID = p.PaSifra 
                                LEFT JOIN StatusVozila sv ON sv.ID = rn.Status 
                                LEFT JOIN AutomobiliTehnickiProblem ap ON au.ID = ap.VoziloID AND CAST(ap.Datum AS date) = @DatumZaProveru
                                WHERE rn.Uvoz = 0 AND ISNULL(RadniNalogOtkazan, 0) <> 1 AND rn.KamionID IS NOT NULL AND rn.KamionID != 0 
                                      AND ISNULL(rn.Arhiviran, 0) <> 1 
                                  
                                UNION ALL 
                                -- Deo 2 (IzvozKonacna)
                                SELECT rn.ID, IsNull(rn.OdobrioPlaner,0) AS  OdobrioPlaner,ik.Scenario,
                                       LTRIM(RTRIM(pa.PaNaziv)) AS Nalogodavac,  
                                       au.Vozac,
                                       au.RegBr AS Kamion, 
                                       au.VlasnistvoLegeta,
                                       ( CASE 
                                         WHEN ik.Scenario in (13,26,7,23) THEN IIF(ik.PlaniranDtSpustanjaPunog > '1900-01-01', ik.PlaniranDtSpustanjaPunog, ik.PlaniraniDtSpustanjaKontejnera)
                                       END) AS DatumIstovara,
                                       rn.NalogID, p.PaNaziv AS Prevoznik, 
                                       rn.PoslataNajava, Rtrim(dk.DeIme) + ' ' + Rtrim(dk.DePriimek) AS NajavuPoslao, 
                                       CONVERT(VARCHAR,rn.NajavaPoslataDatum,104) AS SlanjeNajave,
                                       rn.Status, rn.Status AS StatusID , CASE WHEN ap.VoziloID IS NOT NULL THEN 1 ELSE 0 END AS TehnickiNeispravan,
									   (CASE 
                                            WHEN ik.Scenario in (13,26) THEN IIF(ik.PlaniranDtPreuzimanjaPunog > '1900-01-01', ik.PlaniranDtPreuzimanjaPunog, ik.DtPreuzimanjaPunog)
                                            WHEN ik.Scenario in (7,23) THEN IIF(ik.PlaniranDtUtovaraKontejnera > '1900-01-01', ik.PlaniranDtUtovaraKontejnera, ik.PlaniraniDatumUtovara)
                                            WHEN ik.Scenario in (8,24,9,25) THEN IIF(ik.PlaniranDtUtovaraCerade > '1900-01-01', ik.PlaniranDtUtovaraCerade, ik.PlaniraniDtUtovaraCerade)      
                                       END) AS DatumZaSortiranje,
                                       (
                                         CASE 
                                            WHEN ik.Scenario in (13,26) THEN ik.MestoPreuzimanja
                                            WHEN ik.Scenario in (7,23) THEN ik.MestoPreuzimanja
                                        END
                                        ) MestoPreuzimanjaKontejnera,
                                         (
                                        CASE 
                                            WHEN ik.Scenario in (13,26) THEN 0
                                            WHEN ik.Scenario in (7,23) THEN ik.MesoUtovara
                                        END
                                        ) MestoUtovara,
                                        (
                                        CASE 
                                            WHEN ik.Scenario in (13,26,7,23) THEN ik.MestoPreuzimanja2
                                        END) MestoIstovara,
                                       --CASE WHEN TipTransporta = 2 THEN (CONVERT(date, rn.DatumUtovara)) ELSE  rn.DtPreuzimanjaPraznogKontejnera END  AS DatumZaSortiranje,
								       rn.Uvoz,ik.MestoCarinjenja as polaznaCarinarnica, ik.OdredisnaCarinarnica AS OdredisnaCarinarnica ,  ISNULL(ik.Cirada,0) AS TipTransporta
                                FROM RadniNalogDrumski rn 
                                LEFT JOIN Delavci dk ON dk.DeSifra = rn.NajavuPoslaoKorisnik 
                                INNER JOIN Automobili au ON au.ID = rn.KamionID 
                                INNER JOIN IzvozKonacna ik ON ik.ID = rn.KontejnerID 
                                LEFT join MestaUtovara mu on ik.MesoUtovara = mu.ID
                                LEFT join MestaUtovara mi on rn.MestoIstovara = mi.ID
                                LEFT JOIN Partnerji pa ON pa.PaSifra = ik.Klijent3 
                                LEFT JOIN Partnerji p ON au.PartnerID = p.PaSifra 
                                LEFT JOIN StatusVozila sv ON sv.ID = rn.Status 
                                LEFT JOIN AutomobiliTehnickiProblem ap ON au.ID = ap.VoziloID AND CAST(ap.Datum AS date) = @DatumZaProveru
                                WHERE rn.Uvoz = 0 AND rn.KamionID IS NOT NULL AND ISNULL(RadniNalogOtkazan, 0) <> 1 AND rn.KamionID != 0 
                                      AND ISNULL(rn.Arhiviran, 0) <> 1
                                
                                UNION ALL 
                                -- Deo 3 (UvozKonacna)
                                SELECT rn.ID, IsNull(rn.OdobrioPlaner,0) AS  OdobrioPlaner,rn.Scenario,
                                       LTRIM(RTRIM(pa.PaNaziv)) AS Nalogodavac,  
                                       au.Vozac,
                                       au.RegBr AS Kamion,
                                       au.VlasnistvoLegeta, 
                                       rn.DatumIstovara, 
                                       rn.NalogID, p.PaNaziv AS Prevoznik, 
                                       rn.PoslataNajava, Rtrim(dk.DeIme) + ' ' + Rtrim(dk.DePriimek) AS NajavuPoslao, 
                                       CONVERT(VARCHAR,rn.NajavaPoslataDatum,104) AS SlanjeNajave,
                                       rn.Status, rn.Status AS StatusID , CASE WHEN ap.VoziloID IS NOT NULL THEN 1 ELSE 0 END AS TehnickiNeispravan,
									   ( CASE 
                                        WHEN rn.Scenario in (13,26) THEN IIF(rn.DtNoviPreuzimanjaKontejnera > '1900-01-01', rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera)
                                        WHEN rn.Scenario in (7,23) THEN IIF(rn.DtNoviUtovaraKontejnera > '1900-01-01', rn.DtNoviUtovaraKontejnera,rn.DatumUtovara)
                                        END) AS DatumZaSortiranje,
                                  (
                                         CASE 
                                            WHEN uk.Scenario in (13,26) THEN rn.MestoPreuzimanjaKontejnera
                                            WHEN uk.Scenario in (7,23) THEN rn.MestoPreuzimanjaKontejnera
                                        END
                                        ) MestoPreuzimanjaKontejnera,
                                         (
                                        CASE 
                                            WHEN uk.Scenario in (13,26) THEN 0
                                            WHEN uk.Scenario in (7,23) THEN rn.MestoUtovara
                                        END
                                        ) MestoUtovara,
                                        (
                                        CASE 
                                            WHEN rn.Scenario in (13,26,7,23) THEN rn.MestoSpustanjaPunog
                                            END) MestoIstovara,
                                      --CASE WHEN TipTransporta = 2 THEN (CONVERT(date, rn.DatumUtovara)) ELSE  rn.DtPreuzimanjaPraznogKontejnera END  AS DatumZaSortiranje,
								       rn.Uvoz,  0 as polaznaCarinarnica,  uk.OdredisnaCarina as OdredisnaCarinarnica , 2 AS TipTransporta
                                FROM RadniNalogDrumski rn 
                                LEFT JOIN Delavci dk ON dk.DeSifra = rn.NajavuPoslaoKorisnik 
                                INNER JOIN Automobili au ON au.ID = rn.KamionID 
                                INNER JOIN UvozKonacna uk ON uk.ID = rn.KontejnerID 
                                LEFT JOIN MestaUtovara mu on  rn.MestoUtovara = mu.ID
                                LEFT JOIN MestaUtovara mi on  uk.MestoIstovara = mi.ID 
                                LEFT JOIN Partnerji pa ON pa.PaSifra = uk.Nalogodavac3 
                                LEFT JOIN Partnerji p ON au.PartnerID = p.PaSifra 
                                LEFT JOIN StatusVozila sv ON sv.ID = rn.Status 
                                LEFT JOIN AutomobiliTehnickiProblem ap ON au.ID = ap.VoziloID AND CAST(ap.Datum AS date) = @DatumZaProveru
                                WHERE rn.Uvoz = 1 AND rn.KamionID IS NOT NULL AND ISNULL(RadniNalogOtkazan, 0) <> 1 AND rn.KamionID != 0 
                                      AND ISNULL(rn.Arhiviran, 0) <> 1
                                 
                                UNION ALL 
                                -- Deo 4 (Uvoz)
                                SELECT rn.ID, IsNull(rn.OdobrioPlaner,0) AS  OdobrioPlaner,rn.Scenario,
                                       LTRIM(RTRIM(pa.PaNaziv)) AS Nalogodavac, 
                                       au.Vozac,
                                       au.RegBr AS Kamion, 
                                       au.VlasnistvoLegeta,
                                      rn.DatumIstovara, 
                                       rn.NalogID, p.PaNaziv AS Prevoznik, 
                                       rn.PoslataNajava, Rtrim(dk.DeIme) + ' ' + Rtrim(dk.DePriimek) AS NajavuPoslao, 
                                       CONVERT(VARCHAR,rn.NajavaPoslataDatum,104) AS SlanjeNajave,
                                       rn.Status, rn.Status AS StatusID , CASE WHEN ap.VoziloID IS NOT NULL THEN 1 ELSE 0 END AS TehnickiNeispravan,
                                        ( CASE 
                                            WHEN rn.Scenario in (13,26) THEN IIF(rn.DtNoviPreuzimanjaKontejnera > '1900-01-01', rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera)
                                            WHEN rn.Scenario in (7,23) THEN IIF(rn.DtNoviUtovaraKontejnera > '1900-01-01', rn.DtNoviUtovaraKontejnera,rn.DatumUtovara)
                                           END) AS DatumZaSortiranje,
                                         (
                                         CASE 
                                            WHEN rn.Scenario in (13,26) THEN rn.MestoPreuzimanjaKontejnera
                                            WHEN rn.Scenario in (7,23) THEN rn.MestoPreuzimanjaKontejnera
                                        END
                                        ) MestoPreuzimanjaKontejnera,
                                        (CASE 
                                             WHEN rn.Scenario in (13,26) THEN 0
                                            WHEN rn.Scenario in (7,23) THEN rn.MestoUtovara
                                        END) MestoUtovara,
                                        (
                                        CASE 
                                            WHEN rn.Scenario in (13,26,7,23) THEN rn.MestoSpustanjaPunog
                                        END) MestoIstovara,
									  -- CASE WHEN TipTransporta = 2 THEN (CONVERT(date, rn.DatumUtovara)) ELSE  rn.DtPreuzimanjaPraznogKontejnera END  AS DatumZaSortiranje,
								       rn.Uvoz,  0 as polaznaCarinarnica, u.OdredisnaCarina as OdredisnaCarinarnica , 2 AS TipTransporta
                                FROM RadniNalogDrumski rn 
                                LEFT JOIN Delavci dk ON dk.DeSifra = rn.NajavuPoslaoKorisnik 
                                INNER JOIN Automobili au ON au.ID = rn.KamionID 
                                INNER JOIN Uvoz u ON u.ID = rn.KontejnerID 
                                LEFT JOIN Partnerji pa ON pa.PaSifra = u.Nalogodavac3 
                                LEFT JOIN Partnerji p ON au.PartnerID = p.PaSifra 
                                LEFT JOIN StatusVozila sv ON sv.ID = rn.Status 
                                LEFT JOIN MestaUtovara mu on  rn.MestoUtovara = mu.ID
                                LEFT JOIN MestaUtovara mi on  u.MestoIstovara = mi.ID
                                LEFT JOIN AutomobiliTehnickiProblem ap ON au.ID = ap.VoziloID AND CAST(ap.Datum AS date) = @DatumZaProveru
                                WHERE rn.Uvoz = 1 AND rn.KamionID IS NOT NULL AND ISNULL(RadniNalogOtkazan, 0) <> 1 AND rn.KamionID != 0 
                                      AND ISNULL(rn.Arhiviran, 0) <> 1 
                                   
                                UNION ALL 
                                -- Deo 5 (Ostali drumski)
                                SELECT rn.ID, IsNull(rn.OdobrioPlaner,0) AS  OdobrioPlaner, rn.Scenario,
                                       LTRIM(RTRIM(pa.PaNaziv)) AS Nalogodavac,  
                                       au.Vozac,
                                       au.RegBr AS Kamion,
                                       au.VlasnistvoLegeta, 
                                       ( CASE 
                                         WHEN rn.Scenario in (13,26,7,23) THEN IIF(rn.DtNoviSpustanja > '1900-01-01', rn.DtNoviSpustanja, rn.DtSpustanja)
                                       END) AS DatumIstovara,
                                       rn.NalogID, p.PaNaziv AS Prevoznik, 
                                       rn.PoslataNajava, Rtrim(dk.DeIme) + ' ' + Rtrim(dk.DePriimek) AS NajavuPoslao, 
                                       CONVERT(VARCHAR,rn.NajavaPoslataDatum,104) AS SlanjeNajave,
                                       rn.Status, rn.Status AS StatusID , CASE WHEN ap.VoziloID IS NOT NULL THEN 1 ELSE 0 END AS TehnickiNeispravan,
                                        ( CASE 
                                        WHEN rn.Scenario in (13,26) THEN IIF(rn.DtNoviPreuzimanjaKontejnera > '1900-01-01', rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera)
                                        WHEN rn.Scenario in (7,23) THEN IIF(rn.DtNoviUtovaraKontejnera > '1900-01-01', rn.DtNoviUtovaraKontejnera,rn.DatumUtovara)
                                        WHEN rn.Scenario in (8,24,9,25) THEN IIF(rn.DtNoviUtovaraCerade > '1900-01-01', rn.DtNoviUtovaraCerade,  rn.DtUtovaraCerade)
                                      END) AS DatumZaSortiranje,
                                        (CASE 
                                            WHEN rn.Scenario in (13,26) THEN rn.MestoPreuzimanjaKontejnera
                                            WHEN rn.Scenario in (7,23) THEN rn.MestoPreuzimanjaKontejnera
                                        END
                                        ) MestoPreuzimanjaKontejnera,
                                        (CASE 
                                            WHEN rn.Scenario in (13,26) THEN 0
                                            WHEN rn.Scenario in (7,23) THEN rn.MestoUtovara
                                        END) MestoUtovara,
                                        (
                                        CASE 
                                            WHEN rn.Scenario in (13,26,7,23) THEN rn.MestoSpustanjaPunog
                                        END) MestoIstovara,
									 --  CASE WHEN TipTransporta = 2 THEN (CONVERT(date, rn.DatumUtovara)) ELSE  rn.DtPreuzimanjaPraznogKontejnera END  AS DatumZaSortiranje,
								       rn.Uvoz ,rn.PolaznaCarinarnica, rn.OdredisnaCarinarnica as OdredisnaCarinarnica, IsNUll(rn.TipTransporta,0) AS TipTransporta
                                FROM RadniNalogDrumski rn 
                                LEFT JOIN Delavci dk ON dk.DeSifra = rn.NajavuPoslaoKorisnik 
                                INNER JOIN Automobili au ON au.ID = rn.KamionID 
                                LEFT JOIN Partnerji pa ON pa.PaSifra = rn.Klijent 
                                LEFT JOIN Partnerji p ON au.PartnerID = p.PaSifra 
                                LEFT JOIN MestaUtovara mu on  rn.MestoUtovara = mu.ID
                                LEFT JOIN MestaUtovara mi on  rn.MestoIstovara = mi.ID
                                LEFT JOIN StatusVozila sv ON sv.ID = rn.Status 
                                LEFT JOIN AutomobiliTehnickiProblem ap ON au.ID = ap.VoziloID AND CAST(ap.Datum AS date) = @DatumZaProveru
                                WHERE rn.Uvoz IN (2, 3, 4, 5) AND rn.NalogID > 0 AND ISNULL(RadniNalogOtkazan, 0) <> 1 AND rn.KamionID IS NOT NULL AND rn.KamionID != 0
                                      AND ISNULL(rn.Arhiviran, 0) <> 1 
                                   
                            ) AS x
                                LEFT JOIN MestaUtovara mu on  x.MestoUtovara = mu.ID
                                LEFT JOIN KontejnerskiTerminali mi on  x.MestoIstovara = mi.ID 
                                LEFT JOIN MestaUtovara mp on  x.MestoPreuzimanjaKontejnera = mp.ID 
                                LEFT JOIN (SELECT tt.ID AS ScenarioID, m.TipNalogaID, tt.TipTransporta, tt.PolaznaCI, tt.OdredisnaCI
                                        FROM ScenarijaTokaTransporta tt
                                        JOIN MapiranjeTipaNaloga m ON tt.VrstaNaloga = m.VrstaNaloga
                                         ) AS IdentifikatorScenarija ON 
                                         IdentifikatorScenarija.TipTransporta = x.VlasnistvoLegeta -- Uzimamo tip iz vrste vozila koja prevozi
                                         AND IdentifikatorScenarija.TipNalogaID = x.Uvoz -- To je 0,3,5...
                                         -- Ovde dodaš logiku za CI (npr. provera da li su polja za CI popunjena)
                                         AND IdentifikatorScenarija.PolaznaCI = (CASE WHEN x.PolaznaCarinarnica IS NOT NULL AND x.PolaznaCarinarnica > 0 THEN 1 ELSE 0 END) 
                                         AND IdentifikatorScenarija.OdredisnaCI = (CASE WHEN x.OdredisnaCarinarnica IS NOT NULL AND x.OdredisnaCarinarnica > 0 THEN 1 ELSE 0 END)
                                LEFT JOIN ProtokolRadniNalogDrumski  prn on x.ID = prn.RadniNalogDrumskiID
                                -- Sada spajamo sa spojnom tabelom preko izračunatog Scenarija
                                LEFT JOIN ScenarioTokTransporta_Statusi sts ON 
                                            sts.ScenarioID = IdentifikatorScenarija.ScenarioID 
                                            AND sts.Status = x.Status
                             WHERE  {uslovTipVozila} AND (x.Status IS NULL OR ISNULL(sts.JesteZavrsni, 0) = 0) AND OdobrioPlaner > 1
                            GROUP BY 
                                x.ID,
                                x.Nalogodavac, 
                                x.Vozac,
                                x.Kamion, 
                                x.DatumIstovara, 
                                x.NalogID, 
                                x.Prevoznik, 
                                x.PoslataNajava,
                                x.NajavuPoslao, 
                                x.SlanjeNajave, 
                                x.Status,
                                x.StatusID,
                                x.TehnickiNeispravan,
								x.DatumZaSortiranje,
		                        x.Uvoz,
		                        x.polaznaCarinarnica,
                                mu.Naziv,
                                mi.Naziv,
                                mp.Naziv,
                                x.MestoUtovara,
		                        x.OdredisnaCarinarnica,
                                x.VlasnistvoLegeta,
                                x.TipTransporta,
                                x.Scenario

                            ORDER BY 
                                 x.DatumZaSortiranje,x.DatumIstovara ASC";
                var da = new SqlDataAdapter(select, conn);
                da.SelectCommand.Parameters.Add("@DatumZaProveru", SqlDbType.Date)
                            .Value = datumZaProveru.Date;
                var ds = new DataSet();
                da.Fill(ds);
                mainTable = ds.Tables[0];
                dataGridView3.ReadOnly = true;
                // Napuni status listu
                var stv = "SELECT ID, LTRIM(RTRIM(Naziv)) AS Naziv FROM StatusVozila ORDER BY Naziv";
                var stvAD = new SqlDataAdapter(stv, conn);
                var stvDS = new DataSet();
                stvAD.Fill(stvDS);
                var dtStatus = stvDS.Tables[0];

                // Očisti null vrednosti
                foreach (DataRow row in mainTable.Rows)
                {
                    if (row.IsNull("Status"))
                        row["Status"] = DBNull.Value;
                }
                // Veži glavnu tabelu
                dataGridView3.DataSource = mainTable;


                DodajDugmadKolonu();
                if (!cellClickHandlerAttached)
                {
                    dataGridView3.CellClick += dataGridView3_CellContentClick;
                    cellClickHandlerAttached = true;
                }

                if (!editingControlHandlerAttached)
                {
                    dataGridView3.EditingControlShowing += dataGridView3_EditingControlShowing;
                    editingControlHandlerAttached = true;
                }

                // Napravi ComboBox kolonu za "Status"
                DataGridViewComboBoxColumn cmbStatus = new DataGridViewComboBoxColumn();
                cmbStatus.HeaderText = "Status";
                cmbStatus.Name = "Status";                // isto ime kao u DataTable
                cmbStatus.DataPropertyName = "Status";    // kolona iz mainTable
                cmbStatus.DataSource = dtStatus;          //  tabela StatusVozila
                cmbStatus.DisplayMember = "Naziv";
                cmbStatus.ValueMember = "ID";
                cmbStatus.DisplayStyle = DataGridViewComboBoxDisplayStyle.DropDownButton;
                cmbStatus.FlatStyle = FlatStyle.Flat;

                if (dataGridView3.Columns.Contains("Status"))
                    dataGridView3.Columns.Remove("Status");

                // Dodaj ComboBox kolonu na kraj 
                dataGridView3.Columns.Add(cmbStatus);

                // Omogući editovanje samo za tu kolonu
                dataGridView3.ReadOnly = false;
                foreach (DataGridViewColumn col in dataGridView3.Columns)
                {
                    if (col.Name != "Status")
                        col.ReadOnly = true;
                }
            }
    
            int colIndex = dataGridView3.Columns["PoslataNajava"].Index;

            // Ukloni originalnu kolonu
            dataGridView3.Columns.RemoveAt(colIndex);

            // Dodaj novu CheckBox kolonu
            DataGridViewCheckBoxColumn chk = new DataGridViewCheckBoxColumn();
            chk.Name = "PoslataNajava";
            chk.HeaderText = "Poslata najava";
            chk.DataPropertyName = "PoslataNajava"; // mora da se poklapa sa imenom kolone iz DataTable
            chk.TrueValue = 1;
            chk.FalseValue = 0;
            chk.ThreeState = false;

            // Ubaci novu kolonu na isto mesto
            dataGridView3.Columns.Insert(colIndex, chk);

              // Ukloni originalnu kolonu
            int colIndex1 = dataGridView3.Columns["Protokol"].Index;
            // Ubaci novu kolonu na isto mesto
            // Ukloni originalnu kolonu
            dataGridView3.Columns.RemoveAt(colIndex1);

            DataGridViewCheckBoxColumn chk1 = new DataGridViewCheckBoxColumn();
            chk1.Name = "Protokol";
            chk1.HeaderText = "Protokol";
            chk1.DataPropertyName = "Protokol"; // mora da se poklapa sa imenom kolone iz DataTable
            chk1.TrueValue = 1;
            chk1.FalseValue = 0;
            chk1.ThreeState = false;

            // Ubaci novu kolonu na isto mesto
            dataGridView3.Columns.Insert(colIndex1, chk1);

            upozorenjeTehnickiNeispravni = ""; // reset pre svakog punjenja

            foreach (DataGridViewRow row in dataGridView3.Rows)
            {
                if (row.Cells["TehnickiNeispravan"] != null &&
                    row.Cells["TehnickiNeispravan"].Value != DBNull.Value &&
                    row.Cells["TehnickiNeispravan"].Value.ToString() == "1")
                {
                    string regBr = row.Cells["Kamion"].Value?.ToString();
                    if (!string.IsNullOrWhiteSpace(regBr))
                    {
                        upozorenjeTehnickiNeispravni += $"- Kamion {regBr} koji je već dodeljen je tehnički neispravan.\n";
                    }
                }
            }

            PodesiDatagridView(dataGridView3);

            dataGridView3.RowHeadersWidth = 30; // ili bilo koja vrednost u pikselima

            string[] koloneZaSakrivanje = new string[] {
                    "ID", "KamionID", "Uvoz","StatusID", "IdsRadniNalogDrumski","TehnickiNeispravan", "VoziloDrumskog","DatumZaSortiranje", "OdredisnaCarinarnica", "PolaznaCarinarnica" ,"VlasnistvoLegeta", "TipTransporta","Scenario", "KontejnerID"
                    };
            //string[] koloneZaSakrivanje = new string[] {
            //        "ID", "KamionID", "Cena", "DtPreuzimanjaPraznogKontejnera", "AdresaUtovara", "AdresaIstovara", "MestoUtovara", "MestoIstovara", "BrojKontejnera2",
            //        "KontaktOsobaUtovarIstovar", "NapomenaZaPozicioniranje" , "OdredisnaCarina", "PolaznaCarinarnica", "PolaznaSpedicija", "OdredisnaSpedicija", "BrojKontejnera",
            //        "PDV", "Uvoz","StatusID", "DatumUtovara", "TipVozila"
            //        };

            foreach (string kolona in koloneZaSakrivanje)
            {
                if (dataGridView3.Columns.Contains(kolona))
                {
                    dataGridView3.Columns[kolona].Visible = false;
                }
            }

            if (dataGridView3.Columns.Contains("NalogID"))
            {
                dataGridView3.Columns["NalogID"].Width = 60;   
                dataGridView3.Columns["NalogID"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                dataGridView3.Columns["NalogID"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            if (dataGridView3.Columns.Contains("PoslataNajava"))
            {
                dataGridView3.Columns["PoslataNajava"].Width = 60;
                dataGridView3.Columns["PoslataNajava"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                dataGridView3.Columns["PoslataNajava"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            if (dataGridView3.Columns.Contains("Protokol"))
            {
                dataGridView3.Columns["Protokol"].Width = 60;
                dataGridView3.Columns["Protokol"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                dataGridView3.Columns["Protokol"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
            if (dataGridView3.Columns.Contains("SlanjeNajave"))
            {
                dataGridView3.Columns["SlanjeNajave"].Width = 80;
                //dataGridView3.Columns["SlanjeNajave"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                //dataGridView3.Columns["SlanjeNajave"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }
        }

        private void dataGridView3_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if (dataGridView3.CurrentCell.ColumnIndex == dataGridView3.Columns["Status"].Index && e.Control is ComboBox combo)
            {
                // 1. Ovo sprečava "zaključavanje" fokusa na comoboxu
                combo.CausesValidation = false;

                combo.SelectionChangeCommitted -= Combo_SelectionChangeCommitted;

                object trenutnaVrednost = dataGridView3.CurrentCell.Value;
                if (trenutnaVrednost == DBNull.Value) trenutnaVrednost = 0;

                DataRowView drv = dataGridView3.CurrentRow.DataBoundItem as DataRowView;
                if (drv != null)
                {
                    DataRow row = drv.Row;
                    int tip = Convert.ToInt32(row["VlasnistvoLegeta"]);
                    int tipNaloga = Convert.ToInt32(row["Uvoz"]);
                    int imaCarinuP = (row["PolaznaCarinarnica"] != DBNull.Value && Convert.ToInt32(row["PolaznaCarinarnica"]) > 0) ? 1 : 0;
                    int imaCarinuO = (row["OdredisnaCarinarnica"] != DBNull.Value && Convert.ToInt32(row["OdredisnaCarinarnica"]) > 0) ? 1 : 0;

                    DataTable dt = VratiStatuseZaScenario(tip, tipNaloga, imaCarinuP, imaCarinuO);
                    combo.DataSource = dt;
                    combo.DisplayMember = "Naziv";
                    combo.ValueMember = "ID";

                    // 2. SIGURNIJA SELEKCIJA: Ako nema vrednosti, postavi na praznu stavku (index 0)
                    if (trenutnaVrednost != null && Convert.ToInt32(trenutnaVrednost) != 0)
                        combo.SelectedValue = trenutnaVrednost;
                    else
                        combo.SelectedIndex = 0; // Podrazumevamo da je ID 0 prazna stavka

                    combo.SelectionChangeCommitted += Combo_SelectionChangeCommitted;

                    // 3. DROPDOWN TRIK: Koristimo provere da ne bismo "zaledili" UI
                    this.BeginInvoke(new MethodInvoker(() => {
                        if (dataGridView3.EditingControl != null && combo.IsHandleCreated)
                        {
                            combo.DroppedDown = true;
                        }
                    }));
                }
            }
        }

        private void Combo_SelectionChangeCommitted(object sender, EventArgs e)
        {
            ComboBox combo = sender as ComboBox;
            if (combo != null && combo.SelectedValue != null)
            {
                // 1. Upisujemo vrednost direktno u ćeliju
                dataGridView3.CurrentCell.Value = combo.SelectedValue;

                // 2. Forsiramo kraj editovanja - ovo će okinuti CellValueChanged
                dataGridView3.EndEdit();
            }
        }

        private DataTable VratiStatuseZaScenario(int tip, int nalog, int cip, int cio)
        {
            string query = @"SELECT 0 AS ID, '' AS Naziv, 0 AS Redosled
                            UNION ALL
                            SELECT s.ID, s.Naziv ,ss.Redosled
                            FROM StatusVozila s
                            JOIN ScenarioTokTransporta_Statusi ss ON s.ID = ss.Status
                            JOIN ScenarijaTokaTransporta tt ON ss.ScenarioID = tt.ID
                            JOIN MapiranjeTipaNaloga m ON tt.VrstaNaloga = m.VrstaNaloga
                            WHERE tt.TipTransporta = @tip 
                              AND m.TipNalogaID = @nalog
                              AND tt.PolaznaCI = @cip
                              AND tt.OdredisnaCI = @cio
                            ORDER BY Redosled";

            using (SqlDataAdapter da = new SqlDataAdapter(query, connection))
            {
                da.SelectCommand.Parameters.AddWithValue("@tip", tip);
                da.SelectCommand.Parameters.AddWithValue("@nalog", nalog);
                da.SelectCommand.Parameters.AddWithValue("@cip", cip);
                da.SelectCommand.Parameters.AddWithValue("@cio", cio);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }


        private void dataGridView3_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {

                var grid = dataGridView3;
                var kolona = grid.Columns[e.ColumnIndex].Name;
                int? radniNalogDrumskiID = 0;
                if (kolona == "Instrukcije")
                {

                    DataGridViewRow row = grid.Rows[e.RowIndex];

                    string idsString = row.Cells["ID"].Value?.ToString();

                    if (string.IsNullOrEmpty(idsString))
                    {
                        MessageBox.Show("Nema ID za odabrani red.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // Izvlacimo prvi ID iz stringa (samo za proveru statusa PoslataNajava)
                    
                    string prviIdString = idsString.Split(',').First().Trim();

                    if (int.TryParse(prviIdString, out int parsedID))
                    {
                        radniNalogDrumskiID = parsedID;
                    }
                    else
                    {
                        MessageBox.Show("Greška pri parsiranju ID-ja za proveru statusa.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    int? poslateInstrukcije = ProveriDaLiJePorukaPoslata(radniNalogDrumskiID);
                    if (poslateInstrukcije > 0)
                    {
                        DialogResult result = MessageBox.Show(
                            "Za ovaj nalog instrukcije su već poslate.\nDa li želite da ih ponovo pošaljete?",
                            "Upozorenje",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question);

                        if (result == DialogResult.No)
                            return; // prekid
                    }

                    List<int> idjeviZaNajavu;
                    try
                    {
                        idjeviZaNajavu = idsString
                            .Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(s => int.Parse(s.Trim()))
                            .ToList();
                    }
                    catch (FormatException)
                    {
                        MessageBox.Show("Greška u formatu ID-jeva naloga. Proverite podatke.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    DataTable detaljnaTabela = DobaviDetaljeZaNajavu(idjeviZaNajavu);
                    string nalogodavac = row.Cells["Nalogodavac"].Value?.ToString() ?? "";

                    if (detaljnaTabela.Rows.Count == 0)
                    {
                        MessageBox.Show("Nema detaljnih podataka za odabrane naloge.", "Upozorenje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    frmPregledPorukeVozacu pe = new frmPregledPorukeVozacu(detaljnaTabela, radniNalogDrumskiID);
                    pe.StartPosition = FormStartPosition.CenterParent;
                    pe.ShowDialog(this);
                }
                else  if (kolona == "Upload")
                {
                    radniNalogDrumskiID = Convert.ToInt32(grid.Rows[e.RowIndex].Cells["ID"].Value);
                    int zaposleniID = PostaviVrednostZaposleni();

                    OpenFileDialog ofd = new OpenFileDialog();
                    ofd.Title = "Odaberite fajl za upload";
                    ofd.Filter = "Svi fajlovi|*.*";

                    if (ofd.ShowDialog() == DialogResult.OK)
                    {
                        string izabraniFajl = ofd.FileName;
                        string ekstenzija = Path.GetExtension(izabraniFajl);
                        string cleanName = Path.GetFileNameWithoutExtension(izabraniFajl);

                        // Očisti naziv fajla od nedozvoljenih karaktera
                        string nazivFajla = string.Join("_", cleanName.Split(Path.GetInvalidFileNameChars())) + ekstenzija;

                        // Putanja na server
                        string targetPath = Saobracaj.Administracija.Podesavanja.Putanja("Putanje.Dokumenta") + $@"Drumski\Dokumenta\ID_{radniNalogDrumskiID}";
                        string destinacija = Path.Combine(targetPath, nazivFajla);

                        try
                        {
                            // Ako ne postoji folder, napravi ga
                            if (!Directory.Exists(targetPath))
                                Directory.CreateDirectory(targetPath);

                            // Provera da li fajl već postoji
                            if (File.Exists(destinacija))
                            {
                                DialogResult result = MessageBox.Show("Fajl sa istim imenom već postoji. Da li želite da ga zamenite?",
                                                                      "Upozorenje",
                                                                      MessageBoxButtons.YesNo,
                                                                      MessageBoxIcon.Warning);

                                if (result != DialogResult.Yes)
                                    return; // korisnik ne želi da zameni fajl
                            }

                            // Kopiraj fajl
                            File.Copy(izabraniFajl, destinacija, true);

                            // Snimi u bazu
                            InsertRadniNalogDrumski ins = new InsertRadniNalogDrumski();
                            ins.SnimiUFajlBazu(radniNalogDrumskiID, nazivFajla, destinacija, zaposleniID);

                            MessageBox.Show("Fajl uspešno sačuvan i evidentiran u bazi.");
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Greška prilikom kopiranja fajla: " + ex.Message);
                        }
                    }
                }
                else if (kolona == "Dokumenta")
                {
                    if (aktivnaFormaPregleda == null || aktivnaFormaPregleda.IsDisposed)
                    {
                        var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
                        int radniNalogID = Convert.ToInt32(grid.Rows[e.RowIndex].Cells["ID"].Value);

                        frmPregledFajlova pregled = new frmPregledFajlova(radniNalogID);
                        pregled.ShowDialog();
                    }
                }
            }
        }

        private void DodajDugmadKolonu()
        {
            // Kolona za instrukcije
            DataGridViewButtonColumn instrukcijeBtn = new DataGridViewButtonColumn();
            instrukcijeBtn.Name = "Instrukcije";
            instrukcijeBtn.HeaderText = "Instrukcije";
            instrukcijeBtn.Text = "Pošalji";
            instrukcijeBtn.UseColumnTextForButtonValue = true;
            instrukcijeBtn.Width = 70;

            DataGridViewButtonColumn uploadBtn = new DataGridViewButtonColumn();
            uploadBtn.Name = "Upload";
            uploadBtn.HeaderText = "Dokumenta";
            uploadBtn.Text = "Dodaj";
            uploadBtn.UseColumnTextForButtonValue = true;
            uploadBtn.Width = 75;

            DataGridViewButtonColumn openUploadedBtn = new DataGridViewButtonColumn();
            openUploadedBtn.Name = "Dokumenta";
            openUploadedBtn.HeaderText = ""; // prazno
            openUploadedBtn.Text = "Otvori";
            openUploadedBtn.UseColumnTextForButtonValue = true;
            openUploadedBtn.Width = 70;

            uploadBtn.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            // Dodaj ako već ne postoje
            if (!dataGridView3.Columns.Contains("Instrukcije"))
                dataGridView3.Columns.Add(instrukcijeBtn);

            if (!dataGridView3.Columns.Contains("Upload"))
                dataGridView3.Columns.Add(uploadBtn);

            if (!dataGridView3.Columns.Contains("Dokumenta"))
                dataGridView3.Columns.Add(openUploadedBtn);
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
            dgv.ColumnHeadersHeight = 30;
        }

        private void toolStripItemPregledNaloga_Click(object sender, EventArgs e)
        {
            if (_rightClickedRowIndexDG2 == null || _rightClickedRowIndexDG2 < 0)
            {
                MessageBox.Show("Molimo kliknite desnim tasterom miša na red koji želite da otvorite.");
                return;
            }

            DataGridViewRow selectedRow = dataGridView2.Rows[_rightClickedRowIndexDG2.Value];

            if (selectedRow.Cells["NalogID"].Value == null || selectedRow.Cells["NalogID"].Value == DBNull.Value)
            {
                MessageBox.Show("NalogID nije pronađen ili je nevažeći za izabrani red.");
                return;
            }
            int dan = 0;
            int nalogID = Convert.ToInt32(selectedRow.Cells["NalogID"].Value);
            int? NalogodavacID = null;
            if (selectedRow.Cells["NalogodavacID"]!=null)
                if (selectedRow.Cells["NalogodavacID"]?.Value != null && int.TryParse(selectedRow.Cells["NalogodavacID"].Value.ToString(), out int temp))
                {
                    NalogodavacID = temp;
                }
            dan = Convert.ToInt32(cboDani.SelectedValue);


            frmPregledNalogaDrumski dr = new frmPregledNalogaDrumski(_tipoviIn,_tipoviNotIn,nalogID, NalogodavacID, dan);
            dr.FormClosed += (s, args) =>
            {
                RefreshDataGrid2();
            };

            dr.Show();
        }
        private void dataGridView2_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
            {
                dataGridView2.ClearSelection();
                dataGridView2.Rows[e.RowIndex].Selected = true;
                _rightClickedRowIndexDG2 = e.RowIndex;
            }
        }

        private void dataGridView1_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var colName = "RegBr";
            var colName1 = "TipTransporta";

            if (dataGridView1.Columns.Contains(colName))
            {
                var cellValue = dataGridView1.Rows[e.RowIndex].Cells[colName].Value;
                if (cellValue != null)
                {
                    izabranaRegistracija = cellValue.ToString();
                }
            }
            if (dataGridView1.Columns.Contains(colName1))
            {
                var tipValue = dataGridView1.Rows[e.RowIndex].Cells[colName1].Value;
                izabraniTipTransporta = tipValue?.ToString() ?? "";
            }
        }

        //private void dataGridView2_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        //{
        //    if (e.RowIndex < 0) return;

        //    if (string.IsNullOrWhiteSpace(izabranaRegistracija))
        //    {
        //        MessageBox.Show("Niste izabrali registraciju iz liste vozila.", "Upozorenje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        //        return;
        //    }

        //    //  Uzimanje tipa transporta kontejnera iz grida 2
        //    string tipKontejnera = dataGridView2.Rows[e.RowIndex].Cells["TipTransporta"].Value?.ToString() ?? "";

        //    //  Provera da li se tipovi poklapaju
        //    if (!string.Equals(izabraniTipTransporta, tipKontejnera, StringComparison.OrdinalIgnoreCase))
        //    {
        //        MessageBox.Show(
        //            $"Tip prevoza za selektovani kamion " +
        //            $"nije odgovarajući tipu prevoza kontejnera.",
        //            "Nepodudaranje tipa prevoza",
        //            MessageBoxButtons.OK,
        //            MessageBoxIcon.Warning
        //        );
        //        return; // prekini — ne upisuj kamion
        //    }

        //    //string dan = "";
        //    //if ( chkDatumD.Checked)
        //    //{
        //    //    dan = " za danas ";
        //    //}
        //    //else if ( chkDatumS.Checked)
        //    //{
        //    //    dan = " za sutra ";
        //    //}
        //    string dan = "";

        //    int brojDana = Convert.ToInt32(cboDani.SelectedValue);

        //    if (brojDana == 0)
        //    {
        //        dan = " za danas ";
        //    }
        //    else if (brojDana == 1)
        //    {
        //        dan = " za 1 dan ";
        //    }
        //    else
        //    {
        //        dan = $" za {brojDana} dana ";
        //    }
        //    // Upisuje registraciju u kolonu "Kamion" bez obzira gde se klikne
        //    if (chkN.Checked == true)
        //    {
        //        var result = MessageBox.Show(
        //          $"Kamion sa registarskim tablicama {izabranaRegistracija} je {dan} već dodeljen, da li ste sigurni da želite da ga dodelite još jednom?",
        //          "Potvrda dodavanja kamiona",
        //          MessageBoxButtons.YesNo,
        //          MessageBoxIcon.Question
        //        );

        //        if (result == DialogResult.Yes)
        //            dataGridView2.Rows[e.RowIndex].Cells["Kamion"].Value = izabranaRegistracija;
        //    }
        //    else
        //        dataGridView2.Rows[e.RowIndex].Cells["Kamion"].Value = izabranaRegistracija;
        //}


        private void dataGridView2_CellMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
             if (e.RowIndex < 0 || e.ColumnIndex < 0 || string.IsNullOrWhiteSpace(izabranaRegistracija)) return;

            // PROVERA DUPLIKATA: Da li je ovaj kamion već dodeljen nekom drugom redu u gridu?
            foreach (DataGridViewRow row in dataGridView2.Rows)
            {
                if (row.Cells["Kamion"].Value?.ToString() == izabranaRegistracija)
                {
                    MessageBox.Show($"Kamion {izabranaRegistracija} je već dodat u listu za uparivanje!",
                                    "Duplikat", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                    return; // Prekida proces, ne dozvoljava dupli unos u grid
                }
            }

            // Provera tipa transporta (samo za kliknuti red)
            string tipKontejnera = dataGridView2.Rows[e.RowIndex].Cells["TipTransporta"].Value?.ToString() ?? "";
            if (!string.Equals(izabraniTipTransporta, tipKontejnera, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Tip prevoza se ne poklapa!", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int brojDana = Convert.ToInt32(cboDani.SelectedValue);
            string dan = brojDana == 0 ? " za danas " : (brojDana == 1 ? " za 1 dan " : $" za {brojDana} dana ");


            if (chkN.Checked)
            {
                var result = MessageBox.Show(
                    $"Kamion {izabranaRegistracija} je {dan} već dodeljen u bazi, želite li ponovo?",
                    "Potvrda", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                    dataGridView2.Rows[e.RowIndex].Cells["Kamion"].Value = izabranaRegistracija;
            }
            else
            {
                dataGridView2.Rows[e.RowIndex].Cells["Kamion"].Value = izabranaRegistracija;
            }
        }

        private void btnKreiraj_Click(object sender, EventArgs e)
        {
            int IzborADR = 0;
            int DaLiJeUvoz = 0; // uvoz = 1 je uvoz,  0 je izvoz
            int TipNaloga = 0; // tipNaloga = 1 je  Platforma direktno pun,  tipNaloga  = 2 je Platforma prazan pun
            int DaLiJeCarinskiPostupak = 0;
           
                DialogResult result = Saobracaj.Pomocni.MessageBoxWithCustomButton.Show(
               "Koji tip naloga kreirate?", "A.      3PI", " B.      3PU", // Message text
               "Potvrdite" // Icon
               );

                if (result == DialogResult.Cancel)
                {
                    return; // <--- AKO JE KLIKNUTO NA X, OVDE SE SVE PREKIDA
                }

                // Handle the result based on user selection
                if (result == DialogResult.Yes)
                {

                    DaLiJeUvoz = 0;

                }

                DialogResult result2 = Saobracaj.Pomocni.CustomMessageBox.Show(
               "Da li je u pitanju ADR roba?", // Message text
               "Potvrdite"
               );

                if (result2 == DialogResult.Cancel)
                {
                    return;
                }
                // Handle the result based on user selection
                if (result2 == DialogResult.Yes)
                {

                    IzborADR = 1;
                    //ipnk.UpdStornirajStavku(id); // Promeni ADR
                    // Add logic to save changes here
                }

                DialogResult result3 = Saobracaj.Pomocni.MessageBoxWithCustomButton.Show(
                                   "Nalog za drumski transport je:", "A.      Platforma direktno pun", "B.      Platforma prazan pun", // Message text
                                   "Potvrdite");

                if (result3 == DialogResult.Cancel)
                {
                    return;
                }
                // Handle the result based on user selection
                if (result3 == DialogResult.Yes)
                {

                    TipNaloga = 1;
                }
                else
                {

                    TipNaloga = 2;
                }

                Drumski.frmDrumski1 part = new frmDrumski1(tipoviIn: new List<int> { 1 }, tipoviNotIn: null, "NOVINALOG", null, IzborADR, DaLiJeUvoz, TipNaloga, DaLiJeCarinskiPostupak);
                part.FormClosed += (s, args) =>
                {
                    RefreshDataGrid2();
                };

                part.Show();
            //var parent = this.TopLevelControl as NewMain;
            //parent?.ShowChild(new frmDrumski1(tipoviIn: _tipVozila, tipoviNotIn: _listNotIn, "NOVINALOG", null, IzborADR, DaLiJeUvoz, TipNaloga, DaLiJeCarinskiPostupak), true);
            //FormCollection fc = Application.OpenForms;
            //bool bFormNameOpen = false;
            //foreach (Form frm in fc)
            //{
            //    //iterate through
            //    if (frm.Name == "frmDrumski")
            //    {
            //        bFormNameOpen = true;
            //        frm.Activate();
            //        frm.WindowState = FormWindowState.Normal;
            //    }
            //}
            //if (bFormNameOpen == false)
            //{
            //    if ((_tipoviIn == null || !_tipoviIn.Any()) && (_tipoviNotIn == null || !_tipoviNotIn.Any()))
            //    {
            //        Drumski.frmDrumski part = new Drumski.frmDrumski("NOVINALOG", null);
            //        part.FormClosed += (s, args) =>
            //        {
            //            RefreshDataGrid2();
            //        };

            //        part.Show();
            //    }
            //    else
            //    {

            //        //var parent = this.TopLevelControl as NewMain;
            //        //parent?.ShowChild(new frmDrumski(tipoviIn: new List<int> { 2 }, tipoviNotIn: null, "NOVINALOG", null), true);
            //        Drumski.frmDrumski part = new Drumski.frmDrumski(tipoviIn: _tipoviIn, tipoviNotIn: _tipoviNotIn, "NOVINALOG", null,0,0,0);
            //        part.FormClosed += (s, args) =>
            //        {
            //            RefreshDataGrid2();
            //        };

            //        part.Show();
            //    }

            //}

        }

        private void chkR_CheckedChanged(object sender, EventArgs e)
        {
            CheckBox s = (CheckBox)sender;

            // A. Logika za automatsko odčekiravanje drugog boksa 
            if (s == chkR && chkR.Checked)
            {
                chkN.Checked = false;
            }
            else if (s == chkN && chkN.Checked)
            {
                chkR.Checked = false;
            }

            // Ako pokušamo odčekirati boks, a drugi boks nije čekiran:
            if (s.Checked == false)
            {
                if (s == chkR && chkN.Checked == false)
                {
                    // Ponovo čekiraj Raspolozivi jer je Neraspolozivi odčekiran
                    chkR.Checked = true;
                    return; // Izlazimo da sprečimo redundantno osvežavanje
                }
                else if (s == chkN && chkR.Checked == false)
                {
                    // Ponovo čekiraj Neraspolozivi jer je Raspolozivi odčekiran
                    chkN.Checked = true;
                    return; // Izlazimo da sprečimo redundantno osvežavanje
                }
            }

            // Osveži DataGrid samo ako je došlo do STVARNE promene
            RefreshDataGrid1();
        }

        private void dataGridView3_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (dataGridView3.IsCurrentCellDirty)
            {
                dataGridView3.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }


        private void dataGridView3_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            // 1. Provera da li je promenjena ćelija "Status" u ispravnom redu
            if (e.RowIndex >= 0 && dataGridView3.Columns[e.ColumnIndex].Name == "Status")
            {
                DataGridViewRow row = dataGridView3.Rows[e.RowIndex];

                // Provera da li su potrebne kolone dostupne
                if (row.Cells["Status"].Value == DBNull.Value || row.Cells["ID"].Value == null)
                {
                    return;
                }
                bool trebaOkidatiInterni = false;
                int noviStatusID = Convert.ToInt32(row.Cells["Status"].Value);
                string idsString = row.Cells["ID"].Value.ToString();

                int tip = Convert.ToInt32(row.Cells["VlasnistvoLegeta"].Value);
                int tipNalogaID = Convert.ToInt32(row.Cells["Uvoz"].Value); // Polje 0,1,2,3...
                int imaCarinuP = (row.Cells["PolaznaCarinarnica"].Value != DBNull.Value && Convert.ToInt32(row.Cells["PolaznaCarinarnica"].Value) > 0) ? 1 : 0;
                int imaCarinuO = (row.Cells["OdredisnaCarinarnica"].Value != DBNull.Value && Convert.ToInt32(row.Cells["OdredisnaCarinarnica"].Value) > 0) ? 1 : 0;

                // 1. Provera da li je status završni za ovaj konkretan nalog/scenario
                bool jeZavrsni = ProveriDaLiJeZavrsni(noviStatusID, tip, tipNalogaID, imaCarinuP, imaCarinuO);

                if (noviStatusID == _stariStatusID)
                    return;

                if (jeZavrsni)
                {

                    // Učitaj naziv statusa (iz StatusVozila)
                    string nazivStatusa = VratiNazivStatusa(noviStatusID);

                    var result = MessageBox.Show(
                        $"Da li ste sigurni da želite da promenite status u '{nazivStatusa}'?\n" +
                        $"Ova akcija će arhivirati stavku naloga!",
                        "Potvrda",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);

                    if (result == DialogResult.No)
                    {
                        RefreshDataGrid3();
                        return;
                    }
                    else  if (result == DialogResult.Yes)
                    {
                        trebaOkidatiInterni = true;
                    }
                }

                int id;

                if (int.TryParse(idsString, out id))
                {
                    try
                    {
                        InsertRadniNalogDrumski ins = new InsertRadniNalogDrumski();
                        ins.UpdateStatusRadniNalogDrumski(id, noviStatusID, tKorisnik);
                        int scenario = Convert.ToInt32(row.Cells["Scenario"].Value);
                        logStatusa(scenario, noviStatusID, id);
                        if (jeZavrsni)
                        {
                            ins.ArhiviranRadniNalogDrumski(id);
                        }

                        if (trebaOkidatiInterni)
                        {
                          int  radniNalogInterniID = PribaviRadniNalogInterniID(id);
                            if ( radniNalogInterniID > 0)
                            {

                                InsertRadniNalogInterni updi = new InsertRadniNalogInterni();
                                updi.UpdRadniNalogInterniZavrsen(radniNalogInterniID, Saobracaj.Sifarnici.frmLogovanje.user.Trim());
                            }

                        }

                        this.BeginInvoke(new MethodInvoker(() => {
                            dataGridView3.CellValueChanged -= dataGridView3_CellValueChanged;
                            //RefreshDataGrid3();
                            dataGridView3.CellValueChanged += dataGridView3_CellValueChanged;
                        }));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Greška pri snimanju statusa: " + ex.Message);
                    }
                }
                
            }

            RefreshDataGrid3();
        }
        private int PribaviRadniNalogInterniID(int ID)
        {
            int radniNalogInterniID = 0;
            using (var connection = new SqlConnection(Sifarnici.frmLogovanje.connectionString))
            {
                connection.Open();
                var cmd = new SqlCommand(@"
                                    SELECT ISNULL(rn.Status, 0) AS Status, ri.ID AS RadniNalogInterniID
                                    FROM RadniNalogDrumski rn
                                    LEFT JOIN RadniNalogInterni ri ON ri.KonkretaIDUsluge = rn.UKID
                                    WHERE rn.ID = @ID  and rn.IDVrstaManipulacije = ri.IDManipulacijaJED", connection);
                cmd.Parameters.AddWithValue("@ID", ID);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {

                        if (reader["RadniNalogInterniID"] != DBNull.Value)
                            radniNalogInterniID = Convert.ToInt32(reader["RadniNalogInterniID"]);
                    }
                }

            }
            return radniNalogInterniID;
        }
        private void logStatusa(int ScenarioID, int noviStatusID,  int id)
        {
            InsertIzvoz ins = new InsertIzvoz();
            System.Data.DataTable dtPodaci = VratiPodatkeZaLog(id);
            switch (ScenarioID)
            {
                // GRUPA I
                case 13:
                case 26:
                    if (noviStatusID == 13)
                    {
                        DateTime? vreme = null;
                        string lokacija = string.Empty;
                        int kontejnerID = 0;

                        if (dtPodaci.Rows.Count > 0 && dtPodaci.Rows[0]["MestoSpustanjaPunogKontejnera"] != DBNull.Value)
                        {
                            lokacija = dtPodaci.Rows[0]["MestoSpustanjaPunogKontejnera"].ToString();
                        }

                        // Čitanje prvog vremena (SpustanjePunogPlaniraniDt)
                        if (dtPodaci.Rows.Count > 0 && dtPodaci.Rows[0]["SpustanjePunogPlaniraniDt"] != DBNull.Value)
                        {
                            vreme = DateTime.Now;
                        }
                        if (dtPodaci.Rows.Count > 0 && dtPodaci.Rows[0]["KontejnerID"] != DBNull.Value)
                        {
                            kontejnerID = Convert.ToInt32(dtPodaci.Rows[0]["KontejnerID"]);
                        }

                        string poruka = "Kamion je preuzeo kontejner";
                        ins.InsertKontejnerLog(kontejnerID, poruka, vreme, lokacija, tKorisnik);
                    }
                    else if (noviStatusID == 18)
                    {
                        DateTime? vreme = null;
                        string lokacija = string.Empty;
                        int kontejnerID = 0;

                        if (dtPodaci.Rows.Count > 0 && dtPodaci.Rows[0]["OdredisnaCarinarnica"] != DBNull.Value)
                        {
                            lokacija = dtPodaci.Rows[0]["OdredisnaCarinarnica"].ToString();
                        }

                        // Čitanje prvog vremena (SpustanjePunogPlaniraniDt)
                        if (dtPodaci.Rows.Count > 0 && dtPodaci.Rows[0]["OdredisnaCarinarnica"] != DBNull.Value)
                        {
                            vreme = DateTime.Now;
                        }
                        if (dtPodaci.Rows.Count > 0 && dtPodaci.Rows[0]["KontejnerID"] != DBNull.Value)
                        {
                            kontejnerID = Convert.ToInt32(dtPodaci.Rows[0]["KontejnerID"]);
                        }

                        string poruka = "Kamion čeka izvozno carinjenje";
                        ins.InsertKontejnerLog(kontejnerID, poruka, vreme, lokacija, tKorisnik);

                    }
                    else if (noviStatusID == 19 || noviStatusID == 21)
                    {
                        DateTime? vreme = null;
                        string lokacija = string.Empty;
                        int kontejnerID = 0;

                        if (dtPodaci.Rows.Count > 0 && dtPodaci.Rows[0]["MestoSpustanjaPunogKontejnera"] != DBNull.Value)
                        {
                            lokacija = dtPodaci.Rows[0]["MestoSpustanjaPunogKontejnera"].ToString();
                        }

                        // Čitanje prvog vremena (SpustanjePunogPlaniraniDt)
                        if (dtPodaci.Rows.Count > 0 && dtPodaci.Rows[0]["MestoSpustanjaPunogKontejnera"] != DBNull.Value)
                        {
                            vreme = DateTime.Now;
                        }
                        if (dtPodaci.Rows.Count > 0 && dtPodaci.Rows[0]["KontejnerID"] != DBNull.Value)
                        {
                            kontejnerID = Convert.ToInt32(dtPodaci.Rows[0]["KontejnerID"]);
                        }

                        string poruka = "Kamion je predao kontejner";
                        ins.InsertKontejnerLog(kontejnerID, poruka, vreme, lokacija, tKorisnik);

                    }
                    break;
            }
        }


        private bool ProveriDaLiJeZavrsni(int statusID, int tip, int nalog, int cip, int cio)
        {
            bool result = false;
            string query = @"
                            SELECT sts.JesteZavrsni
                            FROM ScenarioTokTransporta_Statusi sts
                            JOIN ScenarijaTokaTransporta tt ON sts.ScenarioID = tt.ID
                            JOIN MapiranjeTipaNaloga m ON tt.VrstaNaloga = m.VrstaNaloga
                            WHERE sts.Status = @statusID 
                              AND tt.TipTransporta = @tip 
                              AND m.TipNalogaID = @nalog
                              AND tt.PolaznaCI = @cip
                              AND tt.OdredisnaCI = @cio";


            using (SqlConnection conn = new SqlConnection(connection))
            {
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@statusID", statusID);
                cmd.Parameters.AddWithValue("@tip", tip);
                cmd.Parameters.AddWithValue("@nalog", nalog);
                cmd.Parameters.AddWithValue("@cip", cip);
                cmd.Parameters.AddWithValue("@cio", cio);

                conn.Open();
                var val = cmd.ExecuteScalar();
                if (val != null && val != DBNull.Value)
                    result = Convert.ToBoolean(val);
            }
            return result;
        }

        private string VratiNazivStatusa(int statusID)
        {
            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand(
                    "SELECT Naziv FROM StatusVozila WHERE ID = @ID", conn);

                cmd.Parameters.AddWithValue("@ID", statusID);

                var result = cmd.ExecuteScalar();

                return result?.ToString() ?? "(nepoznat status)";
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            string IdsString = ""; 
            string BrojKamiona = "";

            // Lista ID-eva redova iz grida 2 koji su preneti
            List<int> prenetiIdjevi = new List<int>();
            List<string> zauzetiKontejneri = new List<string>();
            List<DataGridViewRow> redoviZaBrisanje = new List<DataGridViewRow>();

            InsertRadniNalogDrumski ins = new InsertRadniNalogDrumski();

            try
            {
                foreach (DataGridViewRow row in dataGridView2.SelectedRows)
                {

                    if (row.IsNewRow) continue;

                    // PROVERA DA LI JE KAMION DODELJEN
                    if (row.Cells["Kamion"].Value != null && !string.IsNullOrEmpty(row.Cells["Kamion"].Value.ToString()))
                    {

                        BrojKamiona = row.Cells["Kamion"].Value.ToString();

                        if (row.Cells["ID"] == null || !int.TryParse(row.Cells["ID"].Value.ToString(), out int id))
                        {
                            MessageBox.Show("ID ne postoji.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        if (ProveriDaLiJeRadniNalogVecDodeljen(id) > 0)
                        {
                            // Uzmi podatke o kontejneru (ili broju naloga)
                            string brojKontejnera = row.Cells["BrojKontejnera"].Value?.ToString() ?? "(nepoznat)";
                            zauzetiKontejneri.Add($"Kontejneru {brojKontejnera} je već dodeljen kamion registracionog broja {BrojKamiona}.");
                            continue; // preskoči dodelu
                        }
                      
                            // 2. POZIV za update
                            ins.DodeliKamionP(id, BrojKamiona);

                            // 3. PAMĆENJE PRENETIH ID-JEVA ZA REFRESHE/SELEKCIJU
                            prenetiIdjevi.Add(id);
                            redoviZaBrisanje.Add(row);
                        int  scenarioID = (Convert.ToInt32(row.Cells["Scenario"].Value.ToString()));
                        upisiLogKontejnera(Convert.ToInt32(row.Cells["ID"].Value.ToString()), scenarioID);

                    }
                }

                if (zauzetiKontejneri.Any())
                {
                    string poruka = string.Join(Environment.NewLine, zauzetiKontejneri);
                    MessageBox.Show("Neki kamioni nisu dodeljeni jer su već zauzeti:\n\n" + poruka,
                                    "Upozorenje",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Warning);
                }

                foreach (DataGridViewRow r in redoviZaBrisanje)
                {
                    dataGridView2.Rows.Remove(r);
                }

                RefreshDataGrid3();
                //RefreshDataGrid2();
                RefreshDataGrid1();

                dataGridView3.ClearSelection();

                foreach (DataGridViewRow row in dataGridView3.Rows)
                {
                    if (!row.IsNewRow && row.Cells["ID"].Value != null && prenetiIdjevi.Contains(Convert.ToInt32(row.Cells["ID"].Value)))
                    {
                        row.Selected = true;
                    }
                }

                if (dataGridView3.SelectedRows.Count > 0)
                {
                    dataGridView3.FirstDisplayedScrollingRowIndex = dataGridView3.SelectedRows[0].Index;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška prilikom snimanja dodele kamiona: " + ex.Message);
            }
        }

        private void upisiLogKontejnera(int ID, int scenarioID)
        {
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
                // GRUPA I
                case 13:
                case 26:
                    foreach (System.Data.DataRow row in dtPodaci.Rows)
                    {
                      
                        string poruka1 = "Novo očekivano vreme preuzimanja punog kontejnera";
                        string poruka2 = "Očekivano vreme spuštanja punog kontejnera";
                        string poruka3 = "Novo očekivano vreme spuštanja punog kontejnera";

                        DateTime? vreme1 = null;
                        DateTime? vreme2 = null;
                        DateTime? vreme3 = null;
                        string lokacija1 = string.Empty;
                        string lokacija2 = string.Empty;

                        int kontejnerID = 0;
                        if (row["MestoPreuzimanjaKontejnera"] != DBNull.Value)
                        {
                            kontejnerID = Convert.ToInt32(row["KontejnerID"].ToString());
                        }
                        // Čitanje lokacije
                        if (row["MestoPreuzimanjaKontejnera"] != DBNull.Value)
                        {
                            lokacija1 = row["MestoPreuzimanjaKontejnera"].ToString();
                        }

                        if (row["MestoSpustanjaPunogKontejnera"] != DBNull.Value)
                        {
                            lokacija2 = row["MestoSpustanjaPunogKontejnera"].ToString();
                        }

                        if (row["DtNoviPreuzimanjaKontejnera"] != DBNull.Value)
                        {
                            vreme1 = Convert.ToDateTime(row["DtNoviPreuzimanjaKontejnera"]);
                        }
                        // Čitanje prvog vremena (SpustanjePunogPlaniraniDt)
                        if (row["SpustanjePunogPlaniraniDt"] != DBNull.Value)
                        {
                            vreme2 = Convert.ToDateTime(row["SpustanjePunogPlaniraniDt"]);
                        }

                        // Čitanje novog vremena (SpustanjePunogNoviPlaniraniDt)
                        if (row["SpustanjePunogNoviPlaniraniDt"] != DBNull.Value)
                        {
                            vreme3 = Convert.ToDateTime(row["SpustanjePunogNoviPlaniraniDt"]);
                        }

                        // 3. PRVI INSERT (ako vreme postoji, ili šalješ null u metodu zavisno kako ti je definisana)
                        // Ako tvoja metoda InsertILog prima DateTime, a ne DateTime?, proveri da li je vreme1 != null pre poziva
                        
                        ins.InsertKontejnerLog(kontejnerID, poruka1, vreme1, lokacija1, tKorisnik);

                        // 4. DRUGI INSERT
                        ins.InsertKontejnerLog(kontejnerID, poruka2, vreme2, lokacija2, tKorisnik);

                        // 5. TRECI INSERT
                        ins.InsertKontejnerLog(kontejnerID, poruka3, vreme3, lokacija2, tKorisnik);


                    }
                    break;
              
            }
        }

        private System.Data.DataTable VratiPodatkeZaLog(int ID)
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            System.Data.DataTable dt = new System.Data.DataTable();


       

            using (SqlConnection con = new SqlConnection(s_connection))
            {

                string query = @"SELECT i.ID, 
                        PlaniranDtSpustanjaPunog as SpustanjePunogNoviPlaniraniDt, 
		                PlaniraniDtSpustanjaKontejnera as SpustanjePunogPlaniraniDt,
                        LTRIM(RTRIM(mu.Naziv)) AS MestoSpustanjaPunogKontejnera,
                        LTRIM(RTRIM(mup.Naziv)) AS MestoPreuzimanjaKontejnera, 
                        CASE 
                            WHEN  rn.Scenario IN (7, 23) THEN PlaniranDtPreuzimanjaPraznog
                            WHEN  rn.Scenario IN (13, 26) THEN PlaniranDtPreuzimanjaPunog 
                        END AS DtNoviPreuzimanjaKontejnera,                    
                        i.ID AS KontejnerID,
                        LTRIM(RTRIM(oc.Naziv)) AS OdredisnaCarinarnica
                        FROM RadninalogDrumski rn 
                             INNER JOIN Izvoz i  ON rn.KontejnerID = i.ID
                             LEFT JOIN MestaUtovara mu ON i.MestoPreuzimanja2 = mu.ID
                             LEFT JOIN MestaUtovara mup ON i.MestoPreuzimanja = mup.ID
                             LEFT JOIN Carinarnice oc ON i.OdredisnaCarinarnica = oc.ID
                        WHERE  rn.ID in ( " + ID + " ) AND rn.Uvoz = 0 " +
                        " UNION " +
                        " SELECT i.ID," +
                        " PlaniranDtSpustanjaPunog as SpustanjePunogNoviPlaniraniDt, "+
                        " PlaniraniDtSpustanjaKontejnera as SpustanjePunogPlaniraniDt, "+
                        " LTRIM(RTRIM(mu.Naziv)) AS MestoSpustanjaPunogKontejnera," +
                        " LTRIM(RTRIM(mup.Naziv)) AS MestoPreuzimanjaKontejnera," +
                        "  CASE " +
                        " WHEN  rn.Scenario IN (7, 23) THEN PlaniranDtPreuzimanjaPraznog  " +
                        " WHEN  rn.Scenario IN (13, 26) THEN PlaniranDtPreuzimanjaPunog " +
                        " END AS DtNoviPreuzimanjaKontejnera, " +
                        " i.ID AS KontejnerID, " +
                        " LTRIM(RTRIM(oc.Naziv)) AS OdredisnaCarinarnica " +
                        " FROM RadninalogDrumski rn " +
                        " INNER JOIN izvozkonacna i ON rn.KontejnerID = i.ID " +
                        " LEFT JOIN MestaUtovara mu ON i.MestoPreuzimanja2 = mu.ID " +
                        " LEFT JOIN MestaUtovara mup ON i.MestoPreuzimanja = mup.ID " +
                        " LEFT JOIN Carinarnice oc ON i.OdredisnaCarinarnica = oc.ID" +
                        " WHERE rn.ID in ( " + ID + " )  AND rn.Uvoz = 0" + 
                        " UNION " +
                        " SELECT rn.KontejnerID AS ID," +
                        " DtNoviSpustanja as SpustanjePunogNoviPlaniraniDt,  " +
                        " DtSpustanja as SpustanjePunogPlaniraniDt, " +
                        " LTRIM(RTRIM(mu.Naziv)) AS MestoSpustanjaPunogKontejnera," +
                        " LTRIM(RTRIM(mup.Naziv)) AS MestoPreuzimanjaKontejnera," +
                        " DtNoviPreuzimanjaKontejnera, " +
                        " rn.KontejnerID AS KontejnerID," +
                        " LTRIM(RTRIM(moc.Naziv)) AS OdredisnaCarinarnica " +
                        " FROM RadniNalogDrumski rn " +
                        " LEFT JOIN MestaUtovara mu ON rn.MestoSpustanjaPunog = mu.ID " +
                        " LEFT JOIN MestaUtovara mup ON rn.MestoPreuzimanja = mup.ID " +
                        " LEFT JOIN MestaUtovara moc ON rn.OdredisnaCarinarnica = moc.ID " +
                        " WHERE rn.ID in ( " + ID + " ) and rn.Uvoz in (-1,2,3, 4, 5)"
                        ;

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

        public int ProveriDaLiJeRadniNalogVecDodeljen(int nalog)
        {
            List<string> statusi = new List<string>();
            SqlConnection conn = new SqlConnection(connection);
            using (conn)
            {
                conn.Open();

                SqlCommand cmd = new SqlCommand($@"
                            SELECT COUNT(*) 
                            FROM RadniNalogDrumski rn
                            WHERE id = @Nalog AND IsNull(KamionID, 0) > 0
                        ", conn);

                cmd.Parameters.AddWithValue("@Nalog", nalog);

                int count = (int)cmd.ExecuteScalar();
                return count;
            }
       
        }

        private void button1_Click(object sender, EventArgs e) 
        {
            InsertRadniNalogDrumski ins = new InsertRadniNalogDrumski();

            // Lista ID-jeva prenetih za kasnije obeležavanje
            List<int> prenetiIdjevi = new List<int>();

            try
            {
                foreach (DataGridViewRow row in dataGridView3.SelectedRows)
                {
                    if (row.IsNewRow) continue;

                    // Dohvati spojeni string ID-jeva
                    string idsString = row.Cells["ID"].Value.ToString();


                    // 1. RAZDVAJANJE STRINGA NA LISTU ID-JEVA
                    List<int> idjeviZaUpdate = idsString
                        .Split(',')
                        .Select(s => int.Parse(s.Trim()))
                        .ToList();

                    // 2. POZIV NOVE METODE ZA UPDATE
                    // Prosleđujemo celu listu ID-jeva metodi
                    ins.VratiKamionUNerasporedjeneLista(idjeviZaUpdate);

                    // 3. PAMĆENJE PRENETIH ID-JEVA 
                    // Dodajemo SVE pojedinačne ID-jeve za kasniji refresh
                    prenetiIdjevi.AddRange(idjeviZaUpdate);
                }

                // --- Refreshi gridova ---
                RefreshDataGrid3();
                RefreshDataGrid2();
                RefreshDataGrid1();

                // --- LOGIKA ZA SELEKCIJU U DRUGOM GRIDU (dataGridView2) ---
                // Budući da se vraća u neraspoređene (grid 2), nalozi moraju biti selektovani u gridu 2
                dataGridView2.ClearSelection();

                foreach (DataGridViewRow row in dataGridView2.Rows)
                {
                    // Proveravamo da li je ID u listi prenetih ID-jeva 
                    if (!row.IsNewRow && row.Cells["ID"].Value != null && prenetiIdjevi.Contains(Convert.ToInt32(row.Cells["ID"].Value)))
                    {
                        row.Selected = true;
                    }
                }

                // Opcionalno: skrol do prvog selektovanog
                if (dataGridView2.SelectedRows.Count > 0)
                {
                    dataGridView2.FirstDisplayedScrollingRowIndex = dataGridView2.SelectedRows[0].Index;
                }
                foreach (DataGridViewRow row in dataGridView2.Rows) // ITERIRAMO KROZ SVE POJEDINAČNE REDOVE u GRIDU 2
                {
                    // 1. Provera da li je red validan i ima vrednost za ID
                    if (!row.IsNewRow && row.Cells["ID"].Value != null)
                    {
                        int currentRowID = Convert.ToInt32(row.Cells["ID"].Value);

                        // 2. Provera da li se pojedinačni ID iz reda nalazi u listi prenetih ID-jeva
                        if (prenetiIdjevi.Contains(currentRowID))
                        {
                            row.Selected = true;
                        }
                    }
                }

                // Opcionalno: skrol do prvog selektovanog
                if (dataGridView2.SelectedRows.Count > 0)
            {
                dataGridView2.FirstDisplayedScrollingRowIndex = dataGridView2.SelectedRows[0].Index;
            }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška prilikom vraćanja kamiona: " + ex.Message);
            }
        }

    
        private void btnNajava_Click(object sender, EventArgs e)
        {
            try
            {
                if (dataGridView3.SelectedRows.Count == 0)
                {
                    MessageBox.Show("Morate selektovati makar jedan red!", "Upozorenje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                List<int> idjeviZaNajavu = new List<int>();

                foreach (DataGridViewRow row in dataGridView3.SelectedRows)
                {
                    string idString = row.Cells["ID"].Value?.ToString();

                    if (int.TryParse(idString, out int id))
                    {
                        idjeviZaNajavu.Add(id);
                    }
                }

                if (idjeviZaNajavu.Count == 0)
                {
                    MessageBox.Show("Nijedan od selektovanih redova nema validan ID.", "Greška", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                int prviID = idjeviZaNajavu.First();
                int? poslataNajava = ProveriDaLiJeNajavaPoslata(prviID);

                if (poslataNajava > 0)
                {
                    DialogResult result = MessageBox.Show(
                        "Najava za ovaj nalog je već poslata.\nDa li želite da je ponovo pošaljete?",
                        "Upozorenje",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (result == DialogResult.No)
                        return;
                }

                int temp = PostaviVrednostZaposleni();
                int? NajavuPoslaoKorisnik = temp == 0 ? (int?)null : temp;


                DataTable detaljnaTabela = DobaviDetaljeZaNajavu(idjeviZaNajavu);

        
                var grupe = detaljnaTabela.AsEnumerable()
        .GroupBy(r =>
        {
            int uvozVal = r["Uvoz"] != DBNull.Value ? Convert.ToInt32(r["Uvoz"]) : -1;
            bool jeUvoz = (uvozVal == 1 || uvozVal == 2 || uvozVal == 4);

            int ocID = r["OdredisnaCarinaID"] != DBNull.Value ? Convert.ToInt32(r["OdredisnaCarinaID"]) : 0;
            int pcID = r["PolaznaCarinaID"] != DBNull.Value ? Convert.ToInt32(r["PolaznaCarinaID"]) : 0;
            bool imaCarinu = (ocID > 0 || pcID > 0);

            string nalogodavac = r["Nalogodavac"]?.ToString() ?? "";
            string napomena = r["NapomenaZaPozicioniranje"]?.ToString() ?? "";

            if (!jeUvoz) // IZVOZ
            {
                return new
                {
                    Tip = "Izvoz",
                    Klijent = nalogodavac,
                    Lokacija = r["MestoUtovara"]?.ToString() ?? "",
                    Datum = r["DatumUtovara"]?.ToString() ?? "",
                    DopunskiPodatak = imaCarinu ? r["polaznaCarinarnica"]?.ToString() : "", // Polazna carina
                    Napomena = napomena
                };
            }
            else // UVOZ
            {
                return new
                {
                    Tip = "Uvoz",
                    Klijent = nalogodavac,
                    Lokacija = r["DtPreuzimanjaPraznogKontejnera"]?.ToString() ?? "", // DatumPreuzimanjaPraznog
                    Datum = r["DatumIstovara"]?.ToString() ?? "",
                    // KLJUČNA LOGIKA: Carina ako je ima, inače Mesto Istovara
                    DopunskiPodatak = imaCarinu ? r["odredisnaCarina"]?.ToString() : r["MestoIstovara"]?.ToString(),
                    Napomena = napomena
                };
            }
        })
        .ToList();

                StringBuilder htmlBuilder = new StringBuilder();
                htmlBuilder.AppendLine("<html><body style='font-family: Arial;'>");

                foreach (var grupa in grupe)
                {
                    var k = grupa.Key;
                    var prviRed = grupa.First();
                    int uvozTip = prviRed["Uvoz"] != DBNull.Value ? Convert.ToInt32(prviRed["Uvoz"]) : -1;
                    bool imaCarinu = (prviRed["OdredisnaCarinaID"] != DBNull.Value && Convert.ToInt32(prviRed["OdredisnaCarinaID"]) > 0) ||
                                     (prviRed["PolaznaCarinaID"] != DBNull.Value && Convert.ToInt32(prviRed["PolaznaCarinaID"]) > 0);

                    // --- DINAMIČKO ZAGLAVLJE ---
                    htmlBuilder.AppendLine("<p>Poštovani,</p>");
                    htmlBuilder.AppendLine($"<p>Podaci vozila koje preuzima kontejner za <b>{k.Klijent}</b>.</p>");
             
                    if (k.Tip == "Izvoz")
                    {
                        htmlBuilder.AppendLine($"<p>Na utovaru je <b>{k.Datum}</b> u {k.Lokacija}</p>");
                        if (imaCarinu)
                            htmlBuilder.AppendLine($"<p>Na <b>{k.DopunskiPodatak}</b> je {k.Datum}</p>");
                    }
                    else // UVOZ
                    {
                        htmlBuilder.AppendLine($"<p>Kontejner preuzima {k.Lokacija}</p>"); // Datum preuzimanja praznog
                        if (imaCarinu)
                            htmlBuilder.AppendLine($"<p>Na {k.DopunskiPodatak} je {k.Datum} na carinjenju.</p>");
                        else
                            htmlBuilder.AppendLine($"<p>Na istovaru je {k.Datum} u {k.DopunskiPodatak}.</p>");
                    }

                    if (!string.IsNullOrEmpty(k.Napomena) && k.Napomena != "/")
                        htmlBuilder.AppendLine($"<p>{k.Napomena}</p>");

                    // Cena za ovu grupu
                    string cena = prviRed["Cena"]?.ToString() ?? "0";
                    string valuta = prviRed["Valuta"]?.ToString() ?? "";
                    htmlBuilder.AppendLine($"<p>&nbsp;</p>");
                    htmlBuilder.AppendLine($"<p style='color:red; font-weight:bold;'>Molimo vas notirajte, cena za ovu relaciju je {cena} {valuta}</p>");

                    // --- TABELE PREVOZNIKA ---
                    foreach (var row in grupa)
                    {
                        string kontejnerString = row["BrojKontejnera"]?.ToString() ?? "";
                        string kontejner2 = row["BrojKontejnera2"]?.ToString() ?? "";
                        string tipVozila = row["TipVozila"] != DBNull.Value ? row["TipVozila"].ToString() : "";
                        string tablice = row["Kamion"] != DBNull.Value ? row["Kamion"].ToString() : "";
                        string datumPreuzimanjaPraznog = row["DtPreuzimanjaPraznogKontejnera"] != DBNull.Value ? row["DtPreuzimanjaPraznogKontejnera"].ToString() : "";
                        if (!string.IsNullOrEmpty(kontejner2)) kontejnerString += ", " + kontejner2;
                        int tipTransporta = GetInt(row, "TipTransporta");
                        int Uvoz = GetInt(row, "Uvoz");

                        int kamionID = row["KamionID"] != DBNull.Value ? Convert.ToInt32(row["KamionID"]) : 0;
                        string brojPosiljke = row["BrojPosiljke"]?.ToString() ?? "";
                        (string vozac, string brLK, string telefon) = DobaviVozaca(kamionID);


                        htmlBuilder.AppendLine("<table border='1' cellpadding='4' cellspacing='0' style='border-collapse: collapse;font-family: Arial; font-size: 14px;'>");
                        htmlBuilder.AppendLine($"<tr><td><b>Kontejner:</b></td><td><b>{kontejnerString}</b></td></tr>");
                        if((Uvoz == 0 || Uvoz == 3 || Uvoz == 5) && tipTransporta != 2)
                            htmlBuilder.AppendLine($"<tr><td><b>Datum preuzimanja:</b></td><td>{datumPreuzimanjaPraznog}</td></tr>");
                        //htmlBuilder.AppendLine($"<tr><td><b>Broj posiljke:</b></td><td>{brojPosiljke}</td></tr>");
                        htmlBuilder.AppendLine($"<tr><td><b>Kamion - vrsta:</b></td><td>{tipVozila}</td></tr>");
                        htmlBuilder.AppendLine($"<tr><td><b>Kamion - tablice:</b></td><td>{tablice}</td></tr>");
                        htmlBuilder.AppendLine($"<tr><td><b>Vozač:</b></td><td>{vozac}</td></tr>");
                        htmlBuilder.AppendLine($"<tr><td><b>BR. L.K:</b></td><td>{brLK}</td></tr>");
                        htmlBuilder.AppendLine($"<tr><td><b>MOB VOZAČA:</b></td><td>{telefon}</td></tr>");
                        htmlBuilder.AppendLine("</table>");

                        htmlBuilder.AppendLine("<div style='height:15px; line-height:15px;'>&nbsp;</div>");


                        // Ovde pozovi tvoju Update/Insert logiku
                        int ID = GetInt(row, "ID");
                        if (ID > 0)
                        {
                            InsertRadniNalogDrumski ins = new InsertRadniNalogDrumski();
                            ins.UpdateRadniNalogDrumskiPoslataNajava(ID, NajavuPoslaoKorisnik);

                            InsertFakture insf = new InsertFakture();
                            int? vecPostojiFaktura = ProveriPostojanjeRadnogNaloga(ID);

                            if (vecPostojiFaktura == 0)
                                insf.InsFaktura(ID);
                        }
                    }     
                }

                htmlBuilder.AppendLine("</body></html>");

                // Kopiraj kao HTML u clipboard
                SetClipboardHtml(htmlBuilder.ToString());
                System.Threading.Thread.Sleep(100);

                MessageBox.Show("Podaci su kopirani u clipboard.");
                RefreshDataGrid3();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Najava vozila", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        private int GetInt(DataRow row, string colName)
        {
            // 1. Proveravamo da li kolona postoji 
            if (!row.Table.Columns.Contains(colName))
            {
                return 0; // Vraća 0 ako kolona ne postoji
            }

            // 2. Proveravamo DBNull.Value (ako je NULL u bazi)
            if (row[colName] == DBNull.Value || row[colName] == null)
            {
                return 0; 
            }

            // 3. Sigurna konverzija
            if (int.TryParse(row[colName].ToString(), out int result))
            {
                return result;
            }

            // 4. Ako konverzija ne uspe (npr. unet tekst), vraća 0
            return 0;
        }

        private int ProveriDaLiJePorukaPoslata(int? radniNalogDrumskiID)
        {
            SqlConnection conn1 = new SqlConnection(connection);
            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();
                string query = "SELECT COUNT(*) FROM RadniNalogDrumski WHERE ID = @ID and InstrukcijePoslate = 1";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ID", radniNalogDrumskiID);
                    int count = (int)cmd.ExecuteScalar();
                    return count > 0 ? 1 : 0;
                }
            }
        }

        private DataTable  DobaviDetaljeZaNajavu(List<int> ids)
        {
            if (ids == null || ids.Count == 0)
            {
                return new DataTable();
            }

            // Spajanje ID-jeva u string format za SQL IN klauzulu
            string idsInClause = string.Join(",", ids);

            // 2. upit

            var unionQueryBody = @"select  rn.ID, i.Scenario," +
                                 "LTRIM(RTRIM(pa.PaNaziv)) as Nalogodavac, " +
                                 "i.BrojKontejnera," +
                                 "'' as BrojKontejnera2,  i.BookingBrodara," +
                                 "au.RegBr AS Kamion, " +
                                 "vv.Naziv as TipVozila, " +
                                 "au.ID as KamionID, " +
                                 " CASE  WHEN i.Scenario in (13,26) THEN  i.PlaniraniDtPreuzimanja WHEN i.Scenario in (7,23) THEN i.PlaniraniDatumUtovara END AS DatumUtovara1," +
                                 " CASE WHEN i.Scenario in (13,26) THEN i.MestoPreuzimanja WHEN i.Scenario in (7,23) THEN i.MesoUtovara END AS MestoUtovaraID, " +
                                 " (Rtrim(pko.PaKOOpomba)) as AdresaUtovara,i.KontaktOsoba AS KontaktUtovara, 'Izvoz' AS Izvor, " +
                                 "  (Rtrim(pko.PaKOIme) + ' ' + Rtrim(pko.PaKoPriimek)) + ' '  + pko.PaKOTel AS KontaktOsobaUtovarIstovar, " +
                                 "CONVERT(varchar,rn.DatumIstovara,104) AS DatumIstovara,  " +
                                  " CASE  WHEN i.Scenario in (13,26,7,23) THEN  i.MestoPreuzimanja2 END AS MestoIstovaraID," +
                                 " rn.AdresaIstovara,  rn.NalogID,  p.PaNaziv AS Prevoznik, " +
                                 "rn.PoslataNajava, Rtrim(dk.DeIme) + ' ' +  Rtrim(dk.DePriimek) as NajavuPoslao,CONVERT(varchar,rn.NajavaPoslataDatum,104) AS SlanjeNajave," +
                                 " CAST(rn.Cena AS DECIMAL(18,2)) AS Cena," +
                                 " CASE  WHEN i.Scenario in (13,26) THEN  CONVERT(varchar,IsNull(i.PlaniranDtPreuzimanjaPunog, i.DtPreuzimanjaPunog),104) WHEN i.Scenario in (7,23) THEN CONVERT(varchar,IsNull(i.PlaniranDtPreuzimanjaPraznog, i.PlaniraniDtPreuzimanja),104) END AS DtPreuzimanjaPraznogKontejnera," +
                                 //" CONVERT(varchar,ISNULL(i.PlaniraniDtPreuzimanja, i.DtPreuzimanjaPunog) ,104) AS DtPreuzimanjaPraznogKontejnera, " +
                                 "rn.MestoPreuzimanjaKontejnera, i.NapomenaZaRobu AS NapomenaZaPozicioniranje ,  '' AS OdredisnaCarina, -1 as OdredisnaCarinaID," +
                                 "'' as polaznaCarinarnica, -1 AS PolaznaCarinaID, '' as polaznaSpedicija, '' as OdredisnaSpedicija,'' AS PolaznaSpedicijaKontakt,  '' AS OdredisnaSpedicijaKontakt, " +
                                 "ISNULL(rn.PDV,0) AS PDV, rn.Uvoz, rn.Status, rn.Status AS StatusID, tk.SkNaziv AS TipKontejnera,  rn.Opis AS DodatniOpis," +
                                 " ISNULL(CONVERT(varchar(50), ut.DatumKreiranja, 104), '(nije slato do danas)') AS DatumKreiranjaTokena, rn.Valuta, rn.TipTransporta, rn.BrojPosiljke   " +
                         " from  RadniNalogDrumski rn " +
                                 "left join Delavci dk on dk.DeSifra = rn.NajavuPoslaoKorisnik " +
                                 "inner join Automobili au on au.ID = rn.KamionID " +
                                 "inner join Izvoz i ON i.ID = rn.KontejnerID " +
                                 "left join TipKontenjera tk ON i.VrstaKontejnera = tk.ID " +
                                 "left join partnerjiKontOsebaMU pko ON pko.PaKOSifra = i.MesoUtovara AND pko.PaKOZapSt = i.KontaktOsoba " +
                                 "left join Partnerji pa ON pa.PaSifra = i.Klijent3 " +
                                 "left join VrstaVozila vv on au.VlasnistvoLegeta = vv.ID " +
                                 "left join Partnerji p on au.PartnerID = p.PaSifra  " +
                                 "left join StatusVozila sv ON sv.ID = rn.Status  " +
                                 "LEFT JOIN (SELECT ut1.*  FROM UploadTokens ut1   WHERE ut1.ID = (SELECT MAX(ID)  FROM UploadTokens ut2  WHERE ut2.RadniNalogDrumskiID = ut1.RadniNalogDrumskiID )) ut ON rn.ID = ut.RadniNalogDrumskiID " +
                                 "where rn.Uvoz = 0 and ISNULL(RadniNalogOtkazan, 0) <> 1 AND rn.KamionID is not NULL AND rn.KamionID != 0  " +
                                 "      AND ISNULL(rn.Arhiviran, 0) <> 1  " +
                         " union all " +
                         " select  rn.ID, ik.Scenario, " +
                                   "LTRIM(RTRIM(pa.PaNaziv)) as Nalogodavac, " +
                                   "ik.BrojKontejnera," +
                                    "'' AS BrojKontejnera2,  ik.BookingBrodara," +
                                   "au.RegBr AS Kamion, " +
                                   "vv.Naziv as TipVozila, " +
                                   "au.ID as KamionID, " +
                                   " CASE  WHEN ik.Scenario in (13,26) THEN  ik.PlaniraniDtPreuzimanja WHEN ik.Scenario in (7,23) THEN ik.PlaniraniDatumUtovara END AS DatumUtovara1," +
                                   " CASE WHEN ik.Scenario in (13,26) THEN ik.MestoPreuzimanja WHEN ik.Scenario in (7,23) THEN ik.MesoUtovara END AS MestoUtovaraID, " +
                                   " (Rtrim(pko.PaKOOpomba)) as AdresaUtovara,ik.KontaktOsoba AS KontaktUtovara, 'Izvoz' AS Izvor, (Rtrim(pko.PaKOIme) + ' ' + Rtrim(pko.PaKoPriimek)) + ' '  + pko.PaKOTel AS KontaktOsobaUtovarIstovar, " +
                                   "CONVERT(varchar,rn.DatumIstovara,104) AS DatumIstovara,  " +
                                   " CASE  WHEN ik.Scenario in (13,26,7,23) THEN  ik.MestoPreuzimanja2 END AS MestoIstovaraID," +
                                   " rn.AdresaIstovara,  rn.NalogID,  p.PaNaziv AS Prevoznik, " +
                                   "rn.PoslataNajava, Rtrim(dk.DeIme) + ' ' +  Rtrim(dk.DePriimek) as NajavuPoslao,CONVERT(varchar,rn.NajavaPoslataDatum,104) AS SlanjeNajave," +
                                   " CAST(rn.Cena AS DECIMAL(18,2)) AS Cena, " +
                                    " CASE  WHEN ik.Scenario in (13,26) THEN CONVERT(varchar, IsNull(ik.PlaniranDtPreuzimanjaPunog, ik.DtPreuzimanjaPunog),104) WHEN ik.Scenario in (7,23) THEN CONVERT(varchar, IsNull(ik.PlaniranDtPreuzimanjaPraznog, ik.PlaniraniDtPreuzimanja),104) END AS DtPreuzimanjaPraznogKontejnera," +
                                   //"CONVERT(varchar,ISNULL(ik.PlaniraniDtPreuzimanja, ik.DtPreuzimanjaPunog),104) AS DtPreuzimanjaPraznogKontejnera ," +
                                   " rn.MestoPreuzimanjaKontejnera, " +
                                   "ik.NapomenaZaRobu as NapomenaZaPozicioniranje,  '' AS OdredisnaCarina, -1 as OdredisnaCarinaID, " +
                                   "'' as polaznaCarinarnica,-1 AS PolaznaCarinaID, '' as polaznaSpedicija, '' as OdredisnaSpedicija, '' AS PolaznaSpedicijaKontakt, '' AS OdredisnaSpedicijaKontakt, " +
                                   "ISNULL(rn.PDV,0) AS PDV, rn.Uvoz, rn.Status, rn.Status AS StatusID, tk.SkNaziv AS TipKontejnera,   rn.Opis AS DodatniOpis," +
                                   "  ISNULL(CONVERT(varchar(50), ut.DatumKreiranja, 104), '(nije slato do danas)') AS DatumKreiranjaTokena , rn.Valuta, rn.TipTransporta, rn.BrojPosiljke  " +
                         " from     RadniNalogDrumski rn " +
                                   "left join Delavci dk on dk.DeSifra = rn.NajavuPoslaoKorisnik " +
                                   "inner join Automobili au on au.ID = rn.KamionID " +
                                   "inner join IzvozKonacna ik ON ik.ID = rn.KontejnerID " +
                                   "left join TipKontenjera tk ON ik.VrstaKontejnera = tk.ID " +
                                   "LEFT JOIN partnerjiKontOsebaMU pko ON pko.PaKOSifra = ik.MesoUtovara AND pko.PaKOZapSt = ik.KontaktOsoba " +
                                   "left join Partnerji pa ON pa.PaSifra = ik.Klijent3 " +
                                   "left join VrstaVozila vv on au.VlasnistvoLegeta = vv.ID " +
                                   "left join Partnerji p on au.PartnerID = p.PaSifra  " +
                                   "left join StatusVozila sv ON sv.ID = rn.Status  " +
                                   "LEFT JOIN (SELECT ut1.*  FROM UploadTokens ut1   WHERE ut1.ID = (SELECT MAX(ID)  FROM UploadTokens ut2  WHERE ut2.RadniNalogDrumskiID = ut1.RadniNalogDrumskiID )) ut ON rn.ID = ut.RadniNalogDrumskiID " +
                                   "where rn.Uvoz = 0 and rn.KamionID is NOT NULL and ISNULL(RadniNalogOtkazan, 0) <> 1 AND rn.KamionID != 0 " +
                                   "       AND ISNULL(rn.Arhiviran, 0) <> 1 " +
                         " union all " +
                         " select  rn.ID, rn.Scenario, " +
                                   "LTRIM(RTRIM(pa.PaNaziv)) as Nalogodavac, " +
                                   "uk.BrojKontejnera," +
                                   " '' as BrojKontejnera2, 0 AS BookingBrodara," +
                                   "au.RegBr AS Kamion, " +
                                   "vv.Naziv as TipVozila, " +
                                   "au.ID as KamionID, " +
                                   " CASE  WHEN rn.Scenario in (13,26) THEN  rn.DtPreuzimanjaPraznogKontejnera WHEN rn.Scenario in (7,23) THEN rn.DatumUtovara END AS DatumUtovara1," +
                                   " CASE WHEN rn.Scenario in (13,26) THEN rn.MestoPreuzimanjaKontejnera WHEN rn.Scenario in (7,23) THEN rn.MestoUtovara END AS MestoUtovaraID, " +
                                   "rn.AdresaUtovara,0 AS KontaktUtovara, 'Uvoz' AS Izvor, uk.KontaktOsobe as KontaktOsobaUtovarIstovar, " +
                                   "CONVERT(varchar,rn.DatumIstovara,104) AS DatumIstovara, " +
                                   " CASE  WHEN rn.Scenario in (13,26,7,23) THEN  rn.MestoSpustanjaPunog END AS MestoIstovaraID," +
                                   " (Rtrim(pko.PaKOOpomba)) AS AdresaIstovara,  rn.NalogID,  p.PaNaziv AS Prevoznik, " +
                                   "rn.PoslataNajava,Rtrim(dk.DeIme) + ' ' +  Rtrim(dk.DePriimek) as NajavuPoslao,CONVERT(varchar,rn.NajavaPoslataDatum,104) AS SlanjeNajave," +
                                   " CAST(rn.Cena AS DECIMAL(18,2)) AS Cena, CONVERT(varchar,IsNull(rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera),104) AS DtPreuzimanjaPraznogKontejnera, rn.MestoPreuzimanjaKontejnera, " +
                                   " np.Naziv as NapomenaZaPozicioniranje, c.Naziv as OdredisnaCarina, uk.OdredisnaCarina as OdredisnaCarinaID, " +
                                   "'' as polaznaCarinarnica, -1 AS PolaznaCarinaID,'' as polaznaSpedicija, p2.PaNaziv as OdredisnaSpedicija, '' AS PolaznaSpedicijaKontakt, '' AS OdredisnaSpedicijaKontakt, " +
                                   "ISNULL(rn.PDV,0) AS PDV , rn.Uvoz, rn.Status, rn.Status AS StatusID, tk.SkNaziv AS TipKontejnera,   rn.Opis AS DodatniOpis," +
                                   " ISNULL(CONVERT(varchar(50), ut.DatumKreiranja, 104), '(nije slato do danas)') AS DatumKreiranjaTokena , rn.Valuta, rn.TipTransporta, rn.BrojPosiljke  " +
                         " from     RadniNalogDrumski rn " +
                                   "left join Delavci dk on dk.DeSifra = rn.NajavuPoslaoKorisnik " +
                                   "inner join Automobili au on au.ID = rn.KamionID " +
                                   "inner join VrstaManipulacije vm on vm.ID = rn.IDVrstaManipulacije " +
                                   "inner join UvozKonacna uk ON uk.ID = rn.KontejnerID " +
                                   "left join NapomenaZaPozicioniranje np ON np.ID = uk.NapomenaZaPozicioniranje " +
                                   "left join TipKontenjera tk ON uk.TipKontejnera = tk.ID " +
                                   "left join Carinarnice c on c.ID = uk.OdredisnaCarina " +
                                   "left join partnerjiKontOsebaMU pko ON pko.PaKOSifra = uk.MestoIstovara AND PaKOZapSt = uk.AdresaMestaUtovara " +
                                   "left join Partnerji pa ON pa.PaSifra = uk.Nalogodavac3 " +
                                   "LEFT JOIN Partnerji p2 on p2.PaSifra = uk.OdredisnaSpedicija " +
                                   "left join VrstaVozila vv on au.VlasnistvoLegeta = vv.ID " +
                                   "left join Partnerji p on au.PartnerID = p.PaSifra  " +
                                   "left join StatusVozila sv ON sv.ID = rn.Status  " +
                                   "LEFT JOIN (SELECT ut1.*  FROM UploadTokens ut1   WHERE ut1.ID = (SELECT MAX(ID)  FROM UploadTokens ut2  WHERE ut2.RadniNalogDrumskiID = ut1.RadniNalogDrumskiID )) ut ON rn.ID = ut.RadniNalogDrumskiID " +
                                   "where rn.Uvoz = 1 and rn.KamionID is NOT NULL  and ISNULL(RadniNalogOtkazan, 0) <> 1 AND rn.KamionID != 0 " +
                                   "       AND ISNULL(rn.Arhiviran, 0) <> 1  " +
                         " union all " +
                         " select   rn.ID,rn.Scenario,  " +
                                   "LTRIM(RTRIM(pa.PaNaziv)) as Nalogodavac, " +
                                   "u.BrojKontejnera," +
                                   "'' AS BrojKontejnera2, 0 AS BookingBrodara," +
                                   "au.RegBr AS Kamion, " +
                                   "vv.Naziv as TipVozila, " +
                                   "au.ID as KamionID, " +
                                   " CASE  WHEN rn.Scenario in (13,26) THEN  rn.DtPreuzimanjaPraznogKontejnera WHEN rn.Scenario in (7,23) THEN rn.DatumUtovara END AS DatumUtovara1," +
                                   " CASE WHEN rn.Scenario in (13,26) THEN rn.MestoPreuzimanjaKontejnera WHEN rn.Scenario in (7,23) THEN rn.MestoUtovara END AS MestoUtovaraID, " +
                                   " rn.AdresaUtovara,0 AS KontaktUtovara,'Uvoz' AS Izvor, u.KontaktOsobe as KontaktOsobaUtovarIstovar, " +
                                   "CONVERT(varchar,rn.DatumIstovara,104) AS DatumIstovara,  " +
                                   " CASE  WHEN rn.Scenario in (13,26,7,23) THEN  rn.MestoSpustanjaPunog END AS MestoIstovaraID," +
                                   "  (Rtrim(pko.PaKOOpomba)) AS AdresaIstovara,  rn.NalogID,  p.PaNaziv AS Prevoznik, " +
                                   "rn.PoslataNajava, Rtrim(dk.DeIme) + ' ' +  Rtrim(dk.DePriimek) as NajavuPoslao,CONVERT(varchar,rn.NajavaPoslataDatum,104) AS SlanjeNajave , " +
                                   " CAST(rn.Cena AS DECIMAL(18,2)) AS Cena , CONVERT(varchar,IsNull(rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera),104) AS DtPreuzimanjaPraznogKontejnera, rn.MestoPreuzimanjaKontejnera, " +
                                   "np.Naziv as NapomenaZaPozicioniranje, c.Naziv as OdredisnaCarina, u.OdredisnaCarina as OdredisnaCarinaID, '' as polaznaCarinarnica,-1 AS PolaznaCarinaID, '' as polaznaSpedicija, p2.PaNaziv as OdredisnaSpedicija,'' AS PolaznaSpedicijaKontakt, '' AS OdredisnaSpedicijaKontakt, " +
                                   "ISNULL(rn.PDV, 0) AS PDV , rn.Uvoz, rn.Status, rn.Status AS StatusID, tk.SkNaziv AS TipKontejnera,  rn.Opis AS DodatniOpis ," +
                                   " ISNULL(CONVERT(varchar(50), ut.DatumKreiranja, 104), '(nije slato do danas)') AS DatumKreiranjaTokena , rn.Valuta, rn.TipTransporta , rn.BrojPosiljke " +
                         " from     RadniNalogDrumski rn " +
                                   "left join Delavci dk on dk.DeSifra = rn.NajavuPoslaoKorisnik " +
                                   "inner join Automobili au on au.ID = rn.KamionID " +
                                   "inner join Uvoz u ON u.ID = rn.KontejnerID " +
                                   "left join NapomenaZaPozicioniranje np ON np.ID = u.NapomenaZaPozicioniranje " +
                                   "left join TipKontenjera tk ON u.TipKontejnera = tk.ID " +
                                   "LEFT JOIN Carinarnice c on c.ID = u.OdredisnaCarina " +
                                   "left join partnerjiKontOsebaMU pko ON pko.PaKOSifra = u.MestoIstovara AND pko.PaKOZapSt = u.AdresaMestaUtovara " +
                                   "left join Partnerji pa ON pa.PaSifra = u.Nalogodavac3 " +
                                   "left join VrstaVozila vv on au.VlasnistvoLegeta = vv.ID " +
                                   "left join Partnerji p on au.PartnerID = p.PaSifra " +
                                   "LEFT JOIN Partnerji p2 on p2.PaSifra = u.OdredisnaSpedicija " +
                                   "LEFT JOIN (SELECT ut1.*  FROM UploadTokens ut1   WHERE ut1.ID = (SELECT MAX(ID)  FROM UploadTokens ut2  WHERE ut2.RadniNalogDrumskiID = ut1.RadniNalogDrumskiID )) ut ON rn.ID = ut.RadniNalogDrumskiID " +
                                   "left join StatusVozila sv ON sv.ID = rn.Status  " +
                                   "where rn.Uvoz = 1 and rn.KamionID is NOT NULL  and ISNULL(RadniNalogOtkazan, 0) <> 1 and rn.KamionID != 0 " +
                                   "       AND ISNULL(rn.Arhiviran, 0) <> 1  " +
                         " union all " +
                         " select   rn.ID,rn.Scenario,  " +
                                   "LTRIM(RTRIM(pa.PaNaziv)) as Nalogodavac, " +
                                   "rn.BrojKontejnera," +
                                   "rn.BrojKontejnera2,rn.BookingBrodara AS BookingBrodara," +
                                   "au.regbr AS Kamion, " +
                                   "vv.Naziv as TipVozila, " +
                                   "au.ID as KamionID, " +
                                   " CASE  WHEN rn.Scenario in (13,26) THEN  rn.DtPreuzimanjaPraznogKontejnera WHEN rn.Scenario in (7,23) THEN rn.DatumUtovara END AS DatumUtovara1," +
                                   " CASE WHEN rn.Scenario in (13,26) THEN rn.MestoPreuzimanjaKontejnera WHEN rn.Scenario in (7,23) THEN rn.MestoUtovara END AS MestoUtovaraID, " +
                                   "  CASE WHEN rn.Scenario in (13,26) THEN rn.AdresaPreuzimanjaKontejnera WHEN rn.Scenario in (7,23) THEN rn.AdresaUtovara END AS AdresaUtovara,0 AS KontaktUtovara, 'RadniNalogDrumski' AS Izvor, " +
                                
                                   " CASE  WHEN rn.Scenario in (13,26) THEN  rn.KontaktPreuzimanjaKontejnera WHEN rn.Scenario in (7,23) THEN rn.KontaktOsobaNaIstovaru END AS KontaktOsobaUtovarIstovar," +
                                   " CONVERT(varchar,rn.DatumIstovara,104) AS DatumIstovara,  " +
                                   " CASE  WHEN rn.Scenario in (13,26,7,23) THEN  rn.MestoSpustanjaPunog END AS MestoIstovaraID," +
                                   
                                   " rn.AdresaIstovara AS AdresaIstovara, rn.NalogID, p.PaNaziv AS Prevoznik,  + " +
                                   "rn.PoslataNajava,Rtrim(dk.DeIme) + ' ' +  Rtrim(dk.DePriimek) as NajavuPoslao,CONVERT(varchar,rn.NajavaPoslataDatum,104) AS SlanjeNajave," +
                                   " CAST(rn.Cena AS DECIMAL(18,2)) AS Cena , CONVERT(varchar,IsNull(rn.DtNoviPreuzimanjaKontejnera,rn.DtPreuzimanjaPraznogKontejnera),104) AS DtPreuzimanjaPraznogKontejnera, rn.MestoPreuzimanjaKontejnera, " +
                                   " LTRIM(RTRIM(dp.Napomena)) as NapomenaZaPozicioniranje, co.Naziv as OdredisnaCarina, rn.OdredisnaCarinarnica as OdredisnaCarinaID," +
                                   "cp.Naziv AS polaznaCarinarnica, rn.PolaznaCarinarnica AS PolaznaCarinaID,pp.PaNaziv AS PolaznaSpedicija,  po.PaNaziv as OdredisnaSpedicija, rn.PolaznaSpedicijaKontakt, rn.OdredisnaSpedicijaKontakt, " +
                                   "ISNULL(rn.PDV, 0) AS PDV, rn.Uvoz, rn.Status, rn.Status AS StatusID, tk.SkNaziv AS TipKontejnera,   rn.Opis AS DodatniOpis," +
                                   " ISNULL(CONVERT(varchar(50), ut.DatumKreiranja, 104), '(nije slato do danas)') AS DatumKreiranjaTokena  , rn.Valuta, rn.TipTransporta, rn.BrojPosiljke " +
                         " from     RadniNalogDrumski rn " +
                                   "left join Delavci dk on dk.DeSifra = rn.NajavuPoslaoKorisnik " +
                                   "inner join Automobili au on au.ID = rn.KamionID " +
                                   "left join Partnerji pa ON pa.PaSifra = rn.Klijent " +
                                   "left join VrstaVozila vv on au.VlasnistvoLegeta = vv.ID " +
                                   "left join Partnerji p on au.PartnerID = p.PaSifra  " +
                                   "left join DrumskiPozicioniranje dp ON dp.id = rn.NapomenaZaPozicioniranje " +
                                   "left join TipKontenjera tk ON rn.TipKontejnera = tk.ID " +
                                   "left join StatusVozila sv ON sv.ID = rn.Status  " +
                                   "LEFT JOIN Carinarnice cp ON cp.ID = rn.PolaznaCarinarnica " +
                                   "LEFT JOIN Carinarnice co ON co.ID = rn.OdredisnaCarinarnica " +
                                   "LEFT JOIN Partnerji po ON po.PaSifra = rn.odredisnaspedicija " +
                                   "LEFT JOIN Partnerji pp ON pp.PaSifra = rn.polaznaspedicija " +
                                   "LEFT JOIN (SELECT ut1.*  FROM UploadTokens ut1   WHERE ut1.ID = (SELECT MAX(ID)  FROM UploadTokens ut2  WHERE ut2.RadniNalogDrumskiID = ut1.RadniNalogDrumskiID )) ut ON rn.ID = ut.RadniNalogDrumskiID " +
                                   "where rn.Uvoz in (2, 3, 4, 5) and rn.NalogID > 0  and ISNULL(RadniNalogOtkazan, 0) <> 1 and rn.KamionID is not NULL AND rn.KamionID != 0" +
                                   "       AND ISNULL(rn.Arhiviran, 0) <> 1   ";

           // 3.
            var finalSelect = $@"
                                SELECT Detalji.ID,Detalji.DtPreuzimanjaPraznogKontejnera,Detalji.MestoPreuzimanjaKontejnera,Detalji.polaznaCarinarnica,Detalji.NapomenaZaPozicioniranje,
                                       mu.Naziv AS MestoUtovara,LTRIM(RTRIM( mi.Naziv + ' - ' + mi.Oznaka)) AS MestoIstovara ,CONVERT(varchar,Detalji.DatumUtovara1,104) AS DatumUtovara,
                                       LTRIM(RTRIM(mu.Naziv)) + ' - ' +  LTRIM(RTRIM( mi.Naziv + ' - ' + mi.Oznaka)) AS Relacija,
                                       case when Izvor != 'Izvoz' THEN AdresaUtovara ELSE (Rtrim(pko.PaKOOpomba)) END as AdresaUtovara ,
                                       CASE 
                                           WHEN Detalji.Scenario IN (13, 26) THEN AdresaUtovara
                                           WHEN Detalji.Scenario IN (7, 23) AND Izvor = 'Izvoz' THEN Rtrim(pko.PaKOOpomba)
                                           ELSE Detalji.AdresaUtovara 
                                       END AS AdresaUtovara,
                                       CASE 
                                           WHEN Detalji.Scenario IN (13, 26) THEN KontaktOsobaUtovarIstovar
                                           WHEN Detalji.Scenario IN (7, 23) AND Izvor = 'Izvoz' THEN  (Rtrim(pko.PaKOIme) + ' ' + Rtrim(pko.PaKoPriimek)) + ' '  + pko.PaKOTel
                                           ELSE Detalji.KontaktOsobaUtovarIstovar 
                                       END AS KontaktOsobaUtovarIstovar,'' AS AdresaIstovara, OdredisnaCarina, OdredisnaSpedicijaKontakt, DodatniOpis, NalogID, PolaznaSpedicija, PolaznaSpedicijaKontakt,
                                       BrojKontejnera, BrojKontejnera2,DatumKreiranjaTokena, Uvoz, PolaznaCarinaID, OdredisnaCarinaID, Nalogodavac, Cena, Valuta, TipVozila, Kamion, KamionID, BrojPosiljke
                                FROM (
                                    {unionQueryBody}
                                ) AS Detalji
                                   left join MestaUtovara mu on Detalji.MestoUtovaraID = mu.ID   
                                   left join KontejnerskiTerminali mi on Detalji.MestoIstovaraID = mi.ID   
                                   left join partnerjiKontOsebaMU pko ON pko.PaKOSifra = Detalji.MestoUtovaraID AND pko.PaKOZapSt = Detalji.KontaktUtovara
                                WHERE Detalji.ID IN ({idsInClause});
                            ";

            // 4. Izvršavanje upita
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            DataTable dt = new DataTable();

            using (SqlConnection c = new SqlConnection(s_connection))
            {
                try
                {
                    // Izvršavanje upita
                    var dataAdapter = new SqlDataAdapter(finalSelect, c);
                    dataAdapter.Fill(dt);
                }
                catch (Exception ex)
                {
                    throw new Exception("Greška pri dohvatanju detalja za najavu.", ex);
                }
            }

            return dt;
        }
        private void SetClipboardHtml(string html)
        {
            string header =
                "Version:0.9\r\nStartHTML:00000097\r\nEndHTML:{0:00000000}\r\nStartFragment:00000131\r\nEndFragment:{1:00000000}\r\n";

            string pre = "<html><body><!--StartFragment-->";
            string post = "<!--EndFragment--></body></html>";

            string fullHtml = pre + html + post;

            string final = string.Format(header, pre.Length + html.Length + post.Length, pre.Length + html.Length) + fullHtml;

            Clipboard.Clear();
            Clipboard.SetText(final, TextDataFormat.Html);
        }

        private (string ImePrezime, string BrLK, string Telefon) DobaviVozaca(int kamionID)
        {
            string query = @"SELECT Vozac, LicnaKarta, BrojTelefona 
                     FROM Automobili 
                     WHERE ID = @KamionID";

            string ime = "-";
            string lk = "-";
            string tel = "-";

            using (SqlConnection conn = new SqlConnection(connection))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@KamionID", kamionID);
                conn.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                         ime = reader["Vozac"].ToString();
                         lk = reader["LicnaKarta"].ToString();
                         tel = reader["BrojTelefona"].ToString();
                       
                    }
                   
                }
            }
            return (ime, lk, tel);
        }

        private int ProveriPostojanjeRadnogNaloga(int? radniNalogDrumskiID)
        {
            SqlConnection conn1 = new SqlConnection(connection);
            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();
                string query = "SELECT COUNT(*) FROM FakturaDrumski WHERE RadniNalogDrumskiID = @ID";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ID", radniNalogDrumskiID);
                    int count = (int)cmd.ExecuteScalar();
                    return count > 0 ? 1 : 0;
                }
            }
        }

        private int PostaviVrednostZaposleni()
        {
            var s_connection = Saobracaj.Sifarnici.frmLogovanje.connectionString;
            int ulogovaniZaposleniID = 0;

            // Korisnik ide kao parametar (apostrof u imenu ne obara upit); konekcija i reader se zatvaraju
            using (SqlConnection con = new SqlConnection(s_connection))
            using (SqlCommand cmd = new SqlCommand("Select  k.DeSifra as ID, (RTrim(DeIme) + ' ' + Rtrim(DePriimek)) as Zaposleni " +
                                                   " FROM Korisnici k " +
                                                   " INNER JOIN Delavci d ON k.DeSifra = d.DeSifra " +
                                                   " where Trim(Korisnik) = @Korisnik", con))
            {
                cmd.Parameters.AddWithValue("@Korisnik", (Saobracaj.Sifarnici.frmLogovanje.user ?? "").Trim());
                con.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        if (dr["ID"] != DBNull.Value)
                            ulogovaniZaposleniID = Convert.ToInt32(dr["ID"].ToString());
                    }
                }
            }
            return ulogovaniZaposleniID;
        }

        private int ProveriDaLiJeNajavaPoslata(int? radniNalogDrumskiID)
        {
            SqlConnection conn1 = new SqlConnection(connection);
            using (SqlConnection conn = new SqlConnection(connection))
            {
                conn.Open();
                string query = "SELECT COUNT(*) FROM RadniNalogDrumski WHERE ID = @ID and PoslataNajava = 1";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ID", radniNalogDrumskiID);
                    int count = (int)cmd.ExecuteScalar();
                    return count > 0 ? 1 : 0;
                }
            }
        }

        private void btnArhiva_Click(object sender, EventArgs e)
        {
            InsertRadniNalogDrumski ins = new InsertRadniNalogDrumski();

            try
            {
                foreach (DataGridViewRow row in dataGridView3.SelectedRows)
                {
                    // Proveri da li red nije novi prazan red
                    if (row.IsNewRow) continue;

                    //  (int) i KamionID (int)
             
                    string idsString = row.Cells["ID"].Value?.ToString();

                    List<int> idjeviZaNajavu;
                    try
                    {
                        idjeviZaNajavu = idsString
                            // 1. Razdvaja string po zarezima (i uklanja prazne elemente)
                            .Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                            // 2. Za svaki dobijeni string element, pokušava da ga parsira u int
                            .Select(s => int.Parse(s.Trim()))
                            // 3. Rezultat pretvara u List<int>
                            .ToList();
                    }
                    catch (FormatException)
                    {
                        MessageBox.Show("Greška u formatu ID-jeva naloga. Proverite podatke.");
                        return;
                    }

                    foreach (int id in idjeviZaNajavu)
                    {
                        try
                        {
                            ins.ArhiviranRadniNalogDrumski(id);
                        }
                        catch (Exception ex)
                        {
                            // po želji možeš prijaviti grešku za pojedinačni ID
                            MessageBox.Show($"Greška pri arhiviranju naloga ID={id}: {ex.Message}");
                        }
                    }
                }
                RefreshDataGrid3();
                RefreshDataGrid1();
                dataGridView2.ClearSelection();

            }
            catch
            {
                MessageBox.Show("Nije uspela selekcija stavki");
            }
        }

        private void btnResetuj_Click(object sender, EventArgs e)
        {
            RefreshDataGrid1();
            RefreshDataGrid2();
            RefreshDataGrid3();
        }

        private void ukloniDodeljenKamionToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (dataGridView2.SelectedRows.Count == 0)
            {
                MessageBox.Show("Niste izabrali nijedan zapis.", "Upozorenje",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dataGridView2.SelectedRows[0];
            var kamionVrednost = row.Cells["Kamion"].Value?.ToString();

            if (string.IsNullOrWhiteSpace(kamionVrednost))
            {
                MessageBox.Show("Za označeni zapis kamion nije bio ni dodeljen.", "Informacija",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // potvrda brisanja
            var potvrda = MessageBox.Show(
                $"Da li ste sigurni da želite da uklonite kamion {kamionVrednost} iz ovog zapisa?",
                "Potvrda uklanjanja",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (potvrda == DialogResult.Yes)
            {
                row.Cells["Kamion"].Value = null;
            }
        }

        private void btnInstrukcije_Click_1(object sender, EventArgs e)
        {
            if (dataGridView3.SelectedRows.Count == 0)
            {
                MessageBox.Show("Morate selektovati makar jedan red!", "Upozorenje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DataGridViewRow selectedRow = dataGridView3.SelectedRows[0];
            string idsString = selectedRow.Cells["ID"].Value?.ToString();

            if (string.IsNullOrEmpty(idsString))
            {
                MessageBox.Show("Nema ID-jeva za odabrani red.");
                return;
            }

            // Izvlacimo prvi ID iz stringa (samo za proveru statusa PoslataNajava)
            int? radniNalogDrumskiID = 0;
            string prviIdString = idsString.Split(',').First().Trim();

            if (int.TryParse(prviIdString, out int parsedID))
            {
                radniNalogDrumskiID = parsedID;
            }
            else
            {
                MessageBox.Show("Greška pri parsiranju ID-ja za proveru statusa.");
                return;
            }
            int? poslateInstrukcije = 0;
            poslateInstrukcije = ProveriDaLiJePorukaPoslata(radniNalogDrumskiID);
            if (poslateInstrukcije > 0)
            {
                DialogResult result = MessageBox.Show(
                       "Za ovaj nalog instrukcije su već poslate.\nDa li želite da je ponovo pošaljete?",
                       "Upozorenje",
                       MessageBoxButtons.YesNo,
                       MessageBoxIcon.Question);

                if (result == DialogResult.No)
                {
                    return; // prekida dalje izvršavanje metode
                }
            }
            List<int> idjeviZaNajavu;
            try
            {
                idjeviZaNajavu = idsString
                    // 1. Razdvaja string po zarezima (i uklanja prazne elemente)
                    .Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    // 2. Za svaki dobijeni string element, pokušava da ga parsira u int
                    .Select(s => int.Parse(s.Trim()))
                    // 3. Rezultat pretvara u List<int>
                    .ToList();
            }
            catch (FormatException)
            {
                MessageBox.Show("Greška u formatu ID-jeva naloga. Proverite podatke.");
                return;
            }
            DataTable detaljnaTabela = DobaviDetaljeZaNajavu(idjeviZaNajavu);
            string nalogodavac = dataGridView3.SelectedRows[0].Cells["Nalogodavac"].Value?.ToString() ?? "";


            if (detaljnaTabela.Rows.Count == 0)
            {
                MessageBox.Show("Nema detaljnih podataka za odabrane naloge.");
                return;
            }

            frmPregledPorukeVozacu pe = new frmPregledPorukeVozacu(detaljnaTabela, radniNalogDrumskiID);
            pe.StartPosition = FormStartPosition.CenterParent;
            pe.ShowDialog(this);

            //if (!string.IsNullOrEmpty(row.Cells["BrojKontejnera2"].Value?.ToString()))
            //    kontejnerString += ", " + row.Cells["BrojKontejnera2"].Value?.ToString();

            // Formiranje poruke
        }

        private void ApplyFilters()
        {
            RefreshDataGrid1();
            //RefreshDataGrid2();
        }

     
        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void cboRegistracija_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_filtersLoaded) return;
            ApplyFilters();
        }

        private void cboPrevoznik_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_filtersLoaded) return;
            ApplyFilters();

        }

        private void cboTipVozila_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!_filtersLoaded) return;
            ApplyFilters();
        }

       

        private void PakovanjeKamiona1_Load(object sender, EventArgs e)
        {
            dataGridView3.DataError += (s, err) => {
                err.ThrowException = false;
            };
            dataGridView3.CellMouseDown += dataGridView3_CellMouseDown;
            DataTable dtGlavni = (DataTable)dataGridView3.DataSource;
            if (dtGlavni != null && dtGlavni.Columns.Contains("Status"))
            {
                dtGlavni.Columns["Status"].AllowDBNull = true;
            }
        }

        private void cboDani_SelectionChangeCommitted(object sender, EventArgs e)
        {
            RefreshDataGrid1();
            RefreshDataGrid2();
        }
        private void dataGridView3_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            // 1. Utišaj grešku
            e.ThrowException = false;

            // 2.  Reci gridu da ne pokušava da zadrži fokus u toj ćeliji
            e.Cancel = false;

            if (e.Context.HasFlag(DataGridViewDataErrorContexts.Commit))
            {
                dataGridView3.Rows[e.RowIndex].Cells[e.ColumnIndex].Value = DBNull.Value;
            }
        }

        private void dataGridView3_CellMouseDown(object sender, DataGridViewCellMouseEventArgs e)
        {

            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && dataGridView3.Columns[e.ColumnIndex].Name == "Status")
            {

                if (dataGridView3.IsCurrentCellInEditMode)
                {
                    dataGridView3.EndEdit(DataGridViewDataErrorContexts.Commit);
                    dataGridView3.CancelEdit(); // Ako commit ne prođe, otkaži ga skroz
                }

                this.BeginInvoke(new MethodInvoker(() =>
                {
                    try
                    {
                        dataGridView3.CurrentCell = dataGridView3.Rows[e.RowIndex].Cells[e.ColumnIndex];
                        dataGridView3.BeginEdit(true);
                    }
                    catch { }
                }));
            }
        }

        private void dataGridView3_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            if (e.RowIndex >= 0 && dataGridView3.Columns[e.ColumnIndex].Name == "Status")
            {
                var value = dataGridView3.Rows[e.RowIndex].Cells["Status"].Value;
                _stariStatusID = value != null && value != DBNull.Value
                    ? Convert.ToInt32(value)
                    : -1;
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (dataGridView3.SelectedRows.Count == 0)
            {
                MessageBox.Show("Morate selektovati makar jedan red!", "Upozorenje", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            foreach (DataGridViewRow row in dataGridView3.SelectedRows)
            {
                    if (row.IsNewRow) continue;

                    // Dohvati spojeni string ID-jeva
                    int id = Convert.ToInt32(row.Cells["ID"].Value.ToString());
                    int tipTransporta = Convert.ToInt32(row.Cells["TipTransporta"].Value.ToString()); 
                    frmListaProtokola frm = new frmListaProtokola( id, tipTransporta);
                    frm.ShowDialog();
                    RefreshDataGrid3();
            }
        }
        
    }

}
