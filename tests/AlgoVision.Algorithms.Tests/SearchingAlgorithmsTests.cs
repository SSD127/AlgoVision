using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Algorithms.Searching;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using Xunit;

namespace AlgoVision.Algorithms.Tests;

public class SearchingAlgorithmsTests
{
    [Fact]
    public void LinearSearch_TargetExists_FindsTarget()
    {
        var algo = new LinearSearch();
        int[] arr = { 10, 50, 30, 70, 20 };
        var steps = algo.GenerateSteps(new SearchInput(arr, 30));

        Assert.Contains(steps, s => s.OperationType == StepOperationType.Found);
    }

    [Fact]
    public void LinearSearch_TargetDoesNotExist_MarksNotFound()
    {
        var algo = new LinearSearch();
        int[] arr = { 10, 50, 30, 70, 20 };
        var steps = algo.GenerateSteps(new SearchInput(arr, 999));

        Assert.Contains(steps, s => s.OperationType == StepOperationType.NotFound);
    }

    [Fact]
    public void BinarySearch_SortedInput_FindsTarget()
    {
        var algo = new BinarySearch();
        int[] arr = { 10, 20, 30, 40, 50, 60, 70 };
        var steps = algo.GenerateSteps(new SearchInput(arr, 40));

        Assert.Contains(steps, s => s.OperationType == StepOperationType.Found);
    }

    [Fact]
    public void BinarySearch_UnsortedInput_ThrowsValidationException()
    {
        var algo = new BinarySearch();
        int[] unsorted = { 50, 10, 40, 20 };

        // Requirement from Section 5.4 & 13: "Binary Search için sıralı girdi doğrulama"
        Assert.Throws<ValidationException>(() => algo.GenerateSteps(new SearchInput(unsorted, 10)));
    }
}
