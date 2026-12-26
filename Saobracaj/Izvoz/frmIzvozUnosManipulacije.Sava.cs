using Saobracaj.Theme;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): unos usluga (manipulacija) za izvoz. Traka od 52 px sa akcijama u jednom redu
    // (uska narandžasta crta „Refresh“ bez funkcije je sakrivena); polja 9 pt, oznake običnim slovima, ID-jevi samo za
    // čitanje; dugmad uz liste 32 px i običnim slovima; „S N I M I“ (uspravno dugme između tabela, čuva izabrane usluge)
    // je glavno dugme, „Obriši selektovane“ crveno; tabele u stilu Sava; meni ostalih firmi sa tekstom. Poziva se na
    // kraju konstruktora, posle ChangeTextBox.
    public partial class frmIzvozUnosManipulacije
    {
        private void PrimeniSava()
        {
            button22.Tag = "primary";
            button8.Tag = "danger";
            button8.Text = "Obriši selektovane";
            button25.Visible = false;   // „Refresh“ širok 10 px, bez funkcije
            foreach (var b in new[] { button15, button18, button16 })
                b.Text = ThemeHelper.NormalnaSlova(b.Text);

            ThemeHelper.ApplyZbijeno(this);
            ThemeHelper.OznakeNormalnimSlovima(this);
            SavaForme.Meni(meniHeader);
            SavaForme.SamoZaCitanje(txtNadredjeni, txtID);
            SavaForme.OznakeAutoSize(this);
            ThemeHelper.OznakeIznadPolja(this);
            SavaForme.TrakaURed(panelHeader, panel2, button26, button24, button23, button27);

            SavaForme.RedDugmadi(button15.Left, button15.Top, button15);
            SavaForme.RedDugmadi(button18.Left, cboGrupaVrsteManipulacije.Top + (cboGrupaVrsteManipulacije.Height - SavaTheme.ButtonHeight) / 2, button18);
            SavaForme.RedDugmadi(button16.Left, cboScenario.Top + (cboScenario.Height - SavaTheme.ButtonHeight) / 2, button16);
            SavaForme.RedDugmadi(button8.Left, button8.Top, button8);
        }
    }
}
