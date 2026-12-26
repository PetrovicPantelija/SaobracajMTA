using Saobracaj.Theme;

namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): raspored usluga (manipulacija) po kontejnerima. Raspored ostaje; meni sa tekstom
    // umesto ikonica (Novo / Sačuvaj / Obriši), polja 9 pt (zbijena), oznake bez dvotačke, običnim slovima; dugmad 32 px
    // uz svoju listu, „Izbriši uslugu“ crveno; tabele u stilu Sava. Poziva se na kraju konstruktora.
    public partial class frmManipulacije
    {
        private void PrimeniSava()
        {
            button2.Tag = "danger";
            chkUradjen.Text = "Urađen";
            SavaForme.ZbijenaFormaSaTrakom(this, null, null, null, toolStrip1, null, null, null);
            ThemeHelper.ZameniOznake(this, "Kaminom", "Kamionom", "Skladište tekuce", "Skladište tekuće", "Pozicija tekuca", "Pozicija tekuća");

            SavaForme.RedDugmadi(btnPretrazi.Left, cboPrijemVozom.Top + (cboPrijemVozom.Height - SavaTheme.ButtonHeight) / 2, btnPretrazi);
            SavaForme.RedDugmadi(button1.Left, cboPrijemKamionom.Top + (cboPrijemKamionom.Height - SavaTheme.ButtonHeight) / 2, button1);
            // Promet / Usluga: između liste „Skladište tekuće“ i tabele ima mesta samo za niže dugme
            int vrh = cboSkladIz.Bottom + 3;
            SavaForme.RedDugmadi(button4.Left, vrh, button4, button5);
            button4.Height = button5.Height = System.Math.Min(SavaTheme.ButtonHeight, dataGridView3.Top - 3 - vrh);
            SavaForme.RedDugmadi(button2.Left, button2.Top, button2);
            button2.Left = System.Math.Min(button2.Left, ClientSize.Width - button2.Width - 8);
        }
    }
}
