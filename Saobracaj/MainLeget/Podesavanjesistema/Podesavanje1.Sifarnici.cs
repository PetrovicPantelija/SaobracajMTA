using Syncfusion.WinForms.Controls;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.MainLeget.LegNew.Podesavanjesistema
{
    // Šifarnici Jedinice mere (MerskeEnote) i Valute: iz njih nalozi skladišta pune JM i valutu.
    // Pločice su iste kao Partneri, u trećem redu pored nje. Tekst pločice je naziv kartice u mainNoviKartice
    // (Saobracaj\MainLeget\Podesavanjesistema\Podesavanja_JM_Valute_2026_12.sql) i ne sme se menjati.
    public partial class Podesavanje1
    {
        private void DodajSifarnike()
        {
            DodajPlocicu("Jedinice mere", btnLogistikaIzvozaPM4.Left, btnLogistikaIzvozaPM3.Style.Image, () => new Saobracaj.Sifarnici.frmJediniceMere());
            DodajPlocicu("Valute", btnLogistikaIzvozaPM5.Left, btnLogistikaIzvozaPM1.Style.Image, () => new Saobracaj.Izvoz.frmValute());
        }

        private void DodajPlocicu(string kartica, int levo, Image ikona, Func<Form> forma)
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
                Location = new Point(levo, sfPartnerji.Top),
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
