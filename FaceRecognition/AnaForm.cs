using System.Diagnostics;
using FaceRecognition.Goruntu;
using OpenCvSharp;
using OpenCvSharp.Extensions;

namespace FaceRecognition
{
    public partial class AnaForm : Form
    {
        private static readonly string UygulamaVeriKlasoru = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "YMH219-FaceRecognition");

        private YuzAlgilayici? _algilayici;
        private readonly YuzTanima _tanima = new(Path.Combine(UygulamaVeriKlasoru, "VeriSeti"));
        private readonly Kamera _kamera = new();

        /// <summary>Örnek eklemek için son işlenen kare (kamera veya dosya) ve içindeki yüzler.</summary>
        private Mat? _sonKare;
        private Rect[] _sonYuzler = Array.Empty<Rect>();
        private readonly object _kareKilidi = new();

        private DateTime _sonKayitZamani = DateTime.MinValue;
        private int _kareIsleniyor; // 0 = boşta, 1 = işleniyor (kare atlamak için)

        public AnaForm()
        {
            InitializeComponent();
        }

        private void AnaForm_Load(object? sender, EventArgs e)
        {
            string modelYolu = Path.Combine(AppContext.BaseDirectory, "Modeller", YuzAlgilayici.VarsayilanModelDosyasi);
            try
            {
                _algilayici = new YuzAlgilayici(modelYolu);
            }
            catch (YuzUygulamaException ex)
            {
                MessageBox.Show(ex.Message, "Model Dosyası Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
                kameraBaslatButton.Enabled = goruntuSecButton.Enabled = false;
                DurumYaz("Yüz algılama modeli yüklenemedi.");
            }

            _kamera.KareGeldi += Kamera_KareGeldi;
            _kamera.Hata += mesaj => Arayuzde(() =>
            {
                KameraDurdur();
                MessageBox.Show(mesaj, "Kamera Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            });

            EtiketleriYenile();
            // Daha önce en az iki kişi için örnek eklendiyse model açılışta eğitilir.
            if (_tanima.OrnekSayilari().Count(x => x.Value > 0) >= 2)
                ModeliEgit(sessiz: true);
        }

        private void AnaForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            _kamera.Dispose();
            _algilayici?.Dispose();
            _tanima.Dispose();
            lock (_kareKilidi) _sonKare?.Dispose();
        }

        // ------------------------------------------------------------------
        // Kamera ve görüntü kaynağı
        // ------------------------------------------------------------------

        private void KameraBaslatButton_Click(object? sender, EventArgs e)
        {
            try
            {
                _kamera.Baslat();
            }
            catch (YuzUygulamaException ex)
            {
                MessageBox.Show(ex.Message, "Kamera Açılamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            kameraBaslatButton.Enabled = false;
            kameraDurdurButton.Enabled = true;
            goruntuSecButton.Enabled = false;
            DurumYaz("Kamera çalışıyor.");
        }

        private void KameraDurdurButton_Click(object? sender, EventArgs e) => KameraDurdur();

        private void KameraDurdur()
        {
            _kamera.Durdur();
            kameraBaslatButton.Enabled = _algilayici != null;
            kameraDurdurButton.Enabled = false;
            goruntuSecButton.Enabled = _algilayici != null;
            DurumYaz("Kamera durduruldu.");
        }

        private void GoruntuSecButton_Click(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Görüntü seç",
                Filter = "Görüntüler (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Tüm dosyalar (*.*)|*.*"
            };
            if (dialog.ShowDialog(this) == DialogResult.OK)
                DosyaAc(dialog.FileName);
        }

        /// <summary>Görüntü dosyasını açar, yüzleri algılar ve gösterir.</summary>
        public void DosyaAc(string yol)
        {
            var mat = Cv2.ImRead(yol, ImreadModes.Color);
            if (mat.Empty())
            {
                mat.Dispose();
                MessageBox.Show($"Görüntü okunamadı:\n{yol}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            var (bitmap, ozet) = KareyiIsle(mat);
            GoruntuyuGoster(bitmap, ozet);
            DurumYaz($"Görüntü: {Path.GetFileName(yol)} — {ozet.YuzSayisi} yüz algılandı.");
        }

        /// <summary>Kamera iş parçacığından gelir; bir önceki kare işlenmeden yenisi gelirse atlanır.</summary>
        private void Kamera_KareGeldi(Mat kare)
        {
            if (Interlocked.Exchange(ref _kareIsleniyor, 1) == 1)
            {
                kare.Dispose();
                return;
            }

            try
            {
                Cv2.Flip(kare, kare, FlipMode.Y); // ayna görüntüsü daha doğal görünür
                var (bitmap, ozet) = KareyiIsle(kare);
                Arayuzde(() => GoruntuyuGoster(bitmap, ozet));
            }
            catch (OpenCVException)
            {
                // Bozuk kare: atla
            }
            finally
            {
                Interlocked.Exchange(ref _kareIsleniyor, 0);
            }
        }

        // ------------------------------------------------------------------
        // Algılama + tanıma
        // ------------------------------------------------------------------

        private record KareOzeti(int YuzSayisi, TanimaSonucu? EnBuyukYuzSonucu);

        /// <summary>
        /// Karedeki yüzleri bulur, (model eğitildiyse) tanır ve dikdörtgen/etiket çizilmiş Bitmap döndürür.
        /// Kare son kare olarak saklanır (sahipliği bu metoda geçer).
        /// </summary>
        private (Bitmap, KareOzeti) KareyiIsle(Mat kare)
        {
            var yuzler = _algilayici!.Algila(kare);
            var sonuclar = new TanimaSonucu?[yuzler.Length];

            bool tani = tanimaCheckBox.Checked && _tanima.Egitildi;
            for (int i = 0; i < yuzler.Length; i++)
            {
                if (!tani) continue;
                using var hazir = YuzAlgilayici.YuzuHazirla(kare, yuzler[i]);
                sonuclar[i] = _tanima.Tahmin(hazir);
            }

            if (kaydetCheckBox.Checked && yuzler.Length > 0)
                AlgilananYuzleriKaydet(kare, yuzler);

            var bitmap = kare.ToBitmap();
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                float kalinlik = Math.Max(2, bitmap.Width / 300f);
                using var font = new Font("Segoe UI", Math.Max(10, bitmap.Width / 50f), FontStyle.Bold);
                for (int i = 0; i < yuzler.Length; i++)
                {
                    var r = yuzler[i];
                    var s = sonuclar[i];
                    Color renk = s == null ? Color.Gold : s.Taninmadi ? Color.OrangeRed : Color.LimeGreen;
                    using var kalem = new Pen(renk, kalinlik);
                    g.DrawRectangle(kalem, r.X, r.Y, r.Width, r.Height);

                    string metin = s == null ? "Yüz" : s.Taninmadi ? "Bilinmiyor" : $"{s.Etiket} %{s.GuvenYuzdesi}";
                    var boyut = g.MeasureString(metin, font);
                    float y = Math.Max(0, r.Y - boyut.Height);
                    using var arka = new SolidBrush(Color.FromArgb(180, renk));
                    g.FillRectangle(arka, r.X, y, boyut.Width, boyut.Height);
                    g.DrawString(metin, font, Brushes.Black, r.X, y);
                }
            }

            lock (_kareKilidi)
            {
                _sonKare?.Dispose();
                _sonKare = kare;
                _sonYuzler = yuzler;
            }

            // Arayüzde en büyük yüzün sonucu gösterilir
            int enBuyuk = Array.FindIndex(yuzler, r => r.Width * r.Height == yuzler.Select(x => x.Width * x.Height).DefaultIfEmpty(0).Max());
            var ozet = new KareOzeti(yuzler.Length, enBuyuk >= 0 ? sonuclar[enBuyuk] : null);
            return (bitmap, ozet);
        }

        private void GoruntuyuGoster(Bitmap bitmap, KareOzeti ozet)
        {
            if (IsDisposed) { bitmap.Dispose(); return; }
            var eski = resimKutusu.Image;
            resimKutusu.Image = bitmap;
            eski?.Dispose();

            yuzSayisiLabel.Text = $"Algılanan yüz: {ozet.YuzSayisi}";
            var s = ozet.EnBuyukYuzSonucu;
            if (s == null)
            {
                sonucLabel.Text = ozet.YuzSayisi == 0 ? "Yüz yok" : _tanima.Egitildi ? "—" : "Model eğitilmedi";
                sonucLabel.ForeColor = SystemColors.ControlText;
                guvenLabel.Text = "Güven: -";
                guvenBar.Value = 0;
            }
            else
            {
                sonucLabel.Text = s.Etiket;
                sonucLabel.ForeColor = s.Taninmadi ? Color.OrangeRed : Color.ForestGreen;
                guvenLabel.Text = $"Güven: %{s.GuvenYuzdesi}   (LBPH mesafe: {s.Mesafe:0.0})";
                guvenBar.Value = s.GuvenYuzdesi;
            }
        }

        private void AlgilananYuzleriKaydet(Mat kare, Rect[] yuzler)
        {
            // Kamerada her karede kaydetmemek için en fazla saniyede bir kez
            if ((DateTime.Now - _sonKayitZamani).TotalSeconds < 1) return;
            _sonKayitZamani = DateTime.Now;

            try
            {
                string klasor = Path.Combine(UygulamaVeriKlasoru, "Algilananlar", DateTime.Now.ToString("yyyyMMdd"));
                Directory.CreateDirectory(klasor);
                for (int i = 0; i < yuzler.Length; i++)
                {
                    var sinir = yuzler[i].Intersect(new Rect(0, 0, kare.Width, kare.Height));
                    using var kesit = new Mat(kare, sinir);
                    Cv2.ImWrite(Path.Combine(klasor, $"{DateTime.Now:HHmmss-fff}-{i}.png"), kesit);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or OpenCVException)
            {
                Arayuzde(() => DurumYaz("Algılanan yüz kaydedilemedi: " + ex.Message));
            }
        }

        // ------------------------------------------------------------------
        // Örnek ekleme ve eğitim
        // ------------------------------------------------------------------

        private void OrnekEkleButton_Click(object? sender, EventArgs e)
        {
            string etiket = etiketTextBox.Text.Trim();
            if (etiket.Length == 0)
            {
                MessageBox.Show("Önce bir etiket (kişi adı) yazın.", "Etiket Gerekli", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                etiketTextBox.Focus();
                return;
            }

            Mat? hazir = null;
            lock (_kareKilidi)
            {
                if (_sonKare != null && _sonYuzler.Length > 0)
                {
                    var enBuyuk = _sonYuzler.OrderByDescending(r => r.Width * r.Height).First();
                    hazir = YuzAlgilayici.YuzuHazirla(_sonKare, enBuyuk);
                }
            }

            if (hazir == null)
            {
                MessageBox.Show("Görüntüde yüz algılanmadı. Kamerayı başlatın veya yüz içeren bir görüntü seçin.",
                    "Yüz Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                using (hazir)
                    _tanima.OrnekEkle(etiket, hazir);
                EtiketleriYenile();
                DurumYaz($"\"{etiket}\" için örnek eklendi. Yeterli örnekten sonra 'Modeli Eğit'e basın.");
            }
            catch (Exception ex) when (ex is YuzUygulamaException or IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(ex.Message, "Örnek Eklenemedi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EgitButton_Click(object? sender, EventArgs e) => ModeliEgit(sessiz: false);

        private void ModeliEgit(bool sessiz)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                int adet = _tanima.Egit();
                DurumYaz($"Model {adet} örnek ve {_tanima.OrnekSayilari().Count(x => x.Value > 0)} etiket ile eğitildi.");
            }
            catch (Exception ex) when (ex is YuzUygulamaException or OpenCVException or IOException)
            {
                if (!sessiz)
                    MessageBox.Show(ex.Message, "Eğitim Yapılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void KlasorAcButton_Click(object? sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{_tanima.VeriKlasoru}\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Klasör Açılamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EtiketlerListBox_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (etiketlerListBox.SelectedItem is string s)
                etiketTextBox.Text = s[..s.LastIndexOf(" (")];
        }

        private void EtiketleriYenile()
        {
            etiketlerListBox.Items.Clear();
            foreach (var (etiket, adet) in _tanima.OrnekSayilari().OrderBy(x => x.Key))
                etiketlerListBox.Items.Add($"{etiket} ({adet})");
        }

        // ------------------------------------------------------------------

        private void DurumYaz(string mesaj) => durumLabel.Text = $"[{DateTime.Now:HH:mm:ss}] {mesaj}";

        private void Arayuzde(Action islem)
        {
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired) BeginInvoke(islem);
            else islem();
        }
    }
}
