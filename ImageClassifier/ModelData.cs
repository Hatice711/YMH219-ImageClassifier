namespace ImageClassifier
{
    // Eğitim verisindeki tek bir görüntü: dosya yolu ve etiketi (klasör adı = kategori)
    public class ImageData
    {
        public string ImagePath { get; set; } = "";
        public string Label { get; set; } = "";
    }

    // Tahmin sırasında modele verilen girdi: görüntünün ham baytları
    public class ImageInput
    {
        public byte[] Image { get; set; } = Array.Empty<byte>();
    }

    // Modelin çıktısı: tahmin edilen etiket ve her kategorinin olasılığı
    public class ModelOutput
    {
        public string PredictedLabel { get; set; } = "";
        public float[] Score { get; set; } = Array.Empty<float>();
    }

    // Değerlendirme için: gerçek etiket ve modelin tahmini
    public class EvaluationRow
    {
        public string Label { get; set; } = "";
        public string PredictedLabel { get; set; } = "";
    }
}
