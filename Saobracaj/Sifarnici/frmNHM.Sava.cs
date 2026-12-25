using Saobracaj.Theme;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.Sifarnici
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): šifarnik NHM brojeva, kao šifarnik tipova paleta (frmTipPalete.Sava.cs):
    // traka od 52 px sa dugmadima sa tekstom umesto ikonica, Sačuvaj plavo, Obriši crveno; polja u dve kolone sa marginom
    // 20 px, tabela ispod polja, zaglavlja kolona rečima. Poziva se na kraju konstruktora (posle ChangeTextBox, koji bira
    // traku za firmu i postavlja stare fontove).
    public partial class frmNHM
    {
        private void PrimeniSava()
        {
            Dugme(button22, "Novo", null);
            Dugme(button21, "Sačuvaj", "primary");
            Dugme(button20, "Obriši", "danger");
            // meni za firme koje ne koriste traku: tekst umesto ikonica
            Stavka(tsNew, "Novo");
            Stavka(tsSave, "Sačuvaj");
            Stavka(tsDelete, "Obriši");

            dataGridView1.Visible = false;   // stara tabela, ne puni se (RefreshDataGrid se ne poziva); podaci su u gridGroupingControl1
            txtSifra.ReadOnly = true;        // ID dodeljuje baza; polje se puni izborom reda, a prazni dugmetom Novo
            txtSifra.TabStop = false;
            foreach (var chk in new[] { chkUvozni, chkInterni, chkRid })
                chk.RightToLeft = RightToLeft.No;   // kvadratić levo od teksta

            ThemeHelper.Apply(this);
            SavaForme.TrakaURed(panelHeader, panel3, button22, button21, button20);
            RasporedPolja();
            Load += (s, e) => NaziviKolona();   // posle frmNHM_Load, koji puni tabelu (nazivi ostaju i posle osvežavanja)
        }

        // Levo: Šifra, Broj, Uvoz / Interni / Potreban RID, ADR; desno Naziv (više redova) do dna leve kolone.
        // Tabela počinje 16 px ispod polja i zauzima ostatak forme (usidrena kao i do sada).
        private void RasporedPolja()
        {
            const int margina = 20, sirinaPolja = 240, razmakRedova = 10;
            int vrh = 0;
            foreach (Control traka in new Control[] { meniHeader, panelHeader })
                if (SavaForme.Postavljena(traka))
                    vrh = System.Math.Max(vrh, traka.Bottom);
            int pocetak = vrh + 16;

            int y = Polje(label1, txtSifra, margina, pocetak, 100) + razmakRedova;
            y = Polje(label2, txtBroj, margina, y, sirinaPolja) + razmakRedova;
            int x = margina;
            foreach (var chk in new[] { chkUvozni, chkInterni, chkRid })
            {
                chk.Location = new Point(x, y);
                x = chk.Right + 16;
            }
            y = chkRid.Bottom + razmakRedova;
            int dno = Polje(label13, txtADR, margina, y, sirinaPolja);

            int desno = System.Math.Max(txtADR.Right, chkRid.Right) + 24;
            lblNaziv.Location = new Point(desno, pocetak);
            int vrhNaziva = lblNaziv.Bottom + 2;
            txtNaziv.SetBounds(desno, vrhNaziva, ClientSize.Width - desno - margina, dno - vrhNaziva);
            txtNaziv.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            int vrhTabele = dno + 16;
            gridGroupingControl1.SetBounds(margina, vrhTabele, ClientSize.Width - 2 * margina, ClientSize.Height - vrhTabele - margina);

            // redosled kretanja tasterom Tab kao na ekranu (Broj pa Naziv, kao i do sada)
            int i = 1;
            foreach (Control c in new Control[] { txtBroj, txtNaziv, chkUvozni, chkInterni, chkRid, txtADR })
                c.TabIndex = i++;
        }

        // Oznaka iznad polja, 2 px razmaka; vraća dno polja
        private static int Polje(Label oznaka, Control polje, int x, int y, int sirina)
        {
            oznaka.Location = new Point(x, y);
            polje.SetBounds(x, oznaka.Bottom + 2, sirina, polje.Height);
            return polje.Bottom;
        }

        // Zaglavlja kolona rečima umesto naziva iz baze (VrstaRobeADR.Naziv dolazi kao NAziv1, jer NHM već ima Naziv)
        private void NaziviKolona()
        {
            string[,] kolone =
            {
                { "ID", "ID", "60" },
                { "Broj", "Broj", "110" },
                { "Naziv", "Naziv", "360" },
                { "RID", "Potreban RID", "110" },
                { "ADRID", "ADR šifra", "90" },
                { "Uvozni", "Uvoz", "70" },
                { "Interni", "Interni", "70" },
                { "NAziv1", "ADR naziv", "280" },
                { "Klasa", "ADR klasa", "90" },
                { "Grupa", "ADR grupa", "90" },
            };
            var opis = gridGroupingControl1.TableDescriptor.Columns;
            for (int i = 0; i < kolone.GetLength(0); i++)
            {
                var kolona = opis[kolone[i, 0]];
                if (kolona == null)
                    continue;
                kolona.HeaderText = kolone[i, 1];
                kolona.Width = int.Parse(kolone[i, 2]);
            }
        }

        private static void Dugme(Button b, string tekst, string uloga)
        {
            b.BackgroundImage = null;
            b.Image = null;
            b.Text = tekst;
            b.Tag = uloga;
            b.TextImageRelation = TextImageRelation.Overlay;
            b.Padding = new Padding(0);
        }

        private static void Stavka(ToolStripItem s, string tekst)
        {
            s.Text = tekst;
            s.DisplayStyle = ToolStripItemDisplayStyle.Text;
        }
    }
}
