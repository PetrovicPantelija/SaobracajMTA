namespace Saobracaj.Dokumenta
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): dokumenta otpreme kontejnera. Raspored u DokumentaSava (polja u dva reda,
    // Pronađi / Otvori / Sačuvaj plavo / Obriši crveno, tabela ispod); „Brisanje“ je „Obriši“. Poziva se na kraju konstruktora.
    public partial class frmDokumentaOtpremaKontejnera
    {
        private void PrimeniSava()
        {
            DokumentaSava.Primeni(this, toolStrip1, label4, txtSifra, label3, txtSifraVozila, label1, txtPutanja, dataGridView1,
                button4, button3, button1, button2, button4, button3);
        }
    }
}
