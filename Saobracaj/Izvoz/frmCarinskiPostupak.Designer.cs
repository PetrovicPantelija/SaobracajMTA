namespace Saobracaj.Izvoz
{
    partial class frmCarinskiPostupak
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(frmCarinskiPostupak));
            this.lblSpediterOdredisna = new System.Windows.Forms.Label();
            this.cboSpediterOdredisna = new System.Windows.Forms.ComboBox();
            this.lblKontaktOsobaOdredisna = new System.Windows.Forms.Label();
            this.cboOdredisnaCarinarnica = new System.Windows.Forms.ComboBox();
            this.lblOdredisnaCarinarnica = new System.Windows.Forms.Label();
            this.lblSpediterPolazna = new System.Windows.Forms.Label();
            this.cboSpediterPolazna = new System.Windows.Forms.ComboBox();
            this.lblKontaktOsobaPolazna = new System.Windows.Forms.Label();
            this.cboPolaznaCarinarnica = new System.Windows.Forms.ComboBox();
            this.label52 = new System.Windows.Forms.Label();
            this.cboCarinskiPUnutrasniTransport = new System.Windows.Forms.ComboBox();
            this.label1 = new System.Windows.Forms.Label();
            this.commandBarController1 = new Syncfusion.Windows.Forms.Tools.CommandBarController(this.components);
            this.panelHeader = new System.Windows.Forms.Panel();
            this.panel4 = new System.Windows.Forms.Panel();
            this.panel5 = new System.Windows.Forms.Panel();
            this.button21 = new System.Windows.Forms.Button();
            this.btnOdredisna = new System.Windows.Forms.Button();
            this.btnPolazna = new System.Windows.Forms.Button();
            this.txtKontaktSpeditera = new System.Windows.Forms.TextBox();
            this.txtKontaktSpediteraOdredisna = new System.Windows.Forms.TextBox();
            this.errorProvider1 = new System.Windows.Forms.ErrorProvider(this.components);
            this.bannerTextProvider1 = new Syncfusion.Windows.Forms.BannerTextProvider(this.components);
            ((System.ComponentModel.ISupportInitialize)(this.commandBarController1)).BeginInit();
            this.panelHeader.SuspendLayout();
            this.panel5.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.errorProvider1)).BeginInit();
            this.SuspendLayout();
            // 
            // lblSpediterOdredisna
            // 
            this.lblSpediterOdredisna.AutoSize = true;
            this.lblSpediterOdredisna.Location = new System.Drawing.Point(137, 357);
            this.lblSpediterOdredisna.Name = "lblSpediterOdredisna";
            this.lblSpediterOdredisna.Size = new System.Drawing.Size(58, 16);
            this.lblSpediterOdredisna.TabIndex = 600;
            this.lblSpediterOdredisna.Text = "Špediter";
            // 
            // cboSpediterOdredisna
            // 
            this.cboSpediterOdredisna.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this.cboSpediterOdredisna.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this.cboSpediterOdredisna.CausesValidation = false;
            this.cboSpediterOdredisna.FormattingEnabled = true;
            this.cboSpediterOdredisna.ItemHeight = 16;
            this.cboSpediterOdredisna.Location = new System.Drawing.Point(135, 378);
            this.cboSpediterOdredisna.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cboSpediterOdredisna.Name = "cboSpediterOdredisna";
            this.cboSpediterOdredisna.Size = new System.Drawing.Size(303, 24);
            this.cboSpediterOdredisna.TabIndex = 60;
            this.cboSpediterOdredisna.TextUpdate += new System.EventHandler(this.cbo_TextUpdate);
            // 
            // lblKontaktOsobaOdredisna
            // 
            this.lblKontaktOsobaOdredisna.AutoSize = true;
            this.lblKontaktOsobaOdredisna.Location = new System.Drawing.Point(137, 414);
            this.lblKontaktOsobaOdredisna.Name = "lblKontaktOsobaOdredisna";
            this.lblKontaktOsobaOdredisna.Size = new System.Drawing.Size(93, 16);
            this.lblKontaktOsobaOdredisna.TabIndex = 601;
            this.lblKontaktOsobaOdredisna.Text = "Kontakt osoba";
            // 
            // cboOdredisnaCarinarnica
            // 
            this.cboOdredisnaCarinarnica.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this.cboOdredisnaCarinarnica.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this.cboOdredisnaCarinarnica.CausesValidation = false;
            this.cboOdredisnaCarinarnica.FormattingEnabled = true;
            this.cboOdredisnaCarinarnica.ItemHeight = 16;
            this.cboOdredisnaCarinarnica.Location = new System.Drawing.Point(135, 321);
            this.cboOdredisnaCarinarnica.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cboOdredisnaCarinarnica.Name = "cboOdredisnaCarinarnica";
            this.cboOdredisnaCarinarnica.Size = new System.Drawing.Size(305, 24);
            this.cboOdredisnaCarinarnica.TabIndex = 50;
            this.cboOdredisnaCarinarnica.TextUpdate += new System.EventHandler(this.cbo_TextUpdate);
            // 
            // lblOdredisnaCarinarnica
            // 
            this.lblOdredisnaCarinarnica.AutoSize = true;
            this.lblOdredisnaCarinarnica.Location = new System.Drawing.Point(137, 300);
            this.lblOdredisnaCarinarnica.Name = "lblOdredisnaCarinarnica";
            this.lblOdredisnaCarinarnica.Size = new System.Drawing.Size(139, 16);
            this.lblOdredisnaCarinarnica.TabIndex = 598;
            this.lblOdredisnaCarinarnica.Text = "Odredisna carinarnica";
            // 
            // lblSpediterPolazna
            // 
            this.lblSpediterPolazna.AutoSize = true;
            this.lblSpediterPolazna.Location = new System.Drawing.Point(137, 186);
            this.lblSpediterPolazna.Name = "lblSpediterPolazna";
            this.lblSpediterPolazna.Size = new System.Drawing.Size(58, 16);
            this.lblSpediterPolazna.TabIndex = 594;
            this.lblSpediterPolazna.Text = "Špediter";
            // 
            // cboSpediterPolazna
            // 
            this.cboSpediterPolazna.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this.cboSpediterPolazna.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this.cboSpediterPolazna.CausesValidation = false;
            this.cboSpediterPolazna.FormattingEnabled = true;
            this.cboSpediterPolazna.ItemHeight = 16;
            this.cboSpediterPolazna.Location = new System.Drawing.Point(135, 207);
            this.cboSpediterPolazna.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cboSpediterPolazna.Name = "cboSpediterPolazna";
            this.cboSpediterPolazna.Size = new System.Drawing.Size(303, 24);
            this.cboSpediterPolazna.TabIndex = 30;
            this.cboSpediterPolazna.TextUpdate += new System.EventHandler(this.cbo_TextUpdate);
            // 
            // lblKontaktOsobaPolazna
            // 
            this.lblKontaktOsobaPolazna.AutoSize = true;
            this.lblKontaktOsobaPolazna.Location = new System.Drawing.Point(137, 243);
            this.lblKontaktOsobaPolazna.Name = "lblKontaktOsobaPolazna";
            this.lblKontaktOsobaPolazna.Size = new System.Drawing.Size(93, 16);
            this.lblKontaktOsobaPolazna.TabIndex = 595;
            this.lblKontaktOsobaPolazna.Text = "Kontakt osoba";
            // 
            // cboPolaznaCarinarnica
            // 
            this.cboPolaznaCarinarnica.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this.cboPolaznaCarinarnica.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this.cboPolaznaCarinarnica.CausesValidation = false;
            this.cboPolaznaCarinarnica.FormattingEnabled = true;
            this.cboPolaznaCarinarnica.ItemHeight = 16;
            this.cboPolaznaCarinarnica.Location = new System.Drawing.Point(135, 150);
            this.cboPolaznaCarinarnica.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cboPolaznaCarinarnica.Name = "cboPolaznaCarinarnica";
            this.cboPolaznaCarinarnica.Size = new System.Drawing.Size(305, 24);
            this.cboPolaznaCarinarnica.TabIndex = 20;
            this.cboPolaznaCarinarnica.TextUpdate += new System.EventHandler(this.cbo_TextUpdate);
            // 
            // label52
            // 
            this.label52.AutoSize = true;
            this.label52.Location = new System.Drawing.Point(137, 129);
            this.label52.Name = "label52";
            this.label52.Size = new System.Drawing.Size(125, 16);
            this.label52.TabIndex = 592;
            this.label52.Text = "Polazna carinarnica";
            // 
            // cboCarinskiPUnutrasniTransport
            // 
            this.cboCarinskiPUnutrasniTransport.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this.cboCarinskiPUnutrasniTransport.AutoCompleteSource = System.Windows.Forms.AutoCompleteSource.ListItems;
            this.cboCarinskiPUnutrasniTransport.CausesValidation = false;
            this.cboCarinskiPUnutrasniTransport.FormattingEnabled = true;
            this.cboCarinskiPUnutrasniTransport.ItemHeight = 16;
            this.cboCarinskiPUnutrasniTransport.Location = new System.Drawing.Point(135, 93);
            this.cboCarinskiPUnutrasniTransport.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cboCarinskiPUnutrasniTransport.Name = "cboCarinskiPUnutrasniTransport";
            this.cboCarinskiPUnutrasniTransport.Size = new System.Drawing.Size(308, 24);
            this.cboCarinskiPUnutrasniTransport.TabIndex = 10;
            this.cboCarinskiPUnutrasniTransport.TextUpdate += new System.EventHandler(this.cbo_TextUpdate);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(137, 72);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(246, 16);
            this.label1.TabIndex = 589;
            this.label1.Text = "Carinski postupak u unutrašnjem tranzitu ";
            // 
            // commandBarController1
            // 
            this.commandBarController1.HostForm = this;
            this.commandBarController1.MetroBackColor = System.Drawing.Color.White;
            this.commandBarController1.MetroColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))), ((int)(((byte)(165)))), ((int)(((byte)(220)))));
            this.commandBarController1.UseBackwardCompatiblity = false;
            // 
            // panelHeader
            // 
            this.panelHeader.AutoSize = true;
            this.panelHeader.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.panelHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(240)))), ((int)(((byte)(248)))));
            this.panelHeader.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panelHeader.Controls.Add(this.panel4);
            this.panelHeader.Controls.Add(this.panel5);
            this.panelHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelHeader.Location = new System.Drawing.Point(0, 0);
            this.panelHeader.Margin = new System.Windows.Forms.Padding(4);
            this.panelHeader.Name = "panelHeader";
            this.panelHeader.Size = new System.Drawing.Size(626, 43);
            this.panelHeader.TabIndex = 659;
            // 
            // panel4
            // 
            this.panel4.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panel4.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.panel4.Location = new System.Drawing.Point(121, 0);
            this.panel4.Margin = new System.Windows.Forms.Padding(4);
            this.panel4.Name = "panel4";
            this.panel4.Size = new System.Drawing.Size(487, 37);
            this.panel4.TabIndex = 6;
            // 
            // panel5
            // 
            this.panel5.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.panel5.Controls.Add(this.button21);
            this.panel5.Dock = System.Windows.Forms.DockStyle.Left;
            this.panel5.Location = new System.Drawing.Point(0, 0);
            this.panel5.Margin = new System.Windows.Forms.Padding(4);
            this.panel5.Name = "panel5";
            this.panel5.Size = new System.Drawing.Size(281, 41);
            this.panel5.TabIndex = 2;
            // 
            // button21
            // 
            this.button21.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("button21.BackgroundImage")));
            this.button21.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.button21.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(240)))), ((int)(((byte)(248)))));
            this.button21.FlatAppearance.BorderSize = 0;
            this.button21.FlatAppearance.MouseDownBackColor = System.Drawing.Color.White;
            this.button21.FlatAppearance.MouseOverBackColor = System.Drawing.Color.White;
            this.button21.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.button21.Location = new System.Drawing.Point(15, 4);
            this.button21.Margin = new System.Windows.Forms.Padding(4);
            this.button21.Name = "button21";
            this.button21.Size = new System.Drawing.Size(36, 33);
            this.button21.TabIndex = 14;
            this.button21.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageAboveText;
            this.button21.UseVisualStyleBackColor = true;
            this.button21.Click += new System.EventHandler(this.button21_Click);
            // 
            // btnOdredisna
            // 
            this.btnOdredisna.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(88)))), ((int)(((byte)(185)))), ((int)(((byte)(87)))));
            this.btnOdredisna.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("btnOdredisna.BackgroundImage")));
            this.btnOdredisna.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnOdredisna.FlatAppearance.BorderSize = 0;
            this.btnOdredisna.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnOdredisna.ForeColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnOdredisna.Location = new System.Drawing.Point(454, 431);
            this.btnOdredisna.Margin = new System.Windows.Forms.Padding(4);
            this.btnOdredisna.Name = "btnOdredisna";
            this.btnOdredisna.Size = new System.Drawing.Size(35, 28);
            this.btnOdredisna.TabIndex = 660;
            this.btnOdredisna.UseVisualStyleBackColor = false;
            this.btnOdredisna.Click += new System.EventHandler(this.button6_Click);
            // 
            // btnPolazna
            // 
            this.btnPolazna.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(88)))), ((int)(((byte)(185)))), ((int)(((byte)(87)))));
            this.btnPolazna.BackgroundImage = ((System.Drawing.Image)(resources.GetObject("btnPolazna.BackgroundImage")));
            this.btnPolazna.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnPolazna.FlatAppearance.BorderSize = 0;
            this.btnPolazna.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPolazna.ForeColor = System.Drawing.SystemColors.ButtonHighlight;
            this.btnPolazna.Location = new System.Drawing.Point(454, 261);
            this.btnPolazna.Margin = new System.Windows.Forms.Padding(4);
            this.btnPolazna.Name = "btnPolazna";
            this.btnPolazna.Size = new System.Drawing.Size(35, 28);
            this.btnPolazna.TabIndex = 661;
            this.btnPolazna.UseVisualStyleBackColor = false;
            this.btnPolazna.Click += new System.EventHandler(this.button1_Click);
            // 
            // txtKontaktSpeditera
            // 
            this.txtKontaktSpeditera.BackColor = System.Drawing.Color.White;
            this.txtKontaktSpeditera.ForeColor = System.Drawing.Color.Black;
            this.txtKontaktSpeditera.Location = new System.Drawing.Point(135, 264);
            this.txtKontaktSpeditera.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtKontaktSpeditera.Name = "txtKontaktSpeditera";
            this.txtKontaktSpeditera.Size = new System.Drawing.Size(303, 22);
            this.txtKontaktSpeditera.TabIndex = 40;
            // 
            // txtKontaktSpediteraOdredisna
            // 
            this.txtKontaktSpediteraOdredisna.BackColor = System.Drawing.Color.White;
            this.txtKontaktSpediteraOdredisna.ForeColor = System.Drawing.Color.Black;
            this.txtKontaktSpediteraOdredisna.Location = new System.Drawing.Point(135, 435);
            this.txtKontaktSpediteraOdredisna.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.txtKontaktSpediteraOdredisna.Name = "txtKontaktSpediteraOdredisna";
            this.txtKontaktSpediteraOdredisna.Size = new System.Drawing.Size(303, 22);
            this.txtKontaktSpediteraOdredisna.TabIndex = 70;
            // 
            // errorProvider1
            // 
            this.errorProvider1.ContainerControl = this;
            // 
            // frmCarinskiPostupak
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(626, 503);
            this.Controls.Add(this.txtKontaktSpediteraOdredisna);
            this.Controls.Add(this.txtKontaktSpeditera);
            this.Controls.Add(this.btnPolazna);
            this.Controls.Add(this.btnOdredisna);
            this.Controls.Add(this.panelHeader);
            this.Controls.Add(this.lblSpediterOdredisna);
            this.Controls.Add(this.cboSpediterOdredisna);
            this.Controls.Add(this.lblKontaktOsobaOdredisna);
            this.Controls.Add(this.cboOdredisnaCarinarnica);
            this.Controls.Add(this.lblOdredisnaCarinarnica);
            this.Controls.Add(this.lblSpediterPolazna);
            this.Controls.Add(this.cboSpediterPolazna);
            this.Controls.Add(this.lblKontaktOsobaPolazna);
            this.Controls.Add(this.cboPolaznaCarinarnica);
            this.Controls.Add(this.label52);
            this.Controls.Add(this.cboCarinskiPUnutrasniTransport);
            this.Controls.Add(this.label1);
            this.Name = "frmCarinskiPostupak";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Carinski postupak";
            this.Load += new System.EventHandler(this.frmCarinskiPostupak_Load);
            ((System.ComponentModel.ISupportInitialize)(this.commandBarController1)).EndInit();
            this.panelHeader.ResumeLayout(false);
            this.panel5.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.errorProvider1)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.Label lblSpediterOdredisna;
        private System.Windows.Forms.ComboBox cboSpediterOdredisna;
        private System.Windows.Forms.Label lblKontaktOsobaOdredisna;
        private System.Windows.Forms.ComboBox cboOdredisnaCarinarnica;
        private System.Windows.Forms.Label lblOdredisnaCarinarnica;
        private System.Windows.Forms.Label lblSpediterPolazna;
        private System.Windows.Forms.ComboBox cboSpediterPolazna;
        private System.Windows.Forms.Label lblKontaktOsobaPolazna;
        private System.Windows.Forms.ComboBox cboPolaznaCarinarnica;
        private System.Windows.Forms.Label label52;
        private System.Windows.Forms.ComboBox cboCarinskiPUnutrasniTransport;
        private System.Windows.Forms.Label label1;
        private Syncfusion.Windows.Forms.Tools.CommandBarController commandBarController1;
        private System.Windows.Forms.Panel panelHeader;
        private System.Windows.Forms.Panel panel5;
        private System.Windows.Forms.Button button21;
        private System.Windows.Forms.Button btnPolazna;
        private System.Windows.Forms.Button btnOdredisna;
        private System.Windows.Forms.TextBox txtKontaktSpeditera;
        private System.Windows.Forms.TextBox txtKontaktSpediteraOdredisna;
        private System.Windows.Forms.Panel panel4;
        private System.Windows.Forms.ErrorProvider errorProvider1;
        private Syncfusion.Windows.Forms.BannerTextProvider bannerTextProvider1;
    }
}