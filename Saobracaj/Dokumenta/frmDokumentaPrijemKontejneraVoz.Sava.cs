namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): dokumenta prijema kontejnera vozom. Raspored u DokumentaSava (polja u dva reda,
    // Pronađi / Otvori / Sačuvaj plavo / Obriši crveno, tabela ispod). Poziva se na kraju konstruktora.
    public partial class frmDokumentaPrijemKontejneraVoz
    {
        private void PrimeniSava()
        {
            DokumentaSava.Primeni(this, toolStrip1, label4, txtSifra, label3, txtSifraVozila, label1, txtPutanja, dataGridView1,
                button4, button3, button1, button2, button4, button3);
        }
    }
}
