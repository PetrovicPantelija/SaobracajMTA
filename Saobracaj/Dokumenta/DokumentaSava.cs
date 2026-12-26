using Saobracaj.Theme;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md), zajednički raspored za dokumenta prijema i otpreme kontejnera
    // (frmDokumentaPrijemKontejneraKamion, frmDokumentaPrijemKontejneraVoz, frmDokumentaOtpremaKontejnera): šifra i šifra
    // prijemnice / otpremnice u prvom redu, putanja ostalih dokumenata u drugom, dugmad u visini polja putanje (Sačuvaj
    // plavo, brisanje crveno i „Obriši“ kao u celoj aplikaciji), tabela 12 px ispod polja; oznake iznad polja. Traka bez
    // stavki se sakriva, a traka sa stavkama dobija tekst umesto ikonica.
    internal static class DokumentaSava
    {
        public static void Primeni(Form forma, ToolStrip traka, Label lSifra, TextBox sifra, Label lSifra2, TextBox sifra2,
            Label lPutanja, TextBox putanja, DataGridView tabela, Button sacuvaj, Button obrisi, params Button[] dugmad)
        {
            sacuvaj.Tag = "primary";
            if (obrisi != null)
            {
                obrisi.Tag = "danger";
                obrisi.Text = "Obriši";
            }
            ThemeHelper.Apply(forma);
            // traka bez ijedne stavke koja radi (samo razdelnici ili narandžaste stavke bez funkcije) se sakriva: inače bi
            // „Sačuvaj“ bez funkcije stajao iznad pravog plavog „Sačuvaj“
            if (traka.Items.Cast<ToolStripItem>().All(s => s is ToolStripSeparator || s.BackColor == SavaTheme.BezFunkcije))
                traka.Visible = false;
            else
                SavaForme.Meni(traka);

            int dno = tabela.Bottom;
            int x = tabela.Left;
            int y = (SavaForme.Postavljena(traka) ? traka.Bottom : 0) + 12;
            Polje(lSifra, sifra, x, y, 110);
            Polje(lSifra2, sifra2, sifra.Right + 24, y, 110);
            Polje(lPutanja, putanja, x, sifra.Bottom + 10, 470);
            int desno = SavaForme.RedDugmadi(putanja.Right + 12, putanja.Bottom - SavaTheme.ButtonHeight, dugmad);
            int vrh = System.Math.Max(putanja.Bottom, dugmad.Max(b => b.Bottom)) + 12;
            tabela.SetBounds(x, vrh, tabela.Width, System.Math.Max(60, dno - vrh));
        }

        // Oznaka iznad polja, 2 px razmaka
        private static void Polje(Label oznaka, Control polje, int x, int y, int sirina)
        {
            oznaka.AutoSize = true;
            oznaka.Location = new Point(x, y);
            polje.SetBounds(x, oznaka.Bottom + 2, sirina, polje.Height);
        }
    }
}
