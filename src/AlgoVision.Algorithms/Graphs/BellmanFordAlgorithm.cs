using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Graphs;

public class BellmanFordAlgorithm : AlgorithmBase
{
    public override string Name => "Bellman-Ford";
    public override AlgorithmType Type => AlgorithmType.BellmanFord;
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Graphs;
    public override string Description => "Negatif ağırlıklı kenarlara sahip yönlü graflarda tek kaynaktan en kısa yolları bulan dinamik programlama tabanlı algoritma. Negatif döngüleri de tespit edebilir.";
    public override string Pseudocode =>
@"BellmanFord(graph, source):
    dist[source] = 0; dist[others] = ∞
    repeat (V - 1) times:
        for each edge (u, v, w):
            if dist[u] + w < dist[v]:
                dist[v] = dist[u] + w
    for each edge (u, v, w):
        if dist[u] + w < dist[v]:
            report 'Negatif döngü var'";

    public override string BestCaseComplexity => "Ω(E)";
    public override string AverageCaseComplexity => "Θ(V·E)";
    public override string WorstCaseComplexity => "O(V·E)";
    public override string SpaceComplexity => "O(V)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var graph = input as Graph<string> ?? CreateDefaultGraph();
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        long ops = 0;

        if (graph.Vertices.Count == 0) return steps;

        var dist = new Dictionary<int, double>();
        foreach (var v in graph.Vertices)
            dist[v.Id] = double.PositiveInfinity;

        var source = graph.Vertices[0];
        dist[source.Id] = 0;

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Highlight,
            new[] { source.Id },
            JsonSerializer.Serialize(dist),
            $"Bellman-Ford başladı. Kaynak: '{source.Label}'. Tüm mesafeler ∞, kaynak mesafesi 0.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        int vertexCount = graph.Vertices.Count;

        for (int iteration = 1; iteration <= vertexCount - 1; iteration++)
        {
            bool anyUpdate = false;

            foreach (var edge in graph.Edges)
            {
                comparisons++;
                double alt = dist[edge.Source.Id] + edge.Weight;

                if (dist[edge.Source.Id] != double.PositiveInfinity && alt < dist[edge.Destination.Id])
                {
                    dist[edge.Destination.Id] = alt;
                    anyUpdate = true;
                    ops++;

                    steps.Add(new SimulationStep(
                        stepNum++,
                        StepOperationType.UpdateDistance,
                        new[] { edge.Destination.Id },
                        JsonSerializer.Serialize(dist),
                        $"Tur {iteration}: '{edge.Source.Label}' → '{edge.Destination.Label}' güncellendi. Yeni mesafe: {alt} (Kenar ağırlığı: {edge.Weight}).",
                        new MetricsSnapshot(comparisons, 0, ops, 0)
                    ));
                }
            }

            if (!anyUpdate) break; // Erken çıkış optimizasyonu
        }

        // Negatif döngü kontrolü
        bool hasNegativeCycle = false;
        foreach (var edge in graph.Edges)
        {
            comparisons++;
            if (dist[edge.Source.Id] != double.PositiveInfinity &&
                dist[edge.Source.Id] + edge.Weight < dist[edge.Destination.Id])
            {
                hasNegativeCycle = true;
                break;
            }
        }

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            dist.Keys.ToArray(),
            JsonSerializer.Serialize(dist),
            hasNegativeCycle
                ? "⚠️ Negatif ağırlıklı döngü tespit edildi! Sonuçlar geçersiz olabilir."
                : $"Bellman-Ford tamamlandı. {vertexCount} düğüm için en kısa mesafeler hesaplandı.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var graph = input as Graph<string> ?? CreateDefaultGraph();
        var sw = Stopwatch.StartNew();

        var dist = new Dictionary<int, double>();
        foreach (var v in graph.Vertices)
            dist[v.Id] = double.PositiveInfinity;

        if (graph.Vertices.Count > 0)
        {
            dist[graph.Vertices[0].Id] = 0;
            int vCount = graph.Vertices.Count;

            for (int i = 1; i <= vCount - 1; i++)
            {
                bool updated = false;
                foreach (var edge in graph.Edges)
                {
                    if (dist[edge.Source.Id] != double.PositiveInfinity &&
                        dist[edge.Source.Id] + edge.Weight < dist[edge.Destination.Id])
                    {
                        dist[edge.Destination.Id] = dist[edge.Source.Id] + edge.Weight;
                        updated = true;
                    }
                }
                if (!updated) break;
            }
        }

        sw.Stop();
        return new MetricsSnapshot(graph.Edges.Count * graph.Vertices.Count, 0, graph.Vertices.Count, sw.Elapsed.TotalMilliseconds);
    }

    public static Graph<string> CreateDefaultGraph()
    {
        // Yönlü graf — Bellman-Ford yönlü grafta anlam taşır
        var g = new Graph<string>(isDirected: true);
        g.AddVertex(1, "A", "A", 80, 150);
        g.AddVertex(2, "B", "B", 220, 60);
        g.AddVertex(3, "C", "C", 220, 240);
        g.AddVertex(4, "D", "D", 380, 60);
        g.AddVertex(5, "E", "E", 380, 240);

        g.AddEdge(1, 2, 6);
        g.AddEdge(1, 3, 7);
        g.AddEdge(2, 4, 5);
        g.AddEdge(2, 3, 8);
        g.AddEdge(2, 5, -4);
        g.AddEdge(3, 5, 9);
        g.AddEdge(3, 4, -3);
        g.AddEdge(4, 2, -2);
        g.AddEdge(5, 4, 7);

        return g;
    }
}
