using System.Diagnostics;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Sorting;

public class MergeSort : SortingAlgorithmBase
{
    public override string Name => "Merge Sort";
    public override AlgorithmType Type => AlgorithmType.MergeSort;
    public override string Description => "Böl ve yönet (Divide and Conquer) paradigmasını kullanan stabil, garantili O(n log n) karmaşıklıklı sıralama algoritması.";
    public override string Pseudocode =>
@"MergeSort(arr, left, right):
    if left < right:
        mid = (left + right) / 2
        MergeSort(arr, left, mid)
        MergeSort(arr, mid+1, right)
        Merge(arr, left, mid, right)";

    public override string BestCaseComplexity => "Ω(n log n)";
    public override string AverageCaseComplexity => "Θ(n log n)";
    public override string WorstCaseComplexity => "O(n log n)";
    public override string SpaceComplexity => "O(n)";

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

        void Merge(int left, int mid, int right)
        {
            int n1 = mid - left + 1;
            int n2 = right - mid;

            int[] leftArr = new int[n1];
            int[] rightArr = new int[n2];

            Array.Copy(array, left, leftArr, 0, n1);
            Array.Copy(array, mid + 1, rightArr, 0, n2);

            int i = 0, j = 0, k = left;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.Highlight,
                Enumerable.Range(left, right - left + 1).ToArray(),
                SerializeState(array),
                $"Alt diziler birleştiriliyor: [{left}..{mid}] ve [{mid + 1}..{right}].",
                new MetricsSnapshot(comparisons, swaps, ops, 0)
            ));

            while (i < n1 && j < n2)
            {
                comparisons++;
                ops++;

                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Compare,
                    new[] { left + i, mid + 1 + j },
                    SerializeState(array),
                    $"Sol alt dizi ({leftArr[i]}) ile sağ alt dizi ({rightArr[j]}) karşılaştırılıyor.",
                    new MetricsSnapshot(comparisons, swaps, ops, 0)
                ));

                if (leftArr[i] <= rightArr[j])
                {
                    array[k] = leftArr[i];
                    i++;
                }
                else
                {
                    array[k] = rightArr[j];
                    j++;
                }
                swaps++; // data assignment/movement
                ops++;

                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Overwrite,
                    new[] { k },
                    SerializeState(array),
                    $"İndeks {k} değerine {array[k]} yazıldı.",
                    new MetricsSnapshot(comparisons, swaps, ops, 0)
                ));

                k++;
            }

            while (i < n1)
            {
                array[k] = leftArr[i];
                i++;
                k++;
                swaps++;
                ops++;
            }

            while (j < n2)
            {
                array[k] = rightArr[j];
                j++;
                k++;
                swaps++;
                ops++;
            }

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.MarkSorted,
                Enumerable.Range(left, right - left + 1).ToArray(),
                SerializeState(array),
                $"[{left}..{right}] aralığı başarıyla birleştirildi.",
                new MetricsSnapshot(comparisons, swaps, ops, 0)
            ));
        }

        void Sort(int left, int right)
        {
            if (left < right)
            {
                int mid = left + (right - left) / 2;
                Sort(left, mid);
                Sort(mid + 1, right);
                Merge(left, mid, right);
            }
        }

        Sort(0, n - 1);

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            Enumerable.Range(0, n).ToArray(),
            SerializeState(array),
            $"Merge Sort tamamlandı! Karşılaştırma: {comparisons}, Veri taşıma: {swaps}.",
            new MetricsSnapshot(comparisons, swaps, ops, 0)
        ));

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var array = ExtractArray(input);
        var n = array.Length;
        long comparisons = 0;
        long moves = 0;
        long ops = 0;

        void Merge(int left, int mid, int right)
        {
            int n1 = mid - left + 1;
            int n2 = right - mid;
            int[] leftArr = new int[n1];
            int[] rightArr = new int[n2];
            Array.Copy(array, left, leftArr, 0, n1);
            Array.Copy(array, mid + 1, rightArr, 0, n2);

            int i = 0, j = 0, k = left;
            while (i < n1 && j < n2)
            {
                comparisons++;
                ops++;
                if (leftArr[i] <= rightArr[j])
                {
                    array[k++] = leftArr[i++];
                }
                else
                {
                    array[k++] = rightArr[j++];
                }
                moves++;
                ops++;
            }
            while (i < n1) { array[k++] = leftArr[i++]; moves++; ops++; }
            while (j < n2) { array[k++] = rightArr[j++]; moves++; ops++; }
        }

        void Sort(int left, int right)
        {
            if (left < right)
            {
                int mid = left + (right - left) / 2;
                Sort(left, mid);
                Sort(mid + 1, right);
                Merge(left, mid, right);
            }
        }

        var sw = Stopwatch.StartNew();
        Sort(0, n - 1);
        sw.Stop();

        return new MetricsSnapshot(comparisons, moves, ops, sw.Elapsed.TotalMilliseconds);
    }
}
