using Saobracaj.HR;
using Saobracaj.Sifarnici;
using Saobracaj.Theme;
using Syncfusion.Windows.Forms.Grid.Grouping;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.Administracija
{
    // Pomoćna tabela za unos ERP korisnika (tabela Delavci): prezime (DePriimek), ime (DeIme), firma (DeFirma)
    // i radno mesto (obavezno za proceduru InsertDelavciMTA). Otvara se iz forme Korisnici.
    public class frmERPKorisnici : Form
    {
        private const string Naslov = "ERP korisnici";
        public const string NemaFirme = "Polje Firma nije dostupno: na bazi pokrenite skriptu Korisnici_DeFirma_2026_12.sql.";
        private readonly GridGroupingControl grid;
        private readonly Label status;

        public frmERPKorisnici()
        {
            HRStil.PripremiFormu(this, Naslov);
            Size = new Size(960, 640);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;

            var telo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 0), BackColor = SavaTheme.Surface };
            var okvir = HRStil.BeliPanel();
            okvir.Dock = DockStyle.Fill;
            grid = HRGrid.Novi();
            okvir.Controls.Add(grid);
            telo.Controls.Add(okvir);
            HRGrid.DuplikKlik(grid, Izmeni);

            var alati = HRStil.AlatnaTraka(this);
            alati.Dugme("Novi ERP korisnik", (s, e) => Dijalog(0), "primary");
            alati.Dugme("Izmeni", (s, e) => Izmeni());
            alati.Dugme("Osveži", (s, e) => Ucitaj());

            status = HRStil.StatusnaLinija(this);
            Controls.Add(telo);
            telo.BringToFront();
            HRStil.PrimeniTemu(this);
            Load += (s, e) => Ucitaj();
        }

        // false dok na bazi nije pokrenuta skripta koja dodaje kolonu
        public static bool ImaFirmu()
        {
            return HRBaza.Skalar("SELECT COL_LENGTH('dbo.Delavci', 'DeFirma')") != null;
        }

        // Lista za polje ,ERP korisnik': aktivni, i trenutno povezani (da izmena ne izgubi vezu)
        public static string UpitListe(int trenutni)
        {
            return "SELECT DeSifra, RTRIM(DePriimek) + ' ' + RTRIM(DeIme) AS Naziv FROM dbo.Delavci " +
                   "WHERE DeSifStat = 'A' OR DeSifra = " + trenutni + " ORDER BY DePriimek, DeIme";
        }

        private void Ucitaj()
        {
            try
            {
                bool imaFirmu = ImaFirmu();
                HRGrid.Kolone(grid,
                    new HRKolona("Prezime", "Prezime", 220),
                    new HRKolona("Ime", "Ime", 180),
                    imaFirmu ? new HRKolona("Firma", "Firma", 240) : new HRKolona("", "", 0),
                    new HRKolona("RadnoMesto", "Radno mesto", 220));
                DataTable dt = HRBaza.Tabela(
                    "SELECT d.DeSifra, RTRIM(d.DePriimek) AS Prezime, RTRIM(d.DeIme) AS Ime, d.DeSifDelMes, " +
                    (imaFirmu ? "d.DeFirma" : "CAST(NULL AS nvarchar(100))") + " AS Firma, RTRIM(m.DmNaziv) AS RadnoMesto " +
                    "FROM dbo.Delavci d LEFT JOIN dbo.DelovnaMesta m ON m.DmSifra = d.DeSifDelMes " +
                    "WHERE d.DeSifStat = 'A' ORDER BY d.DePriimek, d.DeIme");
                HRGrid.Napuni(grid, dt);
                status.Text = "Aktivnih: " + dt.Rows.Count + ". Dupli klik menja podatke." + (imaFirmu ? "" : " " + NemaFirme);
            }
            catch (Exception ex)
            {
                MessageBox.Show("ERP korisnici nisu učitani.\n\n" + ex.Message, Naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Izmeni()
        {
            int sifra = HRBaza.CeoBroj(HRGrid.Vrednost(grid, "DeSifra"));
            if (sifra == 0)
            {
                MessageBox.Show("Izaberite ERP korisnika u tabeli.", Naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Dijalog(sifra);
        }

        // sifra == 0: unos novog
        private void Dijalog(int sifra)
        {
            bool novi = sifra == 0;
            bool imaFirmu = ImaFirmu();
            var polja = new System.Collections.Generic.List<HRPolje>
            {
                HRPolje.Tekst("Prezime", "Prezime", 35, true),
                HRPolje.Tekst("Ime", "Ime", 35, true)
            };
            if (imaFirmu)
                polja.Add(HRPolje.Tekst("Firma", "Firma za koju radi", 100));
            polja.Add(HRPolje.Lista("DeSifDelMes", "Radno mesto", "SELECT DmSifra, RTRIM(DmNaziv) AS Naziv FROM dbo.DelovnaMesta ORDER BY DmNaziv", true));

            var pocetne = new HRVrednosti();
            if (!novi)
            {
                pocetne["Prezime"] = HRGrid.Vrednost(grid, "Prezime");
                pocetne["Ime"] = HRGrid.Vrednost(grid, "Ime");
                pocetne["Firma"] = HRGrid.Vrednost(grid, "Firma");
                pocetne["DeSifDelMes"] = HRGrid.Vrednost(grid, "DeSifDelMes");
            }

            using (var dlg = new frmHRStavka(novi ? "Novi ERP korisnik" : "Izmena ERP korisnika", polja, pocetne, 1))
            {
                // Firma: slobodan unos, uz predlog već upisanih firmi
                if (dlg.Kontrola("Firma") is TextBox firma)
                {
                    var predlozi = new AutoCompleteStringCollection();
                    foreach (DataRow r in HRBaza.Tabela("SELECT DISTINCT DeFirma FROM dbo.Delavci WHERE DeFirma <> ''").Rows)
                        predlozi.Add(Convert.ToString(r[0]));
                    firma.AutoCompleteCustomSource = predlozi;
                    firma.AutoCompleteSource = AutoCompleteSource.CustomSource;
                    firma.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                }
                dlg.Snimanje = v => Snimi(v, sifra, imaFirmu);
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    Ucitaj();
            }
        }

        private static string Snimi(HRVrednosti v, int sifra, bool imaFirmu)
        {
            string prezime = v.Tekst("Prezime").Trim();
            string ime = v.Tekst("Ime").Trim();
            int radnoMesto = v.Broj("DeSifDelMes");

            if (sifra == 0)
            {
                const string isti = "FROM dbo.Delavci WHERE RTRIM(DePriimek) = @p AND RTRIM(DeIme) = @i";
                if (HRBaza.CeoBroj(HRBaza.Skalar("SELECT COUNT(*) " + isti + " AND DeSifStat = 'A'", HRBaza.P("@p", prezime), HRBaza.P("@i", ime))) > 0)
                    return prezime + " " + ime + " već postoji. Izaberite ga u tabeli i kliknite Izmeni.";

                new InsertDelavciMTA().InsDelavciMTA(prezime, ime, "", "", "", "", "", radnoMesto, "A", 0, 0, 0, 0, 0, "");
                if (imaFirmu)
                    HRBaza.Izvrsi("UPDATE dbo.Delavci SET DeFirma = @f WHERE DeSifra = (SELECT MAX(DeSifra) " + isti + ")",
                        HRBaza.P("@f", HRBaza.Tekst(v.Tekst("Firma"))), HRBaza.P("@p", prezime), HRBaza.P("@i", ime));
                return null;
            }

            // samo polja iz ovog dijaloga; ostali podaci zaposlenog ostaju kakvi su
            HRBaza.Izvrsi("UPDATE dbo.Delavci SET DePriimek = @p, DeIme = @i, DeSifDelMes = @m" + (imaFirmu ? ", DeFirma = @f" : "") + " WHERE DeSifra = @s",
                HRBaza.P("@p", prezime), HRBaza.P("@i", ime), HRBaza.P("@m", radnoMesto),
                HRBaza.P("@f", HRBaza.Tekst(v.Tekst("Firma"))), HRBaza.P("@s", sifra));
            return null;
        }
    }
}
