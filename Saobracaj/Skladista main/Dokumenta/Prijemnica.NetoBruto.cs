using Syncfusion.Windows.Forms.Grid;
using Syncfusion.Windows.Forms.Grid.Grouping;
using System;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main.Dokumenta
{
    // Bruto i neto stavki (27.12.2026): prikaz na dve decimale, ručno uneta vrednost se zaokružuje na dve decimale,
    // a neto ne sme biti veći od bruto ni na stavci ni ukupno (Snimi i Potvrdi prijemnicu se odbijaju, ćelija Neto
    // je crvena). Vrednosti iz packing liste se ne zaokružuju: zbir stotina zaokruženih redova bi odstupio od C7
    // u kontroli po naimenovanju. Poređenje ide na dve decimale, kao što se vidi u tabeli.
    public partial class Prijemnica
    {
        const string FormatKg = "N2";
        static readonly Color NetoGreskaPozadina = Color.FromArgb(0xFB, 0xE9, 0xE7);
        static readonly Color NetoGreskaTekst = Color.FromArgb(0xB3, 0x26, 0x1E);
        const string NetoGreskaOpis = "Neto je veći od bruto";

        decimal brutoPreIzmene, netoPreIzmene;

        private static decimal Kg(decimal vrednost)
        {
            return Math.Round(vrednost, 2, MidpointRounding.AwayFromZero);
        }

        private static bool NetoVeciOdBruto(PrijemnicaStavke s)
        {
            return s != null && Kg(s.Neto) > Kg(s.Bruto);
        }

        // false = neto veći od bruto (poruka je prikazana)
        private bool ProveriNetoBruto(string posledica)
        {
            var greske = list.Where(NetoVeciOdBruto).OrderBy(s => s.RB).ToList();
            decimal neto = list.Sum(s => s.Neto), bruto = list.Sum(s => s.Bruto);
            bool ukupno = Kg(neto) > Kg(bruto);
            if (greske.Count == 0 && !ukupno)
                return true;

            var poruka = new StringBuilder("Neto ne sme biti veći od bruto. " + posledica + "\n");
            foreach (var s in greske.Take(15))
                poruka.Append("\nRB " + s.RB + (string.IsNullOrWhiteSpace(s.Naziv) ? "" : " " + s.Naziv.Trim())
                    + ": neto " + s.Neto.ToString(FormatKg) + " kg, bruto " + s.Bruto.ToString(FormatKg) + " kg");
            if (greske.Count > 15)
                poruka.Append("\n… i još " + (greske.Count - 15) + " stavki");
            poruka.Append("\n\nUkupno: neto " + neto.ToString(FormatKg) + " kg, bruto " + bruto.ToString(FormatKg) + " kg");
            MessageBox.Show(poruka.ToString(), "Neto i bruto", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        // Snimi: sa packing listom se neizmenjene stavke ne snimaju (snima se samo zaglavlje), pa se ni ne proveravaju;
        // bez nje Snimi uvek ponovo upisuje sve stavke
        private bool ProveriNetoBrutoPreSnimanja()
        {
            if (ImaPLKolone && PotpisStavki() == stavkeSnimak)
                return true;
            return ProveriNetoBruto("Snimanje nije moguće.");
        }

        private void PoveziNetoBruto()
        {
            gridGroupingControl1.QueryCellStyleInfo += GridStavke_NetoStil;
        }

        private void GridStavke_NetoStil(object sender, GridTableCellStyleInfoEventArgs e)
        {
            var celija = e.TableCellIdentity;
            if (celija.Column == null || celija.Column.Name != "Neto")
                return;
            if (celija.TableCellType != GridTableCellType.RecordFieldCell && celija.TableCellType != GridTableCellType.AlternateRecordFieldCell)
                return;
            if (!NetoVeciOdBruto(StavkaZapisa(celija.DisplayElement)))
                return;
            e.Style.BackColor = NetoGreskaPozadina;
            e.Style.TextColor = NetoGreskaTekst;
            e.Style.CellTipText = NetoGreskaOpis;
        }

        // poziva GridStavke_RecordContextChange na početku izmene reda
        private void ZapamtiKgPreIzmene(PrijemnicaStavke s)
        {
            brutoPreIzmene = s.Bruto;
            netoPreIzmene = s.Neto;
        }

        // na kraju izmene reda: zaokružuje se samo ono što je korisnik promenio; true = boja ćelije Neto se osvežava
        private bool ZaokruziUnetiKg(PrijemnicaStavke s)
        {
            bool promenjeno = s.Bruto != brutoPreIzmene || s.Neto != netoPreIzmene;
            if (s.Bruto != brutoPreIzmene) s.Bruto = Kg(s.Bruto);
            if (s.Neto != netoPreIzmene) s.Neto = Kg(s.Neto);
            return promenjeno;
        }

        // red u Uparivanju (PopuniRedUparivanja)
        private static void ObojiNetoUparivanja(DataGridViewRow red, PrijemnicaStavke s)
        {
            var celija = red.Cells["Neto"];
            bool greska = NetoVeciOdBruto(s);
            celija.Style.BackColor = greska ? NetoGreskaPozadina : Color.Empty;
            celija.Style.ForeColor = greska ? NetoGreskaTekst : Color.Empty;
            celija.ToolTipText = greska ? NetoGreskaOpis : "";
        }
    }
}
