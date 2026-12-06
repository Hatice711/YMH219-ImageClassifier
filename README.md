# YMH219 - ML.NET ile Görüntü Sınıflandırma

Nesne Tabanlı Programlama (YMH 219) dersi kapsamında C#, Windows Forms ve **ML.NET** ile geliştirilmiş bir görüntü sınıflandırma uygulamasıdır. Uygulama, etiketli bir görüntü veri setiyle **kod üzerinden** model eğitir; ardından kullanıcının seçtiği görüntünün hangi kategoriye ait olduğunu, tüm kategorilerin olasılıklarıyla birlikte tahmin eder.

## Geliştirici
- **Ad Soyad:** Hatice Kırmızıgül
- **Öğrenci No:** 250541102

## Kullanılan Teknolojiler
- C#
- .NET 10 (Windows Forms)
- **NuGet paketleri:**
  - [Microsoft.ML](https://www.nuget.org/packages/Microsoft.ML) 6.0.0 — ML.NET
  - [Microsoft.ML.Vision](https://www.nuget.org/packages/Microsoft.ML.Vision) 6.0.0 — görüntü sınıflandırma (transfer öğrenme)
  - [Microsoft.ML.ImageAnalytics](https://www.nuget.org/packages/Microsoft.ML.ImageAnalytics) 6.0.0 — görüntülerin yüklenmesi
  - [SciSharp.TensorFlow.Redist](https://www.nuget.org/packages/SciSharp.TensorFlow.Redist) 2.10.0 — TensorFlow çalışma zamanı (CPU)
- **Model mimarisi:** MobileNetV2 (ImageNet üzerinde önceden eğitilmiş) ile transfer öğrenme
- Visual Studio

## Veri Seti
- **Kaynak:** Microsoft'un ML.NET örnek deposundaki `flower_photos_small_set` ([dotnet/machinelearning-samples](https://github.com/dotnet/machinelearning-samples)); fotoğrafların lisans ve kaynak bilgileri `ImageClassifier/Dataset/LICENSE.txt` dosyasındadır.
- **5 kategori:** `daisy` (papatya), `dandelion` (karahindiba), `roses` (gül), `sunflowers` (ayçiçeği), `tulips` (lale)
- **Eğitim verisi:** `ImageClassifier/Dataset` — her kategoride 37 görüntü (toplam 185). Eğitim sırasında %80 eğitim / %20 doğrulama olarak ayrılır.
- **Ayrı test görüntüleri:** `ImageClassifier/TestImages` — her kategoriden eğitimde **hiç kullanılmayan** 3 görüntü (toplam 15)

## Eğitim Ortamı ve Sonuçlar
| Bilgi | Değer |
|---|---|
| Donanım | CPU (Lenovo ThinkPad dizüstü), GPU kullanılmadı |
| Kategori sayısı | 5 |
| Görüntü sayısı | 185 (eğitim + doğrulama) |
| Mimari | MobileNetV2, 50 epoch üst sınırı, batch 10, öğrenme oranı 0,01 |
| Eğitim süresi | Birkaç dakika |
| Ayrı test seti sonucu | **15 görüntüden 11'i doğru (%73)** — bkz. [`ornek_tahmin_sonuclari.csv`](ornek_tahmin_sonuclari.csv) |

Hatalı tahminler çoğunlukla birbirine benzeyen çiçeklerde görülmüştür (gül ↔ lale, karahindiba ↔ papatya).

## Kurulum ve Çalıştırma
1. Depoyu klonlayın:
   `git clone https://github.com/Hatice711/YMH219-ImageClassifier.git`
2. `ImageClassifier.slnx` dosyasını Visual Studio ile açın. NuGet paketleri ilk derlemede otomatik olarak geri yüklenir.
3. **F5** tuşuna basarak çalıştırın. Eğitilmiş model (`ImageClassifier/Model/model.zip`) depoda bulunduğu ve derlemede programın yanına kopyalandığı için **yeniden eğitim yapmadan** doğrudan tahmin yapılabilir.

> Gereksinim: Windows (64 bit), .NET 10 SDK. Proje TensorFlow nedeniyle **x64** olarak derlenir.

## Kullanım
- **Görüntü Seç ve Tahmin Et:** bir görüntü seçin; görüntü solda gösterilir, sağda tahmin edilen kategori, güven skoru ve tüm kategorilerin olasılıkları listelenir.
- **Toplu Tahmin:** bir klasör seçin; klasördeki tüm görüntüler tahmin edilip listelenir. **Sonuçları Kaydet (.csv)** ile sonuçlar dosyaya kaydedilir.
- **Modeli Eğit:** her kategorinin ayrı alt klasörde olduğu bir veri seti klasörü seçin (ör. `ImageClassifier/Dataset`). Eğitim ilerlemesi **Eğitim Günlüğü** sekmesinde görünür; bitince model kaydedilip otomatik yüklenir. İlk eğitimde önceden eğitilmiş MobileNetV2 modeli internetten indirilir.
- **Model Yükle:** daha önce kaydedilmiş bir `.zip` modelini seçer.

## Özellikler
- ML.NET ile **kod üzerinden model eğitimi** (transfer öğrenme)
- Seçilen görüntünün **PictureBox**'ta gösterilmesi
- Tahmin edilen etiket ve **güven skoru (olasılık)**
- **Tüm kategorilerin olasılıklarının** çubuk grafikle listelenmesi
- Bir klasördeki tüm görüntüleri **toplu tahmin etme**
- Tahmin sonuçlarını **CSV dosyasına kaydetme**
- Eğitimin arka planda çalışması (arayüz donmaz) ve canlı eğitim günlüğü
- 5 kategori (föydeki "üç veya daha fazla kategori" geliştirmesi)

**Hata Yönetimi**
- Model dosyası bulunamadığında veya bozuk olduğunda anlaşılır mesaj; uygulama kapanmadan çalışmaya devam eder
- Geçersiz / okunamayan görüntü dosyası seçildiğinde uyarı
- Model yüklü değilken tahmin yapılmaya çalışıldığında uyarı
- Veri seti klasörü bulunamadığında, görüntü içermediğinde veya ikiden az kategori olduğunda uyarı
- Toplu tahminde bozuk dosyaların listede "HATA" olarak gösterilip diğerlerine devam edilmesi
- İşlem sürerken pencerenin kapatılmasının engellenmesi

## Sınıf Yapısı
| Sınıf | Görevi |
|---|---|
| `ImageData`, `ImageInput`, `ModelOutput`, `EvaluationRow` | Modelin eğitim girdisi, tahmin girdisi/çıktısı ve değerlendirme satırı |
| `ImageModelTrainer` | Veri setini klasörlerden okuma, ön işleme, MobileNetV2 ile eğitim, doğruluk ölçümü ve modeli kaydetme |
| `ImageClassifierService` | Modeli yükleme (`PredictionEngine`), tahmin yapma ve kategori adlarını okuma |
| `PredictionResult`, `ClassScore`, `BatchResult`, `TrainingResult` | Tahmin, toplu tahmin ve eğitim sonuçlarını taşıyan kayıtlar |
| `Form1` | Arayüz, olaylar ve kullanıcı geri bildirimi |

## Nasıl Çalışır?
1. Her alt klasörün adı kategori (etiket) kabul edilir; etiketler `MapValueToKey` ile sayıya çevrilir ve görüntüler `LoadRawImageBytes` ile yüklenir.
2. **Transfer öğrenme:** MobileNetV2'nin önceden öğrendiği genel görsel özellikler (kenar, doku, renk desenleri) kullanılır; yalnızca son sınıflandırma katmanı bizim kategorilerimizle eğitilir. Bu sayede az sayıda görüntüyle ve CPU'da kısa sürede eğitim yapılabilir.
3. Tahminde model, her kategori için bir olasılık (`Score` dizisi) üretir; en yüksek olasılık tahmin edilen etiket ve güven skoru olarak gösterilir.

## Ekran Görüntüleri
### Tek Görüntü Tahmini ve Toplu Tahmin
![Ayçiçeği tahmini](ImageClassifier/screenshots/tahmin_1.png)

### Tüm Kategorilerin Olasılıkları
![Gül tahmini](ImageClassifier/screenshots/tahmin_2.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Veri seti küçüktür (kategori başına 37 görüntü); benzer görünen çiçeklerde (gül/lale, karahindiba/papatya) hatalı tahminler olabilir. Daha fazla ve çeşitli görüntü doğruluğu artırır.
- Model yalnızca eğitildiği 5 çiçek türünü tanır; başka bir nesnenin görüntüsü verildiğinde de bu 5 kategoriden birini seçer.
- Eğitim CPU üzerinde yapılmıştır; büyük veri setlerinde GPU (CUDA) ile eğitim çok daha hızlı olur.
- Güven skoru modelin kendi olasılık tahminidir; yüksek olması tahminin kesin doğru olduğu anlamına gelmez.
