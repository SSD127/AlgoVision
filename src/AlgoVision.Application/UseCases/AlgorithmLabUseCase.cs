using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using AlgoVision.Engine.Benchmark;
using AlgoVision.Engine.Simulation;

namespace AlgoVision.Application.UseCases;

public class AlgorithmLabUseCase
{
    private readonly SimulationHistoryService _historyService;
    private readonly ComparisonService _comparisonService;
    private readonly BenchmarkService _benchmarkService = new();

    public AlgorithmLabUseCase(SimulationHistoryService historyService, ComparisonService comparisonService)
    {
        _historyService = historyService;
        _comparisonService = comparisonService;
    }

    public SimulationEngine CreateEngine() => new();

    public ComparisonResultDto RunBenchmarkAndCompare(
        IEnumerable<AlgorithmType> algorithms,
        IEnumerable<int> sizes,
        DatasetDistribution distribution,
        int repetitions = 3)
    {
        var items = _benchmarkService.RunBenchmark(algorithms, sizes, distribution, repetitions);
        return _comparisonService.Compare(items);
    }

    public Task<Simulation> SaveSimulationAsync(
        int userId,
        AlgorithmType algorithmType,
        int? datasetId,
        IReadOnlyList<SimulationStep> steps,
        PerformanceResult performance,
        string? note = null,
        bool saveSteps = true) =>
        _historyService.SaveSimulationAsync(userId, algorithmType, datasetId, steps, performance, note, saveSteps);
}
