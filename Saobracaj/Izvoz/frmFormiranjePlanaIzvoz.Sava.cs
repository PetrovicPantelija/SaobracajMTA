using Saobracaj.Theme;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): formiranje plana utovara (izvoz). Plan utovara sa dugmetom Osveži (bilo
    // Refresh) u istom redu, ispod u jednom redu „Prenesi selektovano“ (glavna akcija, plavo), „Vrati selektovano“ i
    // „Otvori plan“, 32 px; tabela stavki plana počinje 12 px ispod dugmadi. Obe polovine u boji radne površine, tabele u
    // stilu Sava. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class frmFormiranjePlanaIzvoz
    {
        private void PrimeniSava()
        {
            button1.Tag = "primary";
            button3.BackColor = System.Drawing.SystemColors.Control;   // bilo crvenkasto; vraća izbor, ne briše
            button2.Text = SavaForme.Natpis(button2.Text);
            ThemeHelper.Apply(this);
            splitContainer2.Panel1.BackColor = SavaTheme.Surface;
            splitContainer2.Panel2.BackColor = SavaTheme.Surface;

            int dno = dataGridView2.Bottom;
            cboPlanUtovara.Width = 280;
            SavaForme.RedDugmadi(cboPlanUtovara.Right + 8, cboPlanUtovara.Top + (cboPlanUtovara.Height - SavaTheme.ButtonHeight) / 2, button2);
            SavaForme.RedDugmadi(cboPlanUtovara.Left, cboPlanUtovara.Bottom + 8, button1, button3, button4);
            // zbirovi: polja 9 pt (redovi su 22 px jedan od drugog), oznake desno od dugmadi, u visini svog polja
            foreach (var n in new[] { nmrUkupanBrojKontejnera, nmSpakovanih, txtSpakovaniUB })
                n.Font = SavaTheme.FieldFontZbijeno;
            foreach (var par in new[] { new { L = label29, P = nmrUkupanBrojKontejnera }, new { L = label1, P = nmSpakovanih }, new { L = label2, P = txtSpakovaniUB } })
            {
                par.L.Left = System.Math.Max(par.L.Left, button4.Right + 12);
                par.L.Top = par.P.Top + (par.P.Height - par.L.Height) / 2;
            }
            int vrh = button1.Bottom + 12;
            dataGridView2.SetBounds(dataGridView2.Left, vrh, dataGridView2.Width, System.Math.Max(60, dno - vrh));
        }
    }
}
