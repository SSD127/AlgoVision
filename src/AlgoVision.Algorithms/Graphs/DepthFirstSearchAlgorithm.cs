using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Graphs;

public class DepthFirstSearchAlgorithm : AlgorithmBase
{
    public override string Name => "Depth-First Search (DFS)";
    public override AlgorithmType Type => AlgorithmType.DepthFirstSearch;
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Graphs;
    public override string Description => "Yığın (Stack) veya özyineleme kullanarak başlangıç düğümünden mümkün olduğunca derine inerek grafı dolaşan algoritma. Geri izleme (backtracking) ile tüm düğümleri ziyaret eder.";
    public override string Pseudocode =>
@"DFS(start):
    stack.push(start); visited.add(start)
    while stack is not empty:
        v = stack.pop()
        for u in neighbors(v):
            if u not in visited:
                visited.add(u)
                stack.push(u)";

    public override string BestCaseComplexity => "Ω(V + E)";
    public override string AverageCaseComplexity => "Θ(V + E)";
    public override string WorstCaseComplexity => "O(V + E)";
    public override string SpaceComplexity => "O(V)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var graph = input as Graph<string> ?? BreadthFirstSearchAlgorithm.CreateDefaultGraph();
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        long ops = 0;

        if (graph.Vertices.Count == 0) return steps;

        var visited = new HashSet<int>();
        var stack = new Stack<Vertex<string>>();

        var start = graph.Vertices[0];
        stack.Push(start);
        visited.Add(start.Id);

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Highlight,
            new[] { start.Id },
            JsonSerializer.Serialize(visited),
            $"DFS başladı: Başlangıç düğümü '{start.Label}' yığına eklendi ve ziyaret edildi olarak işaretlendi.",
            new MetricsSnapshot(comparisons, 0, ++ops, 0)
        ));

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            ops++;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.Visit,
                new[] { current.Id },
                JsonSerializer.Serialize(visited),
                $"Düğüm '{current.Label}' yığından çıkarıldı ve komşuları inceleniyor.",
                new MetricsSnapshot(comparisons, 0, ops, 0)
            ));

            foreach (var edge in graph.GetOutgoingEdges(current))
            {
                var neighbor = edge.Source.Id == current.Id ? edge.Destination : edge.Source;
                comparisons++;
                ops++;

                if (!visited.Contains(neighbor.Id))
                {
                    visited.Add(neighbor.Id);
                    stack.Push(neighbor);

                    steps.Add(new SimulationStep(
                        stepNum++,
                        StepOperationType.Highlight,
                        new[] { neighbor.Id },
                        JsonSerializer.Serialize(visited),
                        $"Yeni komşu düğüm '{neighbor.Label}' keşfedildi ve yığına eklendi.",
                        new MetricsSnapshot(comparisons, 0, ops, 0)
                    ));
                }
            }
        }

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            visited.ToArray(),
            JsonSerializer.Serialize(visited),
            $"DFS dolaşması tamamlandı. Toplam {visited.Count} düğüm ziyaret edildi.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var graph = input as Graph<string> ?? BreadthFirstSearchAlgorithm.CreateDefaultGraph();
        var sw = Stopwatch.StartNew();

        var visited = new HashSet<int>();
        var stack = new Stack<Vertex<string>>();

        if (graph.Vertices.Count > 0)
        {
            var start = graph.Vertices[0];
            stack.Push(start);
            visited.Add(start.Id);

            while (stack.Count > 0)
            {
                var cur = stack.Pop();
                foreach (var edge in graph.GetOutgoingEdges(cur))
                {
                    var nbr = edge.Source.Id == cur.Id ? edge.Destination : edge.Source;
                    if (!visited.Contains(nbr.Id))
                    {
                        visited.Add(nbr.Id);
                        stack.Push(nbr);
                    }
                }
            }
        }

        sw.Stop();
        return new MetricsSnapshot(graph.Edges.Count, 0, visited.Count, sw.Elapsed.TotalMilliseconds);
    }
}
