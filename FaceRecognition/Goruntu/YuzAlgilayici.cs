using OpenCvSharp;
using Size = OpenCvSharp.Size;

namespace FaceRecognition.Goruntu
{
    /// <summary>Model dosyası, kamera vb. bulunamadığında kullanıcıya gösterilen hata.</summary>
    public class YuzUygulamaException : Exception
    {
        public YuzUygulamaException(string mesaj, Exception? ic = null) : base(mesaj, ic) { }
    }

    /// <summary>
    /// OpenCV Haar Cascade sınıflandırıcısı ile görüntüdeki yüz bölgelerini bulur.
    /// </summary>
    public sealed class YuzAlgilayici : IDisposable
    {
        public const string VarsayilanModelDosyasi = "haarcascade_frontalface_default.xml";

        private readonly CascadeClassifier _siniflandirici;

        public YuzAlgilayici(string modelYolu)
        {
            if (!File.Exists(modelYolu))
                throw new YuzUygulamaException(
                    $"Yüz algılama modeli bulunamadı:\n{modelYolu}\n\n" +
                    "Modeller klasöründe haarcascade_frontalface_default.xml dosyası olmalıdır.");

            _siniflandirici = new CascadeClassifier(modelYolu);
            if (_siniflandirici.Empty())
                throw new YuzUygulamaException($"Yüz algılama modeli okunamadı (dosya bozuk olabilir):\n{modelYolu}");
        }

        /// <summary>Renkli görüntüdeki tüm yüzleri bulur (aynı karede birden fazla yüz desteklenir).</summary>
        public Rect[] Algila(Mat goruntu)
        {
            using var gri = GriyeCevir(goruntu);
            Cv2.EqualizeHist(gri, gri); // Işık farklarını azaltır

            int enKucuk = Math.Max(40, Math.Min(gri.Width, gri.Height) / 10);
            return _siniflandirici.DetectMultiScale(
                gri,
                scaleFactor: 1.1,
                minNeighbors: 5,
                flags: HaarDetectionTypes.ScaleImage,
                minSize: new Size(enKucuk, enKucuk));
        }

        /// <summary>Tanıma için yüz bölgesini kesip gri ve sabit boyutlu (100x100) hale getirir.</summary>
        public static Mat YuzuHazirla(Mat goruntu, Rect yuz)
        {
            var sinir = yuz.Intersect(new Rect(0, 0, goruntu.Width, goruntu.Height));
            using var kesit = new Mat(goruntu, sinir);
            var gri = GriyeCevir(kesit);
            Cv2.Resize(gri, gri, new Size(100, 100));
            Cv2.EqualizeHist(gri, gri);
            return gri;
        }

        private static Mat GriyeCevir(Mat goruntu)
        {
            var gri = new Mat();
            if (goruntu.Channels() == 1)
                goruntu.CopyTo(gri);
            else
                Cv2.CvtColor(goruntu, gri, ColorConversionCodes.BGR2GRAY);
            return gri;
        }

        public void Dispose() => _siniflandirici.Dispose();
    }
}
