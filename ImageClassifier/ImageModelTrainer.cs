using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Vision;

namespace ImageClassifier
{
    // Klasör yapısındaki etiketli görüntülerle ML.NET görüntü sınıflandırma modeli eğitir.
    // Beklenen yapı: VeriSeti\kategori1\*.jpg, VeriSeti\kategori2\*.jpg ...
    public class ImageModelTrainer
    {
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".bmp" };

        // Eğitim sırasında ilerleme mesajlarını arayüze iletir
        public event Action<string>? Log;

        public TrainingResult Train(string datasetFolder, string modelPath)
        {
            DateTime start = DateTime.Now;
            MLContext mlContext = new MLContext(seed: 1);   // seed: her eğitimde aynı sonuç

            // 1) Görüntüleri ve etiketlerini klasörlerden oku
            List<ImageData> images = LoadImages(datasetFolder);
            string[] classes = images.Select(i => i.Label).Distinct().OrderBy(c => c).ToArray();

            if (classes.Length < 2)
                throw new InvalidOperationException("Veri setinde en az iki kategori (alt klasör) olmalı.");

            WriteLog($"{images.Count} görüntü, {classes.Length} kategori bulundu: {string.Join(", ", classes)}");

            // 2) Veriyi karıştır, etiketleri sayıya çevir, görüntü baytlarını yükle
            IDataView data = mlContext.Data.ShuffleRows(mlContext.Data.LoadFromEnumerable(images), seed: 1);

            var preprocessing = mlContext.Transforms.Conversion.MapValueToKey(outputColumnName: "LabelAsKey", inputColumnName: "Label")
                .Append(mlContext.Transforms.LoadRawImageBytes(outputColumnName: "Image", imageFolder: null, inputColumnName: "ImagePath"));

            IDataView prepared = preprocessing.Fit(data).Transform(data);

            // 3) %80 eğitim, %20 test olarak ayır
            DataOperationsCatalog.TrainTestData split = mlContext.Data.TrainTestSplit(prepared, testFraction: 0.2, seed: 1);

            // 4) Transfer öğrenme: önceden eğitilmiş MobileNetV2'nin son katmanını kendi kategorilerimizle eğit
            ImageClassificationTrainer.Options options = new ImageClassificationTrainer.Options
            {
                FeatureColumnName = "Image",
                LabelColumnName = "LabelAsKey",
                Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
                Epoch = 50,
                BatchSize = 10,
                LearningRate = 0.01f,
                ValidationSet = split.TestSet,
                WorkspacePath = Path.Combine(Path.GetTempPath(), "YMH219-ImageClassifier"),
                MetricsCallback = OnMetrics
            };

            var pipeline = mlContext.MulticlassClassification.Trainers.ImageClassification(options)
                .Append(mlContext.Transforms.Conversion.MapKeyToValue(outputColumnName: "PredictedLabel", inputColumnName: "PredictedLabel"));

            WriteLog("Eğitim başladı (ilk çalıştırmada önceden eğitilmiş model internetten indirilir)...");
            ITransformer model = pipeline.Fit(split.TrainSet);

            // 5) Test verisiyle doğruluğu ölç
            IDataView testPredictions = model.Transform(split.TestSet);
            List<EvaluationRow> rows = mlContext.Data.CreateEnumerable<EvaluationRow>(testPredictions, reuseRowObject: false).ToList();
            double accuracy = rows.Count == 0 ? 0 : rows.Count(r => r.Label == r.PredictedLabel) / (double)rows.Count;
            WriteLog($"Test doğruluğu: %{accuracy * 100:0.0} ({rows.Count} test görüntüsü)");

            // 6) Modeli ve kategori adlarını kaydet
            string? folder = Path.GetDirectoryName(modelPath);
            if (folder != null)
                Directory.CreateDirectory(folder);

            mlContext.Model.Save(model, split.TrainSet.Schema, modelPath);
            File.WriteAllLines(ImageClassifierService.GetLabelsPath(modelPath), GetKeyOrder(prepared));
            WriteLog("Model kaydedildi: " + modelPath);

            return new TrainingResult(images.Count, classes, accuracy, rows.Count, DateTime.Now - start);
        }

        // Alt klasörleri kategori kabul ederek görüntü listesini oluşturur
        private static List<ImageData> LoadImages(string datasetFolder)
        {
            if (!Directory.Exists(datasetFolder))
                throw new DirectoryNotFoundException("Veri seti klasörü bulunamadı: " + datasetFolder);

            List<ImageData> images = new List<ImageData>();

            foreach (string categoryFolder in Directory.GetDirectories(datasetFolder))
            {
                string label = Path.GetFileName(categoryFolder);

                foreach (string file in Directory.GetFiles(categoryFolder))
                {
                    if (ImageExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                        images.Add(new ImageData { ImagePath = file, Label = label });
                }
            }

            if (images.Count == 0)
                throw new InvalidOperationException("Veri seti klasöründe görüntü bulunamadı. Her kategori ayrı bir alt klasörde olmalı.");

            return images;
        }

        // Modelin Score dizisindeki kategori sırası (etiketlerin sayıya çevrilme sırası)
        private static string[] GetKeyOrder(IDataView prepared)
        {
            VBuffer<ReadOnlyMemory<char>> keys = default;
            prepared.Schema["LabelAsKey"].GetKeyValues(ref keys);
            return keys.DenseValues().Select(k => k.ToString()).ToArray();
        }

        // Eğitim ilerlemesini okunabilir mesajlara çevirir
        private void OnMetrics(ImageClassificationTrainer.ImageClassificationMetrics metrics)
        {
            if (metrics.Train != null)
            {
                string set = metrics.Train.DatasetUsed == ImageClassificationTrainer.ImageClassificationMetrics.Dataset.Train ? "eğitim" : "doğrulama";
                WriteLog($"Epoch {metrics.Train.Epoch,2}  {set,-9} doğruluk: %{metrics.Train.Accuracy * 100:0.0}");
            }
            else if (metrics.Bottleneck != null && metrics.Bottleneck.Index % 25 == 0)
            {
                WriteLog($"Görüntü özellikleri çıkarılıyor... ({metrics.Bottleneck.Index})");
            }
        }

        private void WriteLog(string message)
        {
            Log?.Invoke($"[{DateTime.Now:HH:mm:ss}] {message}");
        }
    }
}
