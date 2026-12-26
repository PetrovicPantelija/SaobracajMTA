using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.Pretovari
{
    public partial class PretovariPrijem : Form
    {
        public PretovariPrijem()
        {
            InitializeComponent();
            PrimeniSava();
        }

        // Pločica otvara formu u glavnom prozoru (Povratak vraća na ovaj meni); van NewMain ostaje poseban prozor
        private void btnPretovarPrijem_Click(object sender, EventArgs e)
        {
            Saobracaj.NewMain.OtvoriIzForme(this, () => new frmPretovarPrijem());
        }
    }
}
