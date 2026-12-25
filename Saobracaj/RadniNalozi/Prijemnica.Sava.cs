using Saobracaj.Theme;
using System.Windows.Forms;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md): prijemnica pretovara. Raspored polja i logika ostaju isti; traka od 52 px sa
    // dugmetom Sačuvaj (plavo, tekst umesto ikonice) i ostalim dugmadima u jednom redu; fontovi 9 pt (forma je zbijena,
    // kao Prijemnica skladišta); oznake običnim slovima, tik iznad polja; panel za izbor iz narudžbina je bela kartica.
    // Poziva se na kraju konstruktora, posle ChangeTextBox.
    public partial class Prijemnica
    {
        private void PrimeniSava()
        {
            SavaForme.DugmeSaTekstom(button22, "Sačuvaj", "primary");

            ThemeHelper.ApplyZbijeno(this);
            ThemeHelper.OznakeNormalnimSlovima(this);    // SERISKI BROJ, PROMET ID (panel serijskih brojeva)
            SavaForme.DugmadNormalnimSlovima(this);     // SNIMI, IZBRISI, POTVRDA PRETOVARA... (skrivena dugmad)
            SavaForme.OznakeAutoSize(this);
            ThemeHelper.OznakeIznadPolja(this);

            // oznake polja Polje, Lokacija, Partner i Mesto troška bile su u Designer-u sakrivene, pa su ostale firme videle
            // polja bez oznake; oznaka se sada vidi kad i polje (za Leget konstruktor sakriva polja, pa i oznake ostaju skrivene)
            label2.Text = "Mesto troška";
            Oznaka(label1, cbo_Skladiste);
            Oznaka(label4, cbo_Lokacija);
            Oznaka(label3, cbo_Partner);
            Oznaka(label2, cbo_MestoTroska);

            SavaForme.TrakaURed(panelHeader, panel3, button22, button23, button6);
            panel4.Visible = false;   // prazan posle premeštanja Sačuvaj u traku

            ThemeHelper.Kartica(panel1);   // izbor iz narudžbina (prikazuje se preko forme)
            SavaForme.RedDugmadi(btn_Izaberi.Left, 3, btn_Izaberi, button2);   // 32 px, iznad tabela (počinju na 38)
        }

        // Oznaka se vidi kad i polje, iznad njega: ista leva ivica, 2 px iznad gornje ivice polja
        private static void Oznaka(Label oznaka, Control polje)
        {
            oznaka.Visible = SavaForme.Postavljena(polje);
            oznaka.AutoSize = true;
            oznaka.Left = polje.Left;
            oznaka.Top = polje.Top - oznaka.Height - 2;
        }
    }
}
