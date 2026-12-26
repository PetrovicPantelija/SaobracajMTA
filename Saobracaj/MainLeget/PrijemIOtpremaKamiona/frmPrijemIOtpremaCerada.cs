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
    public partial class frmPrijemIOtpremaCerada : Form
    {
        public frmPrijemIOtpremaCerada()
        {
            InitializeComponent();
            PrimeniSava();
        }

        // Pločice otvaraju formu u glavnom prozoru (Povratak vraća na ovaj meni); van NewMain ostaje poseban prozor
        private void btnPrijemIOtprema1_Click(object sender, EventArgs e)
        {
            Saobracaj.NewMain.OtvoriIzForme(this, () => new frmCerada());
        }

        private void btnPrijemIOtprema2_Click(object sender, EventArgs e)
        {
            Saobracaj.NewMain.OtvoriIzForme(this, () => new frmCeradaOtprema());
        }

        // Ranije ShowDialog, ali posle zatvaranja nije bilo koda koji čeka rezultat
        private void btnPrijemIOtprema3_Click(object sender, EventArgs e)
        {
            Saobracaj.NewMain.OtvoriIzForme(this, () => new VaganjePregled(2));
        }
    }
}
