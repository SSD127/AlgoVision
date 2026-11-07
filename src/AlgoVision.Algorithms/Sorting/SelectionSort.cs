using System.Diagnostics;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Sorting;

public class SelectionSort : SortingAlgorithmBase
{
    public override string Name => "Selection Sort";
    public override AlgorithmType Type => AlgorithmType.SelectionSort;
    public override string Description => "Her adımda dizinin sıralanmamış kısmındaki en küçük elemanı bulup doğru pozisyona yerleştirir.";
    public override string Pseudocode =>
@"for i = 0 to n-1:
    min_idx = i
    for j = i+1 to n-1:
        if arr[j] < arr[min_idx]:
            min_idx = j
    swap(arr[i], arr[min_idx])";

    public override string BestCaseComplexity => "Ω(n²)";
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
            $"Dizi hazırlandı ({n} eleman).",
            new MetricsSnapshot(comparisons, swaps, ops, 0)
        ));

        for (int i = 0; i < n - 1; i++)
        {
            int minIdx = i;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.PivotSelect,
                new[] { minIdx },
                SerializeState(array),
                $"Şu anki minimum aday: indeks {minIdx} ({array[minIdx]}).",
                new MetricsSnapshot(comparisons, swaps, ops, 0)
            ));

            for (int j = i + 1; j < n; j++)
            {
                comparisons++;
                ops++;

                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Compare,
                    new[] { j, minIdx },
                    SerializeState(array),
                    $"İndeks {j} ({array[j]}) ile mevcut minimum {array[minIdx]} karşılaştırılıyor.",
                    new MetricsSnapshot(comparisons, swaps, ops, 0)
                ));

                if (array[j] < array[minIdx])
                {
                    minIdx = j;
                    steps.Add(new SimulationStep(
                        stepNum++,
                        StepOperationType.PivotSelect,
                        new[] { minIdx },
                        SerializeState(array),
                        $"Yeni minimum bulundu: indeks {minIdx} ({array[minIdx]}).",
                        new MetricsSnapshot(comparisons, swaps, ops, 0)
                    ));
                }
            }

            if (minIdx != i)
            {
                Swap(array, i, minIdx);
                swaps++;
                ops++;

                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Swap,
                    new[] { i, minIdx },
                    SerializeState(array),
                    $"En küçük eleman ({array[i]}) indeks {i}'ye taşındı.",
                    new MetricsSnapshot(comparisons, swaps, ops, 0)
                ));
            }

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.MarkSorted,
                new[] { i },
                SerializeState(array),
                $"İndeks {i} artık sıralı bölüme dahil edildi.",
                new MetricsSnapshot(comparisons, swaps, ops, 0)
            ));
        }

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            Enumerable.Range(0, n).ToArray(),
            SerializeState(array),
            $"Selection Sort tamamlandı! Karşılaştırma: {comparisons}, Yer değiştirme: {swaps}.",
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
            int minIdx = i;
            for (int j = i + 1; j < n; j++)
            {
                comparisons++;
                ops++;
                if (array[j] < array[minIdx]) minIdx = j;
            }
            if (minIdx != i)
            {
                Swap(array, i, minIdx);
                swaps++;
                ops++;
            }
        }
        sw.Stop();

        return new MetricsSnapshot(comparisons, swaps, ops, sw.Elapsed.TotalMilliseconds);
    }
}
