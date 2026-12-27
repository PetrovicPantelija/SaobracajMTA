using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main.Dokumenta
{
    // „Novi artikal“ u prozoru za izbor artikla (Izaberi artikal): artikal koga nema u šifarniku Artikli upisuje se ovde
    // i odmah dodeljuje stavki, isto kao izbor i Dodaj. Do sada je nov artikal nastajao samo uvozom packing liste.
    // Artikal je skladišni podatak: promet (Promet.IDSaDokumenta) do njega stiže preko stavke prijemnice, a izlaz preko
    // stavke otpremnice (IDStavkePrijemnice), pa Promet nema svoju kolonu za artikal. Magacinska knjiga je carinska
    // (magacinski broj, C7) i artikal je ne menja.
    // Klasifikacija (četvrti nivo) je obavezna: lista za izbor prikazuje samo artikle sa sva četiri nivoa.
    public partial class Prijemnica
    {
        static int poslednjaKlasifikacija;   // predlog za sledeći nov artikal

        private void InitNoviArtikal()
        {
            var btn = new Button
            {
                Text = "Novi artikal",
                Location = new Point(btnNazadArtikal.Right + 18, btnNazadArtikal.Top),
                Size = new Size(110, btnNazadArtikal.Height),
                UseVisualStyleBackColor = true
            };
            btn.Click += (s, e) => NoviArtikal();
            panel9.Controls.Add(btn);
        }

        private void NoviArtikal()
        {
            // predlog: naziv kucan na stavci bez artikla, inače tekst pretrage (šifra ako je štiklirano „Šifra“)
            var stavka = ciljArtikla;
            string pretraga = txtArtikalGlavni.Text.Trim();
            string predlogSifre = chkArtikal.Checked ? pretraga : "";
            string predlogNaziva = stavka != null && stavka.IDArtikla == 0 && !string.IsNullOrWhiteSpace(stavka.Naziv)
                ? stavka.Naziv.Trim()
                : (chkArtikal.Checked ? "" : pretraga);
            string predlogJM = stavka != null && !string.IsNullOrWhiteSpace(stavka.JM) ? stavka.JM.Trim() : "";

            NoviArtikalDijalog.Upisan upisan;
            try
            {
                upisan = NoviArtikalDijalog.Prikazi(this, connection, predlogSifre, predlogNaziva, predlogJM, poslednjaKlasifikacija);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri upisu artikla: " + ex.Message, "Novi artikal", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (upisan == null)
                return;
            poslednjaKlasifikacija = upisan.Klasifikacija;

            if (stavka == null)
            {
                // prozor nije otvoren za stavku: artikal se samo prikaže u listi
                FillArtikli();
                txtPrviNivo.Text = txtDrugiNivo.Text = txtTreciNivo.Text = txtCetvrtiNivo.Text = "";
                txtArtikalGlavni.Text = upisan.Sifra;
                chkArtikal.Checked = true;
                FiltrirajArtikle();
                return;
            }

            // isto što rade izbor (btnDodajArtikal_Click) i dodela stavci (Prijemnica.Raspored.cs);
            // JM iz liste stavke, jer je MerskeEnote.MeSifra char(3) i kraće oznake imaju razmak na kraju
            string jmListe = JMIzListe(upisan.JM);
            idArtikla = upisan.ID;
            nhm = "";
            txtArtikal.Text = upisan.Naziv;
            if (jmListe != null)
                cboJM.SelectedValue = jmListe;
            panel9.Visible = false;

            stavka.IDArtikla = upisan.ID;
            stavka.NHM = "";
            stavka.Naziv = upisan.Naziv;
            stavka.JM = jmListe ?? upisan.JM;
            ciljArtikla = null;
            OsveziGrid();
        }

        private string JMIzListe(string jm)
        {
            if (string.IsNullOrWhiteSpace(jm) || !(cboJM.DataSource is DataTable dt))
                return null;
            foreach (DataRow r in dt.Rows)
            {
                string v = Convert.ToString(r["MeSifra"]);
                if (string.Equals(v.Trim(), jm.Trim(), StringComparison.OrdinalIgnoreCase))
                    return v;
            }
            return null;
        }
    }

    // Prozor za unos novog artikla u šifarnik Artikli. Kolone koje dodaje skripta za carinski prijem (Katalog, bar kod,
    // kataloški broj) koriste se samo ako postoje, pa prozor radi i u bazama drugih firmi.
    internal static class NoviArtikalDijalog
    {
        internal class Upisan
        {
            public int ID;
            public string Sifra, Naziv, JM;
            public int Klasifikacija;
        }

        // null = korisnik je odustao
        public static Upisan Prikazi(IWin32Window vlasnik, string connection, string sifra, string naziv, string jm, int klasifikacija)
        {
            HashSet<string> kolone;
            bool identitet;
            DataTable nivoi, jedinice;
            using (var conn = new SqlConnection(connection))
            {
                conn.Open();
                kolone = KoloneArtikala(conn, out identitet);
                nivoi = Tabela(conn, @"SELECT c.ID,
                        RTRIM(ISNULL(CONVERT(nvarchar(200), p.Naziv), N'')) + N' › ' + RTRIM(ISNULL(CONVERT(nvarchar(200), d.Naziv), N'')) + N' › '
                        + RTRIM(ISNULL(CONVERT(nvarchar(200), t.Naziv), N'')) + N' › ' + RTRIM(ISNULL(CONVERT(nvarchar(200), c.Naziv), N'')) AS Naziv
                    FROM ArtikliCetvrtiNivo c
                    INNER JOIN ArtikliTreciNivo t ON c.IDNadredjena = t.ID
                    INNER JOIN ArtikliDrugiNivo d ON t.IDNadredjena = d.ID
                    INNER JOIN ArtikliPrviNivo p ON d.IDNadredjena = p.ID
                    ORDER BY Naziv");
                jedinice = Tabela(conn, "SELECT RTRIM(MeSifra) AS JM FROM MerskeEnote WHERE RTRIM(ISNULL(MeSifra, '')) <> '' ORDER BY MeSifra");
            }
            if (nivoi.Rows.Count == 0)
            {
                MessageBox.Show("Nema klasifikacije artikala (četvrti nivo), pa nov artikal ne može da se upiše.\n"
                    + "Klasifikacija se uvozi u prozoru Klasifikacija artikala (Uvoz artikala).", "Novi artikal",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }
            bool imaKatalog = kolone.Contains("Katalog");
            List<string> katalozi = imaKatalog ? ArtikliKatalogDijalozi.Katalozi(connection) : new List<string>();
            if (imaKatalog && katalozi.Count == 0)
            {
                MessageBox.Show("Nema aktivnih kataloga artikala (tabela ArtikliKatalog).", "Novi artikal", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }
            bool imaBarKod = kolone.Contains("Barcode"), imaKataloskiBroj = kolone.Contains("KataloskiBroj");

            using (var frm = new Form
            {
                Text = "Novi artikal",
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                AutoScaleMode = AutoScaleMode.None,
                Font = SavaTheme.FieldFont,
                ClientSize = new Size(560, 100)
            })
            {
                const int levo = 20, sirina = 520;
                int y = 20;
                // oznaka iznad polja; red je visok 58 px
                Action<string, Control, int, int> polje = (oznaka, kontrola, x, w) =>
                {
                    frm.Controls.Add(new Label { Text = oznaka, AutoSize = true, Location = new Point(x, y) });
                    kontrola.Location = new Point(x, y + 20);
                    kontrola.Width = w;
                    frm.Controls.Add(kontrola);
                };

                var cboKatalog = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                if (imaKatalog)
                {
                    foreach (string k in katalozi)
                        cboKatalog.Items.Add(k);
                    int i = katalozi.FindIndex(k => string.Equals(k, "OSTALI", StringComparison.OrdinalIgnoreCase));
                    cboKatalog.SelectedIndex = i >= 0 ? i : 0;
                    polje("Katalog", cboKatalog, levo, 250);
                    y += 58;
                }

                var txtSifra = new TextBox { Text = sifra ?? "", MaxLength = 100 };
                polje("Šifra artikla", txtSifra, levo, 250);
                y += 58;

                var txtNaziv = new TextBox { Text = naziv ?? "" };
                polje("Naziv artikla", txtNaziv, levo, sirina);
                y += 58;

                var cboJM = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                foreach (DataRow r in jedinice.Rows)
                    cboJM.Items.Add(Convert.ToString(r["JM"]));
                int iJM = cboJM.Items.Cast<string>().ToList().FindIndex(x => string.Equals(x, (jm ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
                if (iJM >= 0) cboJM.SelectedIndex = iJM;
                var txtKoeficijent = new TextBox { MaxLength = 20, TextAlign = HorizontalAlignment.Right };
                polje("JM", cboJM, levo, 120);
                polje("Količina JM u jednom koletu", txtKoeficijent, levo + 270, 120);
                y += 58;

                var txtBarKod = new TextBox { MaxLength = 200 };
                var txtKataloskiBroj = new TextBox { MaxLength = 200 };
                if (imaBarKod || imaKataloskiBroj)
                {
                    if (imaBarKod) polje("Bar kod", txtBarKod, levo, 250);
                    if (imaKataloskiBroj) polje("Kataloški broj", txtKataloskiBroj, levo + 270, 250);
                    y += 58;
                }

                var cboKlasifikacija = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    DataSource = nivoi,
                    DisplayMember = "Naziv",
                    ValueMember = "ID",
                    DropDownWidth = 640,
                    MaxDropDownItems = 20
                };
                polje("Klasifikacija (prvi › drugi › treći › četvrti nivo)", cboKlasifikacija, levo, sirina);
                y += 66;

                var btnSacuvaj = new Button { Text = "Sačuvaj", Tag = "primary", Size = new Size(110, SavaTheme.ButtonHeight), Location = new Point(levo + sirina - 230, y) };
                var btnOtkazi = new Button { Text = "Otkaži", Size = new Size(110, SavaTheme.ButtonHeight), Location = new Point(levo + sirina - 110, y), DialogResult = DialogResult.Cancel };
                frm.Controls.Add(btnSacuvaj);
                frm.Controls.Add(btnOtkazi);
                frm.ClientSize = new Size(levo + sirina + 20, y + SavaTheme.ButtonHeight + 20);
                frm.AcceptButton = btnSacuvaj;
                frm.CancelButton = btnOtkazi;

                // DataSource se vezuje tek kad je lista na formi, pa se predlog bira u Load
                frm.Load += (s, e) =>
                {
                    cboKlasifikacija.SelectedIndex = -1;
                    if (klasifikacija > 0 && nivoi.Rows.Cast<DataRow>().Any(r => Convert.ToInt32(r["ID"]) == klasifikacija))
                        cboKlasifikacija.SelectedValue = klasifikacija;
                    (txtSifra.Text == "" ? txtSifra : txtNaziv.Text == "" ? txtNaziv : (Control)cboJM).Select();
                };

                Upisan rezultat = null;
                btnSacuvaj.Click += (s, e) =>
                {
                    string greska = null;
                    Control polje1 = null;
                    string sif = txtSifra.Text.Trim(), naz = txtNaziv.Text.Trim(), kof = txtKoeficijent.Text.Trim();
                    decimal koeficijent = 0;
                    if (sif == "") { greska = "Unesite šifru artikla."; polje1 = txtSifra; }
                    else if (naz == "") { greska = "Unesite naziv artikla."; polje1 = txtNaziv; }
                    else if (cboJM.SelectedIndex < 0) { greska = "Izaberite JM."; polje1 = cboJM; }
                    else if (kof != "" && (!decimal.TryParse(kof.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out koeficijent) || koeficijent <= 0))
                    { greska = "Količina JM u jednom koletu mora biti broj veći od nule (ili prazno)."; polje1 = txtKoeficijent; }
                    else if (cboKlasifikacija.SelectedValue == null || cboKlasifikacija.SelectedIndex < 0)
                    { greska = "Izaberite klasifikaciju. Bez nje artikal se ne vidi u listi za izbor."; polje1 = cboKlasifikacija; }
                    if (greska != null)
                    {
                        MessageBox.Show(greska, frm.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        polje1.Select();
                        return;
                    }

                    var novi = new Upisan
                    {
                        Sifra = sif,
                        Naziv = naz,
                        JM = Convert.ToString(cboJM.SelectedItem),
                        Klasifikacija = Convert.ToInt32(cboKlasifikacija.SelectedValue)
                    };
                    string katalog = imaKatalog ? Convert.ToString(cboKatalog.SelectedItem) : null;
                    try
                    {
                        if (!ProveriDuplikat(frm, connection, novi, katalog))
                            return;
                        novi.ID = Upisi(connection, kolone, identitet, novi, katalog,
                            kof == "" ? null : koeficijent.ToString("0.######", CultureInfo.InvariantCulture),
                            imaBarKod ? txtBarKod.Text.Trim() : "", imaKataloskiBroj ? txtKataloskiBroj.Text.Trim() : "");
                    }
                    catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                    {
                        MessageBox.Show("Artikal sa šifrom „" + sif + "“ je u međuvremenu upisan" + (katalog != null ? " u katalog " + katalog : "")
                            + ". Izaberite ga u listi.", frm.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Artikal nije upisan: " + ex.Message, frm.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    rezultat = novi;
                    frm.DialogResult = DialogResult.OK;
                };

                ThemeHelper.Apply(frm);
                return frm.ShowDialog(vlasnik) == DialogResult.OK ? rezultat : null;
            }
        }

        // ista šifra u katalogu: odbija se (jedinstven ključ Šifra + Katalog); isti naziv: pita
        private static bool ProveriDuplikat(IWin32Window vlasnik, string connection, Upisan novi, string katalog)
        {
            string uKatalogu = katalog != null ? " AND Katalog = @K" : "";
            using (var conn = new SqlConnection(connection))
            using (var cmd = new SqlCommand(
                "SELECT TOP 1 RTRIM(CONVERT(nvarchar(250), Artikal)) FROM dbo.Artikli WHERE RTRIM(Sifra) = @S" + uKatalogu + " ORDER BY ID; " +
                "SELECT TOP 1 RTRIM(CONVERT(nvarchar(100), Sifra)) FROM dbo.Artikli WHERE RTRIM(CONVERT(nvarchar(4000), Artikal)) = @N" + uKatalogu + " ORDER BY ID;", conn))
            {
                cmd.Parameters.AddWithValue("@S", novi.Sifra);
                cmd.Parameters.AddWithValue("@N", novi.Naziv);
                if (katalog != null) cmd.Parameters.AddWithValue("@K", katalog);
                conn.Open();
                string istaSifra = null, istiNaziv = null;
                using (var dr = cmd.ExecuteReader())
                {
                    if (dr.Read()) istaSifra = dr.IsDBNull(0) ? "" : dr.GetString(0);
                    if (dr.NextResult() && dr.Read()) istiNaziv = dr.IsDBNull(0) ? "" : dr.GetString(0);
                }
                string gde = katalog != null ? " u katalogu " + katalog : "";
                if (istaSifra != null)
                {
                    MessageBox.Show("Artikal sa šifrom „" + novi.Sifra + "“ već postoji" + gde + ": " + istaSifra + ".\nIzaberite ga u listi ili unesite drugu šifru.",
                        "Novi artikal", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return false;
                }
                if (istiNaziv != null)
                    return MessageBox.Show(vlasnik, "Artikal sa istim nazivom već postoji" + gde + " (šifra " + istiNaziv + ").\nIpak upisati nov artikal?",
                        "Novi artikal", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
                return true;
            }
        }

        private static int Upisi(string connection, HashSet<string> kolone, bool identitet, Upisan novi, string katalog,
            string koeficijent, string barKod, string kataloskiBroj)
        {
            var nazivi = new List<string> { "Sifra", "Artikal", "JM", "IDNadredjena" };
            var vrednosti = new List<string> { "@Sifra", "@Artikal", "@JM", "@IDNadredjena" };
            Action<string, string> dodaj = (kolona, parametar) =>
            {
                if (!kolone.Contains(kolona)) return;
                nazivi.Add(kolona);
                vrednosti.Add(parametar);
            };
            dodaj("NivoNadredjena", "4");   // IDNadredjena je četvrti nivo, kao kod uvoza artikala kataloga
            if (koeficijent != null) dodaj("KoeficijentKoletaJM", "@Koeficijent");
            if (katalog != null) dodaj("Katalog", "@Katalog");
            if (barKod != "") dodaj("Barcode", "@BarKod");
            if (kataloskiBroj != "") dodaj("KataloskiBroj", "@KataloskiBroj");

            string sql = identitet
                ? "INSERT INTO dbo.Artikli (" + string.Join(", ", nazivi) + ") VALUES (" + string.Join(", ", vrednosti) + "); " +
                  "SELECT CAST(SCOPE_IDENTITY() AS int);"
                // ID bez IDENTITY: sledeći broj se čita sa zaključavanjem (dva korisnika istovremeno)
                : "SET XACT_ABORT ON; BEGIN TRAN; " +
                  "DECLARE @ID int = (SELECT ISNULL(MAX(ID), 0) + 1 FROM dbo.Artikli WITH (UPDLOCK, HOLDLOCK)); " +
                  "INSERT INTO dbo.Artikli (ID, " + string.Join(", ", nazivi) + ") VALUES (@ID, " + string.Join(", ", vrednosti) + "); " +
                  "COMMIT; SELECT @ID;";

            using (var conn = new SqlConnection(connection))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.Add("@Sifra", SqlDbType.NVarChar, 100).Value = novi.Sifra;
                cmd.Parameters.Add("@Artikal", SqlDbType.NVarChar, -1).Value = novi.Naziv;
                cmd.Parameters.Add("@JM", SqlDbType.NVarChar, 100).Value = novi.JM;
                cmd.Parameters.Add("@IDNadredjena", SqlDbType.Int).Value = novi.Klasifikacija;
                cmd.Parameters.Add("@Koeficijent", SqlDbType.NVarChar, 20).Value = (object)koeficijent ?? DBNull.Value;
                cmd.Parameters.Add("@Katalog", SqlDbType.NVarChar, 60).Value = (object)katalog ?? DBNull.Value;
                cmd.Parameters.Add("@BarKod", SqlDbType.NVarChar, 200).Value = barKod;
                cmd.Parameters.Add("@KataloskiBroj", SqlDbType.NVarChar, 200).Value = kataloskiBroj;
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static HashSet<string> KoloneArtikala(SqlConnection conn, out bool identitet)
        {
            var kolone = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = new SqlCommand("SELECT name FROM sys.columns WHERE object_id = OBJECT_ID('dbo.Artikli'); " +
                "SELECT ISNULL(COLUMNPROPERTY(OBJECT_ID('dbo.Artikli'), 'ID', 'IsIdentity'), 0);", conn))
            using (var dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                    kolone.Add(dr.GetString(0));
                identitet = dr.NextResult() && dr.Read() && Convert.ToInt32(dr.GetValue(0)) == 1;
            }
            return kolone;
        }

        private static DataTable Tabela(SqlConnection conn, string upit)
        {
            var dt = new DataTable();
            using (var da = new SqlDataAdapter(upit, conn))
                da.Fill(dt);
            return dt;
        }
    }
}
