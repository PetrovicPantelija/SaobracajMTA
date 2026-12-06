using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Saobracaj.Administracija
{
    // Tabela Podesavanja (ključ–vrednost) za celu aplikaciju: učitava se u memoriju posle prijave,
    // posle izmene na formi Podešavanja poziva se Reload(). Ključ koji ne postoji ili je prazan
    // prijavljuje se porukom "Nedostaje podešavanje ..." umesto tihe vrednosti iz koda.
    public static class Podesavanja
    {
        public class Stavka
        {
            public int ID;
            public string Grupa;
            public string Kljuc;
            public string Vrednost;      // lozinka je ovde već dešifrovana
            public string Tip;
            public string Opis;
        }

        private static Dictionary<string, Stavka> stavke = new Dictionary<string, Stavka>(StringComparer.OrdinalIgnoreCase);
        public static bool Ucitano { get; private set; }

        private static string Konekcija => Sifarnici.frmLogovanje.connectionString;

        // Poziva se posle prijave. Ako tabela još ne postoji (skripta nije puštena), program radi kao do sada.
        public static void Ucitaj()
        {
            try
            {
                PopuniPodrazumevane();
                Reload();
                Primeni();
            }
            catch (Exception)
            {
                // tabela još ne postoji ili baza nije dostupna: program radi sa vrednostima iz koda
                Ucitano = false;
            }
        }

        public static void Reload()
        {
            var nove = new Dictionary<string, Stavka>(StringComparer.OrdinalIgnoreCase);
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand("SELECT ID, Grupa, Kljuc, Vrednost, TipVrednosti, Opis FROM dbo.Podesavanja", con))
            {
                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                    while (dr.Read())
                    {
                        var s = new Stavka
                        {
                            ID = dr.GetInt32(0),
                            Grupa = dr.GetString(1),
                            Kljuc = dr.GetString(2),
                            Vrednost = dr.IsDBNull(3) ? null : dr.GetString(3),
                            Tip = dr.GetString(4).Trim().ToUpperInvariant(),
                            Opis = dr.IsDBNull(5) ? null : dr.GetString(5)
                        };
                        if (s.Tip == "PASSWORD")
                            s.Vrednost = Desifruj(s.Vrednost);
                        nove[s.Kljuc] = s;
                    }
            }
            stavke = nove;
            Ucitano = true;
        }

        public static IEnumerable<Stavka> Sve => stavke.Values;

        public static bool Postoji(string kljuc)
        {
            return stavke.TryGetValue(kljuc, out Stavka s) && !string.IsNullOrWhiteSpace(s.Vrednost);
        }

        public static string Get(string kljuc)
        {
            if (!stavke.TryGetValue(kljuc, out Stavka s) || string.IsNullOrWhiteSpace(s.Vrednost))
                throw new InvalidOperationException("Nedostaje podešavanje " + kljuc + " (Administracija > Podešavanja).");
            return s.Vrednost.Trim();
        }

        public static string Get(string kljuc, string akoNema)
        {
            return Postoji(kljuc) ? stavke[kljuc].Vrednost.Trim() : akoNema;
        }

        public static int GetInt(string kljuc)
        {
            string v = Get(kljuc);
            if (!int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n))
                throw new InvalidOperationException("Podešavanje " + kljuc + " nije ceo broj: " + v);
            return n;
        }

        public static decimal GetDecimal(string kljuc)
        {
            string v = Get(kljuc).Replace(',', '.');
            if (!decimal.TryParse(v, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal d))
                throw new InvalidOperationException("Podešavanje " + kljuc + " nije broj: " + v);
            return d;
        }

        public static bool GetBool(string kljuc)
        {
            string v = Get(kljuc).ToUpperInvariant();
            return v == "1" || v == "TRUE" || v == "DA" || v == "YES";
        }

        public static DateTime GetDate(string kljuc)
        {
            string v = Get(kljuc);
            if (DateTime.TryParse(v, CultureInfo.GetCultureInfo("sr-Latn-RS"), DateTimeStyles.None, out DateTime d)
                || DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                return d;
            throw new InvalidOperationException("Podešavanje " + kljuc + " nije datum: " + v);
        }

        // Snimanje jedne vrednosti (lozinka se šifruje); posle snimanja Reload
        public static void Set(string kljuc, string vrednost)
        {
            stavke.TryGetValue(kljuc, out Stavka s);
            string upis = s != null && s.Tip == "PASSWORD" ? Sifruj(vrednost) : vrednost;
            using (var con = new SqlConnection(Konekcija))
            using (var cmd = new SqlCommand(
                "UPDATE dbo.Podesavanja SET Vrednost = @V, NameOper = @U, DatumIzmene = GETDATE() WHERE Kljuc = @K", con))
            {
                cmd.Parameters.AddWithValue("@V", (object)upis ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@U", Korisnik());
                cmd.Parameters.AddWithValue("@K", kljuc);
                Otvori(con);
                cmd.ExecuteNonQuery();
            }
            Reload();
        }

        private static string Korisnik()
        {
            string k = (Sifarnici.frmLogovanje.user ?? "").Trim();
            return k.Length > 20 ? k.Substring(0, 20) : k;
        }

        private static void Otvori(SqlConnection con)
        {
            con.Open();
            try
            {
                using (var cmd = new SqlCommand("EXEC sp_set_session_context N'Korisnik', @k", con))
                {
                    cmd.Parameters.AddWithValue("@k", Korisnik());
                    cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException)
            {
            }
        }

        // Prazni ključevi firme i putanja Terminala se popunjavaju jednom, iz Config.cs i dosadašnjih
        // vrednosti u kodu, da ponašanje programa ostane isto dok se ne promene na formi.
        private static void PopuniPodrazumevane()
        {
            var vrednosti = new Dictionary<string, string>();
            try
            {
                CompanyConfiguration c = ConfigManager.GetCompanyConfiguration(Sifarnici.frmLogovanje.company);
                if (c != null)
                {
                    vrednosti["Firma.Naziv"] = c.Name_Value;
                    vrednosti["Firma.Adresa"] = c.Ulica_Value;
                    vrednosti["Firma.Mesto"] = c.Grad_Value;
                    vrednosti["Firma.MaticniBroj"] = c.MB_Value;
                    vrednosti["Firma.PIB"] = c.PIB;
                    if (!string.IsNullOrWhiteSpace(c.Dokumenta))
                        vrednosti["Putanje.HRResenja"] = Path.Combine(c.Dokumenta, "HR", "Resenja");
                }
            }
            catch
            {
                // nepoznata firma: podaci se unose na formi
            }
            vrednosti["Putanje.TerminalSlike"] = RNI.frmTerminalPrivremeniSlike.OsnovniFolder;
            vrednosti["Putanje.TerminalDokumenta"] = RNI.frmTerminalPrivremeniDokumenta.OsnovniFolder;
            vrednosti["Putanje.Dokumenta"] = KorenFirme();
            foreach (var kv in PodrazumevanePutanje)
                vrednosti[kv.Key] = kv.Value;
            vrednosti["Integracije.PantheonApi"] = PodrazumevaniPantheonApi;
            if (JeLeget())
            {
                // šifra carinskog skladišta i link za vozače važe samo za Leget; ostale firme ih unose same
                vrednosti["Skladiste.CarinskoSkladiste"] = PodrazumevanoCarinskoSkladisteLeget;
                vrednosti["Integracije.VozaciLink"] = PodrazumevaniVozaciLinkLeget;
            }

            using (var con = new SqlConnection(Konekcija))
            {
                Otvori(con);
                foreach (var kv in vrednosti)
                {
                    if (string.IsNullOrWhiteSpace(kv.Value))
                        continue;
                    using (var cmd = new SqlCommand(
                        "UPDATE dbo.Podesavanja SET Vrednost = @V, NameOper = 'program', DatumIzmene = GETDATE() " +
                        "WHERE Kljuc = @K AND (Vrednost IS NULL OR LTRIM(RTRIM(Vrednost)) = '')", con))
                    {
                        cmd.Parameters.AddWithValue("@V", kv.Value.Trim());
                        cmd.Parameters.AddWithValue("@K", kv.Key);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        // ------------------------------------------------------------------ firma i integracije
        // Dok ključ nije unet (ili tabela ne postoji) važi dosadašnja vrednost iz koda, ali samo za Leget.
        private const string PodrazumevanoCarinskoSkladisteLeget = "1008";
        private const string PodrazumevaniVozaciLinkLeget = "http://legetvozaci.hibint.rs/upload/";
        private const string PodrazumevaniPantheonApi = "http://192.168.129.2:3333";

        private static bool JeLeget()
        {
            return string.Equals(Sifarnici.frmLogovanje.Firma, "Leget", StringComparison.OrdinalIgnoreCase);
        }

        // Šifra carinskog skladišta firme (Leget: 1008); prazno kad nije uneta
        public static string CarinskoSkladiste()
        {
            return Get("Skladiste.CarinskoSkladiste", JeLeget() ? PodrazumevanoCarinskoSkladisteLeget : "");
        }

        // Link za upload vozača sa tokenom; null kad link za firmu nije unet
        public static string VozaciLink(string token)
        {
            string osnova = Get("Integracije.VozaciLink", JeLeget() ? PodrazumevaniVozaciLinkLeget : null);
            if (string.IsNullOrWhiteSpace(osnova))
                return null;
            return osnova.TrimEnd('/') + "/" + token;
        }

        // Puna adresa Pantheon API-ja, npr. PantheonApi("api/Subjekt/SubjektPost")
        public static string PantheonApi(string putanja)
        {
            return Get("Integracije.PantheonApi", PodrazumevaniPantheonApi).TrimEnd('/') + "/" + putanja.TrimStart('/');
        }

        // Putanje Terminala privremenog se čitaju iz tabele
        public static void Primeni()
        {
            if (Postoji("Putanje.TerminalSlike"))
                RNI.frmTerminalPrivremeniSlike.OsnovniFolder = SaKosomCrtom(Get("Putanje.TerminalSlike"));
            if (Postoji("Putanje.TerminalDokumenta"))
                RNI.frmTerminalPrivremeniDokumenta.OsnovniFolder = SaKosomCrtom(Get("Putanje.TerminalDokumenta"));
        }

        private static string SaKosomCrtom(string putanja)
        {
            return putanja.EndsWith("\\") ? putanja : putanja + "\\";
        }

        // ------------------------------------------------------------------ mrežni folderi
        // Koreni foldera za dokumenta i slike. Dok ključ nije unet (ili tabela ne postoji) važi
        // dosadašnja adresa iz koda; Putanje.Dokumenta podrazumevano uzima Dokumenta iz Config.cs.
        private static readonly Dictionary<string, string> PodrazumevanePutanje = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Putanje.DokumentaTA",         @"\\192.168.129.7\TA\" },
            { "Putanje.DokumentaKontejneri", @"\\192.168.1.6\Saobracaj\" },
            { "Putanje.SlikeUsluga",         @"\\192.168.99.10\Leget\" },
            { "Putanje.Uputstva",            @"\\192.168.99.10\Leget\Upustva\" },
            { "Putanje.UputstvaTrackModal",  @"\\192.168.100.2\mta\HELP\" },
            { "Putanje.Pregledac",           @"\\192.168.150.110\Pregledac\" },
        };

        // Koren foldera iz podešavanja, uvek sa kosom crtom na kraju
        public static string Putanja(string kljuc)
        {
            return SaKosomCrtom(Get(kljuc, PodrazumevanaPutanja(kljuc)));
        }

        private static string PodrazumevanaPutanja(string kljuc)
        {
            if (string.Equals(kljuc, "Putanje.Dokumenta", StringComparison.OrdinalIgnoreCase))
                return KorenFirme();
            if (PodrazumevanePutanje.TryGetValue(kljuc, out string p))
                return p;
            throw new ArgumentException("Nepoznat ključ putanje: " + kljuc);
        }

        private static string KorenFirme()
        {
            try
            {
                CompanyConfiguration c = ConfigManager.GetCompanyConfiguration(Sifarnici.frmLogovanje.company);
                if (c != null && !string.IsNullOrWhiteSpace(c.Dokumenta))
                    return c.Dokumenta;
            }
            catch (ArgumentException)
            {
                // nepoznata firma
            }
            return @"\\192.168.150.110\Leget\";
        }

        // ------------------------------------------------------------------ lozinke
        // AES sa ključem iz programa: lozinka nije čitljiva u bazi, a radi na svakom računaru.
        private static readonly byte[] Kljuc = Encoding.UTF8.GetBytes("SaobracajMTA#Podesavanja#2026!!!"); // 32 bajta
        private const string Prefiks = "enc:";

        public static string Sifruj(string tekst)
        {
            if (string.IsNullOrEmpty(tekst))
                return tekst;
            using (Aes aes = Aes.Create())
            {
                aes.Key = Kljuc;
                aes.GenerateIV();
                using (ICryptoTransform t = aes.CreateEncryptor())
                {
                    byte[] ulaz = Encoding.UTF8.GetBytes(tekst);
                    byte[] izlaz = t.TransformFinalBlock(ulaz, 0, ulaz.Length);
                    byte[] sve = new byte[aes.IV.Length + izlaz.Length];
                    Buffer.BlockCopy(aes.IV, 0, sve, 0, aes.IV.Length);
                    Buffer.BlockCopy(izlaz, 0, sve, aes.IV.Length, izlaz.Length);
                    return Prefiks + Convert.ToBase64String(sve);
                }
            }
        }

        public static string Desifruj(string sifrovano)
        {
            if (string.IsNullOrEmpty(sifrovano) || !sifrovano.StartsWith(Prefiks))
                return sifrovano;   // upisano ručno u bazi, nešifrovano
            try
            {
                byte[] sve = Convert.FromBase64String(sifrovano.Substring(Prefiks.Length));
                using (Aes aes = Aes.Create())
                {
                    aes.Key = Kljuc;
                    byte[] iv = new byte[16];
                    Buffer.BlockCopy(sve, 0, iv, 0, 16);
                    aes.IV = iv;
                    using (ICryptoTransform t = aes.CreateDecryptor())
                        return Encoding.UTF8.GetString(t.TransformFinalBlock(sve, 16, sve.Length - 16));
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
