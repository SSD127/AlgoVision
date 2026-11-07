using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Graphs;

public class BreadthFirstSearchAlgorithm : AlgorithmBase
{
    public override string Name => "Breadth-First Search (BFS)";
    public override AlgorithmType Type => AlgorithmType.BreadthFirstSearch;
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Graphs;
    public override string Description => "Kuyruk (Queue) yapısı kullanarak başlangıç düğümünden itibaren katman katman tüm komşuları dolaşan çizge algoritması.";
    public override string Pseudocode =>
@"BFS(start):
    queue.enqueue(start); visited.add(start)
    while queue is not empty:
        v = queue.dequeue()
        for u in neighbors(v):
            if u not in visited:
                visited.add(u); queue.enqueue(u)";

    public override string BestCaseComplexity => "Ω(V + E)";
    public override string AverageCaseComplexity => "Θ(V + E)";
    public override string WorstCaseComplexity => "O(V + E)";
    public override string SpaceComplexity => "O(V)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var graph = input as Graph<string> ?? CreateDefaultGraph();
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        long ops = 0;

        var visited = new HashSet<int>();
        var queue = new Queue<Vertex<string>>();

        if (graph.Vertices.Count == 0) return steps;

        var start = graph.Vertices[0];
        queue.Enqueue(start);
        visited.Add(start.Id);

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Enqueue,
            new[] { start.Id },
            JsonSerializer.Serialize(visited),
            $"BFS başladı: Başlangıç düğümü '{start.Label}' kuyruğa eklendi ve ziyaret edildi olarak işaretlendi.",
            new MetricsSnapshot(comparisons, 0, ++ops, 0)
        ));

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            ops++;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.Dequeue,
                new[] { current.Id },
                JsonSerializer.Serialize(visited),
                $"Düğüm '{current.Label}' kuyruktan çıkarıldı ve komşuları inceleniyor.",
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
                    queue.Enqueue(neighbor);

                    steps.Add(new SimulationStep(
                        stepNum++,
                        StepOperationType.Visit,
                        new[] { neighbor.Id },
                        JsonSerializer.Serialize(visited),
                        $"Yeni komşu düğüm '{neighbor.Label}' keşfedildi ve kuyruğa alındı.",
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
            $"BFS dolaşması tamamlandı. Toplam {visited.Count} düğüm ziyaret edildi.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var graph = input as Graph<string> ?? CreateDefaultGraph();
        var sw = Stopwatch.StartNew();
        var visited = new HashSet<int>();
        var queue = new Queue<Vertex<string>>();

        if (graph.Vertices.Count > 0)
        {
            var start = graph.Vertices[0];
            queue.Enqueue(start);
            visited.Add(start.Id);
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                foreach (var edge in graph.GetOutgoingEdges(cur))
                {
                    var nbr = edge.Source.Id == cur.Id ? edge.Destination : edge.Source;
                    if (!visited.Contains(nbr.Id))
                    {
                        visited.Add(nbr.Id);
                        queue.Enqueue(nbr);
                    }
                }
            }
        }
        sw.Stop();

        return new MetricsSnapshot(graph.Edges.Count, 0, visited.Count, sw.Elapsed.TotalMilliseconds);
    }

    public static Graph<string> CreateDefaultGraph()
    {
        var g = new Graph<string>(isDirected: false);
        var a = g.AddVertex(1, "A", "A", 100, 100);
        var b = g.AddVertex(2, "B", "B", 250, 60);
        var c = g.AddVertex(3, "C", "C", 250, 180);
        var d = g.AddVertex(4, "D", "D", 400, 60);
        var e = g.AddVertex(5, "E", "E", 400, 180);
        var f = g.AddVertex(6, "F", "F", 520, 120);

        g.AddEdge(1, 2, 4);
        g.AddEdge(1, 3, 2);
        g.AddEdge(2, 4, 5);
        g.AddEdge(3, 5, 3);
        g.AddEdge(4, 6, 1);
        g.AddEdge(5, 6, 4);

        return g;
    }
}
