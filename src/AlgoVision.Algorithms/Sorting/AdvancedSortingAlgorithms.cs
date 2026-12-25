using System.Diagnostics;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Sorting;

public class MergeSort : SortingAlgorithmBase
{
    public override string Name => "Merge Sort";
    public override AlgorithmType Type => AlgorithmType.MergeSort;
    public override string Description => "Diziyi yarıya bölerek sıralayan ve birleştiren kararlı Divide & Conquer algoritması.";
    public override string Pseudocode =>
@"MergeSort(A, l, r):
    if l >= r: return
    mid = (l + r) / 2
    MergeSort(A, l, mid)
    MergeSort(A, mid + 1, r)
    Merge(A, l, mid, r)";
    public override string BestCaseComplexity => "Ω(n log n)";
    public override string AverageCaseComplexity => "Θ(n log n)";
    public override string WorstCaseComplexity => "O(n log n)";
    public override string SpaceComplexity => "O(n)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var arr = ExtractIntArray(input);
        var trivial = HandleTrivialArray(arr, Name);
        if (trivial != null) return trivial;

        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0, writes = 0;
        long auxBytes = (long)arr.Length * sizeof(int);

        void Sort(int left, int right)
        {
            if (left >= right) return;
            int mid = left + (right - left) / 2;
            Sort(left, mid);
            Sort(mid + 1, right);
            Merge(left, mid, right);
        }

        void Merge(int left, int mid, int right)
        {
            var leftArr = arr[left..(mid + 1)];
            var rightArr = arr[(mid + 1)..(right + 1)];
            int i = 0, j = 0, k = left;

            while (i < leftArr.Length && j < rightArr.Length)
            {
                comparisons++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Compare, new[] { left + i, mid + 1 + j }, arr,
                    $"Birleştirme: {leftArr[i]} vs {rightArr[j]}", comparisons, writes, auxBytes));

                arr[k] = leftArr[i] <= rightArr[j] ? leftArr[i++] : rightArr[j++];
                writes++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Overwrite, new[] { k }, arr,
                    $"A[{k}] = {arr[k]} yazıldı.", comparisons, writes, auxBytes));
                k++;
            }

            while (i < leftArr.Length)
            {
                arr[k] = leftArr[i++];
                writes++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Overwrite, new[] { k }, arr,
                    $"Sol kalan eleman A[{k}] = {arr[k]} yazıldı.", comparisons, writes, auxBytes));
                k++;
            }

            while (j < rightArr.Length)
            {
                arr[k] = rightArr[j++];
                writes++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Overwrite, new[] { k }, arr,
                    $"Sağ kalan eleman A[{k}] = {arr[k]} yazıldı.", comparisons, writes, auxBytes));
                k++;
            }
        }

        Sort(0, arr.Length - 1);
        steps.Add(CreateStep(stepNum, StepOperationType.Complete, Enumerable.Range(0, arr.Length).ToArray(), arr,
            "Merge Sort tamamlandı.", comparisons, writes, auxBytes));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var arr = ExtractIntArray(input);
        long comparisons = 0, writes = 0;
        var sw = Stopwatch.StartNew();

        var buffer = new int[arr.Length];
        void Sort(int left, int right)
        {
            if (left >= right) return;
            int mid = left + (right - left) / 2;
            Sort(left, mid);
            Sort(mid + 1, right);

            Array.Copy(arr, left, buffer, left, right - left + 1);
            int i = left, j = mid + 1, k = left;
            while (i <= mid && j <= right)
            {
                comparisons++;
                arr[k++] = buffer[i] <= buffer[j] ? buffer[i++] : buffer[j++];
                writes++;
            }
            while (i <= mid) { arr[k++] = buffer[i++]; writes++; }
            while (j <= right) { arr[k++] = buffer[j++]; writes++; }
        }

        if (arr.Length > 1) Sort(0, arr.Length - 1);
        sw.Stop();
        return new MetricsSnapshot(comparisons, writes, comparisons + writes, sw.Elapsed.TotalMilliseconds, (long)arr.Length * sizeof(int));
    }
}

public class QuickSort : SortingAlgorithmBase
{
    public override string Name => "Quick Sort";
    public override AlgorithmType Type => AlgorithmType.QuickSort;
    public override string Description => "Pivot eleman seçerek diziyi iki parçaya ayıran hızlı Divide & Conquer sıralama algoritması.";
    public override string Pseudocode =>
@"QuickSort(A, low, high):
    if low < high:
        p = Partition(A, low, high)
        QuickSort(A, low, p - 1)
        QuickSort(A, p + 1, high)";
    public override string BestCaseComplexity => "Ω(n log n)";
    public override string AverageCaseComplexity => "Θ(n log n)";
    public override string WorstCaseComplexity => "O(n²)";
    public override string SpaceComplexity => "O(log n)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var arr = ExtractIntArray(input);
        var trivial = HandleTrivialArray(arr, Name);
        if (trivial != null) return trivial;

        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0, swaps = 0;

        void Sort(int low, int high)
        {
            if (low >= high)
            {
                if (low == high)
                {
                    steps.Add(CreateStep(stepNum++, StepOperationType.MarkSorted, new[] { low }, arr,
                        $"A[{low}]={arr[low]} tek eleman olarak yerleşti.", comparisons, swaps));
                }
                return;
            }

            int p = Partition(low, high);
            Sort(low, p - 1);
            Sort(p + 1, high);
        }

        int Partition(int low, int high)
        {
            int pivot = arr[high];
            steps.Add(CreateStep(stepNum++, StepOperationType.PivotSelect, new[] { high }, arr,
                $"Pivot seçildi: A[{high}]={pivot}", comparisons, swaps));

            int i = low - 1;
            for (int j = low; j < high; j++)
            {
                comparisons++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Compare, new[] { j, high }, arr,
                    $"A[{j}]={arr[j]} <= pivot({pivot}) kontrolü.", comparisons, swaps));

                if (arr[j] <= pivot)
                {
                    i++;
                    if (i != j)
                    {
                        Swap(arr, i, j);
                        swaps++;
                        steps.Add(CreateStep(stepNum++, StepOperationType.Swap, new[] { i, j }, arr,
                            $"Yer değiştirildi: A[{i}] ↔ A[{j}]", comparisons, swaps));
                    }
                }
            }

            if (i + 1 != high)
            {
                Swap(arr, i + 1, high);
                swaps++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Swap, new[] { i + 1, high }, arr,
                    $"Pivot A[{i + 1}] konumuna yerleştirildi.", comparisons, swaps));
            }

            steps.Add(CreateStep(stepNum++, StepOperationType.MarkSorted, new[] { i + 1 }, arr,
                $"Pivot {pivot} kesin konumunda.", comparisons, swaps));
            return i + 1;
        }

        Sort(0, arr.Length - 1);
        steps.Add(CreateStep(stepNum, StepOperationType.Complete, Enumerable.Range(0, arr.Length).ToArray(), arr,
            "Quick Sort tamamlandı.", comparisons, swaps));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var arr = ExtractIntArray(input);
        long comparisons = 0, swaps = 0;
        var sw = Stopwatch.StartNew();

        void Sort(int low, int high)
        {
            while (low < high)
            {
                // Median-of-three pivot avoids stack overflow on already-sorted large benchmark arrays
                int mid = low + (high - low) / 2;
                if (arr[mid] < arr[low]) { Swap(arr, mid, low); swaps++; }
                if (arr[high] < arr[low]) { Swap(arr, high, low); swaps++; }
                if (arr[mid] < arr[high]) { Swap(arr, mid, high); swaps++; }

                int pivot = arr[high];
                int i = low - 1;
                for (int j = low; j < high; j++)
                {
                    comparisons++;
                    if (arr[j] <= pivot)
                    {
                        i++;
                        if (i != j) { Swap(arr, i, j); swaps++; }
                    }
                }
                Swap(arr, i + 1, high);
                swaps++;
                int p = i + 1;

                if (p - low < high - p)
                {
                    Sort(low, p - 1);
                    low = p + 1;
                }
                else
                {
                    Sort(p + 1, high);
                    high = p - 1;
                }
            }
        }

        if (arr.Length > 1) Sort(0, arr.Length - 1);
        sw.Stop();
        long logDepthBytes = (long)Math.Max(1, Math.Ceiling(Math.Log2(Math.Max(2, arr.Length)))) * 32;
        return new MetricsSnapshot(comparisons, swaps, comparisons + swaps, sw.Elapsed.TotalMilliseconds, logDepthBytes);
    }
}

public class HeapSort : SortingAlgorithmBase
{
    public override string Name => "Heap Sort";
    public override AlgorithmType Type => AlgorithmType.HeapSort;
    public override string Description => "Max-Heap veri yapısını kullanarak en büyük elemanı her adımda sona alır.";
    public override string Pseudocode =>
@"BuildMaxHeap(A)
for i = n - 1 downto 1:
    swap(A[0], A[i])
    Heapify(A, i, 0)";
    public override string BestCaseComplexity => "Ω(n log n)";
    public override string AverageCaseComplexity => "Θ(n log n)";
    public override string WorstCaseComplexity => "O(n log n)";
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

        void Heapify(int heapSize, int root)
        {
            int largest = root;
            int left = 2 * root + 1;
            int right = 2 * root + 2;

            if (left < heapSize)
            {
                comparisons++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Compare, new[] { left, largest }, arr,
                    $"Heapify: sol çocuk A[{left}]={arr[left]} vs kök A[{largest}]={arr[largest]}", comparisons, swaps));
                if (arr[left] > arr[largest]) largest = left;
            }

            if (right < heapSize)
            {
                comparisons++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Compare, new[] { right, largest }, arr,
                    $"Heapify: sağ çocuk A[{right}]={arr[right]} vs A[{largest}]={arr[largest]}", comparisons, swaps));
                if (arr[right] > arr[largest]) largest = right;
            }

            if (largest != root)
            {
                Swap(arr, root, largest);
                swaps++;
                steps.Add(CreateStep(stepNum++, StepOperationType.Swap, new[] { root, largest }, arr,
                    $"Heap düzenleme: A[{root}] ↔ A[{largest}]", comparisons, swaps));
                Heapify(heapSize, largest);
            }
        }

        for (int i = n / 2 - 1; i >= 0; i--) Heapify(n, i);

        for (int i = n - 1; i > 0; i--)
        {
            Swap(arr, 0, i);
            swaps++;
            steps.Add(CreateStep(stepNum++, StepOperationType.Swap, new[] { 0, i }, arr,
                $"En büyük eleman A[0]={arr[i]} sona taşındı.", comparisons, swaps));
            steps.Add(CreateStep(stepNum++, StepOperationType.MarkSorted, new[] { i }, arr,
                $"A[{i}]={arr[i]} kesin konumuna yerleşti.", comparisons, swaps));
            Heapify(i, 0);
        }

        steps.Add(CreateStep(stepNum, StepOperationType.Complete, Enumerable.Range(0, n).ToArray(), arr,
            "Heap Sort tamamlandı.", comparisons, swaps));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var arr = ExtractIntArray(input);
        long comparisons = 0, swaps = 0;
        var sw = Stopwatch.StartNew();
        int n = arr.Length;

        void Heapify(int heapSize, int root)
        {
            while (true)
            {
                int largest = root;
                int left = 2 * root + 1;
                int right = 2 * root + 2;

                if (left < heapSize) { comparisons++; if (arr[left] > arr[largest]) largest = left; }
                if (right < heapSize) { comparisons++; if (arr[right] > arr[largest]) largest = right; }
                if (largest == root) break;

                Swap(arr, root, largest);
                swaps++;
                root = largest;
            }
        }

        for (int i = n / 2 - 1; i >= 0; i--) Heapify(n, i);
        for (int i = n - 1; i > 0; i--)
        {
            Swap(arr, 0, i);
            swaps++;
            Heapify(i, 0);
        }

        sw.Stop();
        return new MetricsSnapshot(comparisons, swaps, comparisons + swaps, sw.Elapsed.TotalMilliseconds, 64);
    }
}
