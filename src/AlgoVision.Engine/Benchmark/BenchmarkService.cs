using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Engine.Complexity;

namespace AlgoVision.Engine.Benchmark;

public class OperationCounter
{
    public long Comparisons { get; private set; }
    public long Swaps { get; private set; }
    public long Visits { get; private set; }

    public void IncrementComparisons(long delta = 1) => Comparisons += delta;
    public void IncrementSwaps(long delta = 1) => Swaps += delta;
    public void IncrementVisits(long delta = 1) => Visits += delta;

    public void Reset()
    {
        Comparisons = 0;
        Swaps = 0;
        Visits = 0;
    }
}

public static class MemoryAnalyzer
{
    public static long EstimateAuxiliaryBytes(AlgorithmType type, int size)
    {
        return type switch
        {
            AlgorithmType.MergeSort => (long)size * sizeof(int),
            AlgorithmType.QuickSort => (long)Math.Max(1, Math.Ceiling(Math.Log2(Math.Max(2, size)))) * 32,
            AlgorithmType.FloydWarshall => (long)size * size * sizeof(double),
            AlgorithmType.BinarySearchTree or AlgorithmType.BstInorderTraversal or AlgorithmType.BstPreorderTraversal or AlgorithmType.BstPostorderTraversal or AlgorithmType.BstSearch or AlgorithmType.BstDelete => size * 32L,
            AlgorithmType.BreadthFirstSearch or AlgorithmType.DepthFirstSearch or AlgorithmType.Dijkstra or AlgorithmType.BellmanFord or AlgorithmType.Prim or AlgorithmType.Kruskal => size * 48L,
            _ => 64L
        };
    }
}

public class BenchmarkService
{
    private readonly Random _rng = new(42);
    private readonly ComplexityAnalyzer _complexity = new();

    public int[] GenerateDataset(int size, DatasetDistribution distribution)
    {
        if (size <= 0) return Array.Empty<int>();
        var data = new int[size];

        switch (distribution)
        {
            case DatasetDistribution.Sorted:
                for (int i = 0; i < size; i++) data[i] = i + 1;
                break;
            case DatasetDistribution.ReverseSorted:
                for (int i = 0; i < size; i++) data[i] = size - i;
                break;
            case DatasetDistribution.NearlySorted:
                for (int i = 0; i < size; i++) data[i] = i + 1;
                int swapCount = Math.Max(1, size / 12);
                for (int k = 0; k < swapCount; k++)
                {
                    int a = _rng.Next(size);
                    int b = _rng.Next(size);
                    (data[a], data[b]) = (data[b], data[a]);
                }
                break;
            case DatasetDistribution.FewUnique:
                int[] buckets = { 10, 25, 50, 75, 90 };
                for (int i = 0; i < size; i++) data[i] = buckets[_rng.Next(buckets.Length)];
                break;
            default:
                for (int i = 0; i < size; i++) data[i] = _rng.Next(1, Math.Max(100, size * 2));
                break;
        }

        return data;
    }

    /// <summary>
    /// Runs pure algorithm execution isolated from UI drawing, animation delay, and DB calls.
    /// </summary>
    public List<BenchmarkResultItemDto> RunBenchmark(
        IEnumerable<AlgorithmType> algorithms,
        IEnumerable<int> sizes,
        DatasetDistribution distribution,
        int repetitions = 3)
    {
        var results = new List<BenchmarkResultItemDto>();
        int runs = Math.Max(1, repetitions);

        foreach (var size in sizes)
        {
            var baseData = GenerateDataset(size, distribution);
            foreach (var type in algorithms)
            {
                var algo = AlgorithmFactory.Create(type);
                object CreateInput(int[] raw) => algo.Category switch
                {
                    AlgorithmCategoryType.Searching => new SearchInput(
                        type == AlgorithmType.BinarySearch ? raw.OrderBy(x => x).ToArray() : raw,
                        raw.Length > 0 ? raw[raw.Length / 2] : 0),
                    _ => raw
                };

                // Warm-up JIT outside measurement
                _ = algo.Benchmark(CreateInput((int[])baseData.Clone()));

                double totalMs = 0;
                long comparisons = 0, swaps = 0, ops = 0, memory = 0;

                for (int r = 0; r < runs; r++)
                {
                    var snap = algo.Benchmark(CreateInput((int[])baseData.Clone()));
                    totalMs += snap.ElapsedMilliseconds;
                    comparisons = snap.Comparisons;
                    swaps = snap.Swaps;
                    ops = snap.Operations;
                    memory = snap.MemoryBytes > 0 ? snap.MemoryBytes : MemoryAnalyzer.EstimateAuxiliaryBytes(type, size);
                }

                results.Add(new BenchmarkResultItemDto(
                    algo.Name,
                    type,
                    size,
                    distribution,
                    totalMs / runs,
                    comparisons,
                    swaps,
                    ops,
                    memory,
                    algo.AverageCaseComplexity,
                    Math.Round(_complexity.ComputeTheoreticalOperations(type, size), 1)));
            }
        }

        return results;
    }
}
