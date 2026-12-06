using System.Text;

namespace ImageClassifier
{
    public partial class Form1 : Form
    {
        private static readonly string DefaultModelPath = Path.Combine(AppContext.BaseDirectory, "Model", "model.zip");
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".bmp" };

        private readonly ImageClassifierService classifier = new ImageClassifierService();
        private readonly List<BatchResult> batchResults = new List<BatchResult>();
        private bool isBusy;   // eğitim veya toplu tahmin sürerken düğmeleri kilitlemek için

        // Üst çubuk
        private readonly Button btnTrain = new Button();
        private readonly Button btnLoadModel = new Button();
        private readonly Label lblModel = new Label();

        // Orta alan: görüntü ve tahmin
        private readonly PictureBox picture = new PictureBox();
        private readonly Button btnSelectImage = new Button();
        private readonly Label lblResult = new Label();
        private readonly Label lblConfidence = new Label();
        private readonly ListView lvScores = new ListView();

        // Alt alan: toplu tahmin ve eğitim günlüğü
        private readonly TabControl tabs = new TabControl();
        private readonly TabPage tabBatch = new TabPage("Toplu Tahmin");
        private readonly TabPage tabLog = new TabPage("Eğitim Günlüğü");
        private readonly Button btnBatch = new Button();
        private readonly Button btnSaveResults = new Button();
        private readonly ListView lvBatch = new ListView();
        private readonly TextBox txtLog = new TextBox();

        // Durum çubuğu
        private readonly StatusStrip statusStrip = new StatusStrip();
        private readonly ToolStripStatusLabel lblStatus = new ToolStripStatusLabel();

        public Form1()
        {
            InitializeComponent();
            BuildUi();
            FormClosing += Form1_FormClosing;
            TryLoadModel(DefaultModelPath, showErrors: false);   // açılışta varsayılan modeli yüklemeyi dene
            UpdateUi();
        }

        // ================= Arayüz =================

        private void BuildUi()
        {
            Text = "ML.NET Görüntü Sınıflandırma - YMH219";
            ClientSize = new Size(1050, 720);
            MinimumSize = new Size(950, 640);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10);

            // Üst çubuk: model işlemleri
            FlowLayoutPanel topBar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false, Padding = new Padding(8, 8, 8, 4) };
            SetupButton(btnTrain, "🧠 Modeli Eğit...", BtnTrain_Click);
            SetupButton(btnLoadModel, "📂 Model Yükle...", BtnLoadModel_Click);
            lblModel.AutoSize = true;
            lblModel.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            lblModel.Margin = new Padding(12, 9, 0, 0);
            topBar.Controls.AddRange(new Control[] { btnTrain, btnLoadModel, lblModel });

            // Orta alan: solda görüntü, sağda tahmin
            TableLayoutPanel main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(8, 0, 8, 0) };
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

            picture.Dock = DockStyle.Fill;
            picture.SizeMode = PictureBoxSizeMode.Zoom;
            picture.BackColor = Color.FromArgb(235, 235, 235);
            picture.BorderStyle = BorderStyle.FixedSingle;

            Panel right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0) };
            SetupButton(btnSelectImage, "🖼 Görüntü Seç ve Tahmin Et...", BtnSelectImage_Click);
            btnSelectImage.Dock = DockStyle.Top;

            lblResult.Dock = DockStyle.Top;
            lblResult.AutoSize = true;
            lblResult.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            lblResult.Padding = new Padding(0, 12, 0, 0);
            lblResult.Text = "Tahmin: -";

            lblConfidence.Dock = DockStyle.Top;
            lblConfidence.AutoSize = true;
            lblConfidence.Font = new Font("Segoe UI", 11);
            lblConfidence.Padding = new Padding(0, 2, 0, 10);

            Label lblScoresTitle = new Label { Text = "Tüm kategorilerin olasılıkları:", Dock = DockStyle.Top, AutoSize = true };

            lvScores.Dock = DockStyle.Fill;
            lvScores.View = View.Details;
            lvScores.FullRowSelect = true;
            lvScores.Columns.Add("Kategori", 120);
            lvScores.Columns.Add("Olasılık", 80);
            lvScores.Columns.Add("", 160);

            right.Controls.Add(lvScores);
            right.Controls.Add(lblScoresTitle);
            right.Controls.Add(lblConfidence);
            right.Controls.Add(lblResult);
            right.Controls.Add(btnSelectImage);

            main.Controls.Add(picture, 0, 0);
            main.Controls.Add(right, 1, 0);

            // Alt alan: sekmeler
            tabs.Dock = DockStyle.Bottom;
            tabs.Height = 230;

            FlowLayoutPanel batchButtons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false };
            SetupButton(btnBatch, "📁 Klasörü Toplu Tahmin Et...", BtnBatch_Click);
            SetupButton(btnSaveResults, "💾 Sonuçları Kaydet (.csv)...", BtnSaveResults_Click);
            batchButtons.Controls.AddRange(new Control[] { btnBatch, btnSaveResults });

            lvBatch.Dock = DockStyle.Fill;
            lvBatch.View = View.Details;
            lvBatch.FullRowSelect = true;
            lvBatch.GridLines = true;
            lvBatch.Columns.Add("Dosya", 260);
            lvBatch.Columns.Add("Tahmin", 160);
            lvBatch.Columns.Add("Güven", 90);

            tabBatch.Controls.Add(lvBatch);
            tabBatch.Controls.Add(batchButtons);

            txtLog.Dock = DockStyle.Fill;
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Font = new Font("Consolas", 9.5f);
            tabLog.Controls.Add(txtLog);

            tabs.TabPages.Add(tabBatch);
            tabs.TabPages.Add(tabLog);

            statusStrip.Items.Add(lblStatus);

            Controls.Add(main);
            Controls.Add(tabs);
            Controls.Add(topBar);
            Controls.Add(statusStrip);
            main.BringToFront();   // Fill olan kontrol en son yerleşsin
        }

        private static void SetupButton(Button button, string text, EventHandler onClick)
        {
            button.Text = text;
            button.AutoSize = true;
            button.MinimumSize = new Size(120, 36);
            button.Click += onClick;
        }

        private void UpdateUi()
        {
            btnTrain.Enabled = !isBusy;
            btnLoadModel.Enabled = !isBusy;
            btnSelectImage.Enabled = !isBusy;
            btnBatch.Enabled = !isBusy && classifier.IsLoaded;
            btnSaveResults.Enabled = !isBusy && batchResults.Count > 0;

            if (classifier.IsLoaded)
            {
                lblModel.Text = $"● Model yüklü: {classifier.ClassNames.Count} kategori ({string.Join(", ", classifier.ClassNames)})";
                lblModel.ForeColor = Color.ForestGreen;
            }
            else
            {
                lblModel.Text = "● Model yüklü değil (önce modeli eğitin ya da yükleyin)";
                lblModel.ForeColor = Color.Crimson;
            }
        }

        private void SetBusy(bool busy, string status)
        {
            isBusy = busy;
            lblStatus.Text = status;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            UpdateUi();
        }

        private void AppendLog(string line)
        {
            txtLog.AppendText(line + Environment.NewLine);
        }

        // Eğitim arka planda çalıştığı için günlük mesajlarını arayüz thread'ine aktar
        private void RunOnUi(Action action)
        {
            if (IsDisposed)
                return;

            if (InvokeRequired)
                BeginInvoke(action);
            else
                action();
        }

        // ================= Model yükleme ve eğitim =================

        private bool TryLoadModel(string modelPath, bool showErrors)
        {
            try
            {
                classifier.Load(modelPath);
                lblStatus.Text = "Model yüklendi: " + modelPath;
                return true;
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is InvalidDataException)
            {
                lblStatus.Text = "Model bulunamadı. \"Modeli Eğit\" ile yeni model oluşturun ya da \"Model Yükle\" ile bir model seçin.";
                if (showErrors)
                    MessageBox.Show(ex.Message, "Model hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                UpdateUi();
            }
        }

        private void BtnLoadModel_Click(object? sender, EventArgs e)
        {
            using OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Model Dosyası Seç";
            dialog.Filter = "ML.NET modeli (*.zip)|*.zip";

            if (dialog.ShowDialog(this) == DialogResult.OK)
                TryLoadModel(dialog.FileName, showErrors: true);
        }

        private async void BtnTrain_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog dialog = new FolderBrowserDialog();
            dialog.Description = "Veri seti klasörünü seçin (her kategori ayrı bir alt klasörde olmalı)";
            dialog.UseDescriptionForTitle = true;

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            DialogResult answer = MessageBox.Show(
                "Eğitim bilgisayarın hızına göre birkaç dakika sürebilir.\n" +
                "İlk eğitimde önceden eğitilmiş MobileNetV2 modeli internetten indirilir.\n\nDevam edilsin mi?",
                "Modeli Eğit", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
                return;

            tabs.SelectedTab = tabLog;
            txtLog.Clear();
            SetBusy(true, "Model eğitiliyor, lütfen bekleyin...");

            ImageModelTrainer trainer = new ImageModelTrainer();
            trainer.Log += line => RunOnUi(() => AppendLog(line));

            try
            {
                string folder = dialog.SelectedPath;
                TrainingResult result = await Task.Run(() => trainer.Train(folder, DefaultModelPath));   // arayüz donmasın
                classifier.Load(DefaultModelPath);

                MessageBox.Show(
                    $"Eğitim tamamlandı.\n\n" +
                    $"Kategori sayısı: {result.Classes.Length} ({string.Join(", ", result.Classes)})\n" +
                    $"Görüntü sayısı: {result.ImageCount}\n" +
                    $"Test doğruluğu: %{result.Accuracy * 100:0.0} ({result.TestImageCount} test görüntüsü)\n" +
                    $"Süre: {result.Duration:mm\\:ss}",
                    "Eğitim tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)   // ML.NET ve TensorFlow farklı türde hatalar fırlatabildiği için genel yakalıyoruz
            {
                AppendLog("HATA: " + ex.Message);
                MessageBox.Show("Model eğitilemedi:\n" + ex.Message, "Eğitim hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false, classifier.IsLoaded ? "Model hazır." : "Model eğitilemedi.");
            }
        }

        // ================= Tek görüntü tahmini =================

        private void BtnSelectImage_Click(object? sender, EventArgs e)
        {
            using OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = "Görüntü Seç";
            dialog.Filter = "Resim dosyaları|*.jpg;*.jpeg;*.png;*.bmp";

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(dialog.FileName);
                ShowImage(bytes);
            }
            catch (ArgumentException)
            {
                MessageBox.Show("Seçilen dosya geçerli bir görüntü değil.", "Geçersiz dosya",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("Dosya okunamadı:\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (!classifier.IsLoaded)
            {
                lblResult.Text = "Tahmin: -";
                lblConfidence.Text = "Model yüklü değil.";
                MessageBox.Show("Tahmin yapmak için önce modeli eğitin ya da yükleyin.", "Model yok",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                PredictionResult result = classifier.Predict(bytes);
                ShowPrediction(result);
                lblStatus.Text = "Tahmin yapıldı: " + Path.GetFileName(dialog.FileName);
            }
            catch (Exception ex)   // bozuk görüntüde model farklı hatalar fırlatabilir
            {
                MessageBox.Show("Tahmin yapılamadı:\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Dosyayı kilitlemeden PictureBox'ta gösterir
        private void ShowImage(byte[] bytes)
        {
            using MemoryStream stream = new MemoryStream(bytes);
            using Image image = Image.FromStream(stream);   // geçersiz görüntüde ArgumentException

            Image? old = picture.Image;
            picture.Image = new Bitmap(image);
            old?.Dispose();
        }

        private void ShowPrediction(PredictionResult result)
        {
            lblResult.Text = "Tahmin: " + result.Label;
            lblConfidence.Text = $"Güven skoru: %{result.Confidence * 100:0.0}";
            lblResult.ForeColor = result.Confidence >= 0.6f ? Color.ForestGreen : Color.DarkOrange;

            lvScores.BeginUpdate();
            lvScores.Items.Clear();
            foreach (ClassScore score in result.AllScores)
            {
                ListViewItem item = new ListViewItem(score.Label);
                item.SubItems.Add($"%{score.Probability * 100:0.0}");
                item.SubItems.Add(new string('█', (int)Math.Round(score.Probability * 20)));   // basit çubuk grafik
                lvScores.Items.Add(item);
            }
            lvScores.EndUpdate();
        }

        // ================= Toplu tahmin =================

        private async void BtnBatch_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog dialog = new FolderBrowserDialog();
            dialog.Description = "Tahmin edilecek görüntülerin bulunduğu klasörü seçin";
            dialog.UseDescriptionForTitle = true;

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            List<string> files = Directory.GetFiles(dialog.SelectedPath)
                .Where(f => ImageExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .OrderBy(f => f)
                .ToList();

            if (files.Count == 0)
            {
                MessageBox.Show("Seçilen klasörde görüntü dosyası bulunamadı.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            tabs.SelectedTab = tabBatch;
            batchResults.Clear();
            lvBatch.Items.Clear();
            SetBusy(true, $"{files.Count} görüntü tahmin ediliyor...");

            foreach (string file in files)
            {
                string name = Path.GetFileName(file);
                ListViewItem item = new ListViewItem(name);

                try
                {
                    byte[] bytes = await File.ReadAllBytesAsync(file);
                    PredictionResult result = await Task.Run(() => classifier.Predict(bytes));

                    batchResults.Add(new BatchResult(name, result.Label, result.Confidence));
                    item.SubItems.Add(result.Label);
                    item.SubItems.Add($"%{result.Confidence * 100:0.0}");
                }
                catch (Exception ex)   // okunamayan ya da bozuk dosya: listede hata olarak göster, devam et
                {
                    batchResults.Add(new BatchResult(name, "HATA", 0));
                    item.SubItems.Add("HATA");
                    item.SubItems.Add(ex.GetType().Name);
                    item.ForeColor = Color.Crimson;
                }

                lvBatch.Items.Add(item);
            }

            SetBusy(false, $"Toplu tahmin tamamlandı: {files.Count} görüntü.");
        }

        private void BtnSaveResults_Click(object? sender, EventArgs e)
        {
            using SaveFileDialog dialog = new SaveFileDialog();
            dialog.Title = "Tahmin Sonuçlarını Kaydet";
            dialog.Filter = "CSV dosyası (*.csv)|*.csv";
            dialog.FileName = $"tahminler_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                // Excel'de Türkçe karakterler düzgün görünsün diye UTF-8 (BOM'lu) ve ';' ayırıcı
                using StreamWriter writer = new StreamWriter(dialog.FileName, false, Encoding.UTF8);
                writer.WriteLine("Dosya;Tahmin;Guven (%)");
                foreach (BatchResult result in batchResults)
                    writer.WriteLine($"{result.FileName};{result.Label};{result.Confidence * 100:0.0}");

                MessageBox.Show("Sonuçlar kaydedildi:\n" + dialog.FileName, "Kaydedildi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show("Dosya kaydedilemedi:\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (isBusy)
            {
                MessageBox.Show("İşlem devam ediyor, lütfen bitmesini bekleyin.", "Bekleyin",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                e.Cancel = true;
                return;
            }

            classifier.Dispose();
            picture.Image?.Dispose();
        }
    }
}
