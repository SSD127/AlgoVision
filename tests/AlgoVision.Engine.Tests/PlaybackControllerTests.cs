using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Engine.Simulation;
using Xunit;

namespace AlgoVision.Engine.Tests;

public class PlaybackControllerTests
{
    [Fact]
    public void PlaybackController_StepForwardAndBackward_CorrectlyRestoresSnapshots()
    {
        using var controller = new PlaybackController();
        var steps = new List<SimulationStep>
        {
            new(1, StepOperationType.Highlight, Array.Empty<int>(), "[1, 2, 3]", "Step 1", new MetricsSnapshot(0, 0, 0, 0)),
            new(2, StepOperationType.Compare, new[] { 0, 1 }, "[1, 2, 3]", "Step 2", new MetricsSnapshot(1, 0, 1, 0)),
            new(3, StepOperationType.Swap, new[] { 0, 1 }, "[2, 1, 3]", "Step 3", new MetricsSnapshot(1, 1, 2, 0))
        };

        controller.LoadSteps(steps);
        Assert.Equal(0, controller.CurrentStepIndex);
        Assert.Equal("Step 1", controller.CurrentStep?.Description);

        // Step forward
        bool f1 = controller.StepForward();
        Assert.True(f1);
        Assert.Equal(1, controller.CurrentStepIndex);
        Assert.Equal("Step 2", controller.CurrentStep?.Description);

        bool f2 = controller.StepForward();
        Assert.True(f2);
        Assert.Equal(2, controller.CurrentStepIndex);
        Assert.Equal("Step 3", controller.CurrentStep?.Description);

        // Cannot step forward beyond last
        Assert.False(controller.CanStepForward);
        Assert.False(controller.StepForward());

        // Step backward (UNDO)
        bool b1 = controller.StepBackward();
        Assert.True(b1);
        Assert.Equal(1, controller.CurrentStepIndex);
        Assert.Equal("Step 2", controller.CurrentStep?.Description);

        bool b2 = controller.StepBackward();
        Assert.True(b2);
        Assert.Equal(0, controller.CurrentStepIndex);
        Assert.Equal("Step 1", controller.CurrentStep?.Description);

        // Cannot step backward beyond 0
        Assert.False(controller.CanStepBackward);
        Assert.False(controller.StepBackward());
    }

    [Fact]
    public void SpeedDelayMs_IsClampedToSafeRange()
    {
        using var controller = new PlaybackController();

        controller.SpeedDelayMs = 1;
        Assert.Equal(20, controller.SpeedDelayMs);

        controller.SpeedDelayMs = 5000;
        Assert.Equal(2000, controller.SpeedDelayMs);

        controller.SpeedDelayMs = 250;
        Assert.Equal(250, controller.SpeedDelayMs);
    }
}
