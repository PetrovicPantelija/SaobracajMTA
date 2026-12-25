namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): pregled otpremnica sa izveštajem, isto kao PrijemnicaPregled (Pregled.PoljeIDugme
    // u PrijemnicaPregled.Sava.cs). Dugme prikazuje izveštaj izabrane otpremnice, pa se zove „Prikaži“ (bilo „Izvezi“).
    // Poziva se na kraju konstruktora.
    public partial class OtpremnicaPregled
    {
        private void PrimeniSava()
        {
            button1.Text = "Prikaži";
            label1.Text = "Šifra";
            Pregled.PoljeIDugme(this, label1, txtSifra, button1, dataGridView1);
        }
    }
}
