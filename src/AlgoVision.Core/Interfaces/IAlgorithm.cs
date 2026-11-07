using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Core.Interfaces;

public interface IAlgorithm
{
    string Name { get; }
    AlgorithmType Type { get; }
    AlgorithmCategoryType Category { get; }
    string Description { get; }
    string Pseudocode { get; }
    string BestCaseComplexity { get; }
    string AverageCaseComplexity { get; }
    string WorstCaseComplexity { get; }
    string SpaceComplexity { get; }

    /// <summary>
    /// Executes the algorithm on the given input and yields simulation steps iteratively or collects them.
    /// UI and DB are completely decoupled from this execution.
    /// </summary>
    IReadOnlyList<SimulationStep> GenerateSteps(object input);

    /// <summary>
    /// Runs the algorithm purely for benchmark without step generation overhead.
    /// </summary>
    MetricsSnapshot Benchmark(object input);
}
