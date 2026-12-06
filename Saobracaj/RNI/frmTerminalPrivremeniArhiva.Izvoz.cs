using Syncfusion.Grouping;
using Syncfusion.Windows.Forms.Grid;
using Syncfusion.Windows.Forms.Grid.Grouping;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Arhiva: Excel filter (lista u zaglavlju kolone), dinamički filter u filter baru, 'Poništi filtere' i 'Opšti izvoz',
    // isto kao u gridu Terminal privremeni. Služi za periodične izveštaje i za kontejnere koji su napustili terminal.
    public partial class frmTerminalPrivremeniArhiva
    {
        private Button btnOpstiIzvoz;
        private Button btnPonistiFiltere;

        private Syncfusion.GridHelperClasses.GridExcelFilter gridExcelFilter;
        private Syncfusion.GridHelperClasses.GridDynamicFilter dynamicFilter;

        private static List<string> poljaOpstegIzvoza;   // poslednji izbor polja u arhivi, pamti se dok je program otvoren

        // Dugmad 'Opšti izvoz' i 'Poništi filtere' desno od 'Vrati iz arhive'; desni klik na gridu: Poništi filtere
        private void PovezIzvozIFiltere()
        {
            btnOpstiIzvoz = NovoDugme("btnOpstiIzvoz", "Opšti izvoz");
            btnOpstiIzvoz.Click += btnOpstiIzvoz_Click;
            btnPonistiFiltere = NovoDugme("btnPonistiFiltere", "Poništi filtere");
            btnPonistiFiltere.Click += (s, e) => PonistiFiltere();

            // dugmad su usidrena levo obrnutim redom u panel2.Controls: indeks 0 je krajnje desno
            panel2.Controls.Add(btnOpstiIzvoz);
            panel2.Controls.SetChildIndex(btnOpstiIzvoz, 0);
            panel2.Controls.Add(btnPonistiFiltere);
            panel2.Controls.SetChildIndex(btnPonistiFiltere, 0);

            var meni = new ContextMenuStrip();
            meni.Items.Add("Poništi filtere", null, (s, e) => PonistiFiltere());
            gridGroupingControl1.ContextMenuStrip = meni;
        }

        // izgled kao ostala dugmad na traci (btnVratiIzArhive)
        private Button NovoDugme(string ime, string tekst)
        {
            var dugme = new Button
            {
                Name = ime,
                Text = tekst,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(2, 0, 2, 0),
                Dock = DockStyle.Left,
                Height = btnVratiIzArhive.Height,
                FlatStyle = FlatStyle.Flat,
                Font = btnVratiIzArhive.Font,
                ForeColor = btnVratiIzArhive.ForeColor,
                UseVisualStyleBackColor = true,
                TextImageRelation = TextImageRelation.ImageAboveText
            };
            dugme.FlatAppearance.BorderColor = btnVratiIzArhive.FlatAppearance.BorderColor;
            dugme.FlatAppearance.BorderSize = btnVratiIzArhive.FlatAppearance.BorderSize;
            dugme.FlatAppearance.MouseDownBackColor = Color.White;
            dugme.FlatAppearance.MouseOverBackColor = Color.White;
            return dugme;
        }

        // Grid pri svakom novom DataSource pravi kolone iznova, pa se filteri povezuju posle učitavanja;
        // prethodno povezivanje se prvo uklanja da se ne gomila.
        private void PovezFiltere()
        {
            if (gridExcelFilter != null)
                gridExcelFilter.UnWireGrid(gridGroupingControl1);
            if (dynamicFilter != null)
                dynamicFilter.UnWireGrid(gridGroupingControl1);

            // EnableDateFilter: za datumske kolone lista je drvo godina > mesec > dan, uz meni "Date Filters"
            gridExcelFilter = new Syncfusion.GridHelperClasses.GridExcelFilter();
            gridExcelFilter.EnableDateFilter = true;
            gridExcelFilter.WireGrid(gridGroupingControl1);

            dynamicFilter = new Syncfusion.GridHelperClasses.GridDynamicFilter();
            dynamicFilter.WireGrid(gridGroupingControl1);
        }

        // Poništava Excel filter, tekst u filter baru i ostale RecordFilters. Sortiranje i grupisanje ostaju.
        private void PonistiFiltere()
        {
            if (gridExcelFilter != null)
                gridExcelFilter.ClearFilters(gridGroupingControl1);

            // tekst ukucan u filter baru se briše ćeliju po ćeliju (filter bar je u prvih nekoliko redova tabele)
            GridTableControl tabela = gridGroupingControl1.TableControl;
            int redova = Math.Min(tabela.Model.RowCount, 10);
            for (int r = 1; r <= redova; r++)
            {
                for (int k = 1; k <= tabela.Model.ColCount; k++)
                {
                    GridTableCellStyleInfo stil = tabela.GetTableViewStyleInfo(r, k);
                    if (stil.TableCellIdentity.TableCellType != GridTableCellType.FilterBarCell)
                        continue;
                    if (stil.CellModel is GridTableFilterBarCellModel model)
                        model.Select(stil.TableCellIdentity, 0);   // stavka 0 = (All)
                }
            }

            gridGroupingControl1.TableDescriptor.RecordFilters.Clear();
            tabela.Refresh();
        }

        // Dugme otvara meni: 'Filtrirani zapisi' ili 'Selektovani zapisi', sa brojem zapisa u zagradi
        private void btnOpstiIzvoz_Click(object sender, EventArgs e)
        {
            if (dt == null)
                return;

            int filtrirano = gridGroupingControl1.Table.FilteredRecords.Count;
            int selektovano = SelektovaniZaIzvoz().Count;

            var meni = new ContextMenuStrip { Font = btnOpstiIzvoz.Font };
            meni.Items.Add("Filtrirani zapisi (" + filtrirano + ")...", null, (s, a) => OpstiIzvoz(false));
            ToolStripItem stavkaSelektovano = meni.Items.Add("Selektovani zapisi (" + selektovano + ")...", null, (s, a) => OpstiIzvoz(true));
            stavkaSelektovano.Enabled = selektovano > 0;
            meni.Closed += (s, a) => BeginInvoke(new Action(meni.Dispose));
            meni.Show(btnOpstiIzvoz, new Point(0, btnOpstiIzvoz.Height));
        }

        // Selektovani zapisi koji su vidljivi posle filtera, redom kao u gridu
        private List<Record> SelektovaniZaIzvoz()
        {
            var selektovani = new HashSet<Record>();
            foreach (SelectedRecord sr in gridGroupingControl1.Table.SelectedRecords)
                selektovani.Add(sr.Record);

            var zapisi = new List<Record>();
            foreach (Record rec in gridGroupingControl1.Table.FilteredRecords)
                if (selektovani.Contains(rec))
                    zapisi.Add(rec);
            return zapisi;
        }

        private void OpstiIzvoz(bool samoSelektovani)
        {
            const string naslov = "Opšti izvoz";
            if (dt == null)
                return;

            // sva polja zapisa, redom kako su kolone u gridu (sakrivene kolone idu na kraj)
            GridTableDescriptor opis = gridGroupingControl1.TableDescriptor;
            var redosled = new List<string>();
            foreach (GridVisibleColumnDescriptor vidljiva in opis.VisibleColumns)
                redosled.Add(vidljiva.Name);
            foreach (GridColumnDescriptor kolona in opis.Columns)
                if (!redosled.Contains(kolona.Name))
                    redosled.Add(kolona.Name);

            // VOZAČ se ne prikazuje u gridu, pa se ne izvozi (kao u terminalu)
            var bezIzvoza = new HashSet<string>(insertTerminalPriv.Polja.Where(p => p.Tip == TerminalPrivTip.TekstZaPotvrdu).Select(p => p.Kolona));

            var polja = new List<KeyValuePair<string, string>>();
            foreach (string ime in redosled)
            {
                GridColumnDescriptor kolona = opis.Columns[ime];
                if (kolona == null || bezIzvoza.Contains(kolona.MappingName))
                    continue;
                string zaglavlje = kolona.MappingName == "DatumArhiviranja" ? "Datum arhiviranja"
                    : string.IsNullOrEmpty(kolona.HeaderText) ? kolona.MappingName : kolona.HeaderText;
                polja.Add(new KeyValuePair<string, string>(kolona.MappingName, zaglavlje));
            }

            List<Record> zapisi;
            if (samoSelektovani)
                zapisi = SelektovaniZaIzvoz();
            else
            {
                zapisi = new List<Record>();
                foreach (Record rec in gridGroupingControl1.Table.FilteredRecords)
                    zapisi.Add(rec);
            }

            if (zapisi.Count == 0)
            {
                MessageBox.Show(samoSelektovani ? "U gridu nije selektovan nijedan zapis." : "Posle filtera u gridu nema zapisa za izvoz.", naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            List<string> izabrana;
            string opisZapisa = samoSelektovani ? "Selektovanih zapisa za izvoz: " : "Zapisa za izvoz (posle filtera): ";
            using (var forma = new frmTerminalPrivremeniOpstiIzvoz(polja, poljaOpstegIzvoza, opisZapisa + zapisi.Count))
            {
                forma.Text = naslov + " - arhiva";
                if (forma.ShowDialog(this) != DialogResult.OK)
                    return;
                izabrana = forma.IzabranaPolja;
            }
            poljaOpstegIzvoza = izabrana;

            string putanja;
            using (var sfd = new SaveFileDialog())
            {
                sfd.Filter = "Excel (*.xlsx)|*.xlsx";
                sfd.FileName = "Terminal arhiva " + DateTime.Now.ToString("yyyy-MM-dd HH-mm", CultureInfo.InvariantCulture) + ".xlsx";
                if (sfd.ShowDialog(this) != DialogResult.OK)
                    return;
                putanja = sfd.FileName;
            }

            var naslovi = izabrana.Select(k => polja.First(p => p.Key == k).Value).ToList();
            var redovi = zapisi.Select(rec => izabrana.Select(k => rec.GetValue(k)).ToArray()).ToList();

            Cursor = Cursors.WaitCursor;
            try
            {
                TerminalPrivOpstiIzvoz.SnimiExcel(naslovi, redovi, putanja);
            }
            catch (System.IO.IOException)
            {
                MessageBox.Show("Fajl nije sačuvan. Zatvorite fajl u Excelu i pokušajte ponovo.", naslov, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Izvoz nije uspeo: " + ex.Message, naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            if (MessageBox.Show("Izvezeno zapisa: " + redovi.Count + ". Otvoriti fajl?", naslov, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(putanja) { UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Fajl ne može da se otvori: " + ex.Message, naslov, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}
