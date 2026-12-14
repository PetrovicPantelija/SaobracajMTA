using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Forms;

namespace Saobracaj.Skladista_main.Dokumenta
{
    // Faza 4 specifikacije „Skladište – 3D mapa polja“: „Prikaži na mapi“ otvara 3D mapu sa istaknutim paletama
    // rezervisanim za ovaj nalog otpreme i spiskom po polju za rukovaoca. Mapa samo čita stanje.
    // Dugme postoji samo uz izlaz po paletama (Otprema.Palete.cs) i 3D mapu (Mapa3D_2026_12.sql).
    public partial class Otprema
    {
        Button btnPrikaziNaMapi;

        private void PodesiPrikazNaMapi()
        {
            bool ima3D;
            try { ima3D = Mapa3D.Mapa3DPodaci.Postoji(); }
            catch { ima3D = false; }
            if (!ima3D || btnIzborPaleta == null) return;

            btnPrikaziNaMapi = new Button
            {
                Text = "PRIKAŽI NA MAPI",
                Location = new System.Drawing.Point(btnIzborPaleta.Right + 32, btnIzborPaleta.Top),
                Size = btnIzborPaleta.Size,
                Font = btnIzborPaleta.Font,
                FlatStyle = btnIzborPaleta.FlatStyle,
                BackColor = btnIzborPaleta.BackColor,
                ForeColor = btnIzborPaleta.ForeColor,
                UseVisualStyleBackColor = btnIzborPaleta.UseVisualStyleBackColor,
                Anchor = btnIzborPaleta.Anchor
            };
            btnPrikaziNaMapi.Click += (s, e) => PrikaziNaMapi();
            Controls.Add(btnPrikaziNaMapi);
            btnPrikaziNaMapi.BringToFront();
        }

        private void PrikaziNaMapi()
        {
            int rn = RNOtpreme();
            if (rn == 0)
            {
                MessageBox.Show("Prvo snimite nalog otpreme i izaberite palete.");
                return;
            }
            var palete = new List<int>();
            var polja = new List<int>();
            try
            {
                using (var conn = new SqlConnection(connection))
                using (var cmd = new SqlCommand(@"
                    SELECT DISTINCT x.IDPalete, p.IDSkladista
                    FROM dbo.RNCarinskoPaletaIzlaz x
                    JOIN dbo.RNCarinskoPaleta p ON p.ID = x.IDPalete
                    WHERE x.RN = @RN AND x.Status = 1", conn))
                {
                    cmd.Parameters.AddWithValue("@RN", rn);
                    conn.Open();
                    using (var dr = cmd.ExecuteReader())
                        while (dr.Read())
                        {
                            palete.Add(dr.GetInt32(0));
                            if (!dr.IsDBNull(1)) polja.Add(dr.GetInt32(1));
                        }
                }
                if (palete.Count == 0)
                {
                    MessageBox.Show("Nalog nema rezervisanih paleta (IZBOR PALETA).");
                    return;
                }
                if (polja.Count == 0)
                {
                    MessageBox.Show("Rezervisane palete nemaju dodeljeno polje.");
                    return;
                }
                var mapa = Mapa3D.Mapa3DFRM.ZaPalete(palete, polja, "Rezervisane palete naloga " + rn);
                var main = TopLevelControl as NewMain;
                if (main != null)
                    main.OtvoriFormuBezPrava(() => mapa);
                else
                    mapa.Show();
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Mapa nije otvorena:\n" + ex.Message);
            }
        }
    }
}
