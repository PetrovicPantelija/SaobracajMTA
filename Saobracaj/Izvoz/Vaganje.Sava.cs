using Saobracaj.Theme;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.Izvoz
{
    // Redizajn Sava (docs/SAVA-DESIGN.md), pilot forma: vaganje kontejnera. Traka od 52 px sa dugmadima sa tekstom umesto
    // ikonica (Sačuvaj plavo); Obriši još nema funkciju (nema Click), pa je narandžast. Polja u kolonama (kontejner, prevoz
    // i roba, merenje, težine u kg) sa oznakom iznad polja i marginom 20 px; tabela ispod polja, zaglavlja kolona rečima.
    // Poziva se na kraju oba konstruktora (posle ChangeTextBox, koji traku prikazuje samo za Leget).
    public partial class Vaganje
    {
        private void PrimeniSava()
        {
            Dugme(button22, "Novo", null);
            Dugme(button21, "Sačuvaj", "primary");
            Dugme(button20, "Obriši", null);
            button20.BackColor = SavaTheme.BezFunkcije;
            SamoZaCitanje(txtID);
            SamoZaCitanje(txtKontID);

            label8.Text = "ID";
            label9.Text = "Kont ID";
            label1.Text = "Broj kontejnera";
            label2.Text = "Vrsta kontejnera";
            label10.Text = "Vozilo";
            label12.Text = "Roba";
            label3.Text = "Broj vagarske potvrde";
            label7.Text = "Datum merenja";
            label4.Text = "Bruto kg";
            label6.Text = "Tara kg";
            label5.Text = "Neto kg";
            label11.Text = "Tara upisana kg";
            chkCirada.Text = "Cerada";

            ThemeHelper.Apply(this);
            // dugmad iz drugog dela trake (Izveštaj, Potvrdi završeno vaganje) prelaze u isti red, pa je taj deo prazan
            SavaForme.TrakaURed(panelHeader, panel3, button22, button21, button20, button23, btnZavrsenoVaganje);
            panel2.Visible = false;
            RasporedPolja();
            dataGridView1.DataBindingComplete += (s, e) => NaziviKolona();   // FillGV svaki put pravi kolone iznova
        }

        // Kolone: Kontejner (ID, Kont ID, broj, vrsta), Prevoz i roba, Merenje (datum, upisana tara, cerada/platforma), Težine.
        // Tabela počinje 16 px ispod polja i zauzima ostatak forme (usidrena kao i do sada).
        private void RasporedPolja()
        {
            const int margina = 20, razmakKolona = 24, razmakRedova = 10;
            int pocetak = (SavaForme.Postavljena(panelHeader) ? panelHeader.Bottom : 0) + 16;

            // Kontejner
            int x = margina;
            Polje(label8, txtID, x, pocetak, 110);
            int y = Polje(label9, txtKontID, x + 122, pocetak, 110) + razmakRedova;
            y = Polje(label1, txtKontejner, x, y, 232) + razmakRedova;
            int dno = Polje(label2, cbovrstakontejnera, x, y, 232);

            // Prevoz i roba
            x += 232 + razmakKolona;
            y = Polje(label10, txtVozilo, x, pocetak, 260) + razmakRedova;
            y = Polje(label12, txtRoba, x, y, 260) + razmakRedova;
            dno = System.Math.Max(dno, Polje(label3, txtVagarskaPotvrda, x, y, 260));

            // Merenje: datum, upisana tara kontejnera, pa cerada / platforma u visini polja trećeg reda
            // (forma kao poseban prozor je široka oko 980 px, pa četiri kolone moraju da stanu u tu širinu)
            x += 260 + razmakKolona;
            y = Polje(label7, dtpDatumMerenja, x, pocetak, 180) + razmakRedova;
            y = Polje(label11, txtTaraZ, x, y, 180) + razmakRedova;
            int vrhPolja = y + label7.Height + 2;
            int xChk = x;
            foreach (var chk in new[] { chkCirada, chkPlatforma })
            {
                chk.AutoSize = true;
                chk.Location = new Point(xChk, vrhPolja + (dtpDatumMerenja.Height - chk.Height) / 2);
                xChk = chk.Right + 16;
            }
            dno = System.Math.Max(dno, vrhPolja + dtpDatumMerenja.Height);

            // Težine
            x += 180 + razmakKolona;
            y = Polje(label4, txtBruto, x, pocetak, 140) + razmakRedova;
            y = Polje(label6, txtTara, x, y, 140) + razmakRedova;
            dno = System.Math.Max(dno, Polje(label5, txtNeto, x, y, 140));

            int vrhTabele = dno + 16;
            dataGridView1.SetBounds(margina, vrhTabele, ClientSize.Width - 2 * margina, ClientSize.Height - vrhTabele - margina);

            // redosled kretanja tasterom Tab kao na ekranu
            int i = 1;
            foreach (Control c in new Control[] { txtKontejner, cbovrstakontejnera, txtVozilo, txtRoba, txtVagarskaPotvrda,
                dtpDatumMerenja, txtTaraZ, chkCirada, chkPlatforma, txtBruto, txtTara, txtNeto, dataGridView1 })
                c.TabIndex = i++;
        }

        // Zaglavlja kolona rečima umesto naziva iz baze; težine poravnate desno, jedinica u zaglavlju
        private void NaziviKolona()
        {
            string[,] kolone =
            {
                { "Kamion", "Kamion" },
                { "VagarskaPotvrdaBroj", "Broj vagarske potvrde" },
                { "Bruto", "Bruto kg" },
                { "Tara", "Tara kg" },
                { "Neto", "Neto kg" },
                { "DatumMerenja", "Datum merenja" },
                { "IzvozKonacnaID", "Kont ID" },
                { "BrojKontejnera", "Broj kontejnera" },
                { "VrstaKontejnera", "Vrsta kontejnera" },
                { "Cirada", "Cerada / platforma" },
            };
            for (int i = 0; i < kolone.GetLength(0); i++)
                if (dataGridView1.Columns.Contains(kolone[i, 0]))
                    dataGridView1.Columns[kolone[i, 0]].HeaderText = kolone[i, 1];
            foreach (string tezina in new[] { "Bruto", "Tara", "Neto" })
                if (dataGridView1.Columns.Contains(tezina))
                {
                    dataGridView1.Columns[tezina].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    dataGridView1.Columns[tezina].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
        }

        // Oznaka iznad polja, 2 px razmaka; vraća dno polja
        private static int Polje(Label oznaka, Control polje, int x, int y, int sirina)
        {
            oznaka.AutoSize = true;
            oznaka.Location = new Point(x, y);
            polje.SetBounds(x, oznaka.Bottom + 2, sirina, polje.Height);
            return polje.Bottom;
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

        // Polje koje se samo prikazuje: tekst taman i čitljiv (ReadOnly) umesto sivog (Enabled = false).
        // Novo (button22_Click) ponovo isključuje ID, pa se polje odmah ponovo uključuje i ostaje samo za čitanje.
        private static void SamoZaCitanje(TextBox t)
        {
            t.ReadOnly = true;
            t.TabStop = false;
            t.Enabled = true;
            t.EnabledChanged += (s, e) =>
            {
                if (!t.Enabled && t.Parent != null && t.Parent.Enabled)
                    t.Enabled = true;
            };
        }
    }
}
