using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Terminal privremeni samo za pregled (Drumski transport > Terminal temp): tabela sa selektovanjem i filtriranjem,
    // a na traci samo 'Osveži', 'Opšti izvoz' i 'Poništi filtere'. Polja za unos ispod tabele se ne prikazuju.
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

            // tabela zauzima celu formu; strana sa poljima (izmena i unos) ostaje u skrivenom kontejneru
            Controls.Add(gridGroupingControl1);
            gridGroupingControl1.Dock = DockStyle.Fill;
            tabSplitterContainer1.Visible = false;
            gridGroupingControl1.BringToFront();
        }
    }
}
