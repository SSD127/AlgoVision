using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Engine.Execution;

public class AlgorithmRunner
{
    public MetricsSnapshot ExecuteBenchmarkOnly(AlgorithmType type, object input)
    {
        var algo = AlgorithmFactory.Create(type);
        return algo.Benchmark(input);
    }

    public IReadOnlyList<SimulationStep> ExecuteSteps(AlgorithmType type, object input)
    {
        var algo = AlgorithmFactory.Create(type);
        return algo.GenerateSteps(input);
    }
}
