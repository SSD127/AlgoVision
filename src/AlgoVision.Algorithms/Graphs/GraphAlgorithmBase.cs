using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Graphs;

public abstract class GraphAlgorithmBase : AlgorithmBase
{
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Graphs;

    protected static GraphInput ExtractGraphInput(object input, bool defaultDirected = false)
    {
        if (input is GraphInput gi) return gi;

        // Default educational weighted graph with 6 nodes (0..5)
        return new GraphInput(
            new[] { 0, 1, 2, 3, 4, 5 },
            new[]
            {
                new GraphEdgeDto(0, 1, 4),
                new GraphEdgeDto(0, 2, 2),
                new GraphEdgeDto(1, 2, 1),
                new GraphEdgeDto(1, 3, 5),
                new GraphEdgeDto(2, 3, 8),
                new GraphEdgeDto(2, 4, 10),
                new GraphEdgeDto(3, 4, 2),
                new GraphEdgeDto(3, 5, 6),
                new GraphEdgeDto(4, 5, 3)
            },
            0,
            null,
            defaultDirected);
    }

    protected static Graph<int> BuildGraph(GraphInput input)
    {
        var graph = new Graph<int>(input.IsDirected);
        foreach (var node in input.Nodes) graph.AddVertex(node);
        foreach (var edge in input.Edges) graph.AddEdge(edge.Source, edge.Target, edge.Weight);
        return graph;
    }

    protected static string SerializeGraphState(
        GraphInput input,
        IEnumerable<int> visited,
        IEnumerable<int>? frontier = null,
        IEnumerable<GraphEdgeDto>? highlightedEdges = null,
        Dictionary<int, string>? distances = null)
    {
        return JsonSerializer.Serialize(new GraphVisualStateDto
        {
            Nodes = input.Nodes.ToList(),
            Edges = input.Edges.ToList(),
            VisitedNodes = visited.ToList(),
            FrontierNodes = frontier?.ToList() ?? new List<int>(),
            HighlightedEdges = highlightedEdges?.ToList() ?? new List<GraphEdgeDto>(),
            Distances = distances ?? new Dictionary<int, string>(),
            IsDirected = input.IsDirected
        });
    }

    protected static SimulationStep CreateGraphStep(
        int stepNumber,
        StepOperationType operation,
        int[] affected,
        GraphInput input,
        IEnumerable<int> visited,
        string description,
        long comparisons,
        long ops,
        IEnumerable<int>? frontier = null,
        IEnumerable<GraphEdgeDto>? highlightedEdges = null,
        Dictionary<int, string>? distances = null)
    {
        return new SimulationStep(
            stepNumber,
            operation,
            affected,
            SerializeGraphState(input, visited, frontier, highlightedEdges, distances),
            description,
            new MetricsSnapshot(comparisons, 0, ops, 0, input.Nodes.Count * 64L),
            "Graph");
    }
}
