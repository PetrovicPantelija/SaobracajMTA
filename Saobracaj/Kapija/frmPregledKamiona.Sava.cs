using Saobracaj.Theme;

namespace Saobracaj.Kapija
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): lista svih dolazaka kamiona na kapiji. Traka od 52 px, tabela u stilu Sava
    // sa zaglavljima kolona rečima; panel za promenu statusa je bela kartica sa dugmadima Zatvori i Sačuvaj (plavo).
    // Poziva se na kraju konstruktora (posle RefreshGrid, pa kolone već postoje).
    public partial class frmPregledKamiona
    {
        private void PrimeniSava()
        {
            button5.Text = "Sačuvaj";   // bilo „Save“
            button5.Tag = "primary";
            button4.Text = "Zatvori";   // bilo „Close“

            ThemeHelper.Apply(this);
            SavaForme.TrakaURed(panelHeader, panel2, button1, button3);

            ThemeHelper.Kartica(panelStatus);
            lblStatus.Left = cboStatus.Left;
            SavaForme.RedDugmadi(cboStatus.Left, cboStatus.Bottom + 12, button4, button5);
            panelStatus.Height = button5.Bottom + 16;
            panelStatus.BringToFront();

            NaziviKolona();
        }

        // Zaglavlja kolona rečima umesto naziva iz upita (SELECT u RefreshGrid)
        private void NaziviKolona()
        {
            string[,] kolone =
            {
                { "DatumDolaska", "Datum dolaska" },
                { "Vozac", "Vozač" },
                { "RegistarskiBroj", "Registarski broj" },
                { "RazlogDolaska", "Razlog dolaska" },
                { "DatumZakazanogDolaska", "Zakazani dolazak" },
                { "KontaktUnutarFirme", "Kontakt unutar firme" },
                { "DatumOdlaska", "Datum odlaska" },
            };
            var opis = gridGroupingControl1.TableDescriptor.Columns;
            for (int i = 0; i < kolone.GetLength(0); i++)
            {
                var kolona = opis[kolone[i, 0]];
                if (kolona != null)
                    kolona.HeaderText = kolone[i, 1];
            }
        }
    }
}
