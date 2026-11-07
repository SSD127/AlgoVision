using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Graphs;

public class DijkstraAlgorithm : AlgorithmBase
{
    public override string Name => "Dijkstra";
    public override AlgorithmType Type => AlgorithmType.Dijkstra;
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Graphs;
    public override string Description => "Negatif ağırlık içermeyen yönlü veya yönsüz bir çizgede tek bir başlangıç düğümünden diğer tüm düğümlere olan en kısa mesafeleri bulan açgözlü (greedy) algoritma.";
    public override string Pseudocode =>
@"Dijkstra(graph, source):
    dist[source] = 0
    while unvisited not empty:
        u = min_distance(unvisited)
        unvisited.remove(u)
        for each neighbor v of u:
            alt = dist[u] + weight(u, v)
            if alt < dist[v]:
                dist[v] = alt";

    public override string BestCaseComplexity => "Ω((V + E) log V)";
    public override string AverageCaseComplexity => "Θ((V + E) log V)";
    public override string WorstCaseComplexity => "O((V + E) log V)";
    public override string SpaceComplexity => "O(V)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var graph = input as Graph<string> ?? BreadthFirstSearchAlgorithm.CreateDefaultGraph();
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        long ops = 0;

        if (graph.Vertices.Count == 0) return steps;

        var distances = new Dictionary<int, double>();
        var unvisited = new HashSet<int>();
        var previous = new Dictionary<int, int?>();

        foreach (var v in graph.Vertices)
        {
            distances[v.Id] = double.PositiveInfinity;
            previous[v.Id] = null;
            unvisited.Add(v.Id);
        }

        var startNode = graph.Vertices[0];
        distances[startNode.Id] = 0;

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Highlight,
            new[] { startNode.Id },
            JsonSerializer.Serialize(distances),
            $"Dijkstra başlatıldı. Başlangıç düğümü: '{startNode.Label}', Mesafe: 0.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        while (unvisited.Count > 0)
        {
            int currentId = -1;
            double minDistance = double.PositiveInfinity;

            foreach (var id in unvisited)
            {
                comparisons++;
                if (distances[id] < minDistance)
                {
                    minDistance = distances[id];
                    currentId = id;
                }
            }

            if (currentId == -1 || double.IsPositiveInfinity(minDistance)) break;

            unvisited.Remove(currentId);
            var currentVertex = graph.Vertices.First(v => v.Id == currentId);
            ops++;

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.Visit,
                new[] { currentId },
                JsonSerializer.Serialize(distances),
                $"En yakın düğüm '{currentVertex.Label}' seçildi (Mesafe: {minDistance}). Komşuları kontrol ediliyor.",
                new MetricsSnapshot(comparisons, 0, ops, 0)
            ));

            foreach (var edge in graph.GetOutgoingEdges(currentVertex))
            {
                var neighbor = edge.Source.Id == currentId ? edge.Destination : edge.Source;
                if (!unvisited.Contains(neighbor.Id)) continue;

                comparisons++;
                ops++;
                double alt = distances[currentId] + edge.Weight;

                if (alt < distances[neighbor.Id])
                {
                    distances[neighbor.Id] = alt;
                    previous[neighbor.Id] = currentId;

                    steps.Add(new SimulationStep(
                        stepNum++,
                        StepOperationType.UpdateDistance,
                        new[] { neighbor.Id },
                        JsonSerializer.Serialize(distances),
                        $"Düğüm '{neighbor.Label}' için daha kısa yol bulundu: {alt} (Kenar ağırlığı: {edge.Weight}).",
                        new MetricsSnapshot(comparisons, 0, ops, 0)
                    ));
                }
            }
        }

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            distances.Keys.ToArray(),
            JsonSerializer.Serialize(distances),
            "Dijkstra en kısa yol hesaplaması tamamlandı.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var graph = input as Graph<string> ?? BreadthFirstSearchAlgorithm.CreateDefaultGraph();
        var sw = Stopwatch.StartNew();

        var distances = new Dictionary<int, double>();
        var unvisited = new HashSet<int>();
        foreach (var v in graph.Vertices)
        {
            distances[v.Id] = double.PositiveInfinity;
            unvisited.Add(v.Id);
        }

        if (graph.Vertices.Count > 0)
        {
            distances[graph.Vertices[0].Id] = 0;
            while (unvisited.Count > 0)
            {
                int currentId = -1;
                double minDistance = double.PositiveInfinity;
                foreach (var id in unvisited)
                {
                    if (distances[id] < minDistance)
                    {
                        minDistance = distances[id];
                        currentId = id;
                    }
                }
                if (currentId == -1 || double.IsPositiveInfinity(minDistance)) break;
                unvisited.Remove(currentId);
                var currentVertex = graph.Vertices.First(v => v.Id == currentId);
                foreach (var edge in graph.GetOutgoingEdges(currentVertex))
                {
                    var neighbor = edge.Source.Id == currentId ? edge.Destination : edge.Source;
                    if (unvisited.Contains(neighbor.Id))
                    {
                        double alt = distances[currentId] + edge.Weight;
                        if (alt < distances[neighbor.Id]) distances[neighbor.Id] = alt;
                    }
                }
            }
        }
        sw.Stop();

        return new MetricsSnapshot(graph.Edges.Count, 0, graph.Vertices.Count, sw.Elapsed.TotalMilliseconds);
    }
}
