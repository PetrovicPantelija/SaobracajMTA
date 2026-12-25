using Saobracaj.Izvoz;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    public partial class frmPrijemIOtpremaPlatforma : Form
    {
        public frmPrijemIOtpremaPlatforma()
        {
            InitializeComponent();
            PrimeniSava();
        }

        // Pločice otvaraju formu u glavnom prozoru (Povratak vraća na ovaj meni); van NewMain ostaje poseban prozor
        private void btnPrijemIOtprema1_Click(object sender, EventArgs e)
        {
            Saobracaj.NewMain.OtvoriIzForme(this, () => new frmPlatforma());
        }

        private void btnPrijemIOtprema3_Click(object sender, EventArgs e)
        {
            Saobracaj.NewMain.OtvoriIzForme(this, () => new VaganjePregled());
        }

        private void btnPrijemIOtprema2_Click(object sender, EventArgs e)
        {
            Saobracaj.NewMain.OtvoriIzForme(this, () => new frmPlatformaOtprema());
        }
    }
}
