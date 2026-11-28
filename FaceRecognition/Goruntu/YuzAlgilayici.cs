using OpenCvSharp;
using Size = OpenCvSharp.Size;
using Point = OpenCvSharp.Point;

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
        /// <summary>
        /// Düz bakan yüz bulunamazsa görüntü bu açılarla döndürülüp tekrar aranır
        /// (selfie'lerde ve başı eğik yüzlerde Haar Cascade tek başına zorlanır).
        /// </summary>
        private static readonly double[] EgikAramaAcilari = { -12, 12, -22, 22 };

        public Rect[] Algila(Mat goruntu)
        {
            using var gri = GriyeCevir(goruntu);
            Cv2.EqualizeHist(gri, gri); // Işık farklarını azaltır

            var duz = AciylaAlgila(gri, 0);
            if (duz.Length > 0)
                return duz;

            // Eğik yüzler: en çok yüzün bulunduğu açının sonucu kullanılır
            Rect[] enIyi = duz;
            foreach (double aci in EgikAramaAcilari)
            {
                var sonuc = AciylaAlgila(gri, aci);
                if (sonuc.Length > enIyi.Length)
                    enIyi = sonuc;
            }
            return enIyi;
        }

        /// <summary>
        /// Gri görüntüyü merkezi etrafında döndürüp yüz arar; bulunan dikdörtgenleri
        /// orijinal görüntünün koordinatlarına geri çevirir.
        /// </summary>
        private Rect[] AciylaAlgila(Mat gri, double aci)
        {
            int enKucuk = Math.Max(40, Math.Min(gri.Width, gri.Height) / 10);
            var minBoyut = new Size(enKucuk, enKucuk);

            if (aci == 0)
                return _siniflandirici.DetectMultiScale(gri, 1.1, 5, HaarDetectionTypes.ScaleImage, minBoyut);

            var merkez = new Point2f(gri.Width / 2f, gri.Height / 2f);
            using var donme = Cv2.GetRotationMatrix2D(merkez, aci, 1.0);
            using var donmus = new Mat();
            Cv2.WarpAffine(gri, donmus, donme, gri.Size(), borderMode: BorderTypes.Replicate);

            var bulunan = _siniflandirici.DetectMultiScale(donmus, 1.1, 5, HaarDetectionTypes.ScaleImage, minBoyut);
            if (bulunan.Length == 0)
                return bulunan;

            // Ters dönüşüm: dikdörtgenin 4 köşesini orijinal görüntüye taşı, onları kapsayan dikdörtgeni al
            using var ters = Cv2.GetRotationMatrix2D(merkez, -aci, 1.0);
            double a = ters.At<double>(0, 0), b = ters.At<double>(0, 1), c = ters.At<double>(0, 2);
            double d = ters.At<double>(1, 0), e = ters.At<double>(1, 1), f = ters.At<double>(1, 2);
            var sinir = new Rect(0, 0, gri.Width, gri.Height);

            return bulunan.Select(r =>
            {
                var koseler = new[]
                {
                    new Point(r.Left, r.Top), new Point(r.Right, r.Top),
                    new Point(r.Left, r.Bottom), new Point(r.Right, r.Bottom)
                }.Select(p => new Point((int)(a * p.X + b * p.Y + c), (int)(d * p.X + e * p.Y + f)));
                return Cv2.BoundingRect(koseler).Intersect(sinir);
            }).Where(r => r.Width > 0 && r.Height > 0).ToArray();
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
