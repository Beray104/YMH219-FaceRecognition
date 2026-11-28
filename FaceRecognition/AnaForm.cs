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
        private readonly YuzTanima _tanima;
        private readonly Kamera _kamera = new();

        /// <summary>Görüntüde yüzleri gizlemek için kullanılan piksel blok sayısı (küçük = daha bulanık).</summary>
        private const int BulaniklikBlokSayisi = 8;

        /// <summary>Örnek eklemek için son işlenen kare (kamera veya dosya) ve içindeki yüzler.</summary>
        private Mat? _sonKare;
        private Rect[] _sonYuzler = Array.Empty<Rect>();
        private readonly object _kareKilidi = new();

        private DateTime _sonKayitZamani = DateTime.MinValue;
        private int _kareIsleniyor; // 0 = boşta, 1 = işleniyor (kare atlamak için)

        public AnaForm()
        {
            InitializeComponent();

            // İsteğe bağlı: --veri <klasör> ile farklı bir örnek klasörü kullanılabilir (deneme/gösterim için)
            string veriKlasoru = ArgumanDegeri("--veri") ?? Path.Combine(UygulamaVeriKlasoru, "VeriSeti");
            _tanima = new YuzTanima(veriKlasoru);
        }

        /// <summary>Komut satırında "--ad deger" biçimindeki argümanın değerini döndürür.</summary>
        private static string? ArgumanDegeri(string ad)
        {
            var arg = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(arg, ad);
            return i >= 0 && i + 1 < arg.Length ? arg[i + 1] : null;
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

            // İsteğe bağlı: --dosya <resim> ile açılışta bir görüntü açılır
            string? dosya = ArgumanDegeri("--dosya");
            if (dosya != null && _algilayici != null)
                DosyaAc(dosya);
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

            // Gizlilik modu: tanıma orijinal görüntüyle yapıldı, ekranda ise yüzler bulanık gösterilir.
            Bitmap bitmap;
            if (bulanikCheckBox.Checked && yuzler.Length > 0)
            {
                using var gosterim = kare.Clone();
                foreach (var r in yuzler)
                    YuzuBulaniklastir(gosterim, r);
                bitmap = gosterim.ToBitmap();
            }
            else
            {
                bitmap = kare.ToBitmap();
            }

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

        /// <summary>
        /// Yüz bölgesini tanınamayacak hâle getirir: önce birkaç piksellik bloklara küçültüp büyütür
        /// (pikselleştirme), sonra kenarları yumuşatmak için Gauss bulanıklığı uygular.
        /// </summary>
        private static void YuzuBulaniklastir(Mat goruntu, Rect yuz)
        {
            // Saç ve çene de gizlensin diye bölge biraz genişletilir
            int pay = yuz.Width / 6;
            var bolge = new Rect(yuz.X - pay, yuz.Y - pay, yuz.Width + 2 * pay, yuz.Height + 2 * pay)
                .Intersect(new Rect(0, 0, goruntu.Width, goruntu.Height));
            if (bolge.Width < 2 || bolge.Height < 2)
                return;

            using var kesit = new Mat(goruntu, bolge);
            using var kucuk = new Mat();
            Cv2.Resize(kesit, kucuk, new OpenCvSharp.Size(BulaniklikBlokSayisi, BulaniklikBlokSayisi), 0, 0, InterpolationFlags.Area);
            Cv2.Resize(kucuk, kesit, kesit.Size(), 0, 0, InterpolationFlags.Nearest);
            int cekirdek = Math.Max(3, (bolge.Width / BulaniklikBlokSayisi) | 1); // tek sayı olmalı
            Cv2.GaussianBlur(kesit, kesit, new OpenCvSharp.Size(cekirdek, cekirdek), 0);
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

        /// <summary>Bir klasördeki tüm resimlerden en büyük yüzü bulup yazılan etiketle örnek olarak ekler.</summary>
        private void KlasordenEkleButton_Click(object? sender, EventArgs e)
        {
            string etiket = etiketTextBox.Text.Trim();
            if (etiket.Length == 0)
            {
                MessageBox.Show("Önce bir etiket (kişi adı) yazın.", "Etiket Gerekli", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                etiketTextBox.Focus();
                return;
            }

            using var dialog = new FolderBrowserDialog
            {
                Description = $"\"{etiket}\" etiketine ait resimlerin bulunduğu klasörü seçin",
                UseDescriptionForTitle = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            var (eklenen, atlanan) = KlasordenOrnekEkle(dialog.SelectedPath, etiket);
            EtiketleriYenile();
            MessageBox.Show($"\"{etiket}\" için {eklenen} örnek eklendi.\n" +
                            (atlanan > 0 ? $"{atlanan} resimde yüz bulunamadı veya resim okunamadı." : ""),
                "Klasörden Örnek Ekleme", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DurumYaz($"\"{etiket}\": {eklenen} örnek eklendi, {atlanan} atlandı.");
        }

        private (int Eklenen, int Atlanan) KlasordenOrnekEkle(string klasor, string etiket)
        {
            string[] uzantilar = { ".jpg", ".jpeg", ".png", ".bmp" };
            int eklenen = 0, atlanan = 0;

            Cursor = Cursors.WaitCursor;
            try
            {
                foreach (var dosya in Directory.EnumerateFiles(klasor)
                             .Where(f => uzantilar.Contains(Path.GetExtension(f).ToLowerInvariant())))
                {
                    using var resim = Cv2.ImRead(dosya, ImreadModes.Color);
                    var yuzler = resim.Empty() ? Array.Empty<Rect>() : _algilayici!.Algila(resim);
                    if (yuzler.Length == 0)
                    {
                        atlanan++;
                        continue;
                    }

                    var enBuyuk = yuzler.OrderByDescending(r => r.Width * r.Height).First();
                    using var hazir = YuzAlgilayici.YuzuHazirla(resim, enBuyuk);
                    _tanima.OrnekEkle(etiket, hazir);
                    eklenen++;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or YuzUygulamaException)
            {
                MessageBox.Show(ex.Message, "Klasör Okunamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
            return (eklenen, atlanan);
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
