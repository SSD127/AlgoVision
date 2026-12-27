using AlgoVision.Core.Enums;
using AlgoVision.Engine.Benchmark;
using AlgoVision.Engine.Complexity;
using AlgoVision.Engine.Simulation;
using AlgoVision.Engine.Visualization;
using Xunit;

namespace AlgoVision.Engine.Tests;

public class EngineTests
{
    [Fact]
    public void PlaybackController_UndoRestoresExactPreviousSnapshot()
    {
        var engine = new SimulationEngine();
        var steps = engine.SetupSimulation(AlgorithmType.BubbleSort, new[] { 5, 1, 4, 2 });
        Assert.True(steps.Count >= 3);

        var firstStep = engine.Playback.CurrentStep!;
        Assert.True(engine.Playback.StepForward());
        Assert.True(engine.Playback.StepForward());
        Assert.Equal(2, engine.Playback.CurrentStepIndex);

        Assert.True(engine.Playback.StepBackward());
        Assert.Equal(1, engine.Playback.CurrentStepIndex);
        Assert.True(engine.Playback.StepBackward());
        Assert.Equal(0, engine.Playback.CurrentStepIndex);
        Assert.Equal(firstStep.StateData, engine.Playback.CurrentStep!.StateData);
        Assert.False(engine.Playback.StepBackward());
    }

    [Fact]
    public void VisualizationController_BuildsArrayTreeAndGraphFrames()
    {
        var engine = new SimulationEngine();
        var vis = new VisualizationController();

        var arraySteps = engine.SetupSimulation(AlgorithmType.InsertionSort, new[] { 3, 1, 2 });
        var arrayFrame = vis.BuildFrame(arraySteps[0]);
        Assert.Equal("Array", arrayFrame.VisualMode);
        Assert.NotEmpty(arrayFrame.ArrayData);

        var treeSteps = engine.SetupSimulation(AlgorithmType.BinarySearchTree, new[] { 10, 5, 15 });
        var treeFrame = vis.BuildFrame(treeSteps[treeSteps.Count - 1]);
        Assert.Equal("Tree", treeFrame.VisualMode);
        Assert.NotNull(treeFrame.TreeState);

        var graphSteps = engine.SetupSimulation(AlgorithmType.Dijkstra, new[] { 1, 2, 3, 4 });
        var graphFrame = vis.BuildFrame(graphSteps[0]);
        Assert.Equal("Graph", graphFrame.VisualMode);
        Assert.NotNull(graphFrame.GraphState);
    }

    [Fact]
    public void Simulation_RecordsAlgorithmTime_NotStepGenerationTime()
    {
        var engine = new SimulationEngine();
        var data = Enumerable.Range(0, 400).Select(i => (i * 7919) % 1000).ToArray();

        engine.SetupSimulation(AlgorithmType.BubbleSort, data); // JIT warm-up
        var sw = System.Diagnostics.Stopwatch.StartNew();
        engine.SetupSimulation(AlgorithmType.BubbleSort, data);
        sw.Stop();

        // Generating ~100k serialized states takes far longer than sorting 400 integers.
        Assert.True(engine.LastPerformance!.ExecutionTimeMs > 0);
        Assert.True(engine.LastPerformance.ExecutionTimeMs < sw.Elapsed.TotalMilliseconds / 10);
    }

    [Fact]
    public void Simulation_AcceptsEveryAlgorithmType()
    {
        foreach (var type in Enum.GetValues<AlgorithmType>())
        {
            var engine = new SimulationEngine();
            Assert.NotEmpty(engine.SetupSimulation(type, new[] { 1, 2, 3, 4 }));
            Assert.NotNull(engine.LastPerformance);
        }
    }

    [Fact]
    public void Benchmark_MeasuredOperationsFollowTheoreticalGrowth()
    {
        var results = new BenchmarkService().RunBenchmark(
            new[] { AlgorithmType.BubbleSort, AlgorithmType.MergeSort }, new[] { 200, 1600 }, DatasetDistribution.Random, 1);
        foreach (var group in results.GroupBy(r => r.AlgorithmType))
        {
            var ratios = group.OrderBy(r => r.DataSize).Select(r => r.OperationRatio).ToList();
            Assert.InRange(ratios[1] / ratios[0], 0.7, 1.4);
        }
    }

    [Fact]
    public void BenchmarkService_And_ComplexityAnalyzer_ProduceMeasurements()
    {
        var bench = new BenchmarkService();
        var results = bench.RunBenchmark(
            new[] { AlgorithmType.BubbleSort, AlgorithmType.MergeSort },
            new[] { 50, 100 },
            DatasetDistribution.ReverseSorted,
            repetitions: 2);

        Assert.Equal(4, results.Count);
        Assert.All(results, r => Assert.True(r.ElapsedMilliseconds >= 0 && r.MemoryBytes > 0));

        var complexity = new ComplexityAnalyzer();
        Assert.True(complexity.ComputeTheoreticalOperations(AlgorithmType.BubbleSort, 100) >
                    complexity.ComputeTheoreticalOperations(AlgorithmType.MergeSort, 100));
    }
}
