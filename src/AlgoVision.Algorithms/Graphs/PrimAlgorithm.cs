using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Graphs;

public class PrimAlgorithm : AlgorithmBase
{
    public override string Name => "Prim (Minimum Yayılan Ağaç)";
    public override AlgorithmType Type => AlgorithmType.Prim;
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Graphs;
    public override string Description => "Yönsüz ve ağırlıklı bir grafta minimum yayılan ağacı (MST) bulan açgözlü algoritma. Her adımda mevcut ağaca en düşük ağırlıklı kenarla bağlanan düğümü ekler.";
    public override string Pseudocode =>
@"Prim(graph, start):
    inMST = {start}; key[start] = 0
    while inMST.size < V:
        pick edge (u, v) with min weight
            where u in inMST, v not in inMST
        inMST.add(v)
        MST.addEdge(u, v)";

    public override string BestCaseComplexity => "Ω(E log V)";
    public override string AverageCaseComplexity => "Θ(E log V)";
    public override string WorstCaseComplexity => "O(E log V)";
    public override string SpaceComplexity => "O(V)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var graph = input as Graph<string> ?? BreadthFirstSearchAlgorithm.CreateDefaultGraph();
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        long ops = 0;

        if (graph.Vertices.Count == 0) return steps;

        var inMST = new HashSet<int>();
        var mstEdges = new List<(string From, string To, double Weight)>();
        double totalWeight = 0;

        var start = graph.Vertices[0];
        inMST.Add(start.Id);

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Highlight,
            new[] { start.Id },
            JsonSerializer.Serialize(mstEdges),
            $"Prim MST başladı. Başlangıç düğümü '{start.Label}' MST'ye eklendi.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        while (inMST.Count < graph.Vertices.Count)
        {
            Edge<string>? bestEdge = null;
            double bestWeight = double.PositiveInfinity;

            foreach (var edge in graph.Edges)
            {
                comparisons++;
                bool sourceInMST = inMST.Contains(edge.Source.Id);
                bool destInMST = inMST.Contains(edge.Destination.Id);

                // Sadece bir ucu MST içinde olan kenarları değerlendir
                if (sourceInMST != destInMST)
                {
                    if (edge.Weight < bestWeight)
                    {
                        bestWeight = edge.Weight;
                        bestEdge = edge;
                    }
                }
            }

            if (bestEdge == null) break; // Graf bağlantısız

            var newVertex = inMST.Contains(bestEdge.Source.Id) ? bestEdge.Destination : bestEdge.Source;
            var fromVertex = inMST.Contains(bestEdge.Source.Id) ? bestEdge.Source : bestEdge.Destination;

            inMST.Add(newVertex.Id);
            totalWeight += bestWeight;
            ops++;

            mstEdges.Add((fromVertex.Label, newVertex.Label, bestWeight));

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.Visit,
                new[] { newVertex.Id },
                JsonSerializer.Serialize(mstEdges),
                $"En düşük ağırlıklı kenar seçildi: '{fromVertex.Label}' → '{newVertex.Label}' (Ağırlık: {bestWeight}). MST'ye eklendi.",
                new MetricsSnapshot(comparisons, 0, ops, 0)
            ));
        }

        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            inMST.ToArray(),
            JsonSerializer.Serialize(mstEdges),
            $"Prim MST tamamlandı. Toplam ağırlık: {totalWeight}. {mstEdges.Count} kenar kullanıldı.",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var graph = input as Graph<string> ?? BreadthFirstSearchAlgorithm.CreateDefaultGraph();
        var sw = Stopwatch.StartNew();

        var inMST = new HashSet<int>();
        double totalWeight = 0;

        if (graph.Vertices.Count > 0)
        {
            inMST.Add(graph.Vertices[0].Id);

            while (inMST.Count < graph.Vertices.Count)
            {
                Edge<string>? best = null;
                double bestW = double.PositiveInfinity;

                foreach (var edge in graph.Edges)
                {
                    bool s = inMST.Contains(edge.Source.Id);
                    bool d = inMST.Contains(edge.Destination.Id);
                    if (s != d && edge.Weight < bestW)
                    {
                        bestW = edge.Weight;
                        best = edge;
                    }
                }

                if (best == null) break;

                var newV = inMST.Contains(best.Source.Id) ? best.Destination : best.Source;
                inMST.Add(newV.Id);
                totalWeight += bestW;
            }
        }

        sw.Stop();
        return new MetricsSnapshot(graph.Edges.Count, 0, graph.Vertices.Count, sw.Elapsed.TotalMilliseconds);
    }
}
