using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.Engine.Benchmark;

public class BenchmarkService
{
    public static int[] GenerateDataset(int size, DatasetDistribution distribution)
    {
        if (size is < 1 or > 1_000_000) throw new ArgumentOutOfRangeException(nameof(size), "Veri boyutu 1 ile 1.000.000 arasında olmalıdır.");
        var array = new int[size];
        for (int i = 0; i < size; i++)
        {
            array[i] = Random.Shared.Next(1, size * 10);
        }

        switch (distribution)
        {
            case DatasetDistribution.Sorted:
                Array.Sort(array);
                break;

            case DatasetDistribution.ReverseSorted:
                Array.Sort(array);
                Array.Reverse(array);
                break;

            case DatasetDistribution.NearlySorted:
                Array.Sort(array);
                // Swap ~5% of elements to create nearly sorted data
                int swaps = Math.Max(1, size / 20);
                for (int s = 0; s < swaps; s++)
                {
                    int i = Random.Shared.Next(0, size);
                    int j = Random.Shared.Next(0, size);
                    (array[i], array[j]) = (array[j], array[i]);
                }
                break;

            case DatasetDistribution.FewUnique:
                int uniqueCount = 5;
                for (int i = 0; i < size; i++)
                {
                    array[i] = Random.Shared.Next(1, uniqueCount + 1);
                }
                break;

            case DatasetDistribution.Random:
            default:
                break;
        }

        return array;
    }

    public List<BenchmarkResultItemDto> RunBenchmark(
        IEnumerable<AlgorithmType> algorithmTypes,
        int[] dataSizes,
        DatasetDistribution distribution = DatasetDistribution.Random)
    {
        var results = new List<BenchmarkResultItemDto>();

        foreach (var size in dataSizes)
        {
            // Use identical dataset for all algorithms to ensure fair comparison
            var originalDataset = GenerateDataset(size, distribution);

            foreach (var type in algorithmTypes)
            {
                var algorithm = AlgorithmFactory.Create(type);
                var datasetCopy = (int[])originalDataset.Clone();

                // Warm up if necessary or directly benchmark
                var metrics = algorithm.Benchmark(datasetCopy);

                results.Add(new BenchmarkResultItemDto(
                    AlgorithmName: algorithm.Name,
                    DataSize: size,
                    ElapsedMilliseconds: Math.Round(metrics.ElapsedMilliseconds, 4),
                    Comparisons: metrics.Comparisons,
                    Swaps: metrics.Swaps,
                    MemoryBytes: metrics.MemoryBytes
                ));
            }
        }

        return results;
    }
}
