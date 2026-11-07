using System.Diagnostics;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Sorting;

public class QuickSort : SortingAlgorithmBase
{
    public override string Name => "Quick Sort";
    public override AlgorithmType Type => AlgorithmType.QuickSort;
    public override string Description => "Pivot eleman belirleyip diziyi bölen, pratikte en hızlı çalışan özyinelemeli sıralama algoritmalarından biridir.";
    public override string Pseudocode =>
@"QuickSort(arr, low, high):
    if low < high:
        pi = Partition(arr, low, high)
        QuickSort(arr, low, pi - 1)
        QuickSort(arr, pi + 1, high)";

    public override string BestCaseComplexity => "Ω(n log n)";
    public override string AverageCaseComplexity => "Θ(n log n)";
    public override string WorstCaseComplexity => "O(n²)";
    public override string SpaceComplexity => "O(log n)";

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

        int Partition(int low, int high)
        {
            int pivot = array[high];
            int i = low - 1;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.PivotSelect,
                new[] { high },
                SerializeState(array),
                $"Pivot seçildi: {pivot} (indeks {high}). [{low}..{high}] aralığı bölümleniyor.",
                new MetricsSnapshot(comparisons, swaps, ops, 0)
            ));

            for (int j = low; j < high; j++)
            {
                comparisons++;
                ops++;

                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Compare,
                    new[] { j, high },
                    SerializeState(array),
                    $"Eleman {array[j]} (indeks {j}) pivot {pivot} ile karşılaştırılıyor.",
                    new MetricsSnapshot(comparisons, swaps, ops, 0)
                ));

                if (array[j] < pivot)
                {
                    i++;
                    if (i != j)
                    {
                        Swap(array, i, j);
                        swaps++;
                        ops++;

                        steps.Add(new SimulationStep(
                            stepNum++,
                            StepOperationType.Swap,
                            new[] { i, j },
                            SerializeState(array),
                            $"{array[j]} < {pivot} olduğu için indeks {i} ile {j} yer değiştirdi.",
                            new MetricsSnapshot(comparisons, swaps, ops, 0)
                        ));
                    }
                }
            }

            Swap(array, i + 1, high);
            swaps++;
            ops++;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.MarkSorted,
                new[] { i + 1 },
                SerializeState(array),
                $"Pivot ({pivot}) nihai konumu olan indeks {i + 1}'e yerleştirildi.",
                new MetricsSnapshot(comparisons, swaps, ops, 0)
            ));

            return i + 1;
        }

        void Sort(int low, int high)
        {
            if (low < high)
            {
                int pi = Partition(low, high);
                Sort(low, pi - 1);
                Sort(pi + 1, high);
            }
            else if (low == high && low >= 0 && low < n)
            {
                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.MarkSorted,
                    new[] { low },
                    SerializeState(array),
                    $"İndeks {low} sıralandı.",
                    new MetricsSnapshot(comparisons, swaps, ops, 0)
                ));
            }
        }

        Sort(0, n - 1);

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            Enumerable.Range(0, n).ToArray(),
            SerializeState(array),
            $"Quick Sort tamamlandı! Karşılaştırma: {comparisons}, Yer değiştirme: {swaps}.",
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

        int Partition(int low, int high)
        {
            int pivot = array[high];
            int i = low - 1;
            for (int j = low; j < high; j++)
            {
                comparisons++;
                ops++;
                if (array[j] < pivot)
                {
                    i++;
                    if (i != j)
                    {
                        Swap(array, i, j);
                        swaps++;
                        ops++;
                    }
                }
            }
            Swap(array, i + 1, high);
            swaps++;
            ops++;
            return i + 1;
        }

        void Sort(int low, int high)
        {
            if (low < high)
            {
                int pi = Partition(low, high);
                Sort(low, pi - 1);
                Sort(pi + 1, high);
            }
        }

        var sw = Stopwatch.StartNew();
        Sort(0, n - 1);
        sw.Stop();

        return new MetricsSnapshot(comparisons, swaps, ops, sw.Elapsed.TotalMilliseconds);
    }
}
