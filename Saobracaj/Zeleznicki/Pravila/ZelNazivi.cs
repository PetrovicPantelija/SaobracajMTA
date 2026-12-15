using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Saobracaj.Zeleznicki.Pravila
{
    // Nazivi stanica i brojevi iz Excel fajlova; zajedničko za uvoz Registra pruga i reda vožnje (trase).
    // Prenos pomoćnih funkcija iz Amtegra ZelRegistarPravila.
    public static class ZelNazivi
    {
        static readonly Dictionary<char, string> Cirilica = new Dictionary<char, string>
        {
            ['а'] = "a", ['б'] = "b", ['в'] = "v", ['г'] = "g", ['д'] = "d", ['ђ'] = "đ", ['е'] = "e", ['ж'] = "ž", ['з'] = "z", ['и'] = "i", ['ј'] = "j", ['к'] = "k", ['л'] = "l",
            ['љ'] = "lj", ['м'] = "m", ['н'] = "n", ['њ'] = "nj", ['о'] = "o", ['п'] = "p", ['р'] = "r", ['с'] = "s", ['т'] = "t", ['ћ'] = "ć", ['у'] = "u", ['ф'] = "f",
            ['х'] = "h", ['ц'] = "c", ['ч'] = "č", ['џ'] = "dž", ['ш'] = "š"
        };

        // Ćirilica -> latinica; digraf u reči velikim slovima je ceo veliki (ЉИГ -> LJIG), inače samo prvo slovo (Љиг -> Ljig).
        public static string Latinica(string tekst)
        {
            if (string.IsNullOrEmpty(tekst)) return tekst ?? "";
            var sb = new StringBuilder(tekst.Length + 4);
            for (int i = 0; i < tekst.Length; i++)
            {
                char z = tekst[i];
                string lat;
                if (!Cirilica.TryGetValue(char.ToLowerInvariant(z), out lat)) { sb.Append(z); continue; }
                if (!char.IsUpper(z)) { sb.Append(lat); continue; }
                bool celaVelika = (i + 1 < tekst.Length && char.IsUpper(tekst[i + 1])) || (i > 0 && char.IsUpper(tekst[i - 1]));
                sb.Append(celaVelika ? lat.ToUpperInvariant() : char.ToUpperInvariant(lat[0]) + lat.Substring(1));
            }
            return sb.ToString();
        }

        // Normalizovan naziv stanice (latinica bez dijakritika, bez „st.“ i „gr.“).
        public static string NormalizujStanicu(string naziv)
        {
            if (string.IsNullOrWhiteSpace(naziv)) return "";
            var sb = new StringBuilder();
            foreach (char z in Latinica(naziv).ToLowerInvariant())
            {
                switch (z)
                {
                    case 'š': sb.Append('s'); break;
                    case 'đ': sb.Append('d'); break;
                    case 'č': case 'ć': sb.Append('c'); break;
                    case 'ž': sb.Append('z'); break;
                    case '-': case '–': case '—': sb.Append(' '); break;
                    default: sb.Append(z); break;
                }
            }
            string t = Regex.Replace(sb.ToString(), @"(?<![\p{L}\p{N}])(st|gr)\.?(?![\p{L}\p{N}])", " ");
            return Regex.Replace(t, @"\s+", " ").Trim();
        }

        public static int Levenshtein(string a, string b)
        {
            var prethodni = new int[b.Length + 1];
            var tekuci = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) prethodni[j] = j;
            for (int i = 1; i <= a.Length; i++)
            {
                tekuci[0] = i;
                for (int j = 1; j <= b.Length; j++)
                    tekuci[j] = Math.Min(Math.Min(tekuci[j - 1] + 1, prethodni[j] + 1), prethodni[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                var t = prethodni; prethodni = tekuci; tekuci = t;
            }
            return prethodni[b.Length];
        }

        // Sličnost naziva: 1 isto, 0,8 jedan sadrži drugi, 0,6 do dve izmene, inače 0.
        public static double Slicnost(string a, string b)
        {
            a = NormalizujStanicu(a); b = NormalizujStanicu(b);
            if (a.Length == 0 || b.Length == 0) return 0;
            if (a == b) return 1;
            if (a.Contains(b) || b.Contains(a)) return 0.8;
            return Levenshtein(a, b) <= 2 ? 0.6 : 0;
        }

        // Decimalni zarez postaje tačka; broj sa dodatkom („361*“) se uzima bez dodatka.
        public static decimal? Dec(string s)
        {
            string t = (s ?? "").Trim().Replace(',', '.');
            if (t.Length == 0) return null;
            decimal v;
            if (decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out v)) return v;
            var m = Regex.Match(t, @"-?\d+(\.\d+)?");
            return m.Success && decimal.TryParse(m.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out v) ? v : (decimal?)null;
        }

        public static int? Ceo(string s)
        {
            decimal? d = Dec(s);
            return d.HasValue && Math.Abs(d.Value) < int.MaxValue ? (int)Math.Round(d.Value) : (int?)null;
        }

        public static string Prazno(string s) { return string.IsNullOrWhiteSpace(s) ? null : s.Trim(); }

        public static string Skrati(string s, int n) { return s != null && s.Length > n ? s.Substring(0, n) : s; }
    }
}
