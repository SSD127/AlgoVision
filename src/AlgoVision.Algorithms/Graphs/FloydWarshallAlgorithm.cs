using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Graphs;

public class FloydWarshallAlgorithm : AlgorithmBase
{
    public override string Name => "Floyd-Warshall";
    public override AlgorithmType Type => AlgorithmType.FloydWarshall;
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Graphs;
    public override string Description => "Tüm düğüm çiftleri arasındaki en kısa yolları bulan dinamik programlama tabanlı algoritma. Negatif kenarlara izin verir ancak negatif döngülerle başa çıkamaz.";
    public override string Pseudocode =>
@"FloydWarshall(graph):
    dist[i][j] = weight(i,j) if edge exists, else ∞
    dist[i][i] = 0
    for k = 0 to V-1:
        for i = 0 to V-1:
            for j = 0 to V-1:
                if dist[i][k] + dist[k][j] < dist[i][j]:
                    dist[i][j] = dist[i][k] + dist[k][j]";

    public override string BestCaseComplexity => "Ω(V³)";
    public override string AverageCaseComplexity => "Θ(V³)";
    public override string WorstCaseComplexity => "O(V³)";
    public override string SpaceComplexity => "O(V²)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var graph = input as Graph<string> ?? CreateDefaultGraph();
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        long ops = 0;

        var vertices = graph.Vertices;
        int n = vertices.Count;
        if (n == 0) return steps;

        // İndeks → vertex.Id eşlemesi
        var idToIndex = new Dictionary<int, int>();
        for (int i = 0; i < n; i++)
            idToIndex[vertices[i].Id] = i;

        // Mesafe matrisini başlat
        var dist = new double[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                dist[i, j] = i == j ? 0 : double.PositiveInfinity;

        foreach (var edge in graph.Edges)
        {
            int si = idToIndex[edge.Source.Id];
            int di = idToIndex[edge.Destination.Id];
            dist[si, di] = edge.Weight;
            if (!graph.IsDirected)
                dist[di, si] = edge.Weight;
        }

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Highlight,
            vertices.Select(v => v.Id).ToArray(),
            SerializeMatrix(dist, vertices),
            $"Floyd-Warshall başladı. {n}×{n} mesafe matrisi oluşturuldu. Kenar ağırlıkları yerleştirildi.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        // Üç döngü
        for (int k = 0; k < n; k++)
        {
            var kVertex = vertices[k];

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    comparisons++;
                    if (dist[i, k] != double.PositiveInfinity &&
                        dist[k, j] != double.PositiveInfinity &&
                        dist[i, k] + dist[k, j] < dist[i, j])
                    {
                        dist[i, j] = dist[i, k] + dist[k, j];
                        ops++;

                        steps.Add(new SimulationStep(
                            stepNum++,
                            StepOperationType.UpdateDistance,
                            new[] { vertices[i].Id, vertices[j].Id },
                            SerializeMatrix(dist, vertices),
                            $"Ara düğüm '{kVertex.Label}': {vertices[i].Label} → {vertices[j].Label} güncellendi → {dist[i, j]}.",
                            new MetricsSnapshot(comparisons, 0, ops, 0)
                        ));
                    }
                }
            }
        }

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            vertices.Select(v => v.Id).ToArray(),
            SerializeMatrix(dist, vertices),
            $"Floyd-Warshall tamamlandı. Tüm {n}×{n} düğüm çiftleri için en kısa mesafeler hesaplandı.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var graph = input as Graph<string> ?? CreateDefaultGraph();
        var sw = Stopwatch.StartNew();

        int n = graph.Vertices.Count;
        var idToIndex = new Dictionary<int, int>();
        for (int i = 0; i < n; i++)
            idToIndex[graph.Vertices[i].Id] = i;

        var dist = new double[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                dist[i, j] = i == j ? 0 : double.PositiveInfinity;

        foreach (var edge in graph.Edges)
        {
            int si = idToIndex[edge.Source.Id];
            int di = idToIndex[edge.Destination.Id];
            dist[si, di] = edge.Weight;
            if (!graph.IsDirected) dist[di, si] = edge.Weight;
        }

        for (int k = 0; k < n; k++)
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    if (dist[i, k] != double.PositiveInfinity && dist[k, j] != double.PositiveInfinity)
                        if (dist[i, k] + dist[k, j] < dist[i, j])
                            dist[i, j] = dist[i, k] + dist[k, j];

        sw.Stop();
        return new MetricsSnapshot((long)(n * n * n), 0, n, sw.Elapsed.TotalMilliseconds);
    }

    private static string SerializeMatrix(double[,] dist, IList<Vertex<string>> vertices)
    {
        int n = vertices.Count;
        var result = new Dictionary<string, Dictionary<string, string>>();

        for (int i = 0; i < n; i++)
        {
            var row = new Dictionary<string, string>();
            for (int j = 0; j < n; j++)
                row[vertices[j].Label] = double.IsPositiveInfinity(dist[i, j]) ? "∞" : dist[i, j].ToString("F0");
            result[vertices[i].Label] = row;
        }

        return JsonSerializer.Serialize(result);
    }

    public static Graph<string> CreateDefaultGraph()
    {
        var g = new Graph<string>(isDirected: false);
        g.AddVertex(1, "A", "A", 80, 150);
        g.AddVertex(2, "B", "B", 220, 60);
        g.AddVertex(3, "C", "C", 220, 240);
        g.AddVertex(4, "D", "D", 380, 150);

        g.AddEdge(1, 2, 3);
        g.AddEdge(1, 3, 8);
        g.AddEdge(2, 4, 2);
        g.AddEdge(3, 4, 5);
        g.AddEdge(2, 3, 1);

        return g;
    }
}
