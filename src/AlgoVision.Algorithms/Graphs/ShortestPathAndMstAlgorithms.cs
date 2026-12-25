using System.Diagnostics;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;

namespace AlgoVision.Algorithms.Graphs;

public class DijkstraAlgorithm : GraphAlgorithmBase
{
    public override string Name => "Dijkstra";
    public override AlgorithmType Type => AlgorithmType.Dijkstra;
    public override string Description => "Negatif ağırlıksız graflarda başlangıç düğümünden tüm düğümlere en kısa yolları hesaplar.";
    public override string Pseudocode =>
@"dist[start] = 0
PQ.push(start, 0)
while PQ not empty:
    u = PQ.popMin()
    for each (u, v, w):
        if dist[u] + w < dist[v]:
            dist[v] = dist[u] + w; PQ.push(v, dist[v])";
    public override string BestCaseComplexity => "Ω((V + E) log V)";
    public override string AverageCaseComplexity => "Θ((V + E) log V)";
    public override string WorstCaseComplexity => "O((V + E) log V)";
    public override string SpaceComplexity => "O(V)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var gi = ExtractGraphInput(input);
        if (gi.Edges.Any(e => e.Weight < 0))
            throw new ValidationException("Dijkstra algoritması negatif ağırlıklı kenarları desteklemez.");

        var graph = BuildGraph(gi);
        var dist = gi.Nodes.ToDictionary(n => n, _ => double.PositiveInfinity);
        var visited = new List<int>();
        var settled = new HashSet<int>();
        var parentEdge = new Dictionary<int, GraphEdgeDto>();
        var pq = new PriorityQueue<int, double>();
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0, relaxations = 0;

        Dictionary<int, string> FormatDist() => dist.ToDictionary(kv => kv.Key, kv => double.IsPositiveInfinity(kv.Value) ? "∞" : kv.Value.ToString("0.#"));

        if (dist.ContainsKey(gi.StartNode))
        {
            dist[gi.StartNode] = 0;
            pq.Enqueue(gi.StartNode, 0);
        }

        while (pq.Count > 0)
        {
            var u = pq.Dequeue();
            if (!settled.Add(u)) continue;
            visited.Add(u);

            steps.Add(CreateGraphStep(stepNum++, StepOperationType.Visit, new[] { u }, gi, visited,
                $"En küçük mesafeli düğüm {u} seçildi (dist={dist[u]:0.#}).", comparisons, comparisons + relaxations,
                null, parentEdge.Values, FormatDist()));

            foreach (var edge in graph.GetNeighbors(u))
            {
                int v = edge.Target.Value;
                if (settled.Contains(v)) continue;
                comparisons++;
                double cand = dist[u] + edge.Weight;
                if (cand < dist[v])
                {
                    dist[v] = cand;
                    parentEdge[v] = new GraphEdgeDto(u, v, edge.Weight);
                    pq.Enqueue(v, cand);
                    relaxations++;
                    steps.Add(CreateGraphStep(stepNum++, StepOperationType.RelaxEdge, new[] { u, v }, gi, visited,
                        $"Gevşetme (Relax): {u}→{v}, yeni dist[{v}]={cand:0.#}.", comparisons, comparisons + relaxations,
                        new[] { v }, parentEdge.Values, FormatDist()));
                }
            }
        }

        steps.Add(CreateGraphStep(stepNum, StepOperationType.Complete, visited.ToArray(), gi, visited,
            "Dijkstra en kısa yol hesaplaması tamamlandı.", comparisons, comparisons + relaxations,
            null, parentEdge.Values, FormatDist()));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var gi = ExtractGraphInput(input);
        if (gi.Edges.Any(e => e.Weight < 0))
            throw new ValidationException("Dijkstra algoritması negatif ağırlıklı kenarları desteklemez.");

        var graph = BuildGraph(gi);
        var sw = Stopwatch.StartNew();
        long comparisons = 0, relaxations = 0;
        var dist = gi.Nodes.ToDictionary(n => n, _ => double.PositiveInfinity);
        var settled = new HashSet<int>();
        var pq = new PriorityQueue<int, double>();
        if (dist.ContainsKey(gi.StartNode)) { dist[gi.StartNode] = 0; pq.Enqueue(gi.StartNode, 0); }

        while (pq.Count > 0)
        {
            var u = pq.Dequeue();
            if (!settled.Add(u)) continue;
            foreach (var e in graph.GetNeighbors(u))
            {
                comparisons++;
                var cand = dist[u] + e.Weight;
                if (cand < dist[e.Target.Value])
                {
                    dist[e.Target.Value] = cand;
                    pq.Enqueue(e.Target.Value, cand);
                    relaxations++;
                }
            }
        }
        sw.Stop();
        return new MetricsSnapshot(comparisons, relaxations, comparisons + relaxations, sw.Elapsed.TotalMilliseconds, gi.Nodes.Count * 48L);
    }
}

public class BellmanFordAlgorithm : GraphAlgorithmBase
{
    public override string Name => "Bellman-Ford";
    public override AlgorithmType Type => AlgorithmType.BellmanFord;
    public override string Description => "Negatif kenar ağırlıklarını destekleyen ve negatif çevrimleri tespit edebilen en kısa yol algoritması.";
    public override string Pseudocode =>
@"dist[start] = 0
repeat |V| - 1 times:
    for each edge (u, v, w):
        if dist[u] + w < dist[v]:
            dist[v] = dist[u] + w";
    public override string BestCaseComplexity => "Ω(E)";
    public override string AverageCaseComplexity => "Θ(V · E)";
    public override string WorstCaseComplexity => "O(V · E)";
    public override string SpaceComplexity => "O(V)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var gi = ExtractGraphInput(input, defaultDirected: true);
        var edgeList = gi.IsDirected
            ? gi.Edges.ToList()
            : gi.Edges.SelectMany(e => new[] { e, new GraphEdgeDto(e.Target, e.Source, e.Weight) }).ToList();

        var dist = gi.Nodes.ToDictionary(n => n, _ => double.PositiveInfinity);
        var parentEdge = new Dictionary<int, GraphEdgeDto>();
        if (dist.ContainsKey(gi.StartNode)) dist[gi.StartNode] = 0;

        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0, relaxations = 0;
        Dictionary<int, string> FormatDist() => dist.ToDictionary(kv => kv.Key, kv => double.IsPositiveInfinity(kv.Value) ? "∞" : kv.Value.ToString("0.#"));

        for (int iter = 1; iter < gi.Nodes.Count; iter++)
        {
            bool changed = false;
            foreach (var e in edgeList)
            {
                comparisons++;
                if (!double.IsPositiveInfinity(dist[e.Source]) && dist[e.Source] + e.Weight < dist[e.Target])
                {
                    dist[e.Target] = dist[e.Source] + e.Weight;
                    parentEdge[e.Target] = e;
                    relaxations++;
                    changed = true;
                    steps.Add(CreateGraphStep(stepNum++, StepOperationType.RelaxEdge, new[] { e.Source, e.Target }, gi,
                        dist.Where(x => !double.IsPositiveInfinity(x.Value)).Select(x => x.Key),
                        $"Tur {iter}: ({e.Source}→{e.Target}) gevşetildi, dist[{e.Target}]={dist[e.Target]:0.#}.",
                        comparisons, comparisons + relaxations, new[] { e.Target }, parentEdge.Values, FormatDist()));
                }
            }
            if (!changed) break;
        }

        foreach (var e in edgeList)
        {
            comparisons++;
            if (!double.IsPositiveInfinity(dist[e.Source]) && dist[e.Source] + e.Weight < dist[e.Target])
            {
                throw new ValidationException("Grafta negatif ağırlıklı çevrim tespit edildi.");
            }
        }

        steps.Add(CreateGraphStep(stepNum, StepOperationType.Complete, gi.Nodes.ToArray(), gi, gi.Nodes,
            "Bellman-Ford tamamlandı (negatif çevrim yok).", comparisons, comparisons + relaxations,
            null, parentEdge.Values, FormatDist()));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var gi = ExtractGraphInput(input, defaultDirected: true);
        var sw = Stopwatch.StartNew();
        long comparisons = 0, relaxations = 0;
        var dist = gi.Nodes.ToDictionary(n => n, _ => double.PositiveInfinity);
        if (dist.ContainsKey(gi.StartNode)) dist[gi.StartNode] = 0;

        for (int iter = 1; iter < gi.Nodes.Count; iter++)
        {
            bool changed = false;
            foreach (var e in gi.Edges)
            {
                comparisons++;
                if (!double.IsPositiveInfinity(dist[e.Source]) && dist[e.Source] + e.Weight < dist[e.Target])
                {
                    dist[e.Target] = dist[e.Source] + e.Weight;
                    relaxations++;
                    changed = true;
                }
            }
            if (!changed) break;
        }
        sw.Stop();
        return new MetricsSnapshot(comparisons, relaxations, comparisons + relaxations, sw.Elapsed.TotalMilliseconds, gi.Nodes.Count * 32L);
    }
}

public class FloydWarshallAlgorithm : GraphAlgorithmBase
{
    public override string Name => "Floyd-Warshall";
    public override AlgorithmType Type => AlgorithmType.FloydWarshall;
    public override string Description => "Graf üzerindeki tüm düğüm çiftleri arasındaki en kısa yolları dinamik programlama ile bulur.";
    public override string Pseudocode =>
@"for k = 0 to V-1:
    for i = 0 to V-1:
        for j = 0 to V-1:
            dist[i][j] = min(dist[i][j], dist[i][k] + dist[k][j])";
    public override string BestCaseComplexity => "Ω(V³)";
    public override string AverageCaseComplexity => "Θ(V³)";
    public override string WorstCaseComplexity => "O(V³)";
    public override string SpaceComplexity => "O(V²)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var gi = ExtractGraphInput(input);
        var nodes = gi.Nodes.ToList();
        int n = nodes.Count;
        var idx = nodes.Select((v, i) => (v, i)).ToDictionary(x => x.v, x => x.i);
        var dist = new double[n, n];

        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                dist[i, j] = i == j ? 0 : double.PositiveInfinity;

        foreach (var e in gi.Edges)
        {
            int u = idx[e.Source], v = idx[e.Target];
            dist[u, v] = Math.Min(dist[u, v], e.Weight);
            if (!gi.IsDirected) dist[v, u] = Math.Min(dist[v, u], e.Weight);
        }

        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0, updates = 0;

        for (int k = 0; k < n; k++)
        {
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    comparisons++;
                    if (dist[i, k] + dist[k, j] < dist[i, j])
                    {
                        dist[i, j] = dist[i, k] + dist[k, j];
                        updates++;
                        var startIdx = idx.GetValueOrDefault(gi.StartNode, 0);
                        var dMap = Enumerable.Range(0, n).ToDictionary(t => nodes[t], t => double.IsPositiveInfinity(dist[startIdx, t]) ? "∞" : dist[startIdx, t].ToString("0.#"));
                        steps.Add(CreateGraphStep(stepNum++, StepOperationType.RelaxEdge, new[] { nodes[i], nodes[k], nodes[j] }, gi,
                            new[] { nodes[k] }, $"Ara düğüm {nodes[k]} ile ({nodes[i]}→{nodes[j]}) mesafesi {dist[i, j]:0.#} olarak güncellendi.",
                            comparisons, comparisons + updates, new[] { nodes[i], nodes[j] }, new[] { new GraphEdgeDto(nodes[i], nodes[j], dist[i, j]) }, dMap));
                    }
                }
            }
        }

        var sIdx = idx.GetValueOrDefault(gi.StartNode, 0);
        var finalDist = Enumerable.Range(0, n).ToDictionary(t => nodes[t], t => double.IsPositiveInfinity(dist[sIdx, t]) ? "∞" : dist[sIdx, t].ToString("0.#"));
        steps.Add(CreateGraphStep(stepNum, StepOperationType.Complete, nodes.ToArray(), gi, nodes,
            "Floyd-Warshall tüm çiftler en kısa yol matrisi tamamlandı.", comparisons, comparisons + updates, null, null, finalDist));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var gi = ExtractGraphInput(input);
        int n = gi.Nodes.Count;
        var idx = gi.Nodes.Select((v, i) => (v, i)).ToDictionary(x => x.v, x => x.i);
        var dist = new double[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) dist[i, j] = i == j ? 0 : double.PositiveInfinity;
        foreach (var e in gi.Edges)
        {
            int u = idx[e.Source], v = idx[e.Target];
            dist[u, v] = Math.Min(dist[u, v], e.Weight);
            if (!gi.IsDirected) dist[v, u] = Math.Min(dist[v, u], e.Weight);
        }

        long comparisons = 0, updates = 0;
        var sw = Stopwatch.StartNew();
        for (int k = 0; k < n; k++)
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    comparisons++;
                    if (dist[i, k] + dist[k, j] < dist[i, j]) { dist[i, j] = dist[i, k] + dist[k, j]; updates++; }
                }
        sw.Stop();
        return new MetricsSnapshot(comparisons, updates, comparisons + updates, sw.Elapsed.TotalMilliseconds, (long)n * n * sizeof(double));
    }
}

public class PrimAlgorithm : GraphAlgorithmBase
{
    public override string Name => "Prim (MST)";
    public override AlgorithmType Type => AlgorithmType.Prim;
    public override string Description => "Ağırlıklı yönsüz grafta en düşük maliyetli yayılan ağacı (Minimum Spanning Tree) oluşturur.";
    public override string Pseudocode =>
@"visited.add(start)
while |visited| < |V|:
    pick min edge (u, v) with u in visited, v not in visited
    add (u, v) to MST; visited.add(v)";
    public override string BestCaseComplexity => "Ω(E log V)";
    public override string AverageCaseComplexity => "Θ(E log V)";
    public override string WorstCaseComplexity => "O(E log V)";
    public override string SpaceComplexity => "O(V + E)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var gi = ExtractGraphInput(input);
        var graph = BuildGraph(new GraphInput(gi.Nodes, gi.Edges, gi.StartNode, gi.TargetNode, false));
        var steps = new List<SimulationStep>();
        var inMst = new HashSet<int>();
        var mstEdges = new List<GraphEdgeDto>();
        var pq = new PriorityQueue<(int u, int v, double w), double>();
        int stepNum = 1;
        long ops = 0;
        double totalWeight = 0;

        if (graph.ContainsVertex(gi.StartNode))
        {
            inMst.Add(gi.StartNode);
            foreach (var e in graph.GetNeighbors(gi.StartNode)) pq.Enqueue((gi.StartNode, e.Target.Value, e.Weight), e.Weight);
        }

        while (pq.Count > 0 && inMst.Count < gi.Nodes.Count)
        {
            var (u, v, w) = pq.Dequeue();
            ops++;
            if (inMst.Contains(v)) continue;

            inMst.Add(v);
            totalWeight += w;
            mstEdges.Add(new GraphEdgeDto(u, v, w));
            steps.Add(CreateGraphStep(stepNum++, StepOperationType.AddMstEdge, new[] { u, v }, gi, inMst,
                $"MST'ye kenar eklendi: ({u}–{v}, ağırlık={w:0.#}). Toplam={totalWeight:0.#}", ops, ops, new[] { v }, mstEdges));

            foreach (var e in graph.GetNeighbors(v))
            {
                if (!inMst.Contains(e.Target.Value)) pq.Enqueue((v, e.Target.Value, e.Weight), e.Weight);
            }
        }

        steps.Add(CreateGraphStep(stepNum, StepOperationType.Complete, inMst.ToArray(), gi, inMst,
            $"Prim MST tamamlandı. Toplam ağırlık: {totalWeight:0.#}", ops, ops, null, mstEdges));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var gi = ExtractGraphInput(input);
        var graph = BuildGraph(new GraphInput(gi.Nodes, gi.Edges, gi.StartNode, gi.TargetNode, false));
        var sw = Stopwatch.StartNew();
        long ops = 0;
        var inMst = new HashSet<int>();
        var pq = new PriorityQueue<(int v, double w), double>();
        if (graph.ContainsVertex(gi.StartNode))
        {
            inMst.Add(gi.StartNode);
            foreach (var e in graph.GetNeighbors(gi.StartNode)) pq.Enqueue((e.Target.Value, e.Weight), e.Weight);
        }
        while (pq.Count > 0 && inMst.Count < gi.Nodes.Count)
        {
            var (v, _) = pq.Dequeue();
            ops++;
            if (!inMst.Add(v)) continue;
            foreach (var e in graph.GetNeighbors(v))
                if (!inMst.Contains(e.Target.Value)) pq.Enqueue((e.Target.Value, e.Weight), e.Weight);
        }
        sw.Stop();
        return new MetricsSnapshot(ops, 0, ops, sw.Elapsed.TotalMilliseconds, gi.Nodes.Count * 48L);
    }
}

public class KruskalAlgorithm : GraphAlgorithmBase
{
    public override string Name => "Kruskal (MST)";
    public override AlgorithmType Type => AlgorithmType.Kruskal;
    public override string Description => "Kenarları ağırlığa göre sıralayıp Union-Find (Disjoint Set) ile çevrim oluşturmadan MST kurar.";
    public override string Pseudocode =>
@"sort edges by weight ascending
for each edge (u, v, w):
    if Find(u) != Find(v):
        Union(u, v); add (u, v) to MST";
    public override string BestCaseComplexity => "Ω(E log E)";
    public override string AverageCaseComplexity => "Θ(E log E)";
    public override string WorstCaseComplexity => "O(E log E)";
    public override string SpaceComplexity => "O(V + E)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var gi = ExtractGraphInput(input);
        var idx = gi.Nodes.Select((v, i) => (v, i)).ToDictionary(x => x.v, x => x.i);
        var dsu = new DisjointSet(gi.Nodes.Count);
        var sortedEdges = gi.Edges.OrderBy(e => e.Weight).ToList();
        var mstEdges = new List<GraphEdgeDto>();
        var touched = new HashSet<int>();
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        double totalWeight = 0;

        foreach (var e in sortedEdges)
        {
            comparisons++;
            if (!idx.TryGetValue(e.Source, out int uIdx) || !idx.TryGetValue(e.Target, out int vIdx)) continue;

            if (dsu.Union(uIdx, vIdx))
            {
                mstEdges.Add(e);
                touched.Add(e.Source);
                touched.Add(e.Target);
                totalWeight += e.Weight;
                steps.Add(CreateGraphStep(stepNum++, StepOperationType.AddMstEdge, new[] { e.Source, e.Target }, gi, touched,
                    $"Kenar ({e.Source}–{e.Target}, w={e.Weight:0.#}) MST'ye eklendi.", comparisons, comparisons, null, mstEdges));
            }
            else
            {
                steps.Add(CreateGraphStep(stepNum++, StepOperationType.Compare, new[] { e.Source, e.Target }, gi, touched,
                    $"Kenar ({e.Source}–{e.Target}) çevrim oluşturduğu için atlandı.", comparisons, comparisons, null, mstEdges));
            }
        }

        steps.Add(CreateGraphStep(stepNum, StepOperationType.Complete, touched.ToArray(), gi, touched,
            $"Kruskal MST tamamlandı. Toplam ağırlık: {totalWeight:0.#}", comparisons, comparisons, null, mstEdges));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var gi = ExtractGraphInput(input);
        var idx = gi.Nodes.Select((v, i) => (v, i)).ToDictionary(x => x.v, x => x.i);
        var sw = Stopwatch.StartNew();
        long ops = 0;
        var dsu = new DisjointSet(gi.Nodes.Count);
        foreach (var e in gi.Edges.OrderBy(x => x.Weight))
        {
            ops++;
            if (idx.TryGetValue(e.Source, out int u) && idx.TryGetValue(e.Target, out int v)) dsu.Union(u, v);
        }
        sw.Stop();
        return new MetricsSnapshot(ops, 0, ops, sw.Elapsed.TotalMilliseconds, gi.Nodes.Count * 32L);
    }
}
