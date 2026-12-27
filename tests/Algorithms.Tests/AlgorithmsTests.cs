using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Algorithms.Graphs;
using AlgoVision.Algorithms.Searching;
using AlgoVision.Algorithms.Sorting;
using AlgoVision.Algorithms.Trees;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using AlgoVision.Core.Interfaces;
using Xunit;

namespace AlgoVision.Algorithms.Tests;

public class AlgorithmsTests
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
    public void Sorting_ProducesSortedFinalState_AcrossAllEdgeCases(IAlgorithm algorithm)
    {
        int[][] cases =
        {
            Array.Empty<int>(),
            new[] { 42 },
            new[] { 1, 2, 3, 4, 5 },
            new[] { 9, 7, 5, 3, 1 },
            new[] { 5, 2, 5, 1, 2, 5, 3 },
            new[] { 34, 12, 89, 5, 23, 77, 1 }
        };

        foreach (var input in cases)
        {
            var steps = algorithm.GenerateSteps(input);
            Assert.NotEmpty(steps);
            var last = steps[steps.Count - 1];
            Assert.Equal(StepOperationType.Complete, last.OperationType);

            var actual = JsonSerializer.Deserialize<int[]>(last.StateData)!;
            var expected = input.OrderBy(x => x).ToArray();
            Assert.Equal(expected, actual);
        }
    }

    [Theory]
    [MemberData(nameof(GetSortingAlgorithms))]
    public void Sorting_Benchmark_RunsWithoutSteps(IAlgorithm algorithm)
    {
        var snap = algorithm.Benchmark(new[] { 50, 20, 10, 40, 30 });
        Assert.True(snap.ElapsedMilliseconds >= 0);
        Assert.True(snap.Operations >= 0);
    }

    [Fact]
    public void BinarySearch_RejectsUnsortedInput_AndFindsTargetWhenSorted()
    {
        var bs = new BinarySearch();
        Assert.Throws<ValidationException>(() => bs.GenerateSteps(new SearchInput(new[] { 10, 3, 8 }, 8)));

        var steps = bs.GenerateSteps(new SearchInput(new[] { 2, 5, 8, 12, 16, 23 }, 16));
        Assert.Equal(StepOperationType.Found, steps[steps.Count - 1].OperationType);
        Assert.Equal(4, steps[steps.Count - 1].AffectedElements[0]);
    }

    [Fact]
    public void LinearSearch_HandlesFoundAndNotFound()
    {
        var ls = new LinearSearch();
        var found = ls.GenerateSteps(new SearchInput(new[] { 9, 4, 7 }, 7));
        Assert.Equal(StepOperationType.Found, found[found.Count - 1].OperationType);

        var missing = ls.GenerateSteps(new SearchInput(new[] { 9, 4, 7 }, 99));
        Assert.Equal(StepOperationType.NotFound, missing[missing.Count - 1].OperationType);
    }

    [Fact]
    public void BstAndTraversals_ProduceExpectedOrders()
    {
        var values = new[] { 50, 30, 70, 20, 40 };
        var inorder = new BstInorderTraversalAlgorithm().GenerateSteps(new TreeInput(values));
        var lastIn = JsonSerializer.Deserialize<TreeVisualStateDto>(inorder[inorder.Count - 1].StateData)!;
        Assert.Equal(new[] { 20, 30, 40, 50, 70 }, lastIn.TraversalOrder);

        var preorder = new BstPreorderTraversalAlgorithm().GenerateSteps(new TreeInput(values));
        var lastPre = JsonSerializer.Deserialize<TreeVisualStateDto>(preorder[preorder.Count - 1].StateData)!;
        Assert.Equal(50, lastPre.TraversalOrder[0]);

        var postorder = new BstPostorderTraversalAlgorithm().GenerateSteps(new TreeInput(values));
        var lastPost = JsonSerializer.Deserialize<TreeVisualStateDto>(postorder[postorder.Count - 1].StateData)!;
        Assert.Equal(50, lastPost.TraversalOrder[lastPost.TraversalOrder.Count - 1]);
    }

    [Theory]
    [InlineData(40, true)]
    [InlineData(99, false)]
    public void BstSearch_FindsOnlyExistingValues(int target, bool exists)
    {
        var input = new TreeInput(new[] { 50, 30, 70, 20, 40 }, Target: target);
        var steps = new BstSearchAlgorithm().GenerateSteps(input);
        Assert.Equal(exists ? StepOperationType.Found : StepOperationType.NotFound, steps[^1].OperationType);
        Assert.Equal(steps[^1].MetricsSnapshot.Comparisons, new BstSearchAlgorithm().Benchmark(input).Comparisons);
    }

    [Theory]
    [InlineData(20)] // leaf
    [InlineData(60)] // one child
    [InlineData(30)] // two children, successor is the direct right child
    [InlineData(50)] // root, successor is deeper and has a child
    [InlineData(99)] // missing
    public void BstDelete_RemovesOnlyTarget_AndKeepsTreeValid(int target)
    {
        var values = new[] { 50, 30, 80, 20, 40, 60, 90, 70 };
        var input = new TreeInput(values, Target: target);
        var steps = new BstDeleteAlgorithm().GenerateSteps(input);
        var last = JsonSerializer.Deserialize<TreeVisualStateDto>(steps[^1].StateData)!;

        // Walk the drawn links in order: this checks the structure, not just the set of values.
        var nodes = last.Nodes.ToDictionary(n => n.Value);
        var inorder = new List<int>();
        void Walk(int? value)
        {
            if (value is not { } v) return;
            Walk(nodes[v].LeftValue);
            inorder.Add(v);
            Walk(nodes[v].RightValue);
        }
        Walk(last.Nodes[0].Value);

        Assert.Equal(values.Where(v => v != target).OrderBy(v => v), inorder);
        Assert.Equal(steps[^1].MetricsSnapshot.Operations, new BstDeleteAlgorithm().Benchmark(input).Operations);
    }

    [Fact]
    public void BstDelete_SingleNode_LeavesEmptyTree()
    {
        var steps = new BstDeleteAlgorithm().GenerateSteps(new TreeInput(new[] { 5 }, Target: 5));
        Assert.Equal(StepOperationType.Complete, steps[^1].OperationType);
        Assert.Empty(JsonSerializer.Deserialize<TreeVisualStateDto>(steps[^1].StateData)!.Nodes);
    }

    [Fact]
    public void GraphAlgorithms_AllExecuteAndValidateNegativeCases()
    {
        var sample = new GraphInput(
            new[] { 0, 1, 2, 3 },
            new[]
            {
                new GraphEdgeDto(0, 1, 2),
                new GraphEdgeDto(1, 2, 3),
                new GraphEdgeDto(0, 3, 6),
                new GraphEdgeDto(2, 3, 1)
            },
            0);

        IAlgorithm[] algos =
        {
            new BreadthFirstSearchAlgorithm(),
            new DepthFirstSearchAlgorithm(),
            new DijkstraAlgorithm(),
            new BellmanFordAlgorithm(),
            new FloydWarshallAlgorithm(),
            new PrimAlgorithm(),
            new KruskalAlgorithm()
        };

        foreach (var algo in algos)
        {
            var steps = algo.GenerateSteps(sample);
            Assert.NotEmpty(steps);
            Assert.Equal("Graph", steps[0].VisualMode);
            Assert.Equal(StepOperationType.Complete, steps[steps.Count - 1].OperationType);
            Assert.NotNull(AlgorithmFactory.Create(algo.Type));
        }

        Assert.Throws<ValidationException>(() =>
            new DijkstraAlgorithm().GenerateSteps(new GraphInput(new[] { 0, 1 }, new[] { new GraphEdgeDto(0, 1, -2) }, 0)));
    }
}
