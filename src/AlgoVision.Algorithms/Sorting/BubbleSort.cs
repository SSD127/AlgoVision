using System.Diagnostics;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Sorting;

public class BubbleSort : SortingAlgorithmBase
{
    public override string Name => "Bubble Sort";
    public override AlgorithmType Type => AlgorithmType.BubbleSort;
    public override string Description => "Komşu iki elemanı karşılaştırıp sırası bozuksa yer değiştiren en klasik sıralama algoritması.";
    public override string Pseudocode =>
@"for i = 0 to n-1:
    for j = 0 to n-i-2:
        if arr[j] > arr[j+1]:
            swap(arr[j], arr[j+1])";

    public override string BestCaseComplexity => "Ω(n)";
    public override string AverageCaseComplexity => "Θ(n²)";
    public override string WorstCaseComplexity => "O(n²)";
    public override string SpaceComplexity => "O(1)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var array = ExtractArray(input);
        var steps = new List<SimulationStep>();
        var n = array.Length;
        var stepNum = 1;
        long comparisons = 0;
        long swaps = 0;
        long ops = 0;

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Highlight,
            Array.Empty<int>(),
            SerializeState(array),
            $"Başlangıç dizisi yüklendi ({n} eleman).",
            new MetricsSnapshot(comparisons, swaps, ops, 0)
        ));

        for (int i = 0; i < n - 1; i++)
        {
            bool swapped = false;
            for (int j = 0; j < n - i - 1; j++)
            {
                comparisons++;
                ops++;

                // Compare step
                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Compare,
                    new[] { j, j + 1 },
                    SerializeState(array),
                    $"İndeks {j} ({array[j]}) ile indeks {j + 1} ({array[j + 1]}) karşılaştırılıyor.",
                    new MetricsSnapshot(comparisons, swaps, ops, 0)
                ));

                if (array[j] > array[j + 1])
                {
                    Swap(array, j, j + 1);
                    swaps++;
                    ops++;
                    swapped = true;

                    // Swap step
                    steps.Add(new SimulationStep(
                        stepNum++,
                        StepOperationType.Swap,
                        new[] { j, j + 1 },
                        SerializeState(array),
                        $"{array[j + 1]} > {array[j]} olduğu için yer değiştirildi.",
                        new MetricsSnapshot(comparisons, swaps, ops, 0)
                    ));
                }
            }

            // Mark sorted
            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.MarkSorted,
                new[] { n - i - 1 },
                SerializeState(array),
                $"İndeks {n - i - 1} ({array[n - i - 1]}) doğru yerine yerleşti.",
                new MetricsSnapshot(comparisons, swaps, ops, 0)
            ));

            if (!swapped) break;
        }

        // Final Complete step
        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            Enumerable.Range(0, n).ToArray(),
            SerializeState(array),
            $"Bubble Sort tamamlandı! Toplam karşılaştırma: {comparisons}, Yer değiştirme: {swaps}.",
            new MetricsSnapshot(comparisons, swaps, ops, 0)
        ));

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var array = ExtractArray(input);
        var n = array.Length;
        long comparisons = 0;
        long swaps = 0;
        long ops = 0;

        var sw = Stopwatch.StartNew();
        for (int i = 0; i < n - 1; i++)
        {
            bool swapped = false;
            for (int j = 0; j < n - i - 1; j++)
            {
                comparisons++;
                ops++;
                if (array[j] > array[j + 1])
                {
                    Swap(array, j, j + 1);
                    swaps++;
                    ops++;
                    swapped = true;
                }
            }
            if (!swapped) break;
        }
        sw.Stop();

        return new MetricsSnapshot(comparisons, swaps, ops, sw.Elapsed.TotalMilliseconds);
    }
}
