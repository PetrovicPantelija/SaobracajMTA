using System;
using System.Configuration;
using System.Net;

namespace Saobracaj
{
    // ZAJ-02 (NewMain-Nalazi.md): lozinke više nisu u kodu ni u App.config u git-u. Sekcija connectionStrings se čita iz
    // fajla Tajne.config pored programa (App.config: configSource="Tajne.config"), koji nije u repozitorijumu, a ide uz
    // instalaciju. Na svakom računaru sekcija se šifruje (Windows DPAPI, ključ računara): instalacija pokreće
    // „Saobracaj.exe /zastiti“, a program pokušava i sam pri pokretanju (bez prava upisa u folder programa samo preskoči).
    // Imena u sekciji: „Firma.<firma>“ (baza firme, Config.cs), „Mail.<nalog>“ (lozinka imejl naloga; „.2“, „.3“ kad je
    // na pojedinim mestima bila druga lozinka), i stare konekcije iz App.config (…NedraConnectionString…). Oblik: Tajne.primer.config.
    public static class Tajne
    {
        public const string Fajl = "Tajne.config";
        const string Zastita = "DataProtectionConfigurationProvider";

        // baza firme iz Tajne.config; "" ako je nema (prijava tada javlja grešku konekcije)
        public static string Konekcija(string firma)
        {
            return Vrednost("Firma." + firma);
        }

        // imejl nalog sa lozinkom iz Tajne.config (varijanta: 1 = Mail.<nalog>, 2 = Mail.<nalog>.2 …)
        public static NetworkCredential Mail(string nalog, int varijanta = 1)
        {
            string lozinka = Vrednost("Mail." + nalog + (varijanta > 1 ? "." + varijanta : ""));
            if (lozinka == "" && varijanta > 1)
                lozinka = Vrednost("Mail." + nalog);
            return new NetworkCredential(nalog, lozinka);
        }

        static string Vrednost(string ime)
        {
            try
            {
                var cs = ConfigurationManager.ConnectionStrings[ime];
                return cs == null ? "" : cs.ConnectionString ?? "";
            }
            catch (ConfigurationErrorsException)
            {
                return "";
            }
        }

        // null = sekcija se čita; inače tekst greške (npr. nema Tajne.config pored programa)
        public static string Provera()
        {
            try
            {
                var broj = ConfigurationManager.ConnectionStrings.Count;
                return null;
            }
            catch (ConfigurationErrorsException ex)
            {
                return "Podešavanja konekcija nisu pročitana (" + Fajl + " pored programa).\n\n" + ex.Message;
            }
        }

        // Šifruje sekciju connectionStrings (ako već nije). Vraća opis ishoda; ne baca izuzetak.
        public static string Zastiti()
        {
            try
            {
                var config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var sekcija = config.GetSection("connectionStrings");
                if (sekcija == null)
                    return "Sekcija connectionStrings ne postoji.";
                if (sekcija.SectionInformation.IsProtected)
                    return "Sekcija je već šifrovana.";
                sekcija.SectionInformation.ProtectSection(Zastita);
                sekcija.SectionInformation.ForceSave = true;
                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("connectionStrings");
                return "Sekcija je šifrovana.";
            }
            catch (Exception ex)
            {
                return "Sekcija nije šifrovana: " + ex.Message;
            }
        }
    }
}
