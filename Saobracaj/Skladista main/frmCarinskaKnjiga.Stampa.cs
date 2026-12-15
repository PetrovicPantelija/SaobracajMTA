using Microsoft.Reporting.WinForms;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main
{
    // RAZ-16: štampa carinske knjige po obrascu (kolone 1–15), A4 položeno, zaglavlje kolona na svakoj strani.
    // Izveštaj Izvestaji\rptCarinskaKnjiga.rdlc (ugrađen resurs); štampa se ono što je prikazano (isti filteri).
    // Iz prozora izveštaja ide i izvoz u PDF (traka ReportViewer-a).
    public partial class frmCarinskaKnjiga
    {
        const string IzvestajKnjige = "Saobracaj.Izvestaji.rptCarinskaKnjiga.rdlc";

        private void Stampa()
        {
            if (knjiga == null || knjiga.Rows.Count == 0)
            {
                MessageBox.Show("Knjiga je prazna. Izaberite filtere i kliknite Prikaži.", Text);
                return;
            }

            var podaci = new DataTable("Podaci");
            foreach (string k in new[] { "Rbr", "Datum", "CIPrijave", "DokumentPrijave", "RBNaimenovanja", "Koleta", "Tezina",
                                         "NerazduzenoKoleta", "NerazduzenaTezina", "VrstaRobe", "Vrednost", "DokumentRazduzenja",
                                         "DatumIzdavanja", "Napomena", "Sektor", "Razduzenje" })
                podaci.Columns.Add(k);
            foreach (DataRow r in knjiga.Rows)
            {
                string valuta = TekstReda(r, "Valuta");
                podaci.Rows.Add(TekstReda(r, "Rbr"), DatumReda(r, "Datum"), TekstReda(r, "CIPrijave"), TekstReda(r, "DokumentPrijave"),
                    TekstReda(r, "RBNaimenovanja"), BrojReda(r, "Koleta", "#,##0.###"), BrojReda(r, "Tezina", "N2"),
                    BrojReda(r, "NerazduzenoKoleta", "#,##0.###"), BrojReda(r, "NerazduzenaTezina", "N2"), TekstReda(r, "VrstaRobe"),
                    BrojReda(r, "Vrednost", "N2") + (valuta != "" ? " " + valuta : ""), TekstReda(r, "DokumentRazduzenja"),
                    DatumReda(r, "DatumIzdavanja"), TekstReda(r, "Napomena"), TekstReda(r, "Sektor"),
                    knjiga.Columns.Contains("VrstaReda") && Convert.ToString(r["VrstaReda"]) == "2" ? "1" : "0");
            }

            var filter = new List<string>();
            if (Izbor(cboGodina) != DBNull.Value) filter.Add("Godina " + cboGodina.Text);
            if (Izbor(cboMagacinskiBroj) != DBNull.Value) filter.Add("MB " + cboMagacinskiBroj.Text);
            if (Izbor(cboVlasnik) != DBNull.Value) filter.Add("Vlasnik " + cboVlasnik.Text);
            if (dtpOd.Checked) filter.Add("od " + dtpOd.Value.ToString("dd.MM.yyyy"));
            if (dtpDo.Checked) filter.Add("do " + dtpDo.Value.ToString("dd.MM.yyyy"));
            if (txtC7.Text.Trim() != "") filter.Add("C7 " + txtC7.Text.Trim());

            var f = new Form
            {
                Text = "Carinska knjiga: štampa",
                Size = new Size(1200, 850),
                StartPosition = FormStartPosition.CenterParent,
                ShowIcon = false,
                BackColor = Color.White
            };
            var rv = new ReportViewer { Dock = DockStyle.Fill };
            f.Controls.Add(rv);
            f.Load += (s, e) =>
            {
                try
                {
                    rv.ProcessingMode = ProcessingMode.Local;
                    rv.LocalReport.ReportEmbeddedResource = IzvestajKnjige;
                    rv.LocalReport.DataSources.Clear();
                    rv.LocalReport.DataSources.Add(new ReportDataSource("Podaci", podaci));
                    rv.LocalReport.SetParameters(new[]
                    {
                        new ReportParameter("Firma", Saobracaj.MainLeget.PrijemIOtpremaKamiona.PregledacIzvestaji.NazivFirme()),
                        new ReportParameter("Filter", filter.Count == 0 ? "Svi zapisi" : string.Join(", ", filter))
                    });
                    rv.SetDisplayMode(DisplayMode.PrintLayout);
                    rv.ZoomMode = ZoomMode.PageWidth;
                    rv.RefreshReport();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(f, "Izveštaj nije prikazan: " + ex.Message, f.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            f.Show(this);
        }

        static string TekstReda(DataRow r, string kolona)
        {
            return !r.Table.Columns.Contains(kolona) || r.IsNull(kolona) ? "" : Convert.ToString(r[kolona]).Trim();
        }

        static string DatumReda(DataRow r, string kolona)
        {
            return !r.Table.Columns.Contains(kolona) || r.IsNull(kolona) ? "" : Convert.ToDateTime(r[kolona]).ToString("dd.MM.yyyy");
        }

        static string BrojReda(DataRow r, string kolona, string format)
        {
            return !r.Table.Columns.Contains(kolona) || r.IsNull(kolona) ? ""
                : Convert.ToDecimal(r[kolona]).ToString(format, CultureInfo.GetCultureInfo("sr-Latn-RS"));
        }
    }
}
