using Saobracaj.Theme;
using System.Windows.Forms;

namespace Saobracaj.RadniNalozi
{
    // Redizajn Sava (docs/SAVA-DESIGN.md), zajednički deo za radne naloge terminala (RN1, RN2, RN4–RN7, RN12): traka i
    // polja kao SavaForme.ZbijenaFormaSaTrakom (Novo / Sačuvaj plavo / Obriši crveno i akcije naloga u jednom redu, polja
    // 9 pt, oznake običnim slovima tik iznad polja, stranice u boji radne površine) i ujednačeni nazivi polja skladišta.
    internal static class RadniNalogSava
    {
        public static void Primeni(Form forma, Panel traka, Panel ikonice, Panel akcije, ToolStrip meni,
            Button novo, Button sacuvaj, Button obrisi, params Button[] akcijeNaloga)
        {
            SavaForme.ZbijenaFormaSaTrakom(forma, traka, ikonice, akcije, meni, novo, sacuvaj, obrisi, akcijeNaloga);
            ThemeHelper.ZameniOznake(forma, "NA SKLADISTE", "Na skladište", "Na skladiste", "Na skladište",
                "NA Polje", "Na polje", "SA Polja", "Sa polja", "NA vozno sredstvo", "Na vozno sredstvo");
        }

        // Dugme ispod polja (npr. „Dodela polja“ ispod polja Na polje): ista leva ivica, 8 px ispod, 32 px, širina po tekstu
        public static void DugmeIspod(Button dugme, Control polje)
        {
            SavaForme.RedDugmadi(polje.Left, polje.Bottom + 8, dugme);
        }
    }
}
