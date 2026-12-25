using System.Diagnostics;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Graphs;

public class BreadthFirstSearchAlgorithm : GraphAlgorithmBase
{
    public override string Name => "BFS (Breadth-First Search)";
    public override AlgorithmType Type => AlgorithmType.BreadthFirstSearch;
    public override string Description => "Grafı başlangıç düğümünden katman katman (kuyruk kullanarak) dolaşır.";
    public override string Pseudocode =>
@"Q.enqueue(start)
visited.add(start)
while Q not empty:
    u = Q.dequeue()
    for each neighbor v of u:
        if v not in visited:
            visited.add(v); Q.enqueue(v)";
    public override string BestCaseComplexity => "Ω(V + E)";
    public override string AverageCaseComplexity => "Θ(V + E)";
    public override string WorstCaseComplexity => "O(V + E)";
    public override string SpaceComplexity => "O(V)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var gi = ExtractGraphInput(input);
        var graph = BuildGraph(gi);
        var steps = new List<SimulationStep>();
        var visited = new HashSet<int>();
        var order = new List<int>();
        var highlighted = new List<GraphEdgeDto>();
        var queue = new Queue<int>();
        int stepNum = 1;
        long ops = 0;

        if (!graph.ContainsVertex(gi.StartNode))
        {
            return new[] { CreateGraphStep(1, StepOperationType.Complete, Array.Empty<int>(), gi, order, "Başlangıç düğümü bulunamadı.", 0, 0) };
        }

        visited.Add(gi.StartNode);
        queue.Enqueue(gi.StartNode);
        steps.Add(CreateGraphStep(stepNum++, StepOperationType.Enqueue, new[] { gi.StartNode }, gi, order,
            $"Başlangıç düğümü {gi.StartNode} kuyruğa eklendi.", 0, ++ops, queue));

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            order.Add(current);
            steps.Add(CreateGraphStep(stepNum++, StepOperationType.Visit, new[] { current }, gi, order,
                $"Düğüm {current} ziyaret edildi.", ops, ++ops, queue, highlighted));

            foreach (var edge in graph.GetNeighbors(current))
            {
                int next = edge.Target.Value;
                if (visited.Add(next))
                {
                    queue.Enqueue(next);
                    highlighted.Add(new GraphEdgeDto(current, next, edge.Weight));
                    steps.Add(CreateGraphStep(stepNum++, StepOperationType.Enqueue, new[] { current, next }, gi, order,
                        $"Komşu {next}, kenar ({current}→{next}) üzerinden kuyruğa eklendi.", ops, ++ops, queue, highlighted));
                }
            }
        }

        steps.Add(CreateGraphStep(stepNum, StepOperationType.Complete, order.ToArray(), gi, order,
            $"BFS tamamlandı: {string.Join(" → ", order)}", ops, ops, null, highlighted));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var gi = ExtractGraphInput(input);
        var graph = BuildGraph(gi);
        var sw = Stopwatch.StartNew();
        long ops = 0;
        var visited = new HashSet<int>();
        var q = new Queue<int>();
        if (graph.ContainsVertex(gi.StartNode))
        {
            visited.Add(gi.StartNode);
            q.Enqueue(gi.StartNode);
            while (q.Count > 0)
            {
                var u = q.Dequeue();
                ops++;
                foreach (var e in graph.GetNeighbors(u))
                {
                    ops++;
                    if (visited.Add(e.Target.Value)) q.Enqueue(e.Target.Value);
                }
            }
        }
        sw.Stop();
        return new MetricsSnapshot(ops, 0, ops, sw.Elapsed.TotalMilliseconds, gi.Nodes.Count * 32L);
    }
}

public class DepthFirstSearchAlgorithm : GraphAlgorithmBase
{
    public override string Name => "DFS (Depth-First Search)";
    public override AlgorithmType Type => AlgorithmType.DepthFirstSearch;
    public override string Description => "Grafı bir dal boyunca mümkün olduğunca derine inerek dolaşır.";
    public override string Pseudocode =>
@"DFS(u):
    visited.add(u)
    for each neighbor v of u:
        if v not in visited:
            DFS(v)";
    public override string BestCaseComplexity => "Ω(V + E)";
    public override string AverageCaseComplexity => "Θ(V + E)";
    public override string WorstCaseComplexity => "O(V + E)";
    public override string SpaceComplexity => "O(V)";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var gi = ExtractGraphInput(input);
        var graph = BuildGraph(gi);
        var steps = new List<SimulationStep>();
        var visited = new HashSet<int>();
        var order = new List<int>();
        var highlighted = new List<GraphEdgeDto>();
        int stepNum = 1;
        long ops = 0;

        void Dfs(int u)
        {
            visited.Add(u);
            order.Add(u);
            steps.Add(CreateGraphStep(stepNum++, StepOperationType.Visit, new[] { u }, gi, order,
                $"Düğüm {u} derinlemesine ziyaret edildi.", ops, ++ops, null, highlighted));

            foreach (var edge in graph.GetNeighbors(u))
            {
                int v = edge.Target.Value;
                ops++;
                if (!visited.Contains(v))
                {
                    highlighted.Add(new GraphEdgeDto(u, v, edge.Weight));
                    steps.Add(CreateGraphStep(stepNum++, StepOperationType.Push, new[] { u, v }, gi, order,
                        $"Kenar ({u}→{v}) üzerinden {v} düğümüne ilerleniyor.", ops, ops, new[] { v }, highlighted));
                    Dfs(v);
                }
            }
        }

        if (graph.ContainsVertex(gi.StartNode)) Dfs(gi.StartNode);

        steps.Add(CreateGraphStep(stepNum, StepOperationType.Complete, order.ToArray(), gi, order,
            $"DFS tamamlandı: {string.Join(" → ", order)}", ops, ops, null, highlighted));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var gi = ExtractGraphInput(input);
        var graph = BuildGraph(gi);
        var sw = Stopwatch.StartNew();
        long ops = 0;
        var visited = new HashSet<int>();
        void Walk(int u)
        {
            visited.Add(u);
            ops++;
            foreach (var e in graph.GetNeighbors(u))
            {
                ops++;
                if (!visited.Contains(e.Target.Value)) Walk(e.Target.Value);
            }
        }
        if (graph.ContainsVertex(gi.StartNode)) Walk(gi.StartNode);
        sw.Stop();
        return new MetricsSnapshot(ops, 0, ops, sw.Elapsed.TotalMilliseconds, gi.Nodes.Count * 32L);
    }
}
