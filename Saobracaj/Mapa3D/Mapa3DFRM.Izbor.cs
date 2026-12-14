using Saobracaj.Theme;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Mapa3D
{
    // Faza 4: izbor polja sa Prijemnice (režim IzborPolja) i prikaz rezervisanih paleta sa Otpreme.
    // Mapa i dalje samo čita; izabrano polje upisuje Prijemnica postojećom procedurom sp_Palete_DodeliPolje (M3D-07).
    public partial class Mapa3DFRM
    {
        // polja koja se smeju izabrati (npr. iz sp_Polja_ZaPalete); null = svako aktivno polje
        public HashSet<int> DozvoljenaPolja { get; set; }

        // palete koje se ističu posle učitavanja (Otprema → Prikaži na mapi)
        public int[] FokusPaleta { get; set; }
        public string NaslovFokusa { get; set; }

        // mapa otvorena na planu gde je najviše datih paleta; polja = IDSkladista paleta (isti redosled kao palete)
        public static Mapa3DFRM ZaPalete(IList<int> palete, IList<int> polja, string naslov)
        {
            int planId = 0;
            foreach (int polje in polja.GroupBy(p => p).OrderByDescending(g => g.Count()).Select(g => g.Key))
            {
                var p = Mapa3DPodaci.PlanPolja(polje);
                if (p != null) { planId = p.Item1; break; }
            }
            return new Mapa3DFRM(planId, RezimMape.Pregled) { FokusPaleta = palete.ToArray(), NaslovFokusa = naslov };
        }

        void PotvrdiIzbor(int skladistaId)
        {
            if (DozvoljenaPolja != null && !DozvoljenaPolja.Contains(skladistaId))
            {
                DataRow e = _ds?.Tables[1].Select("skladistaId = " + skladistaId).FirstOrDefault();
                MessageBox.Show(this, "Polje " + S(e, "polje") + " nije na listi polja za ove palete (neaktivno ili druge vrste).",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            IzabranoSkladisteID = skladistaId;
            DialogResult = DialogResult.OK;
            Close();
        }

        void IzaberiPoljeObjekta(int objekatId)
        {
            try
            {
                DataTable t = Mapa3DPodaci.Tabela(@"
                    SELECT s.ID, RTRIM(s.SkNaziv) AS Polje, RTRIM(s.Naziv) AS Naziv, s.Kapacitet,
                           (SELECT COUNT(*) FROM dbo.vw_Mapa3D_Palete p WHERE p.skladistaId = s.ID) AS Paleta
                    FROM dbo.Skladista s
                    WHERE s.SkladisteObjekatID = @o AND ISNULL(s.Aktivan, 0) = 1
                    ORDER BY s.SkNaziv", new SqlParameter("@o", objekatId));
                if (DozvoljenaPolja != null)
                    foreach (DataRow r in t.Select().Where(r => !DozvoljenaPolja.Contains(Convert.ToInt32(r["ID"]))))
                        t.Rows.Remove(r);
                if (t.Rows.Count == 0)
                {
                    MessageBox.Show(this, "Objekat nema aktivnih polja koja se mogu izabrati.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                using (var dlg = new Mapa3DIzborPoljaDlg(t))
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                        PotvrdiIzbor(dlg.SkladistaID);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // rezervisane palete naloga: istaknute na sceni, spisak po polju za rukovaoca
        void PrikaziFokusPaleta()
        {
            var trazene = new HashSet<int>(FokusPaleta);
            FokusPaleta = null;
            var naPlanu = _ds.Tables[3].AsEnumerable().Where(r => trazene.Contains(Convert.ToInt32(r["paletaId"])))
                             .OrderBy(r => S(r, "polje")).ThenBy(r => S(r, "brojPalete")).ToList();
            int prvi = naPlanu.Count > 0 ? Convert.ToInt32(naPlanu[0]["elementId"]) : 0;
            Posalji(new { tip = "fokus", elementId = prvi > 0 ? (int?)prvi : null, palete = naPlanu.Select(r => Convert.ToString(r["paletaId"])).ToArray() });
            if (prvi > 0) Posalji(new { tip = "izaberi", elementId = prvi });
            _izabranElement = prvi;

            _lblNaslov.Text = NaslovFokusa ?? "Istaknute palete";
            int polja = naPlanu.Select(r => r["skladistaId"]).Distinct().Count();
            _lblOpis.Text = "Palete su istaknute cijan bojom. Klik na element prikazuje njegov sadržaj; Esc vraća robu van mape." +
                            (naPlanu.Count < trazene.Count
                                ? Environment.NewLine + "Na ovom planu nije " + (trazene.Count - naPlanu.Count) + " paleta (drugi plan, polje bez elementa ili paleta bez polja)."
                                : "");
            _lblZbir.Text = string.Format("Paleta {0} na {1} {2}", naPlanu.Count, polja, polja == 1 ? "polju" : "polja");
            var t = new DataTable();
            t.Columns.Add("Kljuc");
            t.Columns.Add("Polje");
            t.Columns.Add("Paleta");
            t.Columns.Add("MB");
            t.Columns.Add("Kontejner");
            t.Columns.Add("Koleta", typeof(decimal));
            t.Columns.Add("Rezervisano", typeof(decimal));
            foreach (var r in naPlanu)
                t.Rows.Add("P:" + S(r, "paletaId"), S(r, "polje"), S(r, "brojPalete"), S(r, "mb"), S(r, "kontejner"),
                           r.IsNull("koleta") ? 0m : Convert.ToDecimal(r["koleta"]), r.IsNull("rezervisano") ? 0m : Convert.ToDecimal(r["rezervisano"]));
            _prikazTabele = true;
            _grid.DataSource = t;
            _grid.Columns["Kljuc"].Visible = false;
            _grid.ClearSelection();
            _prikazTabele = false;
            Dugmad(false, false, false);
        }
    }

    // Izbor jednog polja iz liste (hala sa više polja bez plana unutrašnjosti)
    public class Mapa3DIzborPoljaDlg : Form
    {
        readonly DataGridView _grid = Mapa3DFRM.NovaTabela();
        public int SkladistaID { get; private set; }

        public Mapa3DIzborPoljaDlg(DataTable polja)
        {
            Text = "Izbor polja";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(620, 480);
            MinimizeBox = false;
            ShowIcon = false;
            var lbl = new Label { Text = "Hala ima više polja. Izaberite polje.", AutoSize = true, Location = new Point(20, 16) };
            _grid.SetBounds(20, 48, 564, 330);
            _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _grid.DataSource = polja;
            var btnIzaberi = new Button { Text = "Izaberi", Tag = "primary", Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            var btnOtkazi = new Button { Text = "Otkaži", DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
            btnOtkazi.SetBounds(376, 394, 100, SavaTheme.ButtonHeight);
            btnIzaberi.SetBounds(484, 394, 100, SavaTheme.ButtonHeight);
            Controls.AddRange(new Control[] { lbl, _grid, btnOtkazi, btnIzaberi });
            CancelButton = btnOtkazi;
            btnIzaberi.Click += (s, e) => Izaberi();
            _grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) Izaberi(); };
            Shown += (s, e) => { if (_grid.Columns.Contains("ID")) _grid.Columns["ID"].Visible = false; };
            ThemeHelper.Apply(this);
        }

        void Izaberi()
        {
            if (_grid.CurrentRow == null) return;
            SkladistaID = Convert.ToInt32(((DataRowView)_grid.CurrentRow.DataBoundItem).Row["ID"]);
            DialogResult = DialogResult.OK;
        }
    }
}
