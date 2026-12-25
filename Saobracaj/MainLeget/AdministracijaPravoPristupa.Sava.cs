using Saobracaj.HR;
using Saobracaj.Theme;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): Administracija > Prava, isti raspored kao Korisnici (frmKorisnici):
    // naslovna traka, traka sa glavnom akcijom, ispod izbor korisnika (oznaka iznad polja) i stablo modula i kartica
    // u beloj kartici. Kontrole iz Designer-a ostaju iste, pa i njihovi događaji. Poziva se na kraju konstruktora.
    public partial class AdministracijaPravoPristupa
    {
        private void PrimeniSava()
        {
            Text = "Prava pristupa";

            var oznaka = HRStil.Oznaka("Korisnik");
            oznaka.Location = new Point(0, 0);
            cboKorisnik.Font = SavaTheme.FieldFont;
            cboKorisnik.SetBounds(0, oznaka.PreferredHeight + 4, 280, cboKorisnik.Height);
            var izbor = new Panel { Dock = DockStyle.Top, BackColor = SavaTheme.Surface };
            izbor.Height = cboKorisnik.Top + cboKorisnik.PreferredHeight + 14;
            izbor.Controls.Add(oznaka);
            izbor.Controls.Add(cboKorisnik);

            // stablo: belo, Segoe UI 10 (bilo je 14 pt na svetloplavoj), u kartici sa okvirom
            treeView1.Dock = DockStyle.Fill;
            treeView1.BorderStyle = BorderStyle.None;
            treeView1.BackColor = SavaTheme.White;
            treeView1.ForeColor = SavaTheme.Text;
            treeView1.LineColor = SavaTheme.FieldBorder;
            treeView1.Font = SavaTheme.FieldFont;
            treeView1.ItemHeight = 26;
            treeView1.HideSelection = false;
            if (_treeMenu != null)
                _treeMenu.Font = SavaTheme.FieldFont;
            var okvir = HRStil.BeliPanel();
            okvir.Dock = DockStyle.Left;
            okvir.Width = 640;
            okvir.Controls.Add(treeView1);

            var telo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 20), BackColor = SavaTheme.Surface };
            telo.Controls.Add(okvir);
            telo.Controls.Add(izbor);   // dodat posle kartice, pa se dokuje prvi (iznad nje)

            // Dugme snima sva prava izabranog korisnika (briše postojeća i upisuje označena)
            var alati = HRStil.AlatnaTraka(this);
            button1.Text = "Sačuvaj prava";
            button1.Tag = "primary";
            button1.Margin = new Padding(0);
            button1.Height = SavaTheme.ButtonHeight;
            alati.Levo.Controls.Add(button1);

            HRStil.NaslovnaTraka(this, "Administracija > Prava");
            Controls.Add(telo);
            telo.BringToFront();
            HRStil.PrimeniTemu(this);
            ThemeHelper.SirinaPoTekstu(button1);   // posle teme: glavno dugme ima polu-masni font
        }
    }
}
