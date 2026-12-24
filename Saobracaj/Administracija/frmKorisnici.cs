using Saobracaj.HR;
using Saobracaj.Theme;
using Syncfusion.Windows.Forms.Grid.Grouping;
using System;
using System.Data;
using System.Windows.Forms;

namespace Saobracaj.Administracija
{
    // Administracija > Korisnici (stil Sava, isti raspored kao Podešavanja i HR forme): korisnici programa
    // (tabela Korisnici) i veza sa ERP korisnikom (Delavci). ERP korisnici se unose u frmERPKorisnici.
    public class frmKorisnici : Form
    {
        private const string Naslov = "Korisnici";
        private readonly GridGroupingControl grid;
        private readonly Label status;

        public frmKorisnici()
        {
            HRStil.PripremiFormu(this, Naslov);

            var telo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 0), BackColor = SavaTheme.Surface };
            var okvir = HRStil.BeliPanel();
            okvir.Dock = DockStyle.Fill;
            grid = HRGrid.Novi();
            okvir.Controls.Add(grid);
            telo.Controls.Add(okvir);
            HRGrid.DuplikKlik(grid, Izmeni);

            var alati = HRStil.AlatnaTraka(this);
            alati.Dugme("Novi korisnik", (s, e) => Novi(), "primary");
            alati.Dugme("Izmeni", (s, e) => Izmeni());
            alati.Dugme("Obriši", (s, e) => Obrisi(), "danger");
            alati.Dugme("Osveži", (s, e) => Ucitaj());
            alati.DugmeDesno("ERP korisnici", (s, e) => ERPKorisnici(), null);

            HRStil.NaslovnaTraka(this, "Administracija > Korisnici");
            status = HRStil.StatusnaLinija(this);
            Controls.Add(telo);
            telo.BringToFront();
            HRStil.PrimeniTemu(this);
            Load += (s, e) => Ucitaj();
        }

        private void Ucitaj()
        {
            try
            {
                bool imaFirmu = frmERPKorisnici.ImaFirmu();
                HRGrid.Kolone(grid,
                    new HRKolona("Korisnik", "Korisnik", 220),
                    new HRKolona("ERPKorisnik", "ERP korisnik", 320),
                    new HRKolona(imaFirmu ? "Firma" : "", "Firma", 260));
                DataTable dt = HRBaza.Tabela(
                    "SELECT RTRIM(k.Korisnik) AS Korisnik, k.DeSifra, " +
                    "LTRIM(RTRIM(ISNULL(d.DePriimek, '')) + ' ' + RTRIM(ISNULL(d.DeIme, ''))) AS ERPKorisnik, " +
                    (imaFirmu ? "d.DeFirma" : "CAST(NULL AS nvarchar(100))") + " AS Firma " +
                    "FROM dbo.Korisnici k LEFT JOIN dbo.Delavci d ON d.DeSifra = k.DeSifra ORDER BY k.Korisnik");
                HRGrid.Napuni(grid, dt);
                status.Text = "Broj korisnika: " + dt.Rows.Count + ". Dupli klik menja korisnika." +
                              (imaFirmu ? "" : " " + frmERPKorisnici.NemaFirme);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Korisnici nisu učitani.\n\n" + ex.Message, Naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string Izabrani()
        {
            return Convert.ToString(HRGrid.Vrednost(grid, "Korisnik")).Trim();
        }

        private void Novi()
        {
            Dijalog(null, 0);
        }

        private void Izmeni()
        {
            string korisnik = Izabrani();
            if (korisnik == "")
            {
                MessageBox.Show("Izaberite korisnika u tabeli.", Naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Dijalog(korisnik, HRBaza.CeoBroj(HRGrid.Vrednost(grid, "DeSifra")));
        }

        // korisnik == null: unos novog korisnika
        private void Dijalog(string korisnik, int deSifra)
        {
            bool novi = korisnik == null;
            var ime = HRPolje.Tekst("Korisnik", "Korisnik", 50, novi);
            ime.SamoCitanje = !novi;
            var lozinka = HRPolje.Tekst("Password", novi ? "Password" : "Password (prazno = bez promene)", 20, novi);
            var erp = HRPolje.Lista("DeSifra", "ERP korisnik", frmERPKorisnici.UpitListe(deSifra));

            var pocetne = new HRVrednosti();
            if (!novi)
            {
                pocetne["Korisnik"] = korisnik;
                if (deSifra != 0)
                    pocetne["DeSifra"] = deSifra;
            }

            using (var dlg = new frmHRStavka(novi ? "Novi korisnik" : "Izmena korisnika", new[] { ime, lozinka, erp }, pocetne, 1))
            {
                if (dlg.Kontrola("Password") is TextBox tb)
                    tb.UseSystemPasswordChar = true;
                dlg.Snimanje = v => Snimi(v, novi, deSifra);
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    Ucitaj();
            }
        }

        private static string Snimi(HRVrednosti v, bool novi, int staraSifra)
        {
            string korisnik = v.Tekst("Korisnik").Trim();
            string password = v.Tekst("Password");
            int deSifra = v.Broj("DeSifra");
            var upis = new InsertKorisnici();

            if (novi)
            {
                if (HRBaza.CeoBroj(HRBaza.Skalar("SELECT COUNT(*) FROM dbo.Korisnici WHERE RTRIM(Korisnik) = @k", HRBaza.P("@k", korisnik))) > 0)
                    return "Korisnik " + korisnik + " već postoji.";
                upis.InsKorisnici(korisnik, password, 0, deSifra);
                return null;
            }

            // ranija veza koje nema u listi (nepostojeći zapis u Delavci) ne briše se praznim izborom
            if (deSifra == 0 && staraSifra != 0 &&
                HRBaza.CeoBroj(HRBaza.Skalar("SELECT COUNT(*) FROM dbo.Delavci WHERE DeSifra = @s", HRBaza.P("@s", staraSifra))) == 0)
                deSifra = staraSifra;
            return upis.UpdateKorisnici(korisnik, password, deSifra) == 0 ? "Korisnik " + korisnik + " više ne postoji." : null;
        }

        private void Obrisi()
        {
            string korisnik = Izabrani();
            if (korisnik == "" || !PotvrdaBrisanja.Pitaj("korisnika", korisnik, ""))
                return;
            try
            {
                new InsertKorisnici().DeleteKorisnici(korisnik);
                Ucitaj();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ERPKorisnici()
        {
            using (var forma = new frmERPKorisnici())
                forma.ShowDialog(this);
            Ucitaj();
        }
    }
}
