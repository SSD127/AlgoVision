using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.Engine.Simulation;

public class SimulationEngine
{
    public PlaybackController Playback { get; } = new();
    public IAlgorithm? CurrentAlgorithm { get; private set; }
    public IReadOnlyList<SimulationStep> Steps { get; private set; } = Array.Empty<SimulationStep>();
    public PerformanceResult? LastPerformance { get; private set; }

    public IReadOnlyList<SimulationStep> SetupSimulation(AlgorithmType algorithmType, object input)
    {
        CurrentAlgorithm = AlgorithmFactory.Create(algorithmType);

        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Steps = CurrentAlgorithm.GenerateSteps(input);
            sw.Stop();

            var lastStep = Steps.LastOrDefault();
            var metrics = lastStep?.MetricsSnapshot ?? new MetricsSnapshot(0, 0, 0, 0);

            int elementCount = input switch
            {
                int[] arr => arr.Length,
                IEnumerable<int> list => list.Count(),
                _ => 0
            };

            LastPerformance = new PerformanceResult(
                simulationId: 0,
                executionTimeMs: sw.Elapsed.TotalMilliseconds,
                comparisons: metrics.Comparisons,
                swaps: metrics.Swaps,
                memoryMetricBytes: metrics.MemoryBytes,
                elementCount: elementCount
            );

            Playback.LoadSteps(Steps);
            return Steps;
        }
        catch (Exception ex) when (ex is not AlgoVisionException)
        {
            throw new AlgorithmExecutionException(CurrentAlgorithm.Name, ex.Message, ex);
        }
    }
}
