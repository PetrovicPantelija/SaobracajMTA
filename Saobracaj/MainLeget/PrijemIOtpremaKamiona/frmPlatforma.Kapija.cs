using Syncfusion.Grouping;
using System;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // ZadatakPlatforma.docx: dugmad Potvrdi kapiju, Radni nalog Vaga i Skeniraj dokumenta otvaraju forme
    // za izabranu uslugu. Postojeće radnje (PotvrdiKapiju, AktivirajVaganje) se pozivaju iz tih formi.
    public partial class frmPlatforma
    {
        // Izabrani red: KomNalID (usluga), KontID (kontejner), broj kontejnera i da li je nalog izvozni
        private bool IzabraniNalog(out int komNalID, out int kontID, out string brojKontejnera, out bool izvozni)
        {
            komNalID = 0;
            kontID = 0;
            brojKontejnera = "";
            izvozni = false;

            if (this.gridGroupingControl2.Table.SelectedRecords.Count == 0)
            {
                MessageBox.Show("Izaberite nalog u tabeli.");
                return false;
            }

            Record rec = this.gridGroupingControl2.Table.SelectedRecords[0].Record;
            if (!int.TryParse(Convert.ToString(rec.GetValue("KomNalID")), out komNalID)
                || !int.TryParse(Convert.ToString(rec.GetValue("KontID")), out kontID) || kontID <= 0)
            {
                MessageBox.Show("Za izabrani nalog nije pronađen kontejner.");
                return false;
            }

            brojKontejnera = Convert.ToString(rec.GetValue("Kontejner"));
            izvozni = Convert.ToString(rec.GetValue("OJIzdavanja")) == "2";
            return true;
        }

        // Zadatak 1: Kapija (potvrda, poništavanje, evidencija o izmeni vozila)
        private void button27_Click(object sender, EventArgs e)
        {
            int komNalID, kontID;
            string brojKontejnera;
            bool izvozni;
            if (!IzabraniNalog(out komNalID, out kontID, out brojKontejnera, out izvozni))
                return;

            using (var frm = new frmKapijaPlatforma(komNalID, kontID, brojKontejnera, izvozni, PotvrdiKapiju))
            {
                frm.ShowDialog(this);
                if (frm.TrebaOsveziti)
                    VratiPodatke();
            }
        }

        // Zadatak 2: Vaga (radni nalog za vagu, štampa, potvrda vaganja)
        private void button5_Click(object sender, EventArgs e)
        {
            int komNalID, kontID;
            string brojKontejnera;
            bool izvozni;
            if (!IzabraniNalog(out komNalID, out kontID, out brojKontejnera, out izvozni))
                return;

            using (var frm = new frmVagaPlatforma(komNalID, kontID, brojKontejnera, izvozni, AktivirajVaganje))
            {
                frm.ShowDialog(this);
                if (frm.TrebaOsveziti)
                    VratiPodatke();
            }
        }

        // Zadatak 3: skeniranje dokumenata kontejnera u jedan PDF
        private void button3_Click(object sender, EventArgs e)
        {
            int komNalID, kontID;
            string brojKontejnera;
            bool izvozni;
            if (!IzabraniNalog(out komNalID, out kontID, out brojKontejnera, out izvozni))
                return;

            using (var frm = new frmSkeniranjeKontejnera(kontID, komNalID, brojKontejnera))
                frm.ShowDialog(this);
        }
    }
}
