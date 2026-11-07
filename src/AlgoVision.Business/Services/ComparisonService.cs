using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Engine.Benchmark;

namespace AlgoVision.Business.Services;

public record ComparisonResult(
    string DatasetInfo,
    List<BenchmarkResultItemDto> Items,
    DateTime Timestamp);

public class ComparisonService
{
    private readonly BenchmarkService _benchmarkService = new();

    public ComparisonResult CompareAlgorithms(
        IEnumerable<AlgorithmType> algorithms,
        int[] dataSizes,
        DatasetDistribution distribution = DatasetDistribution.Random)
    {
        var results = _benchmarkService.RunBenchmark(algorithms, dataSizes, distribution);
        var datasetInfo = $"Dağılım: {distribution}, Boyutlar: [{string.Join(", ", dataSizes)}]";

        return new ComparisonResult(datasetInfo, results, DateTime.UtcNow);
    }
}
