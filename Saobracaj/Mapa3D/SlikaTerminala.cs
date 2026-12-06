using System;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace Saobracaj.Mapa3D
{
    // Slika plana terminala (TerminalSlika.png) za 2D i 3D mapu. Program ne zavisi od fajla pored .exe:
    //   1. TerminalSlika.png pored programa, ako postoji (kao do sada; firma može imati svoju sliku);
    //   2. slika plana SM-TERMINAL iz baze (Mapa3DPlan.Pozadina, upisuje je „Početni uvoz“ 3D mape);
    //   3. slika ugrađena u program (Mapa3D\TerminalSlika.png kao EmbeddedResource).
    public static class SlikaTerminala
    {
        public const string Fajl = "TerminalSlika.png";
        const string Resurs = "Saobracaj.Mapa3D.TerminalSlika.png";

        // slika za 2D mapu; null samo ako nijedan izvor ne postoji
        public static Bitmap Ucitaj()
        {
            string putanja = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Fajl);
            if (File.Exists(putanja))
                return new Bitmap(putanja);

            byte[] slika = IzBaze() ?? Ugradjena();
            if (slika == null) return null;
            // Bitmap traži otvoren tok dok postoji; kopija ga oslobađa
            using (var ms = new MemoryStream(slika))
            using (var img = Image.FromStream(ms))
                return new Bitmap(img);
        }

        // slika ugrađena u program (PNG), za početni uvoz i plan bez slike u bazi
        public static byte[] Ugradjena()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Resurs))
            {
                if (s == null) return null;
                using (var ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        // Mapa3DPlan.Pozadina glavnog plana terminala; null ako skripta Mapa3D nije puštena ili slike nema
        static byte[] IzBaze()
        {
            try
            {
                return Mapa3DPodaci.Skalar(@"
                    IF OBJECT_ID('dbo.Mapa3DPlan', 'U') IS NOT NULL
                        SELECT Pozadina FROM dbo.Mapa3DPlan WHERE Oznaka = @o AND Pozadina IS NOT NULL",
                    new SqlParameter("@o", Mapa3DUvoz.OznakaPlana)) as byte[];
            }
            catch (SqlException)
            {
                return null;
            }
        }
    }
}
