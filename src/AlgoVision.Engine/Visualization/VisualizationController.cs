using System.Text.Json;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Engine.Visualization;

public record VisualFrame(
    string VisualMode,
    int[] ArrayData,
    TreeVisualStateDto? TreeState,
    GraphVisualStateDto? GraphState,
    int[] AffectedElements,
    StepOperationType OperationType,
    string Description,
    MetricsSnapshot Metrics);

public class VisualizationController
{
    public VisualFrame BuildFrame(SimulationStep step)
    {
        if (string.Equals(step.VisualMode, "Tree", StringComparison.OrdinalIgnoreCase))
        {
            var tree = string.IsNullOrWhiteSpace(step.StateData)
                ? new TreeVisualStateDto()
                : JsonSerializer.Deserialize<TreeVisualStateDto>(step.StateData) ?? new TreeVisualStateDto();
            return new VisualFrame("Tree", Array.Empty<int>(), tree, null, step.AffectedElements, step.OperationType, step.Description, step.MetricsSnapshot);
        }

        if (string.Equals(step.VisualMode, "Graph", StringComparison.OrdinalIgnoreCase))
        {
            var graph = string.IsNullOrWhiteSpace(step.StateData)
                ? new GraphVisualStateDto()
                : JsonSerializer.Deserialize<GraphVisualStateDto>(step.StateData) ?? new GraphVisualStateDto();
            return new VisualFrame("Graph", Array.Empty<int>(), null, graph, step.AffectedElements, step.OperationType, step.Description, step.MetricsSnapshot);
        }

        var array = string.IsNullOrWhiteSpace(step.StateData)
            ? Array.Empty<int>()
            : JsonSerializer.Deserialize<int[]>(step.StateData) ?? Array.Empty<int>();
        return new VisualFrame("Array", array, null, null, step.AffectedElements, step.OperationType, step.Description, step.MetricsSnapshot);
    }
}
