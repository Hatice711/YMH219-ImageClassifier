namespace ImageClassifier
{
    // Tek bir kategorinin olasılığı
    public record ClassScore(string Label, float Probability);

    // Bir görüntünün tahmin sonucu: en olası etiket, güven skoru ve tüm kategorilerin olasılıkları
    public record PredictionResult(string Label, float Confidence, List<ClassScore> AllScores);

    // Toplu tahminde bir dosyanın sonucu
    public record BatchResult(string FileName, string Label, float Confidence);

    // Eğitim sonucu özeti
    public record TrainingResult(int ImageCount, string[] Classes, double Accuracy, int TestImageCount, TimeSpan Duration);
}
