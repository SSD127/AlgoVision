using AlgoVision.Core.Enums;

namespace AlgoVision.Engine.Complexity;

public class ComplexityAnalyzer
{
    public double ComputeTheoreticalOperations(AlgorithmType type, int n)
    {
        if (n <= 1) return 1;
        return type switch
        {
            AlgorithmType.BinarySearch => Math.Log2(n),
            AlgorithmType.LinearSearch or AlgorithmType.BstInorderTraversal or AlgorithmType.BstPreorderTraversal or AlgorithmType.BstPostorderTraversal => n,
            AlgorithmType.MergeSort or AlgorithmType.QuickSort or AlgorithmType.HeapSort => n * Math.Log2(n),
            AlgorithmType.BubbleSort or AlgorithmType.SelectionSort or AlgorithmType.InsertionSort => (double)n * n,
            AlgorithmType.FloydWarshall => (double)n * n * n,
            _ => n * Math.Log2(n)
        };
    }

    public string FormatBigOComparisonNote(string algorithmName, string best, string avg, string worst, string space) =>
        $"{algorithmName}: En İyi {best} | Ortalama {avg} | En Kötü {worst} | Bellek {space}";
}
