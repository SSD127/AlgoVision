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
