using OpenCvSharp;
using Size = OpenCvSharp.Size;

namespace FaceRecognition.Goruntu
{
    /// <summary>
    /// Kameradan arka planda sürekli kare okur ve her kareyi olayla bildirir.
    /// Kamera yalnızca kullanıcı "Kamera Başlat"a bastığında açılır.
    /// </summary>
    public sealed class Kamera : IDisposable
    {
        private VideoCapture? _yakalayici;
        private CancellationTokenSource? _iptal;
        private Task? _dongu;

        public bool Calisiyor => _dongu is { IsCompleted: false };

        /// <summary>Yeni kare geldiğinde tetiklenir. Kareyi dinleyen taraf Dispose etmelidir.</summary>
        public event Action<Mat>? KareGeldi;

        /// <summary>Kamera beklenmedik şekilde durduğunda tetiklenir.</summary>
        public event Action<string>? Hata;

        public void Baslat(int kameraNo = 0)
        {
            if (Calisiyor) return;

            _yakalayici = new VideoCapture(kameraNo, VideoCaptureAPIs.DSHOW);
            if (!_yakalayici.IsOpened())
            {
                _yakalayici.Dispose();
                _yakalayici = null;
                throw new YuzUygulamaException(
                    "Kamera açılamadı. Kameranın bağlı olduğundan, başka bir uygulamanın kullanmadığından ve " +
                    "Windows Ayarlar > Gizlilik > Kamera bölümünde masaüstü uygulamalarına izin verildiğinden emin olun.");
            }

            _iptal = new CancellationTokenSource();
            var token = _iptal.Token;
            var yakalayici = _yakalayici;
            _dongu = Task.Run(() => Dongu(yakalayici, token), token);
        }

        private void Dongu(VideoCapture yakalayici, CancellationToken iptal)
        {
            int bosKare = 0;
            while (!iptal.IsCancellationRequested)
            {
                var kare = new Mat();
                if (!yakalayici.Read(kare) || kare.Empty())
                {
                    kare.Dispose();
                    if (++bosKare > 50) // ~2-3 saniye boyunca görüntü gelmedi
                    {
                        Hata?.Invoke("Kameradan görüntü alınamıyor; kamera çıkarılmış olabilir.");
                        return;
                    }
                    Thread.Sleep(50);
                    continue;
                }
                bosKare = 0;
                KareGeldi?.Invoke(kare);
                Thread.Sleep(30); // ~25 kare/sn yeterli
            }
        }

        public void Durdur()
        {
            _iptal?.Cancel();
            try { _dongu?.Wait(1000); } catch (AggregateException) { }
            _yakalayici?.Release();
            _yakalayici?.Dispose();
            _yakalayici = null;
            _dongu = null;
        }

        public void Dispose() => Durdur();
    }
}
