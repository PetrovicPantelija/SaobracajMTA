using Saobracaj.Theme;
using Syncfusion.WinForms.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.Zeleznicki
{
    // Ekran sa pločicama modula Železnički transport (plan-dodavanja-u-saobracajmta-newmain-2026-12-12.md, odeljak 5).
    // Svaka pločica otvara formu preko NewMain.OtvoriFormuSaPravom(tekst pločice, ...): tekst pločice je naziv
    // kartice u mainNoviKartice (bez dijakritika, Saobracaj\Zeleznicki\SQL\Zeleznicki_Meni_2026_12.sql) i ne sme se menjati.
    public class ZeleznickiKartice : Form
    {
        protected readonly FlowLayoutPanel Plocice;
        readonly Label naslov;

        public ZeleznickiKartice(string naslovEkrana)
        {
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1048, 594);
            BackColor = SavaTheme.Surface;

            naslov = new Label
            {
                Text = naslovEkrana,
                Dock = DockStyle.Top,
                Height = 96,
                Padding = new Padding(30, 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI Semibold", 24f),
                ForeColor = SavaTheme.Text
            };
            // Klizanje je na spoljnom panelu; pločice se prelamaju na širini bez trake za klizanje.
            // (FlowLayoutPanel sa AutoScroll se zaglavi u rasporedu kad se traka pojavi i nestane.)
            Povrsina = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            Plocice = new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = true,
                Location = new Point(0, 0),
                Padding = new Padding(36, 4, 16, 20)
            };
            Povrsina.Controls.Add(Plocice);
            Povrsina.Resize += (s, e) => PrilagodiSirinu();
            PrilagodiSirinu();

            Controls.Add(Povrsina);
            Controls.Add(naslov);
            Povrsina.BringToFront();   // Fill posle trake naslova (i trake na dnu u izvedenim ekranima)
        }

        protected readonly Panel Povrsina;

        private void PrilagodiSirinu()
        {
            int sirina = Math.Max(Povrsina.Width - SystemInformation.VerticalScrollBarWidth, 260);
            Plocice.MaximumSize = new Size(sirina, 0);
        }

        // Pločica koja otvara formu uz proveru prava za karticu sa istim nazivom
        protected SfButton Dodaj(string nazivKartice, Func<Form> forma)
        {
            var b = new SfButton
            {
                Text = nazivKartice,
                Size = new Size(200, 120),
                Margin = new Padding(0, 0, 20, 20),
                Font = new Font("Segoe UI", 11f),
                TextAlign = ContentAlignment.MiddleCenter
            };
            b.Style.BackColor = Color.FromArgb(32, 61, 85);
            b.Style.FocusedBackColor = Color.FromArgb(32, 61, 85);
            b.Style.HoverBackColor = Color.FromArgb(1, 115, 199);
            b.Style.PressedBackColor = Color.FromArgb(1, 115, 199);
            b.Style.ForeColor = Color.White;
            b.Style.FocusedForeColor = Color.White;
            b.Style.HoverForeColor = Color.White;
            b.Style.PressedForeColor = Color.White;
            b.Click += (s, e) =>
            {
                var main = TopLevelControl as NewMain;
                if (main == null)
                    return;
                main.OtvoriFormuSaPravom(b.Text, forma);
            };
            Plocice.Controls.Add(b);
            return b;
        }

        // Kartica čija forma još nije urađena (plan, odeljak 6: potfaze Z1-Z4)
        protected SfButton DodajUIzradi(string nazivKartice, string potfaza)
        {
            return Dodaj(nazivKartice, () => new ZeleznickiUIzradi(nazivKartice, potfaza));
        }
    }

    // Privremeni ekran za karticu čija forma još nije urađena
    public class ZeleznickiUIzradi : Form
    {
        public ZeleznickiUIzradi(string naziv, string potfaza)
        {
            Font = new Font("Segoe UI", 9f);
            BackColor = SavaTheme.Surface;
            Controls.Add(new Label
            {
                Text = naziv,
                AutoSize = true,
                Font = SavaTheme.FormTitleFont,
                ForeColor = SavaTheme.Text,
                Location = new Point(36, 28)
            });
            Controls.Add(new Label
            {
                Text = "Forma je u izradi (potfaza " + potfaza + ").",
                AutoSize = true,
                Font = SavaTheme.FieldFont,
                ForeColor = SavaTheme.Label,
                Location = new Point(38, 72)
            });
        }
    }
}
