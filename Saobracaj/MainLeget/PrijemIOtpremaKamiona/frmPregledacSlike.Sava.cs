using Saobracaj.Theme;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): fotografije kontejnera iz pregledača. Traka od 52 px u jednom redu (Dodaj slike,
    // Osveži, izbor foldera), polje za prevlačenje slika je bela kartica umesto svetlo plave, statusna linija na radnoj
    // površini. Poziva se na kraju konstruktora (posle dodavanja izbora foldera u traku).
    public partial class frmPregledacSlike
    {
        private void PrimeniSava()
        {
            ThemeHelper.Apply(this);

            pnlDrop.BorderStyle = BorderStyle.None;
            SavaForme.Kartice(pnlDrop);
            lblDrop.Font = SavaTheme.FieldFont;
            lblStatus.BackColor = SavaTheme.Surface;
            listView1.Font = SavaTheme.FieldFont;
            listView1.ForeColor = SavaTheme.Text;

            if (izborFoldera != null)   // pravi se u konstruktoru pre PrimeniSava (alat sava-snimak ga nema)
                RasporedIzboraFoldera();
            SavaForme.TrakaURed(panelHeader, panel2, btnDodajSlike, btnOsvezi, izborFoldera);
        }

        // Izbor foldera (TerminalPrivIzborFoldera) posle teme ima nove fontove: oznaka, lista i dugme u jednom redu,
        // visine dugmeta (32 px), dugme široko po tekstu. Kontrole su u Controls redom kojim ih kontrola dodaje.
        private void RasporedIzboraFoldera()
        {
            izborFoldera.Dock = DockStyle.None;
            izborFoldera.Height = SavaTheme.ButtonHeight;
            int x = 0;
            foreach (Control c in izborFoldera.Controls)
            {
                if (c is Button b)
                {
                    ThemeHelper.SirinaPoTekstu(b);
                    b.Height = SavaTheme.ButtonHeight;
                }
                c.Location = new Point(x, (izborFoldera.Height - c.Height) / 2);
                x = c.Right + 8;
            }
            izborFoldera.Width = System.Math.Max(x - 8, 1);
        }
    }
}
