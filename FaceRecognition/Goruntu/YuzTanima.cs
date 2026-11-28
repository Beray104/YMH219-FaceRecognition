using OpenCvSharp;
using Size = OpenCvSharp.Size;
using OpenCvSharp.Face;

namespace FaceRecognition.Goruntu
{
    /// <summary>Bir tahminin sonucu.</summary>
    public record TanimaSonucu(string Etiket, double Mesafe, int GuvenYuzdesi, bool Taninmadi);

    /// <summary>
    /// Yerel örnek kümesi (VeriSeti/&lt;etiket&gt;/*.png) üzerinde LBPH yüz tanıyıcıyı eğitir ve tahmin yapar.
    /// Örnekler yalnızca bu bilgisayarda, kullanıcının kendi eklediği görüntülerden oluşur.
    /// </summary>
    public sealed class YuzTanima : IDisposable
    {
        /// <summary>LBPH mesafesi bu değerin üstündeyse yüz "Bilinmiyor" sayılır (küçük = daha benzer).</summary>
        public double EsikMesafe { get; set; } = 80;

        private LBPHFaceRecognizer? _tanima;
        private readonly Dictionary<int, string> _etiketler = new();

        public string VeriKlasoru { get; }
        public bool Egitildi => _tanima != null;

        public YuzTanima(string veriKlasoru)
        {
            VeriKlasoru = veriKlasoru;
            Directory.CreateDirectory(VeriKlasoru);
        }

        /// <summary>Etiket adı → örnek sayısı.</summary>
        public Dictionary<string, int> OrnekSayilari()
        {
            return Directory.GetDirectories(VeriKlasoru)
                .ToDictionary(d => Path.GetFileName(d), d => Directory.GetFiles(d, "*.png").Length);
        }

        /// <summary>Hazırlanmış (gri, 100x100) yüzü etiketin klasörüne PNG olarak kaydeder.</summary>
        public string OrnekEkle(string etiket, Mat hazirYuz)
        {
            etiket = GecerliEtiket(etiket);
            string klasor = Path.Combine(VeriKlasoru, etiket);
            Directory.CreateDirectory(klasor);
            string dosya = Path.Combine(klasor, $"{DateTime.Now:yyyyMMdd-HHmmss-fff}.png");
            if (!Cv2.ImWrite(dosya, hazirYuz))
                throw new YuzUygulamaException($"Örnek kaydedilemedi:\n{dosya}");
            return dosya;
        }

        /// <summary>
        /// Veri klasöründeki tüm örneklerle modeli eğitir. En az 2 etiket gerekir.
        /// Eğitilen örnek sayısını döndürür.
        /// </summary>
        public int Egit()
        {
            var goruntuler = new List<Mat>();
            var numaralar = new List<int>();
            _etiketler.Clear();

            try
            {
                int no = 0;
                foreach (var klasor in Directory.GetDirectories(VeriKlasoru).OrderBy(d => d))
                {
                    var dosyalar = Directory.GetFiles(klasor, "*.png");
                    if (dosyalar.Length == 0) continue;

                    _etiketler[no] = Path.GetFileName(klasor);
                    foreach (var dosya in dosyalar)
                    {
                        var mat = Cv2.ImRead(dosya, ImreadModes.Grayscale);
                        if (mat.Empty()) { mat.Dispose(); continue; }
                        if (mat.Width != 100 || mat.Height != 100)
                            Cv2.Resize(mat, mat, new Size(100, 100));
                        goruntuler.Add(mat);
                        numaralar.Add(no);
                    }
                    no++;
                }

                if (_etiketler.Count < 2)
                    throw new YuzUygulamaException(
                        "Eğitim için en az 2 farklı etiket (kişi) ve her birinde örnek yüz gerekir.\n" +
                        $"Şu an {_etiketler.Count} etiket var.");

                _tanima?.Dispose();
                _tanima = LBPHFaceRecognizer.Create();
                _tanima.Train(goruntuler, numaralar);
                return goruntuler.Count;
            }
            finally
            {
                foreach (var m in goruntuler) m.Dispose();
            }
        }

        /// <summary>Hazırlanmış yüzün kime ait olduğunu tahmin eder.</summary>
        public TanimaSonucu Tahmin(Mat hazirYuz)
        {
            if (_tanima == null)
                throw new YuzUygulamaException("Model henüz eğitilmedi.");

            _tanima.Predict(hazirYuz, out int no, out double mesafe);

            // Mesafeyi kullanıcıya anlaşılır bir yüzdeye çevir (0 mesafe = %100, eşik*1.5 ve üstü = %0)
            int guven = (int)Math.Clamp(100 - mesafe / (EsikMesafe * 1.5) * 100, 0, 100);
            bool taninmadi = mesafe > EsikMesafe || !_etiketler.ContainsKey(no);
            string etiket = taninmadi ? "Bilinmiyor" : _etiketler[no];
            return new TanimaSonucu(etiket, mesafe, guven, taninmadi);
        }

        private static string GecerliEtiket(string etiket)
        {
            etiket = etiket.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
                etiket = etiket.Replace(c, '_');
            if (etiket.Length == 0)
                throw new YuzUygulamaException("Etiket (kişi adı) boş olamaz.");
            return etiket;
        }

        public void Dispose() => _tanima?.Dispose();
    }
}
