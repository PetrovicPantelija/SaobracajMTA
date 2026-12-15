using Saobracaj.Theme;
using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.TrackModal.Sifarnici
{
    // CAR-PL07 (Carina_PaketA_Potvrda_Palete_2026_12.sql): „Najviše koleta“ po vrsti palete (TipPalete.MaxKoleta).
    // Prazno = bez ograničenja. Polje se prikazuje samo kad kolona postoji; snima se posle Sačuvaj (iza postojećeg upisa).
    public partial class frmTipPalete
    {
        TextBox txtMaxKoleta;
        bool imaMaxKoleta;

        private void InitMaxKoleta()
        {
            try
            {
                using (var con = new SqlConnection(Saobracaj.Sifarnici.frmLogovanje.connectionString))
                using (var cmd = new SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.TipPalete', 'MaxKoleta') IS NULL THEN 0 ELSE 1 END", con))
                {
                    con.Open();
                    imaMaxKoleta = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                }
            }
            catch (SqlException)
            {
                imaMaxKoleta = false;
            }
            if (!imaMaxKoleta) return;

            var lbl = new Label { Text = "Najviše koleta", AutoSize = true, Font = label2.Font, ForeColor = label2.ForeColor,
                                  Location = new Point(label2.Left, txtNaziv.Bottom + 12) };
            txtMaxKoleta = new TextBox { Font = txtNaziv.Font, Width = 100, TextAlign = HorizontalAlignment.Right,
                                         Location = new Point(txtNaziv.Left, lbl.Bottom + 4) };
            new ToolTip().SetToolTip(txtMaxKoleta, "Najviše koleta na jednoj paleti ove vrste. Prazno = bez ograničenja.");
            txtNaziv.Parent.Controls.Add(lbl);
            txtNaziv.Parent.Controls.Add(txtMaxKoleta);
            ThemeHelper.Apply(txtMaxKoleta);

            dataGridView1.SelectionChanged += (s, e) => UcitajMaxKoleta();
            tsNew.Click += (s, e) => txtMaxKoleta.Text = "";
            button22.Click += (s, e) => txtMaxKoleta.Text = "";
            tsSave.Click += (s, e) => SnimiMaxKoleta();
            button21.Click += (s, e) => SnimiMaxKoleta();
        }

        private void UcitajMaxKoleta()
        {
            if (!imaMaxKoleta || !int.TryParse(txtSifra.Text.Trim(), out int id)) return;
            try
            {
                using (var con = new SqlConnection(Saobracaj.Sifarnici.frmLogovanje.connectionString))
                using (var cmd = new SqlCommand("SELECT MaxKoleta FROM dbo.TipPalete WHERE ID = @id", con))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    con.Open();
                    object v = cmd.ExecuteScalar();
                    txtMaxKoleta.Text = v == null || v == DBNull.Value ? "" : Convert.ToString(v);
                }
            }
            catch (SqlException) { }
        }

        // posle postojećeg Sačuvaj: nov tip nema šifru u polju, pa se traži poslednji tip sa tim nazivom
        private void SnimiMaxKoleta()
        {
            if (!imaMaxKoleta) return;
            string t = txtMaxKoleta.Text.Trim();
            int max = 0;
            if (t.Length > 0 && (!int.TryParse(t, out max) || max <= 0))
            {
                MessageBox.Show("Najviše koleta je ceo broj veći od nule, ili prazno (bez ograničenja).", "Sačuvaj",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                using (var con = new SqlConnection(Saobracaj.Sifarnici.frmLogovanje.connectionString))
                using (var cmd = new SqlCommand(@"
                    UPDATE dbo.TipPalete SET MaxKoleta = @m
                    WHERE ID = ISNULL(@id, (SELECT MAX(ID) FROM dbo.TipPalete WHERE Naziv = @n))", con))
                {
                    cmd.Parameters.AddWithValue("@m", t.Length == 0 ? (object)DBNull.Value : max);
                    cmd.Parameters.AddWithValue("@id", int.TryParse(txtSifra.Text.Trim(), out int id) ? (object)id : DBNull.Value);
                    cmd.Parameters.AddWithValue("@n", txtNaziv.Text);
                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Najviše koleta nije sačuvano:\n" + ex.Message, "Sačuvaj", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
