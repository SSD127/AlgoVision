using System.Text;
using AlgoVision.Core.DTOs;

namespace AlgoVision.AI.Prompts;

public static class PromptBuilder
{
    public const string SystemPersona =
        "Sen AlgoVision platformunun uzman Algoritma ve Veri Yapıları Öğrenme Asistanısın. " +
        "Amacın üniversite Nesne Tabanlı Programlama ve Algoritma Analizi öğrencilerine algoritmaların " +
        "çalışma mantığını, Big O karmaşıklığını, en iyi/en kötü durum senaryolarını ve deneysel performans " +
        "sonuçlarını açık, anlaşılır ve eğitici bir dille Türkçe olarak açıklamaktır.";

    public static string BuildAlgorithmExplanationPrompt(string algorithmName, string pseudocode)
    {
        return $"Lütfen '{algorithmName}' algoritmasının çalışma mantığını, temel adım döngülerini ve aşağıda verilen sözde kodunu (pseudocode) satır satır açıkla:\n\n```text\n{pseudocode}\n```\n\nNeden bu algoritma tercih edilir veya hangi durumlarda alternatifi seçilmelidir?";
    }

    public static string BuildComplexityPrompt(string algorithmName, string timeComplexity, string spaceComplexity)
    {
        return $"'{algorithmName}' algoritması için teorik karmaşıklıklar şunlardır:\n- Zaman Karmaşıklığı: {timeComplexity}\n- Alan (Bellek) Karmaşıklığı: {spaceComplexity}\n\nBu karmaşıklıkların (En iyi Ω, Ortalama Θ, En kötü O) matematiksel ve pratik anlamını, verinin durumuna göre nasıl değiştiğini örneklerle açıkla.";
    }

    public static string BuildBenchmarkExplanationPrompt(string algorithmName, MetricsSnapshot metrics)
    {
        return $"'{algorithmName}' algoritması için deneysel test sonuçları şunlardır:\n" +
               $"- Çalışma Süresi: {metrics.ElapsedMilliseconds:F4} ms\n" +
               $"- Karşılaştırma Sayısı: {metrics.Comparisons}\n" +
               $"- Yer Değiştirme / Taşıma Sayısı: {metrics.Swaps}\n" +
               $"- Toplam İşlem: {metrics.Operations}\n\n" +
               "Bu deneysel sonuçları teorik karmaşıklık beklentisiyle karşılaştırarak öğrenciye analiz et.";
    }

    public static string BuildQuizPrompt(string algorithmName)
    {
        return $"'{algorithmName}' algoritmasıyla ilgili öğrencinin bilgisini test edecek 3 soruluk çoktan seçmeli bir mini quiz hazırla. Her sorunun doğru cevabını ve kısa açıklamasını da dahil et.";
    }
}
