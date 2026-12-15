using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Saobracaj.Drumski
{
    public partial class frmDrumski2: Form
    {
        public frmDrumski2()
        {
            InitializeComponent();
            Saobracaj.Pomocni.ComboPretraga.UkljuciNaFormi(this);
            Saobracaj.Pomocni.ComboPretraga.SlobodanUnos(cboAdresaUtovaraCeradeI4, cboKontaktUtovaraCeradeI4, cboAdresaIstovaraCeradeI4, cboKontaktIstovaraCeradeI4);
        }
    }
}
