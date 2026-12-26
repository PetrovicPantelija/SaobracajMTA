using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.VSD
{
    public partial class VSDMain : Form
    {
        public VSDMain()
        {
            InitializeComponent();
        }

        // Pločice otvaraju formu u glavnom prozoru (Povratak vraća na ovaj meni); van NewMain ostaje poseban prozor.
        // Dnevni uvoz i Dnevne analize su ranije bili ShowDialog, ali posle zatvaranja nije bilo koda koji čeka rezultat.
        private void btnLogistikaIzvozaPM2_Click(object sender, EventArgs e)
        {
            Saobracaj.NewMain.OtvoriIzForme(this, () => new frmDnevniExcel());
        }

        private void btnLogistikaIzvozaPM1_Click(object sender, EventArgs e)
        {
            Saobracaj.NewMain.OtvoriIzForme(this, () => new frmPlan());
        }

        private void btnLogistikaIzvozaPM3_Click(object sender, EventArgs e)
        {
            Saobracaj.NewMain.OtvoriIzForme(this, () => new DnevniAnaliza());
        }
    }
}
