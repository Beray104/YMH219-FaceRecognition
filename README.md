# YMH219-FaceRecognition — OpenCV ile Yüz Algılama ve Tanıma

OpenCvSharp (OpenCV'nin C# sarmalayıcısı) kullanılarak geliştirilmiş bir Windows Forms uygulaması.
Kameradan veya seçilen bir resimden görüntü alır, **yüz bölgelerini dikdörtgenle işaretler** ve
kullanıcının oluşturduğu **küçük yerel örnek kümesi** üzerinde eğitilen modelle yüzün kime ait
olduğunu **etiket ve güven skoruyla** gösterir.

> YMH 219 — Nesne Tabanlı Programlama · Ek Uygulama Ödevi

**Öğrenci:** Beray Akar — **Öğrenci No:** 250541019

## Kapsam ve Güvenlik Sınırı

Bu çalışma yalnızca ders kapsamında, **gönüllü kişilerin veya öğrencinin kendi** yüz örnekleriyle
kullanılmak üzere hazırlanmıştır. Örnek yüzler yalnızca bu bilgisayarda
(`%AppData%\YMH219-FaceRecognition`) saklanır, depoya eklenmez ve hiçbir yere gönderilmez.
Kamera yalnızca kullanıcı **Kamera Başlat**'a bastığında açılır.

## Kullanılan Teknolojiler / NuGet Paketleri

| Teknoloji | Kullanım |
|---|---|
| C# / .NET 10, Windows Forms | Uygulama, `PictureBox` ile görüntü gösterimi |
| **OpenCvSharp4.Windows** 4.14 (NuGet) | OpenCV çekirdeği + Windows yerel kütüphaneleri |
| **OpenCvSharp4.Extensions** 4.14 (NuGet) | `Mat` → `Bitmap` dönüşümü |
| `VideoCapture` | Kameradan kare okuma |
| `CascadeClassifier` + `haarcascade_frontalface_default.xml` | Yüz algılama (Haar Cascade) |
| `LBPHFaceRecognizer` (OpenCV face modülü) | Yüz tanıma (Local Binary Patterns Histograms) |

`Modeller/haarcascade_frontalface_default.xml` dosyası OpenCV'nin resmi deposundan alınmıştır
(OpenCV lisansı ile ücretsiz).

## Kurulum ve Çalıştırma

**Gereksinimler:** Windows 10/11 (64 bit), [.NET 10 SDK](https://dotnet.microsoft.com/download),
(isteğe bağlı) Visual Studio 2026, kamera (isteğe bağlı — resim dosyasıyla da çalışır).

1. Depoyu **kısa yollu** bir klasöre klonlayın (ör. `C:\Projeler\`). OpenCV yerel dosyalarının
   yolları uzun olduğundan çok derin klasörlerde Windows'un 260 karakter sınırına takılabilir.
2. Visual Studio'da `FaceRecognition.sln` → **F5**, ya da:
   ```powershell
   dotnet run --project FaceRecognition
   ```
   NuGet paketleri ilk derlemede otomatik indirilir.

### Kullanım adımları

1. **Kamera Başlat**'a basın (veya **Görüntü Seç...** ile bir resim açın). Algılanan yüzler sarı dikdörtgenle işaretlenir.
2. **Etiket** kutusuna kişinin adını yazın, farklı açılardan **"Görüntüdeki Yüzü Örnek Olarak Ekle"**ye
   birkaç kez basın (kişi başına 10–20 örnek önerilir).
3. En az **iki farklı etiket** için örnek ekleyin (ör. kendi yüzünüz ve bir gönüllü, ya da kendi yüzünüzün
   gözlüklü/gözlüksüz hâli gibi iki farklı sınıf).
4. **Modeli Eğit**'e basın. Artık yüzlerin üstünde etiket ve güven yüzdesi görünür
   (yeşil: tanındı, turuncu: "Bilinmiyor").

## Temel Özellikler

- **Kamera Başlat / Durdur** ve **Görüntü Seç** (jpg, png, bmp)
- Görüntü üzerinde **yüz bölgesi dikdörtgen** ile işaretlenir; **aynı karede birden fazla yüz** desteklenir
- **Eğik yüz desteği:** düz bakan yüz bulunamazsa görüntü ±12° ve ±22° döndürülerek tekrar aranır
  (selfie'lerde başlar genelde eğik olduğu için)
- **Gizlilik modu:** algılanan yüzler ekranda pikselleştirilip bulanıklaştırılır; tanıma arka planda
  orijinal görüntüyle yapılır (varsayılan olarak kapalı; ekran görüntüleri bu mod açıkken alındı)
- **Klasörden toplu örnek ekleme:** bir klasördeki tüm resimlerden yüzleri bulup seçilen etiketle ekler
- **Tahmin edilen etiket ve güven skoru** hem görüntü üzerinde hem sağ panelde gösterilir
  (LBPH mesafesi de yazılır; eşik üstündeki yüzler "Bilinmiyor" sayılır)
- **Basit eğitim / veri ekleme ekranı:** etiket yazıp görüntüdeki yüzü örnek olarak ekleme,
  etiket başına örnek sayıları, modeli eğitme, veri klasörünü açma
- **Algılanan yüzleri ayrı klasöre kaydetme** (`%AppData%\YMH219-FaceRecognition\Algilananlar\<tarih>`)
- Uygulama açılışında daha önce eklenmiş örnekler varsa model otomatik eğitilir

### Hata yönetimi

| Durum | Davranış |
|---|---|
| Haar Cascade model dosyası yok / bozuk | Açılışta hata mesajı, kamera/görüntü butonları pasif |
| Kamera açılamıyor (yok, başka uygulamada, izin kapalı) | Anlaşılır mesaj, uygulama çalışmaya devam eder |
| Kamera çalışırken çıkarıldı | Kamera durdurulur, kullanıcı uyarılır |
| Seçilen dosya resim değil | "Görüntü okunamadı" mesajı |
| Görüntüde yüz yokken örnek ekleme | Bilgi mesajı |
| Eğitim için 2'den az etiket | Uyarı mesajı |

## Ekran Görüntüleri

> 🔒 **Gizlilik notu — yüzler neden bulanık?**
>
> Ekran görüntüleri öğrencinin kendisi ve izin veren bir gönüllünün fotoğrafıyla alınmıştır.
> Bu depo herkese açık (public) olduğu için, kişilerin yüzlerinin internette yayımlanmaması amacıyla
> görüntüler uygulamanın **"Gizlilik: yüzleri bulanıklaştır"** modu açıkken alınmıştır.
>
> - Bulanıklaştırma yalnızca **ekrandaki gösterimi** etkiler; algılama ve tanıma arka planda orijinal
>   görüntü üzerinde yapılır. Bu yüzden dikdörtgenler, etiketler ve güven skorları gerçek sonuçlardır.
> - Orijinal fotoğraf ve eğitimde kullanılan yüz örnekleri depoya **eklenmemiştir**; yalnızca öğrencinin
>   bilgisayarında durur.
> - Bu yaklaşım, ödev föyündeki "Kapsam ve Güvenlik Sınırı" maddesiyle (gönüllü ve yerel örnekler,
>   izinsiz görüntü paylaşmama) uyumludur.
> - Uygulama canlı gösterimde bulanıklaştırma **kapalı** açılır; kutu işaretlenerek istenildiğinde açılabilir.

**Tanıma: aynı karede iki yüz, etiket ve güven skoru (eğitim panelinde Kisi1 / Kisi2 örnekleri)**

![Tanıma](screenshots/tanima.png)

**Model eğitilmeden önce: yalnızca yüz algılama (sarı dikdörtgenler)**

![Algılama](screenshots/algilama.png)

> Not: Gösterim için yalnızca bir fotoğraf vardı. Her yüzden ayna, parlaklık ve hafif döndürme ile
> 18 örnek üretilip model bunlarla eğitildi; tahmin de aynı fotoğraf üzerinde yapıldığı için güven
> %100 çıkmaktadır. Farklı fotoğraflarla / kamerayla güven skoru daha düşük olacaktır.

## Sınıf Tasarımı

```
FaceRecognition/
├── Goruntu/
│   ├── YuzAlgilayici.cs   # CascadeClassifier ile yüz bulma, yüzü tanımaya hazırlama (gri, 100x100)
│   ├── YuzTanima.cs       # LBPH eğitimi/tahmini, örnek kaydetme, TanimaSonucu record'u
│   └── Kamera.cs          # VideoCapture ile arka planda kare okuma, KareGeldi/Hata olayları
├── Modeller/
│   └── haarcascade_frontalface_default.xml
├── AnaForm.cs             # Arayüz, çizim (dikdörtgen + etiket), örnek ekleme, eğitim
└── Program.cs
```

- Görüntü işleme sınıfları formdan bağımsızdır; `Kamera` kareleri **olay** ile bildirir.
- Kamera arka plan iş parçacığında çalışır; önceki kare işlenmeden gelen kareler atlanır ve arayüz
  `BeginInvoke` ile güncellenir, böylece form donmaz.
- `Mat`, `Bitmap`, `VideoCapture` gibi yerel kaynaklar `Dispose` edilerek bellek sızıntısı önlenir.

## Bilinen Sınırlamalar / Geliştirme Notları

- Haar Cascade yalnızca **önden** bakan yüzleri iyi algılar; yan profil ve kötü ışıkta başarı düşer.
- LBPH küçük veri kümeleri için uygundur ancak ışık ve açı değişimlerine duyarlıdır; güven skoru
  yaklaşık bir göstergedir. Daha iyi sonuç için derin öğrenme tabanlı modeller (ör. DNN + embedding) kullanılabilir.
- Yalnızca ilk kamera (0 numaralı) kullanılır.
- Türkçe karakterli etiketler desteklenir; dosya adında geçersiz karakterler `_` ile değiştirilir.
