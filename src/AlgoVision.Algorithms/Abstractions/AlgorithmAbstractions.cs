using System.Text.Json;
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

    protected static int[] ExtractIntArray(object input, int[]? fallback = null)
    {
        return input switch
        {
            int[] arr => (int[])arr.Clone(),
            IEnumerable<int> seq => seq.ToArray(),
            _ => fallback != null ? (int[])fallback.Clone() : Array.Empty<int>()
        };
    }

    protected static string SerializeIntArray(int[] arr) => JsonSerializer.Serialize(arr);
}

public abstract class SortingAlgorithmBase : AlgorithmBase
{
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Sorting;

    protected static void Swap(int[] array, int i, int j)
    {
        (array[i], array[j]) = (array[j], array[i]);
    }

    protected static SimulationStep CreateStep(
        int stepNumber,
        StepOperationType operation,
        int[] affected,
        int[] currentState,
        string description,
        long comparisons,
        long swaps,
        long memoryBytes = 0)
    {
        return new SimulationStep(
            stepNumber,
            operation,
            affected,
            SerializeIntArray(currentState),
            description,
            new MetricsSnapshot(comparisons, swaps, comparisons + swaps, 0, memoryBytes),
            "Array");
    }

    protected static IReadOnlyList<SimulationStep>? HandleTrivialArray(int[] arr, string algorithmName)
    {
        if (arr.Length == 0)
        {
            return new[]
            {
                CreateStep(1, StepOperationType.Complete, Array.Empty<int>(), arr,
                    $"{algorithmName}: Boş dizi, sıralama tamamlandı.", 0, 0)
            };
        }

        if (arr.Length == 1)
        {
            return new[]
            {
                CreateStep(1, StepOperationType.Complete, new[] { 0 }, arr,
                    $"{algorithmName}: Tek elemanlı dizi zaten sıralıdır ({arr[0]}).", 0, 0)
            };
        }

        return null;
    }
}

public abstract class SearchingAlgorithmBase : AlgorithmBase
{
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Searching;

    protected static SearchInput ExtractSearchInput(object input)
    {
        return input switch
        {
            SearchInput si => new SearchInput((int[])si.Array.Clone(), si.Target),
            int[] arr => new SearchInput((int[])arr.Clone(), arr.Length > 0 ? arr[arr.Length / 2] : 0),
            _ => new SearchInput(Array.Empty<int>(), 0)
        };
    }

    protected static bool IsSortedAscending(int[] array)
    {
        for (int i = 1; i < array.Length; i++)
        {
            if (array[i] < array[i - 1]) return false;
        }
        return true;
    }
}
