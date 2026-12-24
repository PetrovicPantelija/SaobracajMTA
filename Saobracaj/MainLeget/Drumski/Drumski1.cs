using Saobracaj.Drumski;
using Saobracaj.MainLeget.Drumski;
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.LegNew
{
    public partial class Drumski1 : Form
    {

        public Drumski1()
        {
            InitializeComponent();
            DodajTerminalTemp();
        }

        // Plocica 'Terminal temp' (Terminal privremeni samo za pregled), na slobodnom mestu u drugom redu.
        // Naziv plocice je naziv kartice za prava.
        private void DodajTerminalTemp()
        {
            var plocica = new Syncfusion.WinForms.Controls.SfButton
            {
                Name = "btnTerminalTemp",
                Text = "Terminal temp",
                Font = btnForm1.Font,
                ForeColor = btnForm1.ForeColor,
                Location = new System.Drawing.Point(btnForm1.Left, sfButton1.Top),
                Size = sfButton1.Size,
                UseVisualStyleBackColor = false
            };
            plocica.Style.BackColor = plocica.Style.FocusedBackColor = plocica.Style.PressedBackColor = btnForm1.Style.BackColor;
            plocica.Style.ForeColor = plocica.Style.FocusedForeColor = plocica.Style.PressedForeColor = btnForm1.ForeColor;
            plocica.Click += (s, e) => (TopLevelControl as NewMain)?.OtvoriFormuSaPravom(
                plocica.Text, () => new Saobracaj.RNI.frmTerminalPrivremeni(true));
            Controls.Add(plocica);
        }

        private void SfButton1_Click(object sender, EventArgs e) { }

        private void pictureBox2_Click(object sender, EventArgs e) => Close();

        private void sfButton5_Click(object sender, EventArgs e)
        {

        }

        private void btnForm1_Click(object sender, EventArgs e)
        {
            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuSaPravom(
                btnForm1.Text,
                () => new Cerade()
            );
        }

        private void sfButton7_Click(object sender, EventArgs e)
        {
            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuSaPravom(
                btnForm1.Text,
                () => new Platforma()
            );
        }

        private void sfButton6_Click(object sender, EventArgs e)
        {
            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuSaPravom(
                btnForm1.Text,
                () => new VanGabaritni()
            );
        }

        private void sfButton1_Click_1(object sender, EventArgs e)
        {
            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuSaPravom(
                btnForm1.Text,
                () => new frmObradaUlaznihFaktura()
            );
         
        }

        private void btnNalogFakturisanje_Click(object sender, EventArgs e)
        {
            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuSaPravom(
                btnNalogFakturisanje.Text,
                () => new frmNalogZaFakturisanje(tipoviIn: new List<int> { 1,2 }, tipoviNotIn: null)
            );
        }
    }
}
