using System;
using System.Configuration;
using System.Reflection;

namespace Saobracaj.Sifarnici
{
    // ZAJ-01 (NewMain-Nalazi.md): stare forme (TrackModal i druge, oko 400 mesta) i tipizovani DataSet-ovi čitaju bazu iz
    // App.config (…NedraConnectionString, …TESTIRANJEConnectionString), a tamo je baza Legeta. Za firmu izabranu jednim .txt
    // fajlom te konekcije su ostajale na Legetu, pa su otprema, manipulacije i putni nalozi drugih firmi pisali u bazu Legeta.
    // Kad se izabere firma (frmLogovanje.connectionString), ove konekcije se u memoriji preusmeravaju na njenu bazu.
    // App.config na disku se ne menja.
    internal static class KonekcijaFirme
    {
        // konekcije koje predstavljaju „glavnu bazu“; posebne baze (Perftech, VSD, Krstenice, webs) se ne diraju
        static readonly string[] Konekcije =
        {
            "WindowsFormsApplication1.Properties.Settings.NedraConnectionString",
            "WindowsFormsApplication1.Properties.Settings.TestiranjeConnectionString",
            "Saobracaj.Properties.Settings.NedraConnectionString",
            "Saobracaj.Properties.Settings.TESTIRANJEConnectionString",
            "WindowsFormsApplication3.Properties.Settings.TESTIRANJEConnectionString"
        };

        public static void Preusmeri(string konekcija)
        {
            if (string.IsNullOrWhiteSpace(konekcija))
                return;
            try
            {
                var kolekcija = ConfigurationManager.ConnectionStrings;
                var ro = typeof(ConfigurationElementCollection).GetField("bReadOnly", BindingFlags.Instance | BindingFlags.NonPublic);
                var roElement = typeof(ConfigurationElement).GetField("_bReadOnly", BindingFlags.Instance | BindingFlags.NonPublic);
                ro?.SetValue(kolekcija, false);
                foreach (string ime in Konekcije)
                {
                    var cs = kolekcija[ime];
                    if (cs == null)
                        continue;
                    roElement?.SetValue(cs, false);
                    cs.ConnectionString = konekcija;
                }
            }
            catch (Exception)
            {
                // bez preusmeravanja stare forme rade kao ranije (App.config)
            }

            // tipizovani DataSet-ovi (TableAdapter) čitaju Properties.Settings
            try
            {
                Properties.Settings.Default["NedraConnectionString"] = konekcija;
                Properties.Settings.Default["TESTIRANJEConnectionString"] = konekcija;
            }
            catch (Exception)
            {
            }
        }
    }
}
