using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Graphs;

public class KruskalAlgorithm : AlgorithmBase
{
    public override string Name => "Kruskal (Minimum Yayılan Ağaç)";
    public override AlgorithmType Type => AlgorithmType.Kruskal;
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Graphs;
    public override string Description => "Yönsüz ağırlıklı grafta minimum yayılan ağacı (MST) bulan açgözlü algoritma. Tüm kenarları ağırlığa göre sıralar ve döngü oluşturmayan kenarları Union-Find yapısıyla MST'ye ekler.";
    public override string Pseudocode =>
@"Kruskal(graph):
    sort all edges by weight
    initialize Union-Find for each vertex
    for each edge (u, v, w) in sorted order:
        if Find(u) != Find(v):
            MST.addEdge(u, v, w)
            Union(u, v)";

    public override string BestCaseComplexity => "Ω(E log E)";
    public override string AverageCaseComplexity => "Θ(E log E)";
    public override string WorstCaseComplexity => "O(E log E)";
    public override string SpaceComplexity => "O(V)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var graph = input as Graph<string> ?? BreadthFirstSearchAlgorithm.CreateDefaultGraph();
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        long ops = 0;

        if (graph.Vertices.Count == 0) return steps;

        // Kenarları ağırlığa göre sırala
        var sortedEdges = graph.Edges.OrderBy(e => e.Weight).ToList();
        var mstEdges = new List<(string From, string To, double Weight)>();
        double totalWeight = 0;

        // Union-Find başlat
        var parent = new Dictionary<int, int>();
        var rank = new Dictionary<int, int>();
        foreach (var v in graph.Vertices)
        {
            parent[v.Id] = v.Id;
            rank[v.Id] = 0;
        }

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Highlight,
            graph.Vertices.Select(v => v.Id).ToArray(),
            JsonSerializer.Serialize(mstEdges),
            $"Kruskal MST başladı. {sortedEdges.Count} kenar ağırlığa göre sıralandı. Union-Find yapısı hazırlandı.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        foreach (var edge in sortedEdges)
        {
            comparisons++;
            int rootSrc = Find(parent, edge.Source.Id);
            int rootDst = Find(parent, edge.Destination.Id);

            if (rootSrc == rootDst)
            {
                // Döngü oluşturur, atla
                steps.Add(new SimulationStep(
                    stepNum++,
                    StepOperationType.Compare,
                    new[] { edge.Source.Id, edge.Destination.Id },
                    JsonSerializer.Serialize(mstEdges),
                    $"Kenar '{edge.Source.Label}' - '{edge.Destination.Label}' (Ağırlık: {edge.Weight}) döngü oluşturur, atlandı.",
                    new MetricsSnapshot(comparisons, 0, ops, 0)
                ));
                continue;
            }

            // MST'ye ekle
            Union(parent, rank, rootSrc, rootDst);
            totalWeight += edge.Weight;
            ops++;
            mstEdges.Add((edge.Source.Label, edge.Destination.Label, edge.Weight));

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.Visit,
                new[] { edge.Source.Id, edge.Destination.Id },
                JsonSerializer.Serialize(mstEdges),
                $"Kenar '{edge.Source.Label}' - '{edge.Destination.Label}' (Ağırlık: {edge.Weight}) MST'ye eklendi.",
                new MetricsSnapshot(comparisons, 0, ops, 0)
            ));

            // MST tamamlandı mı?
            if (mstEdges.Count == graph.Vertices.Count - 1) break;
        }

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            graph.Vertices.Select(v => v.Id).ToArray(),
            JsonSerializer.Serialize(mstEdges),
            $"Kruskal MST tamamlandı. Toplam ağırlık: {totalWeight}. {mstEdges.Count} kenar kullanıldı.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var graph = input as Graph<string> ?? BreadthFirstSearchAlgorithm.CreateDefaultGraph();
        var sw = Stopwatch.StartNew();

        var sortedEdges = graph.Edges.OrderBy(e => e.Weight).ToList();
        var parent = new Dictionary<int, int>();
        var rank = new Dictionary<int, int>();
        foreach (var v in graph.Vertices) { parent[v.Id] = v.Id; rank[v.Id] = 0; }

        int mstCount = 0;
        double totalWeight = 0;

        foreach (var edge in sortedEdges)
        {
            int rs = Find(parent, edge.Source.Id);
            int rd = Find(parent, edge.Destination.Id);
            if (rs != rd)
            {
                Union(parent, rank, rs, rd);
                totalWeight += edge.Weight;
                mstCount++;
                if (mstCount == graph.Vertices.Count - 1) break;
            }
        }

        sw.Stop();
        return new MetricsSnapshot(sortedEdges.Count, 0, graph.Vertices.Count, sw.Elapsed.TotalMilliseconds);
    }

    // Union-Find yardımcı metodları
    private static int Find(Dictionary<int, int> parent, int x)
    {
        if (parent[x] != x)
            parent[x] = Find(parent, parent[x]); // Yol sıkıştırma
        return parent[x];
    }

    private static void Union(Dictionary<int, int> parent, Dictionary<int, int> rank, int x, int y)
    {
        if (rank[x] < rank[y])
            parent[x] = y;
        else if (rank[x] > rank[y])
            parent[y] = x;
        else
        {
            parent[y] = x;
            rank[x]++;
        }
    }
}
