using Saobracaj.Theme;
using System.Windows.Forms;

namespace Testiranje.Sifarnici
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): šifarnik tipova kontejnera, isto kao frmTipPalete: traka od 52 px sa dugmadima
    // sa tekstom umesto ikonica, Sačuvaj plavo, Obriši crveno; tabela u stilu Sava (RefreshDataGrid).
    // Poziva se na kraju konstruktora (posle ChangeTextBox, koji bira traku ili meni za firmu).
    public partial class frmTipKontejnera
    {
        private void PrimeniSava()
        {
            Dugme(button22, "Novo", null);
            Dugme(button21, "Sačuvaj", "primary");
            Dugme(button20, "Obriši", "danger");
            // meni za firme koje ne koriste traku: tekst umesto ikonica
            Stavka(tsNew, "Novo");
            Stavka(tsSave, "Sačuvaj");
            Stavka(tsDelete, "Obriši");
            Stavka(tsPrvi, "Prvi");
            Stavka(tsNazad, "Prethodni");
            Stavka(tsNapred, "Sledeći");
            Stavka(tsPoslednja, "Poslednji");
            label6.Text = "Skraćeni naziv";
            ThemeHelper.Apply(this);
            SavaForme.OznakeAutoSize(this);
            // oznake stoje levo od polja: na sredini visine polja (polje sa Segoe UI je više od oznake)
            foreach (var (oznaka, polje) in new (Label, Control)[] { (label1, txtSifra), (label2, txtNaziv), (label6, txtSkNaziv),
                (label7, txtVelicina), (label11, txtDuzina), (label3, txtSirina), (label4, txtVisina), (label5, txtTara), (label8, txtISO) })
                oznaka.Top = polje.Top + (polje.Height - oznaka.Height) / 2;
            foreach (var oznaka in new[] { label1, label2, label6, label7 })
                oznaka.Left = 20;   // margina forme; „Skraćeni naziv“ bi inače bio 2 px od polja
            panel3.BackgroundImage = null;
            SavaForme.TrakaURed(panelHeader, panel3, button22, button21, button20);
        }

        private static void Dugme(Button b, string tekst, string uloga)
        {
            b.BackgroundImage = null;
            b.Image = null;
            b.Text = tekst;
            b.Tag = uloga;
            b.TextImageRelation = TextImageRelation.Overlay;
            b.Padding = new Padding(0);
        }

        private static void Stavka(ToolStripItem s, string tekst)
        {
            s.Text = tekst;
            s.DisplayStyle = ToolStripItemDisplayStyle.Text;
        }
    }
}
