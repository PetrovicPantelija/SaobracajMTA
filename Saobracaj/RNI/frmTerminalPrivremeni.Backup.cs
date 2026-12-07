using System;
using System.Drawing;
using System.Windows.Forms;

namespace Saobracaj.RNI
{
    // Dugme 'Backup' na traci (desno od 'Opšti izvoz'): meni sa 'Napravi backup...' i 'Učitaj backup...'.
    // Sam posao radi TerminalPrivBackup (TerminalPriv, arhiva i izveštaji brodaru u CSV fajlove i nazad).
    public partial class frmTerminalPrivremeni
    {
        private Button btnBackup;

        private void PovezBackup()
        {
            var meni = new ContextMenuStrip { Font = btnOpstiIzvoz.Font };
            meni.Items.Add("Napravi backup (CSV)...", null, (s, e) => TerminalPrivBackup.NapraviBackup(this));
            meni.Items.Add("Učitaj backup (CSV)...", null, (s, e) =>
            {
                if (TerminalPrivBackup.UcitajBackup(this))
                    OsveziPodatke();
            });

            // izgled kao ostala dugmad na traci (btnOpstiIzvoz)
            btnBackup = new Button
            {
                Name = "btnBackup",
                Text = "Backup ▾",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(2, 0, 2, 0),
                Dock = DockStyle.Left,
                Height = btnOpstiIzvoz.Height,
                FlatStyle = FlatStyle.Flat,
                Font = btnOpstiIzvoz.Font,
                ForeColor = btnOpstiIzvoz.ForeColor,
                UseVisualStyleBackColor = true,
                TextImageRelation = TextImageRelation.ImageAboveText
            };
            btnBackup.FlatAppearance.BorderColor = btnOpstiIzvoz.FlatAppearance.BorderColor;
            btnBackup.FlatAppearance.BorderSize = btnOpstiIzvoz.FlatAppearance.BorderSize;
            btnBackup.FlatAppearance.MouseDownBackColor = Color.White;
            btnBackup.FlatAppearance.MouseOverBackColor = Color.White;
            btnBackup.Click += (s, e) => meni.Show(btnBackup, new Point(0, btnBackup.Height));
            Disposed += (s, e) => meni.Dispose();

            // dugmad su usidrena levo obrnutim redom u panel2.Controls: isti indeks kao 'Opšti izvoz' stavlja dugme desno od njega
            panel2.Controls.Add(btnBackup);
            panel2.Controls.SetChildIndex(btnBackup, panel2.Controls.GetChildIndex(btnOpstiIzvoz));
        }
    }
}
