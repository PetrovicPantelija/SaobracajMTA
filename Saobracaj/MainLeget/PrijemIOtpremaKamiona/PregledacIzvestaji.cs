using Microsoft.Reporting.WinForms;
using System;
using System.Data;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Izveštaji Pregledača: „Evidencija o nepravilnosti“ (Izvestaji\rptEvidencijaNepravilnosti.rdlc)
    // i „Potvrda o izvršenoj usluzi“ (Izvestaji\rptPotvrdaUsluge.rdlc). Oba su ugrađeni resursi;
    // podaci idu kao jedan red DataTable-a (skup podataka „Podaci“ u izveštaju).
    internal static class PregledacIzvestaji
    {
        internal const string Nepravilnost = "Saobracaj.Izvestaji.rptEvidencijaNepravilnosti.rdlc";
        internal const string Usluga = "Saobracaj.Izvestaji.rptPotvrdaUsluge.rdlc";
        internal const string Cir = "Saobracaj.Izvestaji.rptCIRPregledac.rdlc";

        internal static DataTable TabelaNepravilnosti()
        {
            var dt = new DataTable("Podaci");
            dt.Columns.Add("Firma");
            dt.Columns.Add("Logo", typeof(byte[]));
            foreach (string k in new[] { "Broj", "Lokacija", "Datum",
                "StariBroj", "StaraVrsta", "StaraBrodska", "StareOstale",
                "NoviBroj", "NovaVrsta", "NovaBrodska", "NoveOstale" })
                dt.Columns.Add(k);
            return dt;
        }

        internal static DataTable TabelaUsluge()
        {
            var dt = new DataTable("Podaci");
            dt.Columns.Add("Firma");
            dt.Columns.Add("Logo", typeof(byte[]));
            foreach (string k in new[] { "Broj", "Lokacija", "Datum", "BrojKontejnera", "VrstaKontejnera", "Usluga", "Primio" })
                dt.Columns.Add(k);
            return dt;
        }

        internal static DataTable TabelaCir()
        {
            var dt = new DataTable("Podaci");
            dt.Columns.Add("Firma");
            dt.Columns.Add("Logo", typeof(byte[]));
            foreach (string k in new[] { "Broj", "BrojKontejnera", "Tezina", "Datum", "TipKontejnera", "Vagon", "Kamion",
                "Celik", "Aluminijum", "UDolasku", "UOdlasku", "Pun", "Prazan",
                "Plomba1", "Plomba1Neispravna", "Plomba1Ispravna", "Plomba2", "Plomba2Neispravna", "Plomba2Ispravna",
                "Ostecen", "Ispravan", "TransportnoSposoban", "Primedbe", "Napomene", "Ostecenja", "Primio", "Pregledao", "Predao" })
                dt.Columns.Add(k);
            return dt;
        }

        // CIR (obrazac koji je dostavio Leget): pun naziv sa oblikom firme
        internal static string NazivFirmeCir()
        {
            return Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget" ? "LEGET CONTAINER TRANSPORT DOO" : NazivFirme();
        }

        // Naziv u zaglavlju: Leget kao na obrascu, ostale firme po podacima iz Config.cs
        internal static string NazivFirme()
        {
            if (Saobracaj.Sifarnici.frmLogovanje.Firma == "Leget")
                return "LEGET CONTAINER TRANSPORT";
            try
            {
                var c = ConfigManager.GetCompanyConfiguration(Saobracaj.Sifarnici.frmLogovanje.company);
                return c == null ? "" : (c.Name_Value ?? "").Trim();
            }
            catch
            {
                return "";
            }
        }

        // Mesto firme iz Config.cs (Grad_Value)
        internal static string Lokacija()
        {
            try
            {
                var c = ConfigManager.GetCompanyConfiguration(Saobracaj.Sifarnici.frmLogovanje.company);
                return c == null ? "" : (c.Grad_Value ?? "").Trim();
            }
            catch
            {
                return "";
            }
        }

        // Logo samo za Leget (ostale firme nemaju logo u resursima); null = bez logotipa
        internal static byte[] Logo()
        {
            if (Saobracaj.Sifarnici.frmLogovanje.Firma != "Leget")
                return null;
            try
            {
                using (Bitmap b = Saobracaj.Properties.Resources.LEGET_colorP)
                using (var ms = new MemoryStream())
                {
                    b.Save(ms, ImageFormat.Png);
                    return ms.ToArray();
                }
            }
            catch
            {
                return null;
            }
        }

        internal static void Prikazi(ReportViewer rv, string izvestaj, DataTable podaci)
        {
            rv.Reset();
            rv.ProcessingMode = ProcessingMode.Local;
            rv.LocalReport.ReportEmbeddedResource = izvestaj;
            rv.LocalReport.DataSources.Clear();
            rv.LocalReport.DataSources.Add(new ReportDataSource("Podaci", podaci));
            rv.SetDisplayMode(DisplayMode.PrintLayout);
            rv.ZoomMode = ZoomMode.PageWidth;
            rv.RefreshReport();
        }

        // Prozor sa izveštajem (Štampaj u Pregledaču): pregled pa štampa iz trake izveštaja
        internal static void OtvoriProzor(IWin32Window vlasnik, string naslov, string izvestaj, DataTable podaci)
        {
            var f = new Form
            {
                Text = naslov,
                Size = new Size(900, 900),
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
                    Prikazi(rv, izvestaj, podaci);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            f.Show(vlasnik);
        }
    }
}
