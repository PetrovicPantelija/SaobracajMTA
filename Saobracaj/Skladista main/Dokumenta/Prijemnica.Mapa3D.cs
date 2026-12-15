using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main.Dokumenta
{
    // Faza 4 specifikacije „Skladište – 3D mapa polja“: Dodeli palete → Mapa otvara 3D mapu u režimu izbora polja.
    // Izbor je ograničen na polja iz sp_Polja_ZaPalete (lista „Polje“); izabrano polje se upisuje kao i iz liste
    // (sp_Palete_DodeliPolje), odmah ako su palete označene. Bez skripte 3D mape otvara se 2D mapa kao ranije.
    public partial class Prijemnica
    {
        private void IzaberiPoljeNaMapi()
        {
            bool ima3D;
            try { ima3D = Mapa3D.Mapa3DPodaci.Postoji() && Mapa3D.Mapa3DPodaci.Planovi().Rows.Count > 0; }
            catch { ima3D = false; }
            if (!ima3D)
            {
                button1_Click(this, EventArgs.Empty);   // postojeća 2D mapa (pregled)
                return;
            }

            var dozvoljena = new HashSet<int>();
            if (cboPolje.DataSource is DataTable polja)
                foreach (DataRow r in polja.Rows)
                    dozvoljena.Add(Convert.ToInt32(r["ID"]));

            int? izabrano;
            using (var mapa = new Mapa3D.Mapa3DFRM(0, Mapa3D.RezimMape.IzborPolja) { DozvoljenaPolja = dozvoljena })
            {
                int oznacenih = IzabranePalete().Count;
                mapa.Text = oznacenih > 0
                    ? "Izbor polja za " + oznacenih + " označenih paleta: kliknite polje"
                    : "Izbor polja: kliknite polje (palete označite u tabeli ispod)";
                if (mapa.ShowDialog(this) != DialogResult.OK || !mapa.IzabranoSkladisteID.HasValue) return;
                izabrano = mapa.IzabranoSkladisteID;
            }

            cboPolje.SelectedValue = izabrano.Value;
            if (cboPolje.SelectedValue == null || Convert.ToInt32(cboPolje.SelectedValue) != izabrano.Value)
            {
                MessageBox.Show("Izabrano polje nije na listi polja za palete.");
                return;
            }
            if (IzabranePalete().Count > 0)
                DodeliPolje();
            else
                MessageBox.Show("Polje „" + cboPolje.Text + "“ je izabrano. Označite palete u donjoj tabeli i kliknite Dodeli polje.");
        }
    }
}
