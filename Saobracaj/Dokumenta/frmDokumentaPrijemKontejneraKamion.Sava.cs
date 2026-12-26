namespace Saobracaj.Dokumeta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): dokumenta prijema kontejnera kamionom. Raspored u Dokumenta.DokumentaSava (polja
    // u dva reda sa oznakom iznad, Pronađi / Otvori / Sačuvaj plavo, tabela ispod); traka dobija tekst umesto ikonica.
    // Poziva se na kraju konstruktora.
    public partial class frmDokumentaPrijemKontejneraKamion
    {
        private void PrimeniSava()
        {
            Saobracaj.Dokumenta.DokumentaSava.Primeni(this, toolStrip1, label4, txtSifra, label3, txtSifraVozila, label1, txtPutanja,
                dataGridView1, button4, null, button1, button2, button4);
        }
    }
}
