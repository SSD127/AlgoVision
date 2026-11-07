using System.Diagnostics;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.Algorithms.Abstractions;

public abstract class AlgorithmBase : IAlgorithm
{
    public abstract string Name { get; }
    public abstract AlgorithmType Type { get; }
    public abstract AlgorithmCategoryType Category { get; }
    public abstract string Description { get; }
    public abstract string Pseudocode { get; }
    public abstract string BestCaseComplexity { get; }
    public abstract string AverageCaseComplexity { get; }
    public abstract string WorstCaseComplexity { get; }
    public abstract string SpaceComplexity { get; }

    public abstract IReadOnlyList<SimulationStep> GenerateSteps(object input);

    public abstract MetricsSnapshot Benchmark(object input);
}
