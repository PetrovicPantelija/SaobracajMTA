using Syncfusion.WinForms.Controls;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.Mapa3D
{
    // Pločica „3D mapa polja“ u menijima Carinsko i Komercijalno skladište (Operacije skladišta):
    // isti izgled kao pločica uzor (Magacinska knjiga), otvara Mapa3DFRM u glavnom prozoru.
    public static class Mapa3DDugme
    {
        public const string Tekst = "3D mapa polja";

        public static SfButton Plocica(Form meni, SfButton uzor, Point lokacija)
        {
            var btn = new SfButton
            {
                AccessibleName = "Button",
                Text = Tekst,
                Font = uzor.Font,
                ForeColor = uzor.ForeColor,
                BackColor = uzor.BackColor,
                ImageMargin = uzor.ImageMargin,
                ImageSize = uzor.ImageSize,
                Size = uzor.Size,
                Location = lokacija,
                TextImageRelation = uzor.TextImageRelation,
                UseVisualStyleBackColor = false
            };
            btn.Style.BackColor = uzor.Style.BackColor;
            btn.Style.DisabledBackColor = uzor.Style.DisabledBackColor;
            btn.Style.FocusedBackColor = uzor.Style.FocusedBackColor;
            btn.Style.FocusedForeColor = uzor.Style.FocusedForeColor;
            btn.Style.ForeColor = uzor.Style.ForeColor;
            btn.Style.Image = uzor.Style.Image;
            btn.Style.PressedBackColor = uzor.Style.PressedBackColor;
            btn.Style.PressedForeColor = uzor.Style.PressedForeColor;
            btn.Click += (s, e) =>
            {
                var main = meni.TopLevelControl as NewMain;
                if (main != null) main.OtvoriFormuBezPrava(() => new Mapa3DFRM());
                else new Mapa3DFRM().Show();
            };
            meni.Controls.Add(btn);
            meni.AutoScroll = true;   // treći red pločica: klizač ako prozor nije dovoljno visok
            return btn;
        }
    }
}
