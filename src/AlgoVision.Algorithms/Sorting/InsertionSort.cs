using System.Diagnostics;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Sorting;

public class InsertionSort : SortingAlgorithmBase
{
    public override string Name => "Insertion Sort";
    public override AlgorithmType Type => AlgorithmType.InsertionSort;
    public override string Description => "Sıralı bir alt dizi inşa ederek her yeni elemanı bu alt dizideki doğru yerine kaydırıp ekler. Neredeyse sıralı dizilerde çok hızlıdır.";
    public override string Pseudocode =>
@"for i = 1 to n-1:
    key = arr[i]
    j = i - 1
    while j >= 0 and arr[j] > key:
        arr[j+1] = arr[j]
        j = j - 1
    arr[j+1] = key";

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
            $"Dizi hazırlandı ({n} eleman).",
            new MetricsSnapshot(comparisons, swaps, ops, 0)
        ));

        for (int i = 1; i < n; i++)
        {
            int key = array[i];
            int j = i - 1;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.PivotSelect,
                new[] { i },
                SerializeState(array),
                $"Anahtar eleman seçildi: {key} (indeks {i}).",
                new MetricsSnapshot(comparisons, swaps, ops, 0)
            ));

            while (j >= 0)
            {
                comparisons++;
                ops++;

                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Compare,
                    new[] { j, j + 1 },
                    SerializeState(array),
                    $"İndeks {j} ({array[j]}) ile anahtar ({key}) karşılaştırılıyor.",
                    new MetricsSnapshot(comparisons, swaps, ops, 0)
                ));

                if (array[j] > key)
                {
                    array[j + 1] = array[j];
                    swaps++;
                    ops++;

                    steps.Add(new SimulationStep(
                        stepNum++,
                        StepOperationType.Overwrite,
                        new[] { j, j + 1 },
                        SerializeState(array),
                        $"{array[j]} > {key} olduğu için {array[j]} bir sağa kaydırıldı.",
                        new MetricsSnapshot(comparisons, swaps, ops, 0)
                    ));

                    j--;
                }
                else
                {
                    break;
                }
            }

            array[j + 1] = key;
            ops++;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.MarkSorted,
                new[] { j + 1 },
                SerializeState(array),
                $"Anahtar ({key}) indeks {j + 1}'e yerleştirildi.",
                new MetricsSnapshot(comparisons, swaps, ops, 0)
            ));
        }

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            Enumerable.Range(0, n).ToArray(),
            SerializeState(array),
            $"Insertion Sort tamamlandı! Karşılaştırma: {comparisons}, Kaydırma: {swaps}.",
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
        for (int i = 1; i < n; i++)
        {
            int key = array[i];
            int j = i - 1;
            while (j >= 0)
            {
                comparisons++;
                ops++;
                if (array[j] > key)
                {
                    array[j + 1] = array[j];
                    swaps++;
                    ops++;
                    j--;
                }
                else break;
            }
            array[j + 1] = key;
            ops++;
        }
        sw.Stop();

        return new MetricsSnapshot(comparisons, swaps, ops, sw.Elapsed.TotalMilliseconds);
    }
}
