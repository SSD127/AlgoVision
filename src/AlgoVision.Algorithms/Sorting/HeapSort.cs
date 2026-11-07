using System.Diagnostics;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Sorting;

public class HeapSort : SortingAlgorithmBase
{
    public override string Name => "Heap Sort";
    public override AlgorithmType Type => AlgorithmType.HeapSort;
    public override string Description => "Max-Heap veri yapısını kullanarak en büyük elemanı tepeye çıkaran ve ardından sırayla sona alan O(n log n) sıralama algoritması.";
    public override string Pseudocode =>
@"HeapSort(arr):
    BuildMaxHeap(arr)
    for i = n-1 down to 1:
        swap(arr[0], arr[i])
        Heapify(arr, i, 0)";

    public override string BestCaseComplexity => "Ω(n log n)";
    public override string AverageCaseComplexity => "Θ(n log n)";
    public override string WorstCaseComplexity => "O(n log n)";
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
            $"Dizi hazırlandı ({n} eleman). Max-Heap oluşturuluyor.",
            new MetricsSnapshot(comparisons, swaps, ops, 0)
        ));

        void Heapify(int heapSize, int rootIdx)
        {
            int largest = rootIdx;
            int left = 2 * rootIdx + 1;
            int right = 2 * rootIdx + 2;

            if (left < heapSize)
            {
                comparisons++;
                ops++;
                if (array[left] > array[largest]) largest = left;
            }

            if (right < heapSize)
            {
                comparisons++;
                ops++;
                if (array[right] > array[largest]) largest = right;
            }

            if (largest != rootIdx)
            {
                Swap(array, rootIdx, largest);
                swaps++;
                ops++;

                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Swap,
                    new[] { rootIdx, largest },
                    SerializeState(array),
                    $"Heapify: {array[rootIdx]} ile {array[largest]} yer değiştirdi.",
                    new MetricsSnapshot(comparisons, swaps, ops, 0)
                ));

                Heapify(heapSize, largest);
            }
        }

        // Build max heap
        for (int i = n / 2 - 1; i >= 0; i--)
        {
            Heapify(n, i);
        }

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Highlight,
            Enumerable.Range(0, n).ToArray(),
            SerializeState(array),
            "Max-Heap başarıyla oluşturuldu.",
            new MetricsSnapshot(comparisons, swaps, ops, 0)
        ));

        // One by one extract elements
        for (int i = n - 1; i > 0; i--)
        {
            Swap(array, 0, i);
            swaps++;
            ops++;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.MarkSorted,
                new[] { i },
                SerializeState(array),
                $"En büyük eleman ({array[i]}) dizinin sonuna taşındı (indeks {i}).",
                new MetricsSnapshot(comparisons, swaps, ops, 0)
            ));

            Heapify(i, 0);
        }

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            Enumerable.Range(0, n).ToArray(),
            SerializeState(array),
            $"Heap Sort tamamlandı! Karşılaştırma: {comparisons}, Yer değiştirme: {swaps}.",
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

        void Heapify(int heapSize, int rootIdx)
        {
            int largest = rootIdx;
            int left = 2 * rootIdx + 1;
            int right = 2 * rootIdx + 2;

            if (left < heapSize)
            {
                comparisons++;
                ops++;
                if (array[left] > array[largest]) largest = left;
            }

            if (right < heapSize)
            {
                comparisons++;
                ops++;
                if (array[right] > array[largest]) largest = right;
            }

            if (largest != rootIdx)
            {
                Swap(array, rootIdx, largest);
                swaps++;
                ops++;
                Heapify(heapSize, largest);
            }
        }

        var sw = Stopwatch.StartNew();
        for (int i = n / 2 - 1; i >= 0; i--) Heapify(n, i);
        for (int i = n - 1; i > 0; i--)
        {
            Swap(array, 0, i);
            swaps++;
            ops++;
            Heapify(i, 0);
        }
        sw.Stop();

        return new MetricsSnapshot(comparisons, swaps, ops, sw.Elapsed.TotalMilliseconds);
    }
}
