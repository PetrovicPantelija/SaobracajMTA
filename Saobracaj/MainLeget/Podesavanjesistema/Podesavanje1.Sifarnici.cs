using Syncfusion.WinForms.Controls;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.LegNew.Podesavanjesistema
{
    // Šifarnici Jedinice mere (MerskeEnote) i Valute: iz njih nalozi skladišta pune JM i valutu.
    // Pločice su iste kao Partneri, u trećem redu pored nje. Tekst pločice je naziv kartice u mainNoviKartice
    // (Saobracaj\MainLeget\Podesavanjesistema\Podesavanja_JM_Valute_2026_12.sql) i ne sme se menjati.
    // Ispod su pločice grupa šifarnika koji su ranije bili samo u starom meniju (SifarniciGrupa.cs,
    // Podesavanja_Sifarnici_2026_12.sql), po tri u redu; ekran se kliza kad ne stanu.
    public partial class Podesavanje1
    {
        private void DodajSifarnike()
        {
            DodajPlocicu("Jedinice mere", btnLogistikaIzvozaPM4.Left, btnLogistikaIzvozaPM3.Style.Image, () => new Saobracaj.Sifarnici.frmJediniceMere());
            DodajPlocicu("Valute", btnLogistikaIzvozaPM5.Left, btnLogistikaIzvozaPM1.Style.Image, () => new Saobracaj.Izvoz.frmValute());

            int[] kolone = { btnLogistikaIzvozaPM1.Left, btnLogistikaIzvozaPM2.Left, btnObjekti.Left };
            Image[] ikone = { btnObjekti.Style.Image, btnLogistikaIzvozaPM5.Style.Image, btnLogistikaIzvozaPM3.Style.Image };
            int korak = sfPartnerji.Top - btnLogistikaIzvozaPM3.Top;   // razmak redova iz dizajnera
            var grupe = SifarniciGrupa.Grupe;
            for (int i = 0; i < grupe.Length; i++)
            {
                var grupa = grupe[i];
                DodajPlocicu(grupa.Naziv, kolone[i % 3], ikone[i % 3], () => new SifarniciGrupa(grupa),
                    sfPartnerji.Top + korak * (1 + i / 3));
            }
            AutoScroll = true;
            AutoScrollMargin = new Size(0, 20);
        }

        private void DodajPlocicu(string kartica, int levo, Image ikona, Func<Form> forma, int? gore = null)
        {
            var b = new SfButton
            {
                AccessibleName = "Button",
                AllowWrapText = true,
                BackColor = sfPartnerji.BackColor,
                Font = sfPartnerji.Font,
                ForeColor = sfPartnerji.ForeColor,
                ImageMargin = sfPartnerji.ImageMargin,
                ImageSize = sfPartnerji.ImageSize,
                Location = new Point(levo, gore ?? sfPartnerji.Top),
                Size = sfPartnerji.Size,
                Text = kartica,
                TextImageRelation = sfPartnerji.TextImageRelation,
                UseVisualStyleBackColor = false
            };
            b.Style.BackColor = sfPartnerji.Style.BackColor;
            b.Style.ForeColor = sfPartnerji.Style.ForeColor;
            b.Style.Image = ikona;
            b.Click += (s, e) =>
            {
                var main = TopLevelControl as NewMain;
                if (main == null) return;

                main.OtvoriFormuSaPravom(b.Text, forma);
            };
            Controls.Add(b);
        }
    }
}
