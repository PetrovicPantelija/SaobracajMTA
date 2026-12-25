using Saobracaj.Theme;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): otpremnica pretovara. Raspored polja i logika ostaju isti; traka od 52 px sa
    // dugmetom Sačuvaj (plavo, tekst umesto ikonice), ostalim dugmadima i poljem „Novi kontejner“ u jednom redu; fontovi
    // 9 pt (forma je zbijena, kao Otpremnica skladišta); oznake običnim slovima, tik iznad polja; panel za izbor iz
    // porudžbina je bela kartica. Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class Otpremnica
    {
        private void PrimeniSava()
        {
            SavaForme.DugmeSaTekstom(button22, "Sačuvaj", "primary");
            btnDodeli.Text = "Dodaj u otpremnicu";   // bilo „^ ^ ^ ^“: izabrane stavke prijemnica dodaje u stavke otpremnice

            ThemeHelper.ApplyZbijeno(this);
            ThemeHelper.ZameniOznake(this, "Skladiste", "Skladište", "Mesto troska", "Mesto troška");
            btn_Povuci.Text = "Povuci iz porudžbina";
            SavaForme.DugmadNormalnimSlovima(this);     // OTPREMNICE PREGLED (skriveno dugme)
            SavaForme.OznakeAutoSize(this);
            ThemeHelper.OznakeIznadPolja(this);

            // traka: Sačuvaj, Otpremnice pregled, Dodeli kontejner, pa polje novog kontejnera koje to dugme koristi
            SavaForme.TrakaURed(panelHeader, panel3, button22, button23, button5, label12, txtNoviKontejner);
            panel4.Visible = false;   // prazan posle premeštanja Sačuvaj u traku
            label12.Left += 16;
            txtNoviKontejner.Left = label12.Right + 8;
            panel3.Width = txtNoviKontejner.Right + 8;

            SavaForme.RedDugmadi(dataGridView4.Left, 5, btnDodeli);   // iznad tabele prijemnica (počinje na 43)

            ThemeHelper.Kartica(panel1);   // izbor iz porudžbina (prikazuje se preko forme)
            SavaForme.RedDugmadi(btn_Izaberi.Left, 14, btn_Izaberi, button2);   // 32 px, iznad tabela (počinju na 54)
        }
    }
}
