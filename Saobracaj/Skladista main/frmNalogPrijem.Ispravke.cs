using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main
{
    // Ispravke posle testa carinskog prijema (Carina-Prijemnica-Ispravke, ISP-04, ISP-05, ISP-06, ISP-09).
    // Granice brojčanih polja se postavljaju posle InitializeComponent, da se dizajner ne menja.
    public partial class frmNalogPrijem
    {
        // Klijent 4.1: C7 upisan na nalogu nije ostajao u bazi (test 19.12.2026: posle Snimi i ponovnog otvaranja polje je prazno),
        // pa ga prijemnica nije imala odakle da povuče. Upisuje se direktno na nalog i na njegov magacinski predmet.
        private void SnimiSmestajniDokumentNaloga(int nalogID, string smestajniDokument)
        {
            if (nalogID <= 0 || string.IsNullOrWhiteSpace(smestajniDokument))
                return;
            using (var conn = new System.Data.SqlClient.SqlConnection(connection))
            {
                conn.Open();
                using (var cmd = new System.Data.SqlClient.SqlCommand(
                    "UPDATE RadniNalogSkladista SET SmestajniDokument = @SD WHERE ID = @ID; " +
                    "UPDATE MagacinskiPredmet SET BrojJCI = @SD WHERE RN = @ID", conn))
                {
                    cmd.Parameters.AddWithValue("@SD", smestajniDokument.Trim());
                    cmd.Parameters.AddWithValue("@ID", nalogID);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private void PodesiBrojcanaPolja()
        {
            // ISP-05: granice koje primaju kontejner (kg) i vrednost pošiljke; PDV i carina su procenti
            PostaviMaksimum(99999999m, txtKoleta, txtKoletaE, txtKolicinaJM, txtPaleta);
            PostaviMaksimum(999999999.999m, txtNeto, txtBruto, txtNetoE, txtBrutoE, txtVrednost, txtVrednostE);
            PostaviMaksimum(100m, txtPDV, txtCarina);

            // Primedba klijenta 3.2: carina težinu zaokružuje na 2 decimale, koleta i paleta su celi brojevi;
            // količina po JM ostaje na 3 decimale (dopunska jedinica: KG, M3, LT)
            foreach (var tezina in new[] { txtNeto, txtBruto, txtNetoE, txtBrutoE })
            {
                var t = tezina;
                t.DecimalPlaces = 2;
                t.ValueChanged += (s, e) =>
                {
                    decimal zaokruzeno = Math.Round(t.Value, 2, MidpointRounding.AwayFromZero);
                    if (zaokruzeno != t.Value)
                        t.Value = zaokruzeno;
                };
            }
            foreach (var cele in new[] { txtKoleta, txtKoletaE, txtPaleta })
                cele.DecimalPlaces = 0;

            // RAZ-01/02: tarifni broj je tekst od 8 (ili 10) cifara, sa vodećom nulom; brojčano polje iz dizajnera se skriva
            NapraviPoljeTarifnogBroja();
            // dvoklik na naimenovanje (obrada iz dizajnera puni polja) pamti učitani broj, da izmena starog naimenovanja prođe
            gridGroupingControl1.TableControlCurrentCellControlDoubleClick += (s, e) => ZapamtiUcitaniNHM();
            // jedan klik na red naimenovanja puni polja isto kao dvoklik; klik na zaglavlje, filter ili TOTAL ne dira polja
            gridGroupingControl1.TableControlCellClick += (s, e) =>
            {
                var tip = e.TableControl.GetTableViewStyleInfo(e.Inner.RowIndex, e.Inner.ColIndex).TableCellIdentity.TableCellType;
                if (tip != Syncfusion.Windows.Forms.Grid.Grouping.GridTableCellType.RecordFieldCell
                    && tip != Syncfusion.Windows.Forms.Grid.Grouping.GridTableCellType.AlternateRecordFieldCell)
                    return;
                gridGroupingControl1_TableControlCurrentCellControlDoubleClick(s, null);   // e se u obradi ne koristi
                ZapamtiUcitaniNHM();
            };

            // ISP-06: klik ili ulazak u brojčano polje označava ceo sadržaj, pa novi broj zamenjuje stari
            foreach (var polje in SvaBrojcanaPolja(this))
            {
                var p = polje;
                p.Enter += (s, e) => { p.Tag = "oznaci"; p.BeginInvoke(new Action(() => p.Select(0, p.Text.Length))); };
                p.MouseUp += (s, e) =>
                {
                    if (Equals(p.Tag, "oznaci"))
                    {
                        p.Select(0, p.Text.Length);
                        p.Tag = null;
                    }
                };
            }
        }

        private static void PostaviMaksimum(decimal maksimum, params NumericUpDown[] polja)
        {
            foreach (var p in polja)
                if (p != null && p.Maximum < maksimum)
                    p.Maximum = maksimum;
        }

        private static IEnumerable<NumericUpDown> SvaBrojcanaPolja(Control roditelj)
        {
            foreach (Control c in roditelj.Controls)
            {
                if (c is NumericUpDown n)
                    yield return n;
                foreach (var dete in SvaBrojcanaPolja(c))
                    yield return dete;
            }
        }

        // tarifni broj naimenovanja (zamena za brojčano polje txtNHMNaimenovanje)
        TextBox txtTarifniBroj;

        private void NapraviPoljeTarifnogBroja()
        {
            txtTarifniBroj = new TextBox
            {
                Name = "txtTarifniBroj",
                Location = txtNHMNaimenovanje.Location,
                Size = txtNHMNaimenovanje.Size,
                Anchor = txtNHMNaimenovanje.Anchor,
                Font = txtNHMNaimenovanje.Font,
                TabIndex = txtNHMNaimenovanje.TabIndex,
                MaxLength = TarifniBroj.MaxDuzina,
                TextAlign = HorizontalAlignment.Right
            };
            // samo cifre (i kontrolni tasteri, npr. Backspace); odbijen znak dobija kratko objašnjenje pored polja
            var napomena = new ToolTip();
            txtTarifniBroj.KeyPress += (s, e) =>
            {
                if (char.IsControl(e.KeyChar) || char.IsDigit(e.KeyChar))
                    return;
                e.Handled = true;
                napomena.Show("Samo cifre: 8, ili 10 za TARIC.", txtTarifniBroj, 0, txtTarifniBroj.Height + 2, 2500);
            };
            // nalepljen tekst (npr. "7321 19 00") gubi razmake i tačke; slova ostaju, pa ih Dodaj/Izmeni prijavi
            txtTarifniBroj.Leave += (s, e) => txtTarifniBroj.Text = TarifniBroj.BezRazdvajanja(txtTarifniBroj.Text);
            txtNHMNaimenovanje.Parent.Controls.Add(txtTarifniBroj);
            txtTarifniBroj.BringToFront();
            txtNHMNaimenovanje.Visible = false;
            txtNHMNaimenovanje.TabStop = false;
        }

        // tarifni broj iz polja, samo cifre; "" kad nije unet
        private string TarifniBrojNaimenovanja
        {
            get { return TarifniBroj.Normalizuj(txtTarifniBroj.Text); }
            set { txtTarifniBroj.Text = TarifniBroj.Normalizuj(value); }
        }

        // tarifni broj naimenovanja učitanog dvoklikom iz tabele (null kad nije učitano)
        string nhmUcitan;

        private void ZapamtiUcitaniNHM()
        {
            nhmUcitan = null;
            try
            {
                var zapis = gridGroupingControl1.Table.CurrentRecord;
                object v = zapis == null ? null : zapis.GetValue("NHM naimenovanja");
                nhmUcitan = TarifniBroj.Normalizuj(v);
                TarifniBrojNaimenovanja = nhmUcitan;
            }
            catch
            {
                // bez učitane vrednosti važi pravilo od 8 cifara
            }
        }

        // RAZ-01: tarifni broj ima 8 cifara (10 za TARIC) ili je prazan.
        // Izmena postojećeg naimenovanja prolazi dok se broj ne menja: stara naimenovanja imaju 7 cifara iz ranijeg pravila.
        private bool NHMIspravan(bool izmenaPostojeceg = false)
        {
            string uneto = TarifniBroj.BezRazdvajanja(txtTarifniBroj.Text);
            bool samoCifre = uneto.All(char.IsDigit);
            string nhm = TarifniBrojNaimenovanja;
            if (izmenaPostojeceg && samoCifre && nhmUcitan != null && nhm == nhmUcitan)
                return true;
            string greska = TarifniBroj.Provera(samoCifre ? nhm : uneto);
            if (greska != null)
            {
                MessageBox.Show(greska, "Tarifni broj", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTarifniBroj.Focus();
                txtTarifniBroj.SelectAll();
                return false;
            }
            return true;
        }

        // Dodaj: magacinski predmet u koji se upisuje mora postojati i pripadati otvorenom nalogu, jer tabela
        // naimenovanja prikazuje stavke po nalogu (MagacinskiPredmet.RN). null = u redu, inače poruka.
        private string PredmetZaNaimenovanje(int magacinskiPredmet)
        {
            using (var conn = new System.Data.SqlClient.SqlConnection(connection))
            using (var cmd = new System.Data.SqlClient.SqlCommand("SELECT RN FROM dbo.MagacinskiPredmet WHERE ID = @ID", conn))
            {
                cmd.Parameters.AddWithValue("@ID", magacinskiPredmet);
                conn.Open();
                object rn = cmd.ExecuteScalar();
                if (rn == null)
                    return "Magacinski predmet " + magacinskiPredmet + " ne postoji u bazi.\n\nZatvorite nalog, otvorite ga ponovo i kliknite Snimi.";
                if (rn == DBNull.Value || Convert.ToString(rn).Trim() != txtID.Text.Trim())
                    return "Magacinski predmet " + magacinskiPredmet + " pripada nalogu " + Convert.ToString(rn) + ", a otvoren je nalog " + txtID.Text.Trim() +
                           ".\nNaimenovanje se ne bi videlo u tabeli ovog naloga.\n\nZatvorite nalog i otvorite ga ponovo.";
                return null;
            }
        }

        // broj naimenovanja magacinskog predmeta; Dodaj poredi broj pre i posle upisa
        private int BrojNaimenovanja(int magacinskiPredmet)
        {
            using (var conn = new System.Data.SqlClient.SqlConnection(connection))
            using (var cmd = new System.Data.SqlClient.SqlCommand("SELECT COUNT(*) FROM dbo.RNCarinskoStavke WHERE IDNadredjena = @ID", conn))
            {
                cmd.Parameters.AddWithValue("@ID", magacinskiPredmet);
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        // Raspored kao na Prijemnici: grupe koje se skrivaju i pokazuju, bez praznih delova; tabela naimenovanja
        // popunjava ostatak prozora, a desnim klikom (ili dugmetom Kolone) biraju se kolone koje se prikazuju.
        // Poziva se posle podesiPolja: grupe čije je kontrole forma sakrila (npr. komercijalni nalog) se ne prikazuju.
        GrupeForme grupeForme;
        const string KljucKolona = "NalogPrijemNaimenovanja";

        private void InitRaspored()
        {
            grupeForme = new GrupeForme(this, "NalogPrijem");
            grupeForme.Dodaj("Osnovni", "Osnovni podaci", true, false, false,
                label1, txtID, lblMagacinskiBroj, cboMagacinskiBroj, btnMagacinskiBroj, lblCarinskoSkladiste, txtCarinskoSkladiste,
                label4, cboNalogodavac, lblCarinskiPostupak, cboCarinskiPostupak, label44, txtOpisPosla);
            grupeForme.Dodaj("Vlasnik", "Vlasnik i roba", true, false, true, panel1);
            grupeForme.Dodaj("Predmet", "Magacinski predmet, prevoz i dodatne usluge", true, true, true, panelMP, panelPrijem2, panel4);
            grupeForme.Dodaj("Unos", "Unos naimenovanja", true, false, true, panelUnosStavki);

            var traka = new FlowLayoutPanel { Height = 40, Padding = new Padding(8, 5, 8, 2), WrapContents = false, BackColor = BackColor };
            var btnKolone = new Button { Text = "Kolone", AutoSize = true, MinimumSize = new System.Drawing.Size(100, 30), UseVisualStyleBackColor = true };
            var meni = KoloneGrida.Ukljuci(gridGroupingControl1, KljucKolona);
            btnKolone.Click += (s, e) => meni.Show(btnKolone, new System.Drawing.Point(0, btnKolone.Height));
            traka.Controls.Add(btnKolone);
            traka.Controls.Add(new Label { Text = "Desni klik na tabelu: izbor kolona koje se prikazuju.", AutoSize = true, Margin = new Padding(12, 9, 0, 0) });

            grupeForme.Zavrsi(panelStavke, traka, panelMPEdit);
        }

        // Da li stavke prijemnice upućuju na naimenovanje (kolona IDNaimenovanja postoji tek posle skripte packing liste)
        private bool NaimenovanjeKoristePrijemnice(int idNaimenovanja)
        {
            const string upit = "IF COL_LENGTH('dbo.RNCarinskoPrijemnicaStavke', 'IDNaimenovanja') IS NULL SELECT 0 " +
                "ELSE EXEC sp_executesql N'SELECT COUNT(*) FROM dbo.RNCarinskoPrijemnicaStavke WHERE IDNaimenovanja = @ID', N'@ID int', @ID = @ID";
            using (var conn = new System.Data.SqlClient.SqlConnection(connection))
            using (var cmd = new System.Data.SqlClient.SqlCommand(upit, conn))
            {
                cmd.Parameters.AddWithValue("@ID", idNaimenovanja);
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // Vrsta komercijalnog naloga stiže kao „Komercijalno“ (TipSkladista, VrstaRN iz baze);
        // ranije poređenje sa „Komercijalo“ nikad nije bilo tačno, pa se lista brojeva nije punila.
        private bool JeKomercijalno
        {
            get { return string.Equals((Vrsta ?? "").Trim(), "Komercijalno", StringComparison.OrdinalIgnoreCase); }
        }

        // Tabela MagacinskiBrojKomercijalni se koristi samo ovde; ako je u bazi nema, lista ostaje prazna kao do sada
        // (upit nad nepostojećom tabelom bi oborio formu pri kliku na „?“).
        private bool PostojiTabelaKomercijalnihBrojeva()
        {
            using (var conn = new System.Data.SqlClient.SqlConnection(connection))
            using (var cmd = new System.Data.SqlClient.SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.MagacinskiBrojKomercijalni') IS NULL THEN 0 ELSE 1 END", conn))
            {
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        // ISP-09: lista magacinskih brojeva se puni pri otvaranju forme (ne tek posle klika na „?“)
        private void UcitajMagacinskeBrojeve()
        {
            if (Vrsta != "Carinsko" && !JeKomercijalno)
                return;
            try
            {
                FillMagacinskiBroj();
            }
            catch (Exception)
            {
                // lista će se napuniti pri učitavanju naloga ili klikom na „?“
            }
        }
    }
}
