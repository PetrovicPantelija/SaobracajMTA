using Saobracaj.MainLeget;
using System;
using System.Windows.Forms;

namespace Saobracaj.Administracija
{
    // Modul Administracija u NewMain (u stilu Podesavanje1): kartice Korisnici i Prava
    public partial class Administracija1 : Form
    {
        string Korisnik = Sifarnici.frmLogovanje.user;

        public Administracija1()
        {
            InitializeComponent();
            PrimeniSava();   // redizajn Sava (Administracija1.Sava.cs)
        }

        private void btnKorisnici_Click(object sender, EventArgs e)
        {
            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuSaPravom(
                btnKorisnici.Text,
                () => new frmKorisnici());
        }

        private void btnPrava_Click(object sender, EventArgs e)
        {
            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuSaPravom(
                btnPrava.Text,
                () => new AdministracijaPravoPristupa(Korisnik));
        }

        // Podešavanja aplikacije (tabela Podesavanja); otvara se samo uz pravo na karticu 'Podešavanja'
        private void btnPodesavanja_Click(object sender, EventArgs e)
        {
            var main = this.TopLevelControl as NewMain;
            if (main == null) return;

            main.OtvoriFormuSaPravom(
                btnPodesavanja.Text,
                () => new frmPodesavanja());
        }
    }
}
