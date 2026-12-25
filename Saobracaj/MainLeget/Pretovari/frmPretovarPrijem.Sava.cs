using Saobracaj.Theme;

namespace Saobracaj.MainLeget.Pretovari
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): lista naloga za prijem na pretovaru. Traka od 52 px sa dugmadima u jednom redu
    // (Refresh -> Osveži), tabela u stilu Sava; žuto označeni nalozi (scenario 3) ostaju. Nema plavog dugmeta: forma je
    // lista, svako dugme radi nad izabranim redom. Poziva se na kraju konstruktora.
    public partial class frmPretovarPrijem
    {
        private void PrimeniSava()
        {
            // dugmad bez Click handlera: narandžasta (SavaTheme.BezFunkcije), kao u ostalim modulima
            button3.BackColor = SavaTheme.BezFunkcije;   // Skeniraj dokumenta
            button6.BackColor = SavaTheme.BezFunkcije;   // Štampaj

            ThemeHelper.Apply(this);
            button8.Text = SavaForme.Natpis(button8.Text);   // Refresh -> Osveži

            panel6.Top = 0;
            SavaForme.TrakaURed(panel6, panel6, button27, button1, button2, button3, button6, button4, button8, button5);

            // forma je zaseban prozor, uži od osam dugmadi sa tekstom u jednom redu: širi se koliko traka traži
            // (traka i tabela su usidrene levo i desno, pa rastu sa prozorom)
            int sirina = button5.Right + panel6.Padding.Right;
            if (ClientSize.Width < sirina)
                ClientSize = new System.Drawing.Size(sirina, ClientSize.Height);
        }
    }
}
