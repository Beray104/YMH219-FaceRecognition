namespace FaceRecognition
{
    partial class AnaForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            ustPanel = new FlowLayoutPanel();
            kameraBaslatButton = new Button();
            kameraDurdurButton = new Button();
            goruntuSecButton = new Button();
            tanimaCheckBox = new CheckBox();
            kaydetCheckBox = new CheckBox();
            bulanikCheckBox = new CheckBox();
            resimKutusu = new PictureBox();
            sagPanel = new FlowLayoutPanel();
            sonucGrubu = new GroupBox();
            sonucLabel = new Label();
            guvenLabel = new Label();
            guvenBar = new ProgressBar();
            yuzSayisiLabel = new Label();
            egitimGrubu = new GroupBox();
            etiketLabel = new Label();
            etiketTextBox = new TextBox();
            ornekEkleButton = new Button();
            klasordenEkleButton = new Button();
            etiketlerLabel = new Label();
            etiketlerListBox = new ListBox();
            egitButton = new Button();
            klasorAcButton = new Button();
            bilgiLabel = new Label();
            statusStrip = new StatusStrip();
            durumLabel = new ToolStripStatusLabel();
            ustPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)resimKutusu).BeginInit();
            sagPanel.SuspendLayout();
            sonucGrubu.SuspendLayout();
            egitimGrubu.SuspendLayout();
            statusStrip.SuspendLayout();
            SuspendLayout();
            //
            // ustPanel
            //
            ustPanel.AutoSize = true;
            ustPanel.Controls.Add(kameraBaslatButton);
            ustPanel.Controls.Add(kameraDurdurButton);
            ustPanel.Controls.Add(goruntuSecButton);
            ustPanel.Controls.Add(tanimaCheckBox);
            ustPanel.Controls.Add(kaydetCheckBox);
            ustPanel.Controls.Add(bulanikCheckBox);
            ustPanel.Dock = DockStyle.Top;
            ustPanel.Name = "ustPanel";
            ustPanel.Padding = new Padding(6);
            //
            // kameraBaslatButton
            //
            kameraBaslatButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            kameraBaslatButton.Name = "kameraBaslatButton";
            kameraBaslatButton.Size = new Size(130, 34);
            kameraBaslatButton.Text = "📷 Kamera Başlat";
            kameraBaslatButton.Click += KameraBaslatButton_Click;
            //
            // kameraDurdurButton
            //
            kameraDurdurButton.Enabled = false;
            kameraDurdurButton.Name = "kameraDurdurButton";
            kameraDurdurButton.Size = new Size(120, 34);
            kameraDurdurButton.Text = "■ Kamera Durdur";
            kameraDurdurButton.Click += KameraDurdurButton_Click;
            //
            // goruntuSecButton
            //
            goruntuSecButton.Name = "goruntuSecButton";
            goruntuSecButton.Size = new Size(120, 34);
            goruntuSecButton.Text = "🖼 Görüntü Seç...";
            goruntuSecButton.Click += GoruntuSecButton_Click;
            //
            // tanimaCheckBox
            //
            tanimaCheckBox.AutoSize = true;
            tanimaCheckBox.Checked = true;
            tanimaCheckBox.CheckState = CheckState.Checked;
            tanimaCheckBox.Margin = new Padding(16, 12, 3, 3);
            tanimaCheckBox.Name = "tanimaCheckBox";
            tanimaCheckBox.Text = "Tanımayı uygula";
            //
            // kaydetCheckBox
            //
            kaydetCheckBox.AutoSize = true;
            kaydetCheckBox.Margin = new Padding(12, 12, 3, 3);
            kaydetCheckBox.Name = "kaydetCheckBox";
            kaydetCheckBox.Text = "Algılanan yüzleri klasöre kaydet";
            // 
            // bulanikCheckBox
            // 
            bulanikCheckBox.AutoSize = true;
            bulanikCheckBox.Checked = true;
            bulanikCheckBox.CheckState = CheckState.Checked;
            bulanikCheckBox.Margin = new Padding(12, 12, 3, 3);
            bulanikCheckBox.Name = "bulanikCheckBox";
            bulanikCheckBox.Text = "Gizlilik: yüzleri bulanıklaştır";
            //
            // resimKutusu
            //
            resimKutusu.BackColor = Color.FromArgb(30, 30, 30);
            resimKutusu.Dock = DockStyle.Fill;
            resimKutusu.Name = "resimKutusu";
            resimKutusu.SizeMode = PictureBoxSizeMode.Zoom;
            resimKutusu.TabStop = false;
            //
            // sagPanel
            //
            sagPanel.Controls.Add(sonucGrubu);
            sagPanel.Controls.Add(egitimGrubu);
            sagPanel.Controls.Add(bilgiLabel);
            sagPanel.Dock = DockStyle.Right;
            sagPanel.FlowDirection = FlowDirection.TopDown;
            sagPanel.Name = "sagPanel";
            sagPanel.Padding = new Padding(4);
            sagPanel.Size = new Size(300, 560);
            sagPanel.WrapContents = false;
            //
            // sonucGrubu
            //
            sonucGrubu.Controls.Add(sonucLabel);
            sonucGrubu.Controls.Add(guvenLabel);
            sonucGrubu.Controls.Add(guvenBar);
            sonucGrubu.Controls.Add(yuzSayisiLabel);
            sonucGrubu.Name = "sonucGrubu";
            sonucGrubu.Size = new Size(286, 150);
            sonucGrubu.Text = "Tanıma sonucu";
            //
            // sonucLabel
            //
            sonucLabel.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            sonucLabel.Location = new Point(10, 22);
            sonucLabel.Name = "sonucLabel";
            sonucLabel.Size = new Size(266, 36);
            sonucLabel.Text = "—";
            //
            // guvenLabel
            //
            guvenLabel.AutoSize = true;
            guvenLabel.Location = new Point(10, 62);
            guvenLabel.Name = "guvenLabel";
            guvenLabel.Text = "Güven: -";
            //
            // guvenBar
            //
            guvenBar.Location = new Point(10, 84);
            guvenBar.Name = "guvenBar";
            guvenBar.Size = new Size(266, 18);
            //
            // yuzSayisiLabel
            //
            yuzSayisiLabel.AutoSize = true;
            yuzSayisiLabel.Location = new Point(10, 114);
            yuzSayisiLabel.Name = "yuzSayisiLabel";
            yuzSayisiLabel.Text = "Algılanan yüz: 0";
            //
            // egitimGrubu
            //
            egitimGrubu.Controls.Add(etiketLabel);
            egitimGrubu.Controls.Add(etiketTextBox);
            egitimGrubu.Controls.Add(ornekEkleButton);
            egitimGrubu.Controls.Add(klasordenEkleButton);
            egitimGrubu.Controls.Add(etiketlerLabel);
            egitimGrubu.Controls.Add(etiketlerListBox);
            egitimGrubu.Controls.Add(egitButton);
            egitimGrubu.Controls.Add(klasorAcButton);
            egitimGrubu.Name = "egitimGrubu";
            egitimGrubu.Size = new Size(286, 304);
            egitimGrubu.Text = "Örnek veri ve eğitim";
            //
            // etiketLabel
            //
            etiketLabel.AutoSize = true;
            etiketLabel.Location = new Point(10, 24);
            etiketLabel.Name = "etiketLabel";
            etiketLabel.Text = "Etiket (kişi adı):";
            //
            // etiketTextBox
            //
            etiketTextBox.Location = new Point(10, 44);
            etiketTextBox.MaxLength = 30;
            etiketTextBox.Name = "etiketTextBox";
            etiketTextBox.Size = new Size(266, 23);
            //
            // ornekEkleButton
            //
            ornekEkleButton.Location = new Point(10, 72);
            ornekEkleButton.Name = "ornekEkleButton";
            ornekEkleButton.Size = new Size(266, 30);
            ornekEkleButton.Text = "➕ Görüntüdeki Yüzü Örnek Olarak Ekle";
            ornekEkleButton.Click += OrnekEkleButton_Click;
            // 
            // klasordenEkleButton
            // 
            klasordenEkleButton.Location = new Point(10, 106);
            klasordenEkleButton.Name = "klasordenEkleButton";
            klasordenEkleButton.Size = new Size(266, 30);
            klasordenEkleButton.Text = "📁 Klasördeki Resimlerden Örnek Ekle...";
            klasordenEkleButton.Click += KlasordenEkleButton_Click;
            //
            // etiketlerLabel
            //
            etiketlerLabel.AutoSize = true;
            etiketlerLabel.Location = new Point(10, 144);
            etiketlerLabel.Name = "etiketlerLabel";
            etiketlerLabel.Text = "Etiketler (örnek sayısı):";
            //
            // etiketlerListBox
            //
            etiketlerListBox.IntegralHeight = false;
            etiketlerListBox.Location = new Point(10, 164);
            etiketlerListBox.Name = "etiketlerListBox";
            etiketlerListBox.Size = new Size(266, 90);
            etiketlerListBox.SelectedIndexChanged += EtiketlerListBox_SelectedIndexChanged;
            //
            // egitButton
            //
            egitButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            egitButton.Location = new Point(10, 260);
            egitButton.Name = "egitButton";
            egitButton.Size = new Size(130, 32);
            egitButton.Text = "Modeli Eğit";
            egitButton.Click += EgitButton_Click;
            //
            // klasorAcButton
            //
            klasorAcButton.Location = new Point(146, 260);
            klasorAcButton.Name = "klasorAcButton";
            klasorAcButton.Size = new Size(130, 32);
            klasorAcButton.Text = "Veri Klasörünü Aç";
            klasorAcButton.Click += KlasorAcButton_Click;
            //
            // bilgiLabel
            //
            bilgiLabel.ForeColor = SystemColors.GrayText;
            bilgiLabel.Name = "bilgiLabel";
            bilgiLabel.Size = new Size(286, 90);
            bilgiLabel.Text = "Ders kapsamında yalnızca gönüllü / kendi yüz örneklerinizle kullanın. " +
                "Örnekler yalnızca bu bilgisayarda saklanır, hiçbir yere gönderilmez.";
            //
            // statusStrip
            //
            statusStrip.Items.AddRange(new ToolStripItem[] { durumLabel });
            statusStrip.Name = "statusStrip";
            //
            // durumLabel
            //
            durumLabel.Name = "durumLabel";
            durumLabel.Spring = true;
            durumLabel.Text = "Hazır";
            durumLabel.TextAlign = ContentAlignment.MiddleLeft;
            //
            // AnaForm
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1100, 660);
            Controls.Add(resimKutusu);
            Controls.Add(sagPanel);
            Controls.Add(statusStrip);
            Controls.Add(ustPanel);
            MinimumSize = new Size(900, 560);
            Name = "AnaForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Yüz Algılama ve Tanıma (OpenCV)";
            FormClosing += AnaForm_FormClosing;
            Load += AnaForm_Load;
            ustPanel.ResumeLayout(false);
            ustPanel.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)resimKutusu).EndInit();
            sagPanel.ResumeLayout(false);
            sonucGrubu.ResumeLayout(false);
            sonucGrubu.PerformLayout();
            egitimGrubu.ResumeLayout(false);
            egitimGrubu.PerformLayout();
            statusStrip.ResumeLayout(false);
            statusStrip.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private FlowLayoutPanel ustPanel;
        private Button kameraBaslatButton;
        private Button kameraDurdurButton;
        private Button goruntuSecButton;
        private CheckBox tanimaCheckBox;
        private CheckBox kaydetCheckBox;
        private CheckBox bulanikCheckBox;
        private PictureBox resimKutusu;
        private FlowLayoutPanel sagPanel;
        private GroupBox sonucGrubu;
        private Label sonucLabel;
        private Label guvenLabel;
        private ProgressBar guvenBar;
        private Label yuzSayisiLabel;
        private GroupBox egitimGrubu;
        private Label etiketLabel;
        private TextBox etiketTextBox;
        private Button ornekEkleButton;
        private Button klasordenEkleButton;
        private Label etiketlerLabel;
        private ListBox etiketlerListBox;
        private Button egitButton;
        private Button klasorAcButton;
        private Label bilgiLabel;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel durumLabel;
    }
}
