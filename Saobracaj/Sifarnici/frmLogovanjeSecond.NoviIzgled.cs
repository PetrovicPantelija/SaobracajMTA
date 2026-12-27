using Saobracaj.Theme;
using Syncfusion.WinForms.Controls;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Saobracaj.Sifarnici
{
    // Nov izgled prijave na Leget+ (PLAN-LEGET-PLUS-NOVI-DIZAJN.md, faza 1; stil Sava, docs/SAVA-DESIGN.md):
    // levo znak Leget+ na plavoj pozadini, desno kartica sa korisnikom, lozinkom (sa prikazom), izborom izgleda i prijavom.
    // Kontrole iz Designer-a ostaju iste (imena i događaji), ovde se samo premeštaju i boje; prijava je u frmLogovanjeSecond.cs.
    public partial class frmLogovanjeSecond
    {
        private const int SirinaLevo = 380;
        private const int SirinaKartice = 360;
        private const int Unutra = 32;   // razmak sadržaja od ivice kartice

        private Panel _levo;
        private Panel _kartica;
        private Panel _okvirLozinke;
        private OkoLozinke _oko;
        private Image _krst;
        private ToolTip _savet;
        private List<Form> _glavniProzori;

        private void PrimeniNoviIzgled()
        {
            SuspendLayout();
            _savet = new ToolTip();
            _glavniProzori = new List<Form>();

            ClientSize = new Size(880, 540);
            BackColor = SavaTheme.Surface;
            Text = "Leget+ – Prijava";
            Icon = Properties.Resources.LegetIcon;
            ShowIcon = true;
            ShowInTaskbar = true;

            _krst = new Icon(Properties.Resources.LegetIconPNG, 64, 64).ToBitmap();
            _levo = new Panel { Dock = DockStyle.Left, Width = SirinaLevo, BackColor = SavaTheme.Primary };
            _levo.Paint += Levo_Paint;
            _levo.MouseDown += Pomeri_MouseDown;

            _kartica = new Panel { BackColor = SavaTheme.White };
            _kartica.Paint += (s, e) => ControlPaint.DrawBorder(e.Graphics, _kartica.ClientRectangle, SavaTheme.Line, ButtonBorderStyle.Solid);
            MouseDown += Pomeri_MouseDown;

            // Designer drži sve u panel1; kontrole prelaze u karticu, a panel1 i stari znak (panel2) se ne prikazuju
            panel1.Visible = false;
            panel2.Visible = false;
            int w = SirinaKartice - 2 * Unutra;
            int y = 28;

            label1.Parent = _kartica;
            label1.Text = "Prijava";
            label1.Font = SavaTheme.FormTitleFont;
            label1.ForeColor = SavaTheme.Text;
            label1.TextAlign = ContentAlignment.MiddleLeft;
            label1.AutoSize = false;
            label1.SetBounds(Unutra - 3, y, w, 32);   // klik na naslov otvara sistemsku tabelu, uz ispravnu lozinku (label1_MouseClick)
            y += 34;

            Oznaka("Izaberi korisnika i unesi lozinku.", y);
            y += 34;

            Oznaka("Korisnik", y);
            y += 20;
            cboKorisnik.Font = SavaTheme.FieldFont;
            cboKorisnik.ForeColor = SavaTheme.Text;
            cboKorisnik.BackColor = SavaTheme.White;
            cboKorisnik.FlatStyle = FlatStyle.Flat;
            int visinaPolja = Math.Max(cboKorisnik.Height + 2, 28);
            NapraviPoljeKorisnika(new Rectangle(Unutra, y, w, visinaPolja));
            cboKorisnik.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                txtPassword.Focus();
            };
            // lista korisnika se sužava dok se kuca (Pomocni/ComboPretraga); uključuje se posle punjenja liste u Load-u.
            // Slobodan unos: nepotpuno ime ostaje kako je otkucano (prijava ga odbije), a ne postaje prvi korisnik sa liste.
            Load += (s, e) => global::Saobracaj.Pomocni.ComboPretraga.Ukljuci(cboKorisnik, true);
            y += visinaPolja + 14;

            Oznaka("Lozinka", y);
            y += 20;
            NapraviPoljeLozinke(new Rectangle(Unutra, y, w, visinaPolja));
            y += visinaPolja + 14;

            y += 4;
            foreach (CheckBox izbor in new[] { checkBox1, checkBox2 })
            {
                izbor.Parent = _kartica;
                ThemeHelper.StyleCheckBox(izbor);
                izbor.AutoSize = true;
            }
            checkBox1.Location = new Point(Unutra, y);
            checkBox2.Location = new Point(Unutra + 140, y);
            y += 26 + 24;

            button1.Parent = _kartica;
            button1.Text = "Prijava";
            PrimarnoDugme(button1);
            button1.SetBounds(Unutra, y, w, 36);
            y += 36 + 28;

            _kartica.Size = new Size(SirinaKartice, y);
            int desno = ClientSize.Width - SirinaLevo;
            _kartica.Location = new Point(SirinaLevo + (desno - SirinaKartice) / 2, (ClientSize.Height - y) / 2);

            // „Zatvori“ prelazi u gornji desni ugao prozora (forma nema naslovnu traku)
            sfButton1.Parent = this;
            sfButton1.Text = "✕";
            sfButton1.AccessibleName = "Zatvori";
            DugmeZatvori(sfButton1);
            sfButton1.SetBounds(ClientSize.Width - 44, 8, 36, 30);
            _savet.SetToolTip(sfButton1, "Zatvori");

            Controls.Add(_kartica);
            Controls.Add(_levo);
            sfButton1.BringToFront();

            // redosled Tab tastera u kartici određuju okviri polja (Korisnik i Lozinka su u njima), ne sama polja
            cboKorisnik.Parent.TabIndex = 1;
            _okvirLozinke.TabIndex = 2;
            cboKorisnik.TabIndex = 1;
            txtPassword.TabIndex = 2;
            checkBox1.TabIndex = 3;
            checkBox2.TabIndex = 4;
            button1.TabIndex = 5;
            // prvi prikaz: lista je već izabrala prvog korisnika, pa fokus ide na korisnika (kucanje zamenjuje ime), da se
            // lozinka ne otkuca za tuđe ime; posle Odjave fokus ide u Lozinku (GlavniProzorZatvoren)
            Shown += (s, e) =>
            {
                cboKorisnik.Focus();
                cboKorisnik.SelectAll();
            };
            Disposed += (s, e) => { _krst.Dispose(); _savet.Dispose(); };
            ResumeLayout(true);
        }

        private Label Oznaka(string tekst, int y)
        {
            var oznaka = new Label { Text = tekst, AutoSize = true, Parent = _kartica, Location = new Point(Unutra - 2, y) };
            ThemeHelper.StyleLabel(oznaka);
            return oznaka;
        }

        // Korisnik: ravna lista nema svoju ivicu, pa je u okviru koji je crta kao kod lozinke (cijan dok je lista u fokusu)
        private void NapraviPoljeKorisnika(Rectangle mesto)
        {
            var okvir = new Panel { Parent = _kartica, Bounds = mesto, BackColor = SavaTheme.White };
            okvir.Paint += (s, e) =>
                ControlPaint.DrawBorder(e.Graphics, okvir.ClientRectangle,
                    cboKorisnik.Focused ? SavaTheme.Cyan : SavaTheme.FieldBorder, ButtonBorderStyle.Solid);
            cboKorisnik.Parent = okvir;
            cboKorisnik.SetBounds(1, (mesto.Height - cboKorisnik.Height) / 2, mesto.Width - 2, cboKorisnik.Height);
            cboKorisnik.Enter += (s, e) => okvir.Invalidate();
            cboKorisnik.Leave += (s, e) => okvir.Invalidate();
        }

        // Lozinka: polje bez ivice u okviru koji crta ivicu (cijan dok je polje u fokusu) i oko za prikaz lozinke
        private void NapraviPoljeLozinke(Rectangle mesto)
        {
            _okvirLozinke = new Panel { Parent = _kartica, Bounds = mesto, BackColor = SavaTheme.White, Cursor = Cursors.IBeam };
            _okvirLozinke.Paint += (s, e) =>
                ControlPaint.DrawBorder(e.Graphics, _okvirLozinke.ClientRectangle,
                    txtPassword.Focused ? SavaTheme.Cyan : SavaTheme.FieldBorder, ButtonBorderStyle.Solid);
            _okvirLozinke.Click += (s, e) => txtPassword.Focus();

            _oko = new OkoLozinke { Parent = _okvirLozinke, Bounds = new Rectangle(mesto.Width - 34, 1, 33, mesto.Height - 2) };
            _oko.Click += (s, e) => PrikaziLozinku(txtPassword.UseSystemPasswordChar);
            _savet.SetToolTip(_oko, "Prikaži lozinku");

            txtPassword.Parent = _okvirLozinke;
            txtPassword.BorderStyle = BorderStyle.None;
            txtPassword.Font = SavaTheme.FieldFont;
            txtPassword.ForeColor = SavaTheme.Text;
            txtPassword.BackColor = SavaTheme.White;
            txtPassword.PasswordChar = '\0';
            txtPassword.UseSystemPasswordChar = true;
            txtPassword.SetBounds(8, (mesto.Height - txtPassword.Height) / 2, mesto.Width - 8 - 36, txtPassword.Height);
            txtPassword.Enter += (s, e) => _okvirLozinke.Invalidate();
            txtPassword.Leave += (s, e) => _okvirLozinke.Invalidate();
            txtPassword.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;
                button1_Click(button1, EventArgs.Empty);
            };
        }

        private void PrikaziLozinku(bool prikazi)
        {
            txtPassword.UseSystemPasswordChar = !prikazi;
            _oko.Otvoreno = prikazi;
            string opis = prikazi ? "Sakrij lozinku" : "Prikaži lozinku";
            _oko.AccessibleName = opis;
            _savet.SetToolTip(_oko, opis);
            txtPassword.Focus();
            txtPassword.SelectionStart = txtPassword.TextLength;
        }

        // Posle uspešne prijave forma za prijavu se sakriva dok radi bar jedan otvoreni glavni prozor; kad se svi zatvore
        // (ili korisnik izabere Odjava), prijava se ponovo pokazuje, kao da je sve vreme stajala ispod. Program se i dalje
        // gasi zatvaranjem prijave (Application.Run), pa se gašenje ne menja.
        private void SakrijDokRadeProzori(List<Form> prozori)
        {
            if (prozori.Count == 0) return;
            foreach (Form prozor in prozori)
            {
                _glavniProzori.Add(prozor);
                prozor.FormClosed += GlavniProzorZatvoren;
            }
            txtPassword.Clear();
            PrikaziLozinku(false);
            Hide();
        }

        private void GlavniProzorZatvoren(object sender, FormClosedEventArgs e)
        {
            _glavniProzori.Remove((Form)sender);
            if (_glavniProzori.Count > 0 || IsDisposed) return;
            Show();
            Activate();
            txtPassword.Focus();
        }

        private void Levo_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            // gornji levi ugao: krst iz logotipa i naziv firme
            var krst = new Rectangle(28, 24, 36, 36);
            g.DrawImage(_krst, krst);
            string firma = (frmLogovanje.Firma ?? "").Trim();
            if (firma.Length > 0)
                TextRenderer.DrawText(g, firma, SavaTheme.HeaderTitleFont, new Rectangle(krst.Right + 10, krst.Top, SirinaLevo - krst.Right - 38, krst.Height),
                    Color.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            using (var znak = new Font("Segoe UI Semibold", 34f))
                TextRenderer.DrawText(g, "Leget+", znak, new Point(40, 206), Color.White, TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "Integrated Logistics Management System", SavaTheme.SubtitleFont,
                new Rectangle(48, 276, SirinaLevo - 96, 48), Color.FromArgb(225, Color.White), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }

        private static void PrimarnoDugme(SfButton b)
        {
            b.Font = SavaTheme.ButtonFontSemibold;
            b.ForeColor = SavaTheme.White;
            b.BackColor = SavaTheme.Primary;
            b.Style.BackColor = SavaTheme.Primary;
            b.Style.ForeColor = SavaTheme.White;
            b.Style.HoverBackColor = SavaTheme.PrimaryHover;
            b.Style.HoverForeColor = SavaTheme.White;
            b.Style.PressedBackColor = SavaTheme.PrimaryHover;
            b.Style.PressedForeColor = SavaTheme.White;
            b.Style.FocusedBackColor = SavaTheme.Primary;
            b.Style.FocusedForeColor = SavaTheme.White;
            b.FocusRectangleVisible = false;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
        }

        private static void DugmeZatvori(SfButton b)
        {
            b.Font = SavaTheme.ButtonFont;
            b.ForeColor = SavaTheme.Label;
            b.BackColor = SavaTheme.Surface;
            b.Style.BackColor = SavaTheme.Surface;
            b.Style.ForeColor = SavaTheme.Label;
            b.Style.HoverBackColor = SavaTheme.HoverLight;
            b.Style.HoverForeColor = SavaTheme.Text;
            b.Style.PressedBackColor = SavaTheme.HoverLight;
            b.Style.PressedForeColor = SavaTheme.Text;
            b.Style.FocusedBackColor = SavaTheme.Surface;
            b.Style.FocusedForeColor = SavaTheme.Label;
            b.FocusRectangleVisible = false;
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            b.TabStop = false;
        }

        // Forma nema naslovnu traku: pomera se prevlačenjem plavog dela ili prazne površine
        private void Pomeri_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
        }

        // Senka oko prozora bez okvira
        protected override CreateParams CreateParams
        {
            get
            {
                const int CS_DROPSHADOW = 0x20000;
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= CS_DROPSHADOW;
                return cp;
            }
        }

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        // Oko u polju za lozinku: precrtano dok je lozinka skrivena
        private sealed class OkoLozinke : Control
        {
            private bool _otvoreno;
            private bool _preko;

            public OkoLozinke()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                    | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                BackColor = SavaTheme.White;
                Cursor = Cursors.Hand;
                AccessibleRole = AccessibleRole.PushButton;
                AccessibleName = "Prikaži lozinku";
            }

            public bool Otvoreno
            {
                get { return _otvoreno; }
                set { _otvoreno = value; Invalidate(); }
            }

            protected override void OnMouseEnter(EventArgs e) { _preko = true; Invalidate(); base.OnMouseEnter(e); }
            protected override void OnMouseLeave(EventArgs e) { _preko = false; Invalidate(); base.OnMouseLeave(e); }

            protected override void OnPaint(PaintEventArgs e)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                Color boja = _preko ? SavaTheme.Text : SavaTheme.Label;
                float cx = Width / 2f, cy = Height / 2f;
                using (var olovka = new Pen(boja, 1.5f))
                using (var oblik = new GraphicsPath())
                {
                    oblik.AddBezier(cx - 9, cy, cx - 5, cy - 6, cx + 5, cy - 6, cx + 9, cy);
                    oblik.AddBezier(cx + 9, cy, cx + 5, cy + 6, cx - 5, cy + 6, cx - 9, cy);
                    g.DrawPath(olovka, oblik);
                    g.DrawEllipse(olovka, cx - 2.5f, cy - 2.5f, 5f, 5f);
                    if (!_otvoreno)
                        g.DrawLine(olovka, cx - 8, cy + 6, cx + 8, cy - 6);
                }
            }
        }
    }
}
