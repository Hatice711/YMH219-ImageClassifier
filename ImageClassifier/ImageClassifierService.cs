using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifier
{
    // Eğitilmiş modeli yükleyip görüntüler için tahmin yapan sınıf
    public class ImageClassifierService : IDisposable
    {
        private readonly MLContext mlContext = new MLContext();
        private PredictionEngine<ImageInput, ModelOutput>? engine;
        private string[] classNames = Array.Empty<string>();

        public bool IsLoaded => engine != null;
        public IReadOnlyList<string> ClassNames => classNames;
        public string ModelPath { get; private set; } = "";

        // Kategori adlarının modelin yanında saklandığı dosya (model.zip -> model.labels.txt)
        public static string GetLabelsPath(string modelPath)
        {
            return Path.ChangeExtension(modelPath, ".labels.txt");
        }

        public void Load(string modelPath)
        {
            if (!File.Exists(modelPath))
                throw new FileNotFoundException("Model dosyası bulunamadı.", modelPath);

            ITransformer model;
            try
            {
                model = mlContext.Model.Load(modelPath, out _);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                throw new InvalidDataException("Model dosyası okunamadı ya da geçerli bir ML.NET modeli değil.", ex);
            }

            engine?.Dispose();
            engine = mlContext.Model.CreatePredictionEngine<ImageInput, ModelOutput>(model);
            classNames = ReadClassNames(modelPath, engine.OutputSchema);
            ModelPath = modelPath;
        }

        // Görüntünün baytlarından tahmin yapar
        public PredictionResult Predict(byte[] imageBytes)
        {
            if (engine == null)
                throw new InvalidOperationException("Önce bir model yüklenmeli.");

            ModelOutput output = engine.Predict(new ImageInput { Image = imageBytes });

            List<ClassScore> scores = output.Score
                .Select((probability, index) => new ClassScore(
                    index < classNames.Length ? classNames[index] : $"Sınıf {index + 1}", probability))
                .OrderByDescending(s => s.Probability)
                .ToList();

            float confidence = scores.Count > 0 ? scores[0].Probability : 0;
            return new PredictionResult(output.PredictedLabel, confidence, scores);
        }

        // Kategori adlarını önce modelin içinden, olmazsa yanındaki .labels.txt dosyasından okur
        private static string[] ReadClassNames(string modelPath, DataViewSchema schema)
        {
            try
            {
                VBuffer<ReadOnlyMemory<char>> slotNames = default;
                schema["Score"].GetSlotNames(ref slotNames);
                string[] names = slotNames.DenseValues().Select(n => n.ToString()).ToArray();
                if (names.Length > 0 && names.All(n => n.Length > 0))
                    return names;
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                // modelde kategori adı yoksa dosyadan okunacak
            }

            string labelsPath = GetLabelsPath(modelPath);
            return File.Exists(labelsPath) ? File.ReadAllLines(labelsPath) : Array.Empty<string>();
        }

        public void Dispose()
        {
            engine?.Dispose();
        }
    }
}
