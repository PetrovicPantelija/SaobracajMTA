using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Terminal privremeni samo za pregled (Drumski transport > Terminal temp): tabela sa selektovanjem i filtriranjem
    // i ispod nje polja izabranog zapisa, samo za citanje. Na traci su samo 'Osvezi', 'Opsti izvoz' i 'Ponisti filtere';
    // dugmad za unos i promenu (i u donjem delu) se ne prikazuju.
    public partial class frmTerminalPrivremeni
    {
        private readonly bool samoPregled;

        public frmTerminalPrivremeni(bool samoPregled) : this()
        {
            this.samoPregled = samoPregled;
            if (samoPregled)
                PrimeniSamoPregled();
        }

        private void PrimeniSamoPregled()
        {
            foreach (Control c in panel2.Controls)
                c.Visible = c == btnOsvezi || c == btnOpstiIzvoz || c == btnPonistiFiltere;

            ZakljucajPolja(tabSplitterPage2);
        }

        // Tekst se moze oznaciti i kopirati, ali ne menjati; liste i datumi su zakljucani, a dugmad skrivena
        private static void ZakljucajPolja(Control roditelj)
        {
            foreach (Control c in roditelj.Controls)
            {
                if (c is Button)
                    c.Visible = false;
                else if (c is TextBoxBase tekst)
                    tekst.ReadOnly = true;
                else if (c is ComboBox || c is DateTimePicker || c is CheckBox)
                    c.Enabled = false;
                else
                    ZakljucajPolja(c);
            }
        }
    }
}