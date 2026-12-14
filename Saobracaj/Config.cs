using System;

namespace Saobracaj
{
    public class CompanyConfiguration
    {
        public string Naziv { get; set; }
        public string DB { get; set; }
        public string Dokumenta { get; set; }
        public string PIB { get; set; }
        public string Name_Value { get; set; }
        public string Ulica_Value { get; set; }
        public string Grad_Value { get; set; }
        public string PostanskiBroj_Value { get; set; }
        public string Line_Value { get; set; }
        public string CompanyID_Value { get; set; }
        public string MB_Value { get; set; }
        public string EmailSender_Value { get; set; }
        public string OsnovnoSkladiste { get; set; }
        public string OsnovnaLokacija { get; set; }
    }
    //komentar 1
    public static class ConfigManager
    {
        public static CompanyConfiguration GetCompanyConfiguration(string naziv)
        {
            switch (naziv)
            {
                case "Leget":
                    return new CompanyConfiguration
                    {
                        Naziv = "Leget",
                         DB = Tajne.Konekcija("Leget"),   // ZAJ-02: Tajne.config, Firma.Leget
                        //Dokumenta = @"\\192.168.99.10\Leget\",
                        Dokumenta = @"\\192.168.150.110\Leget\",
                        PIB = "100791711",
                        Name_Value = "RTC LUKA LEGET AD SREMSKA MITROVICA",
                        Ulica_Value = "Jarački put 10",
                        Grad_Value = "Sremska Mitrovica",
                        PostanskiBroj_Value = "22000",
                        Line_Value = "Jarački put 10,22000 Sremska Mitrovica",
                        CompanyID_Value = "RS100791711",
                        MB_Value = "08039534",
                        EmailSender_Value = "office@leget.rs",
                        OsnovnoSkladiste = "1",
                        OsnovnaLokacija = "1"

                    };
                case "TA":
                    return new CompanyConfiguration
                    {
                        Naziv = "TA",
                        DB = Tajne.Konekcija("TA"),   // ZAJ-02: Tajne.config, Firma.TA
                        Dokumenta= @"\\192.168.99.10\TA\",
                        PIB = "108430447",
                        Name_Value = "TRANSAGENT OPERATOR DOO BEOGRAD\r\n",
                        Ulica_Value = "Uzun Mirkova 3",
                        Grad_Value = "Beograd",
                        PostanskiBroj_Value = "11000",
                        Line_Value = "Uzun Mirkova 3,11000 Beograd",
                        CompanyID_Value = "RS108430447",
                        MB_Value = "20997923",
                        EmailSender_Value = "office@transagent.rs",
                        OsnovnoSkladiste= "1",
                        OsnovnaLokacija= "1"
                        
                    };

                case "TA_TEST":
                    return new CompanyConfiguration
                    {
                        Naziv = "TA",
                        DB = Tajne.Konekcija("TA_TEST"),   // ZAJ-02: Tajne.config, Firma.TA_TEST
                        Dokumenta = @"\\192.168.99.10\TA\",
                        PIB = "108430447",
                        Name_Value = "TRANSAGENT OPERATOR DOO BEOGRAD TEST\r\n",
                        Ulica_Value = "Uzun Mirkova 3",
                        Grad_Value = "Beograd",
                        PostanskiBroj_Value = "11000",
                        Line_Value = "Uzun Mirkova 3,11000 Beograd",
                        CompanyID_Value = "RS108430447",
                        MB_Value = "20997923",
                        EmailSender_Value = "office@transagent.rs",
                        OsnovnoSkladiste = "1",
                        OsnovnaLokacija = "1"

                    };

                case "DPT":
                    return new CompanyConfiguration
                    {
                        Naziv = "DPT",
                        DB = Tajne.Konekcija("DPT"),   // ZAJ-02: Tajne.config, Firma.DPT
                        Dokumenta = @"\\192.168.129.7\TA\",
                        PIB = "111824604",
                        Name_Value = "Dry Port Terminals doo, Beograd\r\n",
                        Ulica_Value = "Kamenogorska 10 sprat 1, stan 3",
                        Grad_Value = "Beograd",
                        PostanskiBroj_Value = "11000",
                        Line_Value = "Kamenogorska 10 sprat 1, stan 3",
                        CompanyID_Value = "RS111824604",
                        MB_Value = "21547042",
                        EmailSender_Value = "office@dpterminals.rs",
                        OsnovnoSkladiste = "9",
                        OsnovnaLokacija = "1044"
                        //

                    };
                case "VSD":
                    return new CompanyConfiguration
                    {
                        Naziv = "VSD",
                        DB = Tajne.Konekcija("VSD"),   // ZAJ-02: Tajne.config, Firma.VSD
                        //Dokumenta = @"\\192.168.99.10\Leget\",
                        Dokumenta = @"\\192.168.150.110\Leget\",
                        PIB = "100791711",
                        Name_Value = "RTC LUKA LEGET AD SREMSKA MITROVICA",
                        Ulica_Value = "Jarački put 10",
                        Grad_Value = "Sremska Mitrovica",
                        PostanskiBroj_Value = "22000",
                        Line_Value = "Jarački put 10,22000 Sremska Mitrovica",
                        CompanyID_Value = "RS100791711",
                        MB_Value = "08039534",
                        EmailSender_Value = "office@leget.rs",
                        OsnovnoSkladiste = "1",
                        OsnovnaLokacija = "1"
                        //

                    };
                case "KP":
                    return new CompanyConfiguration
                    {
                        Naziv = "KP",
                        DB = Tajne.Konekcija("KP"),   // ZAJ-02: Tajne.config, Firma.KP

                        Dokumenta = @"\\192.168.99.10\Leget\",
                        PIB = "100791711",
                        Name_Value = "RTC LUKA LEGET AD SREMSKA MITROVICA",
                        Ulica_Value = "Jarački put 10",
                        Grad_Value = "Sremska Mitrovica",
                        PostanskiBroj_Value = "22000",
                        Line_Value = "Jarački put 10,22000 Sremska Mitrovica",
                        CompanyID_Value = "RS100791711",
                        MB_Value = "08039534",
                        EmailSender_Value = "office@leget.rs"
                    };
                default:
                    throw new ArgumentException("Company configuration not found");
            }
        }
    }
}
