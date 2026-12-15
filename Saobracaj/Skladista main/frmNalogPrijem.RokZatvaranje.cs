using Saobracaj.Theme;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main
{
    // Paket D (skripta Carina_PaketD_RokZatvaranje_2026_12.sql): rok razduženja i zatvaranje magacinskog predmeta.
    //   - Dugme „Rok i zatvaranje“ na traci otvara prozor sa rokom, kontrolom po naimenovanju i zatvaranjem (CAR-P05).
    //   - Privremeni smeštaj (SD): posle Snimi predmet bez roka dobija rok 90 dana od početka skladištenja; C7 se unosi ručno.
    // Bez skripte dugme se ne prikazuje i Snimi radi kao ranije.
    public partial class frmNalogPrijem
    {
        bool? imaRokZatvaranje;

        private bool RokZatvaranjePostoji()
        {
            if (!imaRokZatvaranje.HasValue)
            {
                try
                {
                    using (var conn = new SqlConnection(connection))
                    using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.sp_MagacinskiPredmet_Zatvori', 'P') IS NULL THEN 0 ELSE 1 END", conn))
                    {
                        conn.Open();
                        imaRokZatvaranje = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                    }
                }
                catch (SqlException)
                {
                    imaRokZatvaranje = false;
                }
            }
            return imaRokZatvaranje.Value;
        }

        // poziva se iz InitMagacinskiPredmet; dugme kao „Novi vlasnik robe“ (dokuje se levo od njega)
        private void InitRokZatvaranje()
        {
            if (!RokZatvaranjePostoji())
                return;
            var btn = new Button
            {
                Text = "Rok i zatvaranje",
                AutoSize = true,
                Dock = DockStyle.Left,
                Font = button2.Font,
                ForeColor = button2.ForeColor,
                FlatStyle = button2.FlatStyle,
                Margin = button2.Margin,
                UseVisualStyleBackColor = true
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseDownBackColor = button2.FlatAppearance.MouseDownBackColor;
            btn.FlatAppearance.MouseOverBackColor = button2.FlatAppearance.MouseOverBackColor;
            new ToolTip().SetToolTip(btn, "Rok razduženja (SD 90 dana, C7 ručno) i zatvaranje predmeta kad je primljeno sve sa C7");
            btn.Click += (s, e) => OtvoriRokZatvaranje();
            var traka = button2.Parent;
            traka.Controls.Add(btn);
            traka.Controls.SetChildIndex(btn, traka.Controls.GetChildIndex(button2));
        }

        private int MagacinskiPredmetID()
        {
            int id;
            return int.TryParse(txtMagacinskiPredmetID.Text.Trim(), out id) ? id : 0;
        }

        private void OtvoriRokZatvaranje()
        {
            int mp = MagacinskiPredmetID();
            if (mp == 0)
            {
                MessageBox.Show("Prvo snimite magacinski predmet (Snimi).");
                return;
            }
            try
            {
                using (var dlg = new MagacinskiPredmetRokDlg(connection, mp, (txtVrstaCP.Text ?? "").Trim(), txtSmestajniDokument.Text.Trim()))
                    dlg.ShowDialog(this);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Podaci predmeta nisu učitani: " + ex.Message);
            }
        }

        // posle Snimi: SD bez roka dobija rok 90 dana od početka skladištenja (prva potvrđena prijemnica, inače danas)
        private void PredloziRokSD()
        {
            int mp = MagacinskiPredmetID();
            if (mp == 0 || !RokZatvaranjePostoji() || !(txtVrstaCP.Text ?? "").Trim().StartsWith("SD", StringComparison.OrdinalIgnoreCase))
                return;
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand(@"
                    UPDATE mp SET RokRazduzenja = DATEADD(day, 90, ISNULL((SELECT CAST(MIN(p.Datum) AS date) FROM dbo.RNCarinskoSkladistePrijemnica p
                                                                           WHERE p.RN = mp.RN AND RTRIM(p.Status) = N'ZA'),
                                                                          CAST(ISNULL(mp.Datum, GETDATE()) AS date)))
                    FROM dbo.MagacinskiPredmet mp
                    WHERE mp.ID = @ID AND mp.RokRazduzenja IS NULL", conn))
                {
                    cmd.Parameters.AddWithValue("@ID", mp);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException)
            {
                // rok se može uneti i ručno (Rok i zatvaranje)
            }
        }
    }

    // Prozor „Rok i zatvaranje“: rok razduženja, kontrola prijavljeno/primljeno po naimenovanju i zatvaranje predmeta
    public class MagacinskiPredmetRokDlg : Form
    {
        readonly string connection;
        readonly int mp;
        readonly string vrstaCP;
        readonly DateTimePicker dtpRok = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy", ShowCheckBox = true, Width = 130 };
        readonly Label lblStanje = new Label { AutoSize = false };
        readonly Label lblPocetak = new Label { AutoSize = true };
        readonly DataGridView dgv = new DataGridView
        {
            ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
        };
        readonly Button btnZatvori = new Button { Text = "Zatvori predmet", Tag = "primary" };
        DateTime? pocetak;
        bool zatvoren;

        public MagacinskiPredmetRokDlg(string connection, int mp, string vrstaCP, string brojC7)
        {
            this.connection = connection;
            this.mp = mp;
            this.vrstaCP = vrstaCP;
            Text = "Rok i zatvaranje predmeta";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(860, 600);
            MinimizeBox = false;
            ShowIcon = false;

            var lblNaslov = new Label { Text = "Magacinski predmet " + mp + (brojC7 != "" ? " · " + brojC7 : "") + (vrstaCP != "" ? " · " + vrstaCP : ""),
                                        AutoSize = true, Location = new Point(20, 16) };
            Controls.Add(lblNaslov);
            Controls.Add(new Label { Text = "Rok razduženja", AutoSize = true, Location = new Point(20, 58) });
            dtpRok.Location = new Point(20, 78);
            Controls.Add(dtpRok);
            var btnSD = new Button { Text = "SD: 90 dana od početka", Location = new Point(166, 76), AutoSize = true };
            var btnSacuvajRok = new Button { Text = "Sačuvaj rok", Location = new Point(350, 76), AutoSize = true };
            lblPocetak.Location = new Point(20, 112);
            Controls.AddRange(new Control[] { btnSD, btnSacuvajRok, lblPocetak });
            new ToolTip().SetToolTip(dtpRok, "Prazno (bez kvačice) = bez roka; pregled nerazduženih tada koristi opšti rok iz filtera.\n"
                                            + "SD (privremeni smeštaj): 90 dana. C7: rok koji odredi carina.");

            lblStanje.SetBounds(20, 140, 800, 40);
            Controls.Add(lblStanje);
            dgv.SetBounds(20, 184, 804, 310);
            dgv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(dgv);
            var btnZatvoriProzor = new Button { Text = "Zatvori prozor", DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            btnZatvori.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnZatvoriProzor.SetBounds(574, 508, 120, SavaTheme.ButtonHeight);
            btnZatvori.SetBounds(702, 508, 122, SavaTheme.ButtonHeight);
            Controls.AddRange(new Control[] { btnZatvoriProzor, btnZatvori });
            CancelButton = btnZatvoriProzor;

            btnSD.Click += (s, e) =>
            {
                dtpRok.Value = (pocetak ?? DateTime.Today).AddDays(90);
                dtpRok.Checked = true;
            };
            btnSacuvajRok.Click += (s, e) => SacuvajRok();
            btnZatvori.Click += (s, e) => PromeniZatvaranje();
            dgv.DataBindingComplete += (s, e) => ObojiStatus();

            ThemeHelper.Apply(this);
            lblNaslov.Font = SavaTheme.FormTitleFont;
            ThemeHelper.StyleGrid(dgv);
            Ucitaj();
        }

        private void Ucitaj()
        {
            using (var conn = new SqlConnection(connection))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"SELECT mp.RokRazduzenja, mp.Zatvoren, mp.DatumZatvaranja, mp.KorisnikZatvaranja,
                        (SELECT CAST(MIN(p.Datum) AS date) FROM dbo.RNCarinskoSkladistePrijemnica p WHERE p.RN = mp.RN AND RTRIM(p.Status) = N'ZA') AS Pocetak
                    FROM dbo.MagacinskiPredmet mp WHERE mp.ID = @ID", conn))
                {
                    cmd.Parameters.AddWithValue("@ID", mp);
                    using (var dr = cmd.ExecuteReader())
                        if (dr.Read())
                        {
                            pocetak = dr.IsDBNull(4) ? (DateTime?)null : dr.GetDateTime(4);
                            if (dr.IsDBNull(0))
                            {
                                dtpRok.Value = (pocetak ?? DateTime.Today).AddDays(90);
                                dtpRok.Checked = false;
                            }
                            else
                            {
                                dtpRok.Value = dr.GetDateTime(0);
                                dtpRok.Checked = true;
                            }
                            zatvoren = !dr.IsDBNull(1) && dr.GetBoolean(1);
                            lblStanje.Text = zatvoren
                                ? "Predmet je zatvoren" + (dr.IsDBNull(2) ? "" : " " + dr.GetDateTime(2).ToString("dd.MM.yyyy HH:mm"))
                                  + (dr.IsDBNull(3) ? "" : " (" + dr.GetString(3).Trim() + ")") + ". Nova prijemnica se ne potvrđuje dok se predmet ponovo ne otvori."
                                : "Predmet je otvoren. Zatvara se kad je za svako naimenovanje primljeno isto koliko je prijavljeno na C7 (u toleranciji iz podešavanja).";
                        }
                }
                lblPocetak.Text = "Početak skladištenja (prva potvrđena prijemnica): " + (pocetak.HasValue ? pocetak.Value.ToString("dd.MM.yyyy") : "još nema");
                using (var da = new SqlDataAdapter("dbo.sp_MagacinskiPredmet_Kontrola", conn))
                {
                    da.SelectCommand.CommandType = CommandType.StoredProcedure;
                    da.SelectCommand.Parameters.AddWithValue("@MagacinskiPredmet", mp);
                    var dt = new DataTable();
                    da.Fill(dt);
                    int nepotvrdjenih = dt.Rows.Count > 0 ? Convert.ToInt32(dt.Rows[0]["NepotvrdjenihPrijemnica"]) : 0;
                    if (nepotvrdjenih > 0 && !zatvoren)
                        lblStanje.Text += " Nepotvrđenih prijemnica: " + nepotvrdjenih + ".";
                    dgv.DataSource = dt;
                    foreach (var k in new[] { "IDNaimenovanja", "NepotvrdjenihPrijemnica" })
                        if (dgv.Columns.Contains(k)) dgv.Columns[k].Visible = false;
                    foreach (var k in new[] { "Prijavljeno", "Primljeno", "Razlika" })
                        if (dgv.Columns.Contains(k))
                        {
                            dgv.Columns[k].DefaultCellStyle.Format = "#,##0.###";
                            dgv.Columns[k].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                        }
                }
            }
            btnZatvori.Text = zatvoren ? "Ponovo otvori" : "Zatvori predmet";
        }

        private void ObojiStatus()
        {
            if (!dgv.Columns.Contains("Status")) return;
            foreach (DataGridViewRow r in dgv.Rows)
            {
                string s = Convert.ToString(r.Cells["Status"].Value);
                r.Cells["Status"].Style.BackColor = s == "Slaže se" ? Color.Honeydew : s == "Prekoračeno" ? Color.MistyRose : Color.LemonChiffon;
            }
        }

        private void SacuvajRok()
        {
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand("dbo.sp_MagacinskiPredmet_Rok", conn) { CommandType = CommandType.StoredProcedure })
                {
                    cmd.Parameters.AddWithValue("@MagacinskiPredmet", mp);
                    cmd.Parameters.Add("@Rok", SqlDbType.Date).Value = dtpRok.Checked ? (object)dtpRok.Value.Date : DBNull.Value;
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                MessageBox.Show(this, dtpRok.Checked ? "Rok razduženja je sačuvan: " + dtpRok.Value.ToString("dd.MM.yyyy") + "." : "Rok razduženja je obrisan.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void PromeniZatvaranje()
        {
            if (zatvoren && MessageBox.Show(this, "Ponovo otvoriti predmet? Tada se na njega može primiti nova roba.", Text,
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand("dbo.sp_MagacinskiPredmet_Zatvori", conn) { CommandType = CommandType.StoredProcedure })
                {
                    cmd.Parameters.AddWithValue("@MagacinskiPredmet", mp);
                    cmd.Parameters.AddWithValue("@Zatvori", !zatvoren);
                    cmd.Parameters.AddWithValue("@Korisnik", (Saobracaj.Sifarnici.frmLogovanje.user ?? "").Trim());
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                Ucitaj();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
