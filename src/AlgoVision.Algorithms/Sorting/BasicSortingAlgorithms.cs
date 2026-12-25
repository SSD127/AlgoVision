using System.Diagnostics;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Sorting;

public class BubbleSort : SortingAlgorithmBase
{
    public override string Name => "Bubble Sort";
    public override AlgorithmType Type => AlgorithmType.BubbleSort;
    public override string Description => "Komşu elemanları karşılaştırıp sırası bozuk olanları yer değiştirerek en büyük elemanı sona taşır.";
    public override string Pseudocode =>
@"for i = 0 to n - 2:
    swapped = false
    for j = 0 to n - i - 2:
        if A[j] > A[j + 1]:
            swap(A[j], A[j + 1])
            swapped = true
    if not swapped: break";
    public override string BestCaseComplexity => "Ω(n)";
    public override string AverageCaseComplexity => "Θ(n²)";
    public override string WorstCaseComplexity => "O(n²)";
    public override string SpaceComplexity => "O(1)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var arr = ExtractIntArray(input);
        var trivial = HandleTrivialArray(arr, Name);
        if (trivial != null) return trivial;

        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0, swaps = 0;
        int n = arr.Length;

        for (int i = 0; i < n - 1; i++)
        {
            bool swapped = false;
            for (int j = 0; j < n - i - 1; j++)
            {
                comparisons++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Compare, new[] { j, j + 1 }, arr,
                    $"Karşılaştırılıyor: A[{j}]={arr[j]} ve A[{j + 1}]={arr[j + 1]}", comparisons, swaps));

                if (arr[j] > arr[j + 1])
                {
                    Swap(arr, j, j + 1);
                    swaps++;
                    swapped = true;
                    steps.Add(CreateStep(stepNum++, StepOperationType.Swap, new[] { j, j + 1 }, arr,
                        $"Yer değiştirildi: A[{j}] ↔ A[{j + 1}]", comparisons, swaps));
                }
            }

            steps.Add(CreateStep(stepNum++, StepOperationType.MarkSorted, new[] { n - i - 1 }, arr,
                $"Eleman A[{n - i - 1}]={arr[n - i - 1]} kesin konumuna yerleşti.", comparisons, swaps));

            if (!swapped) break;
        }

        steps.Add(CreateStep(stepNum, StepOperationType.Complete, Enumerable.Range(0, n).ToArray(), arr,
            "Bubble Sort tamamlandı.", comparisons, swaps));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var arr = ExtractIntArray(input);
        long comparisons = 0, swaps = 0;
        var sw = Stopwatch.StartNew();

        for (int i = 0; i < arr.Length - 1; i++)
        {
            bool swapped = false;
            for (int j = 0; j < arr.Length - i - 1; j++)
            {
                comparisons++;
                if (arr[j] > arr[j + 1])
                {
                    Swap(arr, j, j + 1);
                    swaps++;
                    swapped = true;
                }
            }
            if (!swapped) break;
        }

        sw.Stop();
        return new MetricsSnapshot(comparisons, swaps, comparisons + swaps, sw.Elapsed.TotalMilliseconds, 64);
    }
}

public class SelectionSort : SortingAlgorithmBase
{
    public override string Name => "Selection Sort";
    public override AlgorithmType Type => AlgorithmType.SelectionSort;
    public override string Description => "Her geçişte sıralanmamış kısımdaki en küçük elemanı bulup başa yerleştirir.";
    public override string Pseudocode =>
@"for i = 0 to n - 2:
    minIdx = i
    for j = i + 1 to n - 1:
        if A[j] < A[minIdx]:
            minIdx = j
    swap(A[i], A[minIdx])";
    public override string BestCaseComplexity => "Ω(n²)";
    public override string AverageCaseComplexity => "Θ(n²)";
    public override string WorstCaseComplexity => "O(n²)";
    public override string SpaceComplexity => "O(1)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var arr = ExtractIntArray(input);
        var trivial = HandleTrivialArray(arr, Name);
        if (trivial != null) return trivial;

        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0, swaps = 0;
        int n = arr.Length;

        for (int i = 0; i < n - 1; i++)
        {
            int minIdx = i;
            for (int j = i + 1; j < n; j++)
            {
                comparisons++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Compare, new[] { minIdx, j }, arr,
                    $"En küçük aday A[{minIdx}]={arr[minIdx]} ile A[{j}]={arr[j]} karşılaştırılıyor.", comparisons, swaps));
                if (arr[j] < arr[minIdx]) minIdx = j;
            }

            if (minIdx != i)
            {
                Swap(arr, i, minIdx);
                swaps++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Swap, new[] { i, minIdx }, arr,
                    $"En küçük eleman A[{i}] ile A[{minIdx}] yer değiştirildi.", comparisons, swaps));
            }

            steps.Add(CreateStep(stepNum++, StepOperationType.MarkSorted, new[] { i }, arr,
                $"A[{i}]={arr[i]} sıralı bölüme eklendi.", comparisons, swaps));
        }

        steps.Add(CreateStep(stepNum, StepOperationType.Complete, Enumerable.Range(0, n).ToArray(), arr,
            "Selection Sort tamamlandı.", comparisons, swaps));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var arr = ExtractIntArray(input);
        long comparisons = 0, swaps = 0;
        var sw = Stopwatch.StartNew();

        for (int i = 0; i < arr.Length - 1; i++)
        {
            int minIdx = i;
            for (int j = i + 1; j < arr.Length; j++)
            {
                comparisons++;
                if (arr[j] < arr[minIdx]) minIdx = j;
            }
            if (minIdx != i)
            {
                Swap(arr, i, minIdx);
                swaps++;
            }
        }

        sw.Stop();
        return new MetricsSnapshot(comparisons, swaps, comparisons + swaps, sw.Elapsed.TotalMilliseconds, 64);
    }
}

public class InsertionSort : SortingAlgorithmBase
{
    public override string Name => "Insertion Sort";
    public override AlgorithmType Type => AlgorithmType.InsertionSort;
    public override string Description => "Sıralı alt diziyi büyüterek her yeni elemanı doğru konumuna ekler.";
    public override string Pseudocode =>
@"for i = 1 to n - 1:
    key = A[i]
    j = i - 1
    while j >= 0 and A[j] > key:
        A[j + 1] = A[j]
        j = j - 1
    A[j + 1] = key";
    public override string BestCaseComplexity => "Ω(n)";
    public override string AverageCaseComplexity => "Θ(n²)";
    public override string WorstCaseComplexity => "O(n²)";
    public override string SpaceComplexity => "O(1)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var arr = ExtractIntArray(input);
        var trivial = HandleTrivialArray(arr, Name);
        if (trivial != null) return trivial;

        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0, swaps = 0;
        int n = arr.Length;

        for (int i = 1; i < n; i++)
        {
            int key = arr[i];
            int j = i - 1;
            steps.Add(CreateStep(stepNum++, StepOperationType.PivotSelect, new[] { i }, arr,
                $"Eklenecek anahtar değer seçildi: key={key} (indeks {i}).", comparisons, swaps));

            while (j >= 0)
            {
                comparisons++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Compare, new[] { j, j + 1 }, arr,
                    $"A[{j}]={arr[j]} > {key} kontrolü.", comparisons, swaps));

                if (arr[j] <= key) break;

                arr[j + 1] = arr[j];
                swaps++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Overwrite, new[] { j + 1 }, arr,
                    $"A[{j}] sağa kaydırıldı.", comparisons, swaps));
                j--;
            }

            arr[j + 1] = key;
            steps.Add(CreateStep(stepNum++, StepOperationType.Overwrite, new[] { j + 1 }, arr,
                $"Anahtar {key}, indeks {j + 1} konumuna yerleştirildi.", comparisons, swaps));
        }

        steps.Add(CreateStep(stepNum, StepOperationType.Complete, Enumerable.Range(0, n).ToArray(), arr,
            "Insertion Sort tamamlandı.", comparisons, swaps));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var arr = ExtractIntArray(input);
        long comparisons = 0, swaps = 0;
        var sw = Stopwatch.StartNew();

        for (int i = 1; i < arr.Length; i++)
        {
            int key = arr[i];
            int j = i - 1;
            while (j >= 0)
            {
                comparisons++;
                if (arr[j] <= key) break;
                arr[j + 1] = arr[j];
                swaps++;
                j--;
            }
            arr[j + 1] = key;
        }

        sw.Stop();
        return new MetricsSnapshot(comparisons, swaps, comparisons + swaps, sw.Elapsed.TotalMilliseconds, 64);
    }
}
