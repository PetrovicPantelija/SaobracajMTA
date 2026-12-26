using Saobracaj.Theme;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): pregled naručenih manipulacija. Filteri ostaju u istim redovima (vozom,
    // kamionom, broj kontejnera); oznake bez dvotačke, dugmad 32 px u jednom redu uz svoju listu, „Izbriši uslugu“
    // crveno; tabela 12 px ispod. Poziva se na kraju konstruktora.
    public partial class frmPregledNarucenihManipulacija
    {
        private void PrimeniSava()
        {
            button2.Tag = "danger";
            ThemeHelper.Apply(this);
            int dno = dataGridView3.Bottom;

            // red Vozom: oznaka levo od liste, na sredini po visini; dugmad u visini liste
            int y1 = cboPrijemVozom.Top + (cboPrijemVozom.Height - SavaTheme.ButtonHeight) / 2;
            SavaForme.RedDugmadi(btnPretrazi.Left, y1, btnPretrazi, button6, button2);
            int y2 = System.Math.Max(cboPrijemKamionom.Top, btnPretrazi.Bottom + 8);
            cboPrijemKamionom.Top = y2;
            SavaForme.RedDugmadi(btnPretrazi.Left, cboPrijemKamionom.Top + (cboPrijemKamionom.Height - SavaTheme.ButtonHeight) / 2,
                button1, button5, button3, button4);
            label5.Top = cboPrijemVozom.Top + (cboPrijemVozom.Height - label5.Height) / 2;
            label6.Top = cboPrijemKamionom.Top + (cboPrijemKamionom.Height - label6.Height) / 2;
            chkVoz.Top = cboPrijemVozom.Top + (cboPrijemVozom.Height - chkVoz.Height) / 2;

            // broj kontejnera iznad dugmeta „Pretraži po kontejneru“, kome pripada
            txtBrojKontejnera.SetBounds(button6.Left, btnPretrazi.Top - txtBrojKontejnera.Height - 6, button6.Width, txtBrojKontejnera.Height);
            label1.AutoSize = true;
            label1.Location = new System.Drawing.Point(button6.Left, txtBrojKontejnera.Top - label1.Height - 2);

            int vrh = System.Math.Max(cboPrijemKamionom.Bottom, button1.Bottom) + 12;
            dataGridView3.SetBounds(dataGridView3.Left, vrh, dataGridView3.Width, dno - vrh);
        }
    }
}
