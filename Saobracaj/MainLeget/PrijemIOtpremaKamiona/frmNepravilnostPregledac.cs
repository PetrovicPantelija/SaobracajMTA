using Microsoft.Reporting.WinForms;
using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Zadatak 1 (Pregledac-zahtevi.md): zapisnik o nepravilnosti iz Pregledača.
    // Ispravlja broj kontejnera, vrstu kontejnera i plombe u IzvozKonacna i RNPrijemPlatforme,
    // a stare vrednosti čuva u RadniNalogInterniNepravilnosti. Posle snimanja prikazuje „Evidencija o nepravilnosti“.
    // Postojeća forma Uvoz\ZapisnikONepravilnosti (tabela ZapisnikONepravilnosti) ostaje za Pregled radnih naloga.
    public class frmNepravilnostPregledac : Form
    {
        readonly int brojOsnov;     // IzvozKonacna.ID
        readonly int komNalogID;    // RadniNalogInterni.ID
        KontejnerVrednosti stare;
        int? evidencija;

        TextBox txtNalogID, txtBrojKontejnera, txtBrojPlombe, txtOstalePlombe, txtNapomena;
        ComboBox cboVrstaKontejnera;
        Button btnSnimi, btnStampaj, btnObrisi;
        ReportViewer reportViewer;

        public frmNepravilnostPregledac(int brojOsnov, int komNalogID)
        {
            this.brojOsnov = brojOsnov;
            this.komNalogID = komNalogID;

            Text = "Zapisnik o nepravilnosti";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1280, 680);
            MinimumSize = new Size(900, 520);
            Font = new Font("Segoe UI", 9f);
            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
                Icon = Saobracaj.Properties.Resources.LegetIconPNG;
            else
                ShowIcon = false;

            NapraviKontrole();
            ThemeHelper.Apply(this);
            Load += Form_Load;
        }

        private T Polje<T>(Control roditelj, string oznaka, T c, int y, int sirina) where T : Control
        {
            roditelj.Controls.Add(new Label { Text = oznaka, AutoSize = true, Location = new Point(20, y) });
            c.Location = new Point(20, y + 20);
            c.Width = sirina;
            roditelj.Controls.Add(c);
            return c;
        }

        private void NapraviKontrole()
        {
            var traka = new Panel { Dock = DockStyle.Top };
            btnSnimi = new Button { Text = "Snimi", Tag = "primary", Height = 32 };
            btnStampaj = new Button { Text = "Štampaj", Height = 32, Enabled = false };
            btnObrisi = new Button { Text = "Obriši", Tag = "danger", Height = 32 };
            traka.Controls.Add(btnSnimi);
            traka.Controls.Add(btnStampaj);
            traka.Controls.Add(btnObrisi);
            ThemeHelper.Toolbar(traka);
            ThemeHelper.SirinaPoTekstu(btnSnimi);
            ThemeHelper.SirinaPoTekstu(btnStampaj);
            ThemeHelper.SirinaPoTekstu(btnObrisi);
            ThemeHelper.PoredjajLevo(traka, btnSnimi, btnStampaj, btnObrisi);

            var levo = new Panel { Dock = DockStyle.Left, Width = 360, AutoScroll = true };
            txtNalogID = Polje(levo, "Nalog ID", new TextBox { ReadOnly = true, TabStop = false }, 16, 120);
            txtBrojKontejnera = Polje(levo, "Broj kontejnera", new TextBox(), 72, 300);
            cboVrstaKontejnera = Polje(levo, "Vrsta kontejnera", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 128, 300);
            txtBrojPlombe = Polje(levo, "Broj plombe", new TextBox(), 184, 300);
            txtOstalePlombe = Polje(levo, "Ostale plombe", new TextBox(), 240, 300);
            txtNapomena = Polje(levo, "Napomena", new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, MaxLength = 500 }, 296, 320);
            txtNapomena.Height = 180;

            reportViewer = new ReportViewer { Dock = DockStyle.Fill };

            Controls.Add(reportViewer);
            Controls.Add(levo);
            Controls.Add(traka);

            btnSnimi.Click += (s, e) => Snimi();
            btnStampaj.Click += (s, e) => Stampaj();
            btnObrisi.Click += (s, e) => Obrisi();
        }

        private void Form_Load(object sender, EventArgs e)
        {
            txtNalogID.Text = komNalogID.ToString();
            try
            {
                cboVrstaKontejnera.DataSource = PregledacBaza.VrsteKontejnera();
                cboVrstaKontejnera.DisplayMember = "SkNaziv";
                cboVrstaKontejnera.ValueMember = "ID";

                Dictionary<string, int> duzine = PregledacBaza.DuzineKolona();
                PostaviDuzinu(txtBrojKontejnera, duzine, "BrojKontejnera");
                PostaviDuzinu(txtBrojPlombe, duzine, "BrodskaPlomba");
                PostaviDuzinu(txtOstalePlombe, duzine, "OstalePlombe");

                stare = PregledacBaza.UcitajKontejner(brojOsnov);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Podaci kontejnera nisu učitani: " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnSnimi.Enabled = false;
                return;
            }

            if (stare == null)
            {
                MessageBox.Show("Kontejner " + brojOsnov + " nije pronađen u izvozu.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                btnSnimi.Enabled = false;
                return;
            }

            txtBrojKontejnera.Text = Convert.ToString(stare.BrojKontejnera);
            if (stare.VrstaKontejnera == DBNull.Value)
                cboVrstaKontejnera.SelectedIndex = -1;
            else
                cboVrstaKontejnera.SelectedValue = Convert.ToInt32(stare.VrstaKontejnera);
            txtBrojPlombe.Text = Convert.ToString(stare.BrodskaPlomba);
            txtOstalePlombe.Text = Convert.ToString(stare.OstalePlombe);
        }

        private static void PostaviDuzinu(TextBox t, Dictionary<string, int> duzine, string kolona)
        {
            int d;
            if (duzine.TryGetValue(kolona, out d) && d > 0)
                t.MaxLength = d;
        }

        // Nova vrednost polja: nepromenjen tekst zadržava staru vrednost (i NULL), prazno polje je NULL
        private static object Nova(string tekst, object stara)
        {
            string t = (tekst ?? "").Trim();
            string s = stara == null || stara == DBNull.Value ? "" : Convert.ToString(stara).Trim();
            if (t == s)
                return stara ?? DBNull.Value;
            return t == "" ? (object)DBNull.Value : t;
        }

        private void Snimi()
        {
            if (stare == null)
                return;

            var nove = new KontejnerVrednosti
            {
                BrojKontejnera = Nova(txtBrojKontejnera.Text, stare.BrojKontejnera),
                VrstaKontejnera = cboVrstaKontejnera.SelectedValue == null ? (object)DBNull.Value : Convert.ToInt32(cboVrstaKontejnera.SelectedValue),
                BrodskaPlomba = Nova(txtBrojPlombe.Text, stare.BrodskaPlomba),
                OstalePlombe = Nova(txtOstalePlombe.Text, stare.OstalePlombe)
            };

            if (nove.IstoKao(stare))
            {
                MessageBox.Show("Podaci kontejnera nisu promenjeni.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (nove.BrojKontejnera == DBNull.Value)
            {
                MessageBox.Show("Unesite broj kontejnera.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtBrojKontejnera.Focus();
                return;
            }

            try
            {
                evidencija = PregledacBaza.SnimiNepravilnost(brojOsnov, komNalogID, stare, nove, txtNapomena.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Zapisnik nije snimljen. " + ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Svaki Snimi je nov zapisnik: sledeća izmena polazi od upravo snimljenih podataka
            try
            {
                stare = PregledacBaza.UcitajKontejner(brojOsnov) ?? nove;
            }
            catch
            {
                stare = nove;
            }
            txtNapomena.Text = "";
            btnStampaj.Enabled = true;
            PrikaziIzvestaj();
            MessageBox.Show("Zapisnik o nepravilnosti je snimljen, evidencija broj " + evidencija + ".", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void PrikaziIzvestaj()
        {
            try
            {
                DataTable dt = PregledacBaza.IzvestajNepravilnosti(evidencija.Value, brojOsnov);
                PregledacIzvestaji.Prikazi(reportViewer, PregledacIzvestaji.Nepravilnost, dt);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Zapisnik je snimljen (evidencija broj " + evidencija + "), ali izveštaj nije prikazan: " + ex.Message,
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // Obriši: briše zapisnik snimljen u ovoj formi, a ako ga nema, poslednji zapisnik naloga.
        // Podaci kontejnera ostaju kakvi jesu (vraćanje je Poništi u Pregledaču na Platformi).
        private void Obrisi()
        {
            int? id;
            try
            {
                id = evidencija ?? PregledacBaza.PoslednjaNepravilnost(komNalogID);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Obriši", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (!id.HasValue)
            {
                MessageBox.Show("Za nalog " + komNalogID + " nema zapisnika o nepravilnosti.", "Obriši", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!Saobracaj.Servis.SERDijalog.Potvrdi(this, "Da li ste sigurni da želite da obrišete zapisnik o nepravilnosti broj " + id + "? " +
                "Podaci kontejnera ostaju kakvi su sada; stari podaci se vraćaju sa Poništi u Pregledaču na Platformi.", "Obriši"))
                return;

            try
            {
                if (PregledacBaza.ObrisiNepravilnost(id.Value) == 0)
                {
                    MessageBox.Show("Zapisnik broj " + id + " nije obrisan: ne postoji ili je poništen.", "Obriši", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                // Posle brisanja forma kreće od trenutnih podataka kontejnera
                stare = PregledacBaza.UcitajKontejner(brojOsnov);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Zapisnik nije obrisan. " + ex.Message, "Obriši", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (evidencija == id)
            {
                evidencija = null;
                reportViewer.Reset();
                btnStampaj.Enabled = false;
                btnSnimi.Enabled = stare != null;
            }
            MessageBox.Show("Zapisnik broj " + id + " je obrisan.", "Obriši", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void Stampaj()
        {
            if (!evidencija.HasValue)
                return;
            try
            {
                reportViewer.PrintDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Štampaj", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
