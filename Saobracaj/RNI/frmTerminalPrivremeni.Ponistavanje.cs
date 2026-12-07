using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Poništi poslednju izmenu: za zapis koji je još u terminalu, isto što 'Vrati iz arhive' radi za arhivirani zapis, ali samo za
    // poslednju izmenu (procedura PonistiIzmenuTerminalPriv, skripta TerminalPriv_PonistiIzmenu_2026_12.sql). Polja se vraćaju na
    // vrednost pre izmene, iz izveštaja brodaru brišu se pokreti koje je ona upisala, a iz loga ona sama. Sledeći klik poništava
    // izmenu pre toga. Dugme je u prozoru 'Pregled log' otvorenom iz terminala (traka ove forme je puna); log iz arhive ga nema.
    public partial class frmTerminalPrivremeni
    {
        private const string FormatProvere = "dd.MM.yyyy HH:mm";

        // vlasnik = prozor loga, iznad koga se prikazuju poruke. Vraća true ako je izmena poništena (grid je tada osvežen).
        private bool PonistiPoslednjuIzmenu(int id, string kontejner, IWin32Window vlasnik)
        {
            const string naslov = "Poništi poslednju izmenu";

            // grid i polja ispod grida se posle poništavanja čitaju iz baze
            if (PoljaSuIzmenjena())
            {
                MessageBox.Show(vlasnik, "Polja ispod tabele su izmenjena, a nisu sačuvana. Sačuvajte ih ili osvežite podatke pre poništavanja.",
                    naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (!PotvrdiOsvezavanje())
                return false;

            var ins = new insertTerminalPriv();
            DataSet provera;
            try
            {
                provera = ins.ProveriPonistavanjeIzmene(id);
            }
            catch (Exception ex)
            {
                string poruka = ex.Message.Contains("PonistiIzmenuTerminalPriv")
                    ? "Procedura PonistiIzmenuTerminalPriv ne postoji u bazi. Na bazi treba pustiti skriptu TerminalPriv_PonistiIzmenu_2026_12.sql."
                    : ex.Message;
                MessageBox.Show(vlasnik, poruka, naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            DataRow stanje = provera.Tables[0].Rows[0];
            DataTable pokreti = provera.Tables[1];
            DataTable promene = provera.Tables[2];

            if (stanje["LogID"] == DBNull.Value)
            {
                MessageBox.Show(vlasnik, "Kontejner " + kontejner + " (ID " + id + ") nema izmenu koja može da se poništi: posle unosa ili vraćanja iz arhive nije menjan.",
                    naslov, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (Convert.ToBoolean(stanje["Neprocitano"]))
            {
                MessageBox.Show(vlasnik, "Poslednja izmena kontejnera " + kontejner + " (ID " + id + ") ne može da se pročita iz loga, pa se ne poništava.",
                    naslov, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            bool poslat = pokreti.Rows.Cast<DataRow>().Any(p => Convert.ToBoolean(p["Poslat"]));

            var pitanje = new StringBuilder();
            pitanje.AppendLine("Poništiti poslednju izmenu kontejnera " + kontejner + " (ID " + id + ")?");
            pitanje.AppendLine();
            pitanje.AppendLine("Izmena od " + Convert.ToDateTime(stanje["DatumIzmene"]).ToString(FormatProvere)
                + (stanje["Racunar"] == DBNull.Value ? "" : " (računar " + stanje["Racunar"] + ")")
                + ". Polja se vraćaju na vrednost pre izmene:");

            foreach (DataRow d in promene.Rows)
            {
                bool jeDatum = Convert.ToBoolean(d["JeDatum"]);
                pitanje.AppendLine("- " + d["Polje"] + ": " + VrednostProvere(d["Sada"], jeDatum) + " → " + VrednostProvere(d["Postaje"], jeDatum));
            }
            if (promene.Rows.Count == 0)
                pitanje.AppendLine("- polja već imaju vrednost pre izmene.");

            if (pokreti.Rows.Count == 0)
                pitanje.AppendLine("- Izmena nije upisala pokret u izveštaj brodaru, pa se izveštaji brodaru ne menjaju.");
            foreach (DataRow p in pokreti.Rows)
            {
                pitanje.Append("- Iz izveštaja brodaru " + p["Izvestaj"] + " briše se pokret " + p["Pokret"] + " " + p["DatumPokreta"]
                    + " (upisao ga je " + p["Polje"] + ").");
                if (Convert.ToBoolean(p["Poslat"]))
                    pitanje.Append(" Pokret je već poslat brodaru"
                        + (p["DatumIzvoza"] == DBNull.Value ? "" : " " + Convert.ToDateTime(p["DatumIzvoza"]).ToString(FormatProvere))
                        + "; brodaru treba javiti.");
                pitanje.AppendLine();
            }
            pitanje.AppendLine("- Izmena se briše iz loga; red PONIŠTENO u logu beleži šta je vraćeno.");

            if (MessageBox.Show(vlasnik, pitanje.ToString(), naslov, MessageBoxButtons.YesNo,
                poslat ? MessageBoxIcon.Warning : MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return false;

            try
            {
                ins.PonistiIzmenu(id);
            }
            catch (Exception ex)
            {
                MessageBox.Show(vlasnik, ex.Message, naslov, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            // filteri ostaju (kao posle svakog čuvanja); polja prikazuju vraćene vrednosti
            OsveziPodatke();
            return true;
        }

        // Vrednost iz provere: datum je tekst stilom 120 (2026-11-23 12:51:00), prazno je NULL
        private static string VrednostProvere(object vrednost, bool jeDatum)
        {
            if (vrednost == null || vrednost == DBNull.Value)
                return "(prazno)";

            string tekst = Convert.ToString(vrednost);
            DateTime datum;
            if (jeDatum && DateTime.TryParseExact(tekst, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out datum))
                return datum.ToString(FormatProvere);
            return tekst.Length == 0 ? "\"\"" : tekst;
        }
    }
}
