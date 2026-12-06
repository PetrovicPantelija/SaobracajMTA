using Syncfusion.XlsIO;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Windows.Forms;

namespace Saobracaj.RNI
{
    public partial class frmTerminalPrivremeniExcel : Form
    {
        // Excel kolone koje se uvoze, redom kao insertTerminalPriv.KoloneIzExcela:
        // KONTEJNER, VRSTA, BRODAR, NALOGODAVAC/UVOZ, POSTUPAK/UVOZ, UVOZNIK, BL/UVOZ, VOZ/kamion (AC = najava voza), L/R, PLOMBA_UVOZ,
        // BOOKING/IZVOZ (AL, samo kad je izabran Izvoz)
        private static readonly string[] KoloneZaUvoz = { "C", "D", "K", "L", "T", "M", "H", "AC", "E", "AJ", "AL" };
        private static readonly string[] NaziviPolja = insertTerminalPriv.KoloneIzExcela;
        private const int MinBrojKolona = 39;   // do kolone AM

        // Izvozni voz: AL ide u BOOKING/IZVOZ, a AM u PLOMBA_UVOZ umesto AJ. Prazna ćelija ništa ne menja.
        private const string KolonaBooking = "AL";
        private const string KolonaPlombaIzvoz = "AM";
        private static readonly int MestoPlombe = Array.IndexOf(NaziviPolja, "PLOMBA_UVOZ");
        private static readonly int MestoBookinga = Array.IndexOf(NaziviPolja, "BOOKING/IZVOZ");

        private DataTable tabela;
        private int prviRedPodataka;   // broj Excel reda prvog reda u tabeli

        // Broj redova upisanih u bazu (koristi forma koja je otvorila ovu formu)
        public int Uvezeno { get; private set; }

        public frmTerminalPrivremeniExcel()
        {
            InitializeComponent();
        }

        // 1 -> A, 26 -> Z, 27 -> AA ...
        private static string NazivKolone(int broj)
        {
            string naziv = "";
            while (broj > 0)
            {
                broj--;
                naziv = (char)('A' + broj % 26) + naziv;
                broj /= 26;
            }
            return naziv;
        }

        private void btnOtvoriFajl_Click(object sender, EventArgs e)
        {
            if (ofdDialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                UcitajFajlUGrid(ofdDialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fajl nije moguće otvoriti: " + ex.Message, "Uvoz Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Prvi list fajla se prikazuje u dataGridView1. Prvi red u fajlu je zaglavlje;
        // kolone se nazivaju slovima iz Excel-a (A, B, C...) jer se po njima mapiraju polja.
        private void UcitajFajlUGrid(string putanja)
        {
            var nova = new DataTable();

            using (ExcelEngine engine = new ExcelEngine())
            {
                IWorkbook radnaKnjiga = engine.Excel.Workbooks.Open(putanja);
                IWorksheet list = radnaKnjiga.Worksheets[0];
                IRange opseg = list.UsedRange;

                int redZaglavlja = opseg.Row;
                int poslednjiRed = opseg.LastRow;
                int brojKolona = Math.Max(opseg.LastColumn, MinBrojKolona);

                for (int c = 1; c <= brojKolona; c++)
                    nova.Columns.Add(NazivKolone(c), typeof(string));

                var zaglavlja = new string[brojKolona + 1];
                for (int c = 1; c <= brojKolona; c++)
                    zaglavlja[c] = (list[redZaglavlja, c].DisplayText ?? "").Trim();

                for (int r = redZaglavlja + 1; r <= poslednjiRed; r++)
                {
                    DataRow red = nova.NewRow();
                    bool imaPodataka = false;
                    for (int c = 1; c <= brojKolona; c++)
                    {
                        string tekst = (list[r, c].DisplayText ?? "").Trim();
                        red[c - 1] = tekst;
                        if (tekst.Length > 0)
                            imaPodataka = true;
                    }

                    if (imaPodataka)
                    {
                        nova.Rows.Add(red);
                        nova.ExtendedProperties["red" + (nova.Rows.Count - 1)] = r;
                    }
                }

                radnaKnjiga.Close();

                tabela = nova;
                prviRedPodataka = redZaglavlja + 1;
                dataGridView1.DataSource = tabela;

                for (int c = 1; c <= brojKolona; c++)
                {
                    DataGridViewColumn kolona = dataGridView1.Columns[c - 1];
                    kolona.SortMode = DataGridViewColumnSortMode.NotSortable;
                    kolona.HeaderText = zaglavlja[c].Length > 0 ? NazivKolone(c) + " - " + zaglavlja[c] : NazivKolone(c);
                }
                ObojKoloneZaUvoz();
            }

            if (tabela.Rows.Count == 0)
            {
                MessageBox.Show("U fajlu nema redova sa podacima ispod zaglavlja.", "Uvoz Excel",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private bool Izvoz
        {
            get { return rbIzvoz.Checked; }
        }

        private void rbVrstaUvoza_CheckedChanged(object sender, EventArgs e)
        {
            if (((RadioButton)sender).Checked)
                ObojKoloneZaUvoz();
        }

        // Kolone koje se uvoze su obojene; AL i AM samo kad je izabran Izvoz
        private void ObojKoloneZaUvoz()
        {
            if (tabela == null)
                return;

            foreach (DataGridViewColumn kolona in dataGridView1.Columns)
            {
                string naziv = kolona.DataPropertyName;
                bool uvozi = Array.IndexOf(KoloneZaUvoz, naziv) >= 0;
                if (naziv == KolonaBooking || naziv == KolonaPlombaIzvoz)
                    uvozi = Izvoz;

                kolona.DefaultCellStyle.BackColor = uvozi ? System.Drawing.Color.FromArgb(220, 240, 255) : System.Drawing.Color.Empty;
            }
        }

        private void btnUcitaj_Click(object sender, EventArgs e)
        {
            if (tabela == null || tabela.Rows.Count == 0)
            {
                MessageBox.Show("Prvo otvorite Excel fajl sa podacima.", "Uvoz Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            dataGridView1.EndEdit();

            // Kontejneri koji su već u terminalu se ne upisuju ponovo (ponovljen uvoz istog ili dopunjenog fajla)
            HashSet<string> uTerminalu;
            try
            {
                uTerminalu = new insertTerminalPriv().AktivniKontejneri();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nije moguće proveriti kontejnere koji su već u terminalu: " + ex.Message, "Uvoz Excel",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var redovi = new List<string[]>();
            var greske = new List<string>();
            var skracenja = new List<string>();
            var preskoceni = new List<string>();
            var redKontejnera = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < tabela.Rows.Count; i++)
            {
                DataRow red = tabela.Rows[i];
                int excelRed = ExcelRed(i);

                var vrednosti = new string[KoloneZaUvoz.Length];
                var izvori = (string[])KoloneZaUvoz.Clone();   // Excel kolona iz koje je vrednost (za poruke)
                for (int k = 0; k < KoloneZaUvoz.Length; k++)
                    vrednosti[k] = Vrednost(red, KoloneZaUvoz[k]);

                if (!Izvoz)
                {
                    vrednosti[MestoBookinga] = "";   // uvozni voz: BOOKING/IZVOZ se ne uvozi
                }
                else
                {
                    string plombaIzvoz = Vrednost(red, KolonaPlombaIzvoz);
                    if (plombaIzvoz.Length > 0)
                    {
                        vrednosti[MestoPlombe] = plombaIzvoz;
                        izvori[MestoPlombe] = KolonaPlombaIzvoz;
                    }
                }

                var greskeReda = new List<string>();
                if (vrednosti[0].Length != insertTerminalPriv.DuzinaKontejnera)
                    greskeReda.Add("KONTEJNER (kolona C) mora imati tačno " + insertTerminalPriv.DuzinaKontejnera + " karaktera");
                else if (redKontejnera.ContainsKey(vrednosti[0]))
                    greskeReda.Add("kontejner " + vrednosti[0] + " je u fajlu dva puta (i u redu " + redKontejnera[vrednosti[0]] + ")");
                else
                    redKontejnera[vrednosti[0]] = excelRed;

                // Predugačka vrednost se ne odbija: skraćuje se na dozvoljenu dužinu (bez razmaka na kraju) i beleži u log
                for (int k = 1; k < vrednosti.Length; k++)
                {
                    int maxDuzina = insertTerminalPriv.Polje(NaziviPolja[k]).Velicina;
                    if (vrednosti[k].Length > maxDuzina)
                    {
                        string skraceno = vrednosti[k].Substring(0, maxDuzina).TrimEnd();
                        skracenja.Add("Red " + excelRed + ", " + NaziviPolja[k] + " (kolona " + izvori[k] + "): "
                            + vrednosti[k].Length + " -> " + skraceno.Length + " karaktera, upisano '" + skraceno + "'");
                        vrednosti[k] = skraceno;
                    }
                }

                // Polja sa šifarnikom (BRODAR, VRSTA) moraju biti prazna ili iz šifarnika; upisuje se vrednost
                // iz šifarnika (maersk -> MAERSK, 40'HC -> 40' HC)
                for (int k = 1; k < vrednosti.Length; k++)
                {
                    TerminalPrivPolje polje = insertTerminalPriv.Polje(NaziviPolja[k]);
                    if (polje.Dozvoljeno == null || vrednosti[k].Length == 0)
                        continue;

                    string tacna = insertTerminalPriv.DozvoljenaVrednost(polje, vrednosti[k]);
                    if (tacna == null)
                        greskeReda.Add(NaziviPolja[k] + " (kolona " + izvori[k] + ") '" + vrednosti[k] + "' nije u šifarniku");
                    else
                        vrednosti[k] = tacna;
                }

                if (greskeReda.Count > 0)
                    greske.Add("Red " + excelRed + ": " + string.Join("; ", greskeReda));
                else if (uTerminalu.Contains(vrednosti[0]))
                    preskoceni.Add("Red " + excelRed + ": " + vrednosti[0]);
                else
                    redovi.Add(vrednosti);
            }

            if (greske.Count > 0)
            {
                var poruka = new StringBuilder();
                poruka.AppendLine("Ništa nije upisano. Ispravite podatke u tabeli (ćelije se mogu menjati) i ponovo kliknite 'Učitaj'.");
                poruka.AppendLine("Redova sa greškom: " + greske.Count);
                foreach (string g in greske.GetRange(0, Math.Min(15, greske.Count)))
                    poruka.AppendLine(g);
                if (greske.Count > 15)
                    poruka.AppendLine("...");
                poruka.AppendLine();
                poruka.AppendLine("Vrednosti van šifarnika ispravite u Excel fajlu ili u tabeli. Šifarnici:");
                poruka.AppendLine("BRODAR: " + string.Join(", ", insertTerminalPriv.Brodari));
                poruka.AppendLine("VRSTA: " + string.Join(", ", insertTerminalPriv.VrsteCnt));
                MessageBox.Show(poruka.ToString(), "Uvoz Excel", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (redovi.Count == 0)
            {
                var sviPostoje = new StringBuilder();
                sviPostoje.AppendLine("Ništa nije upisano: svi kontejneri iz fajla su već u terminalu (bez konačnog GATE OUT).");
                DodajSpisak(sviPostoje, preskoceni);
                MessageBox.Show(sviPostoje.ToString(), "Uvoz Excel", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Uvezeno = new insertTerminalPriv().InsTerminalPrivFromExcel(redovi);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Uvoz Excel", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var izvestaj = new StringBuilder();
            izvestaj.AppendLine("Upisano redova u TerminalPriv: " + Uvezeno);
            if (preskoceni.Count > 0)
            {
                izvestaj.AppendLine();
                izvestaj.AppendLine("Preskočeno kontejnera koji su već u terminalu: " + preskoceni.Count);
                DodajSpisak(izvestaj, preskoceni);
            }
            if (skracenja.Count > 0)
            {
                izvestaj.AppendLine();
                izvestaj.AppendLine("Skraćeno vrednosti dužih od dozvoljenog: " + skracenja.Count);
                foreach (string s in skracenja.GetRange(0, Math.Min(15, skracenja.Count)))
                    izvestaj.AppendLine(s);
                if (skracenja.Count > 15)
                    izvestaj.AppendLine("...");
            }
            MessageBox.Show(izvestaj.ToString(), "Uvoz Excel", MessageBoxButtons.OK,
                skracenja.Count > 0 || preskoceni.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            Close();
        }

        private static string Vrednost(DataRow red, string kolona)
        {
            object v = red[kolona];
            return v == null || v == DBNull.Value ? "" : v.ToString().Trim();
        }

        // Prvih 15 stavki spiska, pa „...“
        private static void DodajSpisak(StringBuilder poruka, List<string> spisak)
        {
            foreach (string s in spisak.GetRange(0, Math.Min(15, spisak.Count)))
                poruka.AppendLine(s);
            if (spisak.Count > 15)
                poruka.AppendLine("...");
        }

        // Broj reda u Excel fajlu za red tabele (redovi bez podataka su izostavljeni, pa se pamti stvarni broj)
        private int ExcelRed(int indeks)
        {
            object sacuvano = tabela.ExtendedProperties["red" + indeks];
            return sacuvano == null ? prviRedPodataka + indeks : Convert.ToInt32(sacuvano);
        }
    }
}
