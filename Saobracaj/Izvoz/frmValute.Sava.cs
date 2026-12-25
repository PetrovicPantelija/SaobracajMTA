using Saobracaj.Theme;
using System.Windows.Forms;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): šifarnik valuta, isto kao frmTipPalete: traka od 52 px sa dugmadima
    // sa tekstom umesto ikonica, Sačuvaj plavo, Obriši crveno; tabela u stilu Sava (RefreshDataGrid).
    // Poziva se na kraju konstruktora (posle ChangeTextBox, koji bira traku ili meni za firmu).
    public partial class frmValute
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
            lblNaziv.Text = "Naziv";   // kao zaglavlje kolone u tabeli
            lblNaziv.Left = label3.Left;
            txtNaziv.Left = txtSifra.Left;
            ThemeHelper.Apply(this);
            SavaForme.OznakeAutoSize(this);
            ThemeHelper.OznakeIznadPolja(this);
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
