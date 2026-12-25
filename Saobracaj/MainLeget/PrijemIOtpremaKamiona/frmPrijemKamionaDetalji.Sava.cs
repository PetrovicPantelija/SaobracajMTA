using Saobracaj.Theme;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.PrijemIOtpremaKamiona
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): detalji prijema kamiona (samo prikaz). Mnogo polja jedno do drugog, pa polja
    // ostaju 9 pt (ApplyZbijeno). Oznake i tekstualna polja više nisu izbledelo sivi: oznake su uključene, a tekstualna i
    // brojčana polja su samo za čitanje umesto isključenih. Liste, datumi i kvačica Vaganje ostaju isključeni (Windows ih
    // crta sivo i nemaju režim samo za čitanje). Oznake su u jednom redu i tik iznad polja. Raspored polja i paneli po
    // scenariju (panelGrupa1, panelGrupa3) ostaju isti. Poziva se na kraju konstruktora (posle ChangeTextBox).
    public partial class frmPrijemKamionaDetalji
    {
        private void PrimeniSava()
        {
            foreach (var c in SavaForme.SveKontrole(this).ToList())
            {
                if (c is Label l)
                {
                    l.Enabled = true;
                    if (l.BorderStyle == BorderStyle.None && l.Dock == DockStyle.None && !l.Text.Contains("\n"))
                        l.AutoSize = true;   // „Brodska plomba broj“ je bila široka 174 px i prekrivala „Ostale plombe“
                }
                else if (c is TextBox t && !t.Enabled)
                {
                    t.ReadOnly = true;
                    t.TabStop = false;
                    t.Enabled = true;
                }
                else if (c is NumericUpDown n && !n.Enabled)
                {
                    n.ReadOnly = true;
                    n.TabStop = false;
                    n.InterceptArrowKeys = false;
                    n.Enabled = true;
                    n.Controls[0].Enabled = false;   // strelice ne menjaju vrednost (kao Trenutna tara u frmTaraKontejnera)
                }
            }

            ThemeHelper.ApplyZbijeno(this);
            foreach (var n in SavaForme.SveKontrole(this).OfType<NumericUpDown>().Where(n => n.ReadOnly))
                n.BackColor = SavaTheme.Surface;
            ThemeHelper.OznakeIznadPolja(this);

            // paneli po scenariju: polja 9 pt su viša, pa panel raste do dna najniže kontrole (datumi su bili 2 px van panela)
            foreach (var p in new Panel[] { panelGrupa1, panelGrupa3 })
            {
                int dno = p.Controls.Cast<Control>().Select(c => c.Bottom).DefaultIfEmpty(0).Max() + 2;
                if (p.Height < dno)
                    p.Height = dno;
            }
        }
    }
}
