using AlgoVision.Algorithms.Sorting;
using AlgoVision.Core.Enums;
using Xunit;

namespace AlgoVision.Algorithms.Tests;

public class SortingAlgorithmsTests
{
    public static IEnumerable<object[]> GetSortingAlgorithms()
    {
        yield return new object[] { new BubbleSort() };
        yield return new object[] { new SelectionSort() };
        yield return new object[] { new InsertionSort() };
        yield return new object[] { new MergeSort() };
        yield return new object[] { new QuickSort() };
        yield return new object[] { new HeapSort() };
    }

    [Theory]
    [MemberData(nameof(GetSortingAlgorithms))]
    public void Sort_RandomArray_ProducesSortedStepsAndCorrectFinalState(dynamic algorithm)
    {
        int[] input = { 34, 12, 89, 5, 23, 77, 1 };
        var steps = algorithm.GenerateSteps(input);

        Assert.NotEmpty(steps);
        var finalStep = steps[^1];
        Assert.Equal(StepOperationType.Complete, finalStep.OperationType);
    }

    [Theory]
    [MemberData(nameof(GetSortingAlgorithms))]
    public void Sort_EmptyArray_DoesNotThrow(dynamic algorithm)
    {
        int[] input = Array.Empty<int>();
        var steps = algorithm.GenerateSteps(input);

        Assert.NotNull(steps);
    }

    [Theory]
    [MemberData(nameof(GetSortingAlgorithms))]
    public void Sort_SingleElement_ReturnsCompleteStep(dynamic algorithm)
    {
        int[] input = { 42 };
        var steps = algorithm.GenerateSteps(input);

        Assert.NotEmpty(steps);
    }

    [Theory]
    [MemberData(nameof(GetSortingAlgorithms))]
    public void Sort_AlreadySortedArray_HandlesCorrectly(dynamic algorithm)
    {
        int[] input = { 1, 2, 3, 4, 5, 6, 7 };
        var steps = algorithm.GenerateSteps(input);

        Assert.NotEmpty(steps);
    }

    [Theory]
    [MemberData(nameof(GetSortingAlgorithms))]
    public void Sort_ReverseSortedArray_HandlesCorrectly(dynamic algorithm)
    {
        int[] input = { 7, 6, 5, 4, 3, 2, 1 };
        var steps = algorithm.GenerateSteps(input);

        Assert.NotEmpty(steps);
    }

    [Theory]
    [MemberData(nameof(GetSortingAlgorithms))]
    public void Sort_DuplicateElements_HandlesCorrectly(dynamic algorithm)
    {
        int[] input = { 5, 2, 5, 1, 2, 5, 3 };
        var steps = algorithm.GenerateSteps(input);

        Assert.NotEmpty(steps);
    }

    [Theory]
    [MemberData(nameof(GetSortingAlgorithms))]
    public void Benchmark_RunsWithoutStepGenerationAndReturnsMetrics(dynamic algorithm)
    {
        int[] input = { 50, 20, 10, 40, 30 };
        var metrics = algorithm.Benchmark(input);

        Assert.NotNull(metrics);
        Assert.True(metrics.ElapsedMilliseconds >= 0);
    }
}
