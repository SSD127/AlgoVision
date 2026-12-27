using System.Diagnostics;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Trees;

/// <summary>
/// Shared walk from the root towards a target value, used by BST search and delete.
/// </summary>
public abstract class BstTargetAlgorithmBase : BinarySearchTreeAlgorithm
{
    public override string BestCaseComplexity => "Ω(1)";
    public override string AverageCaseComplexity => "Θ(log n)";
    public override string WorstCaseComplexity => "O(n)";
    public override string SpaceComplexity => "O(1)";

    protected static TreeNode<int>? BuildTree(int[] values)
    {
        var bst = new BinarySearchTreeAlgorithm();
        foreach (var v in values) bst.Insert(v);
        return bst.Root;
    }

    protected static int ResolveTarget(TreeInput input) =>
        input.Target ?? (input.Values.Length > 0 ? input.Values[input.Values.Length / 2] : 0);

    protected static (TreeNode<int>? Parent, TreeNode<int>? Node) Find(TreeNode<int>? root, int target, ref long comparisons)
    {
        TreeNode<int>? parent = null;
        var cur = root;
        while (cur != null)
        {
            comparisons++;
            if (target == cur.Value) break;
            parent = cur;
            cur = target < cur.Value ? cur.Left : cur.Right;
        }
        return (parent, cur);
    }

    /// <summary>Collects simulation steps together with the counters they snapshot.</summary>
    protected sealed class StepRecorder
    {
        private readonly List<SimulationStep> _steps = new();
        private long _comparisons;
        private long _operations;

        public IReadOnlyList<SimulationStep> Steps => _steps;

        public void CountComparison() { _comparisons++; _operations++; }
        public void CountOperation() => _operations++;

        public void Add(StepOperationType operation, int[] affected, TreeNode<int>? root, List<int> path, int? active, string description) =>
            _steps.Add(new SimulationStep(_steps.Count + 1, operation, affected,
                SerializeTreeState(root, path, active), description,
                new MetricsSnapshot(_comparisons, 0, _operations, 0), "Tree"));
    }

    protected (TreeNode<int>? Parent, TreeNode<int>? Node) FindWithSteps(int target, StepRecorder recorder, List<int> path)
    {
        TreeNode<int>? parent = null;
        var cur = Root;
        while (cur != null)
        {
            path.Add(cur.Value);
            recorder.CountComparison();
            var direction = target == cur.Value ? "eşit, değer bulundu"
                : target < cur.Value ? "küçük, sola gidiliyor"
                : "büyük, sağa gidiliyor";
            recorder.Add(StepOperationType.Compare, new[] { cur.Value, target }, Root, path, cur.Value,
                $"{target} değeri düğüm {cur.Value} ile karşılaştırılıyor: {direction}.");
            if (target == cur.Value) break;
            parent = cur;
            cur = target < cur.Value ? cur.Left : cur.Right;
        }
        return (parent, cur);
    }
}

public class BstSearchAlgorithm : BstTargetAlgorithmBase
{
    public override string Name => "BST Search";
    public override AlgorithmType Type => AlgorithmType.BstSearch;
    public override string Description => "Hedef değeri kökten başlayıp küçükse sola, büyükse sağa inerek arar.";
    public override string Pseudocode =>
@"Search(root, target):
    node = root
    while node != null:
        if target == node.val: return node
        if target < node.val: node = node.left
        else: node = node.right
    return null";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var treeInput = ExtractTreeInput(input);
        int target = ResolveTarget(treeInput);
        Root = BuildTree(treeInput.Values);

        var recorder = new StepRecorder();
        var path = new List<int>();
        var (_, node) = FindWithSteps(target, recorder, path);

        if (node != null)
            recorder.Add(StepOperationType.Found, new[] { target }, Root, path, target,
                $"{target} bulundu. İzlenen yol: {string.Join(" -> ", path)}");
        else
            recorder.Add(StepOperationType.NotFound, Array.Empty<int>(), Root, path, null,
                $"{target} ağaçta yok.");
        return recorder.Steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var treeInput = ExtractTreeInput(input);
        int target = ResolveTarget(treeInput);
        var root = BuildTree(treeInput.Values);

        long comparisons = 0;
        var sw = Stopwatch.StartNew();
        _ = Find(root, target, ref comparisons);
        sw.Stop();
        return new MetricsSnapshot(comparisons, 0, comparisons, sw.Elapsed.TotalMilliseconds);
    }
}

public class BstDeleteAlgorithm : BstTargetAlgorithmBase
{
    public override string Name => "BST Delete";
    public override AlgorithmType Type => AlgorithmType.BstDelete;
    public override string Description => "Hedef düğümü bulup yaprak, tek çocuklu ve iki çocuklu durumlara göre BST kuralını bozmadan siler.";
    public override string Pseudocode =>
@"Delete(root, target):
    node = Search(root, target)
    if node == null: return root
    if node has two children:
        s = min(node.right)      // inorder successor
        node.val = s.val
        node = s                 // s has at most one child
    replace node with its only child (or null)
    return root";

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var treeInput = ExtractTreeInput(input);
        int target = ResolveTarget(treeInput);
        Root = BuildTree(treeInput.Values);

        var recorder = new StepRecorder();
        var path = new List<int>();
        var (parent, node) = FindWithSteps(target, recorder, path);

        if (node == null)
        {
            recorder.Add(StepOperationType.NotFound, Array.Empty<int>(), Root, path, null,
                $"{target} ağaçta yok, silme yapılmadı.");
            return recorder.Steps;
        }

        string how;
        if (node.Left != null && node.Right != null)
        {
            recorder.Add(StepOperationType.Highlight, new[] { target }, Root, path, target,
                $"{target} düğümünün iki çocuğu var; sağ alt ağacın en küçüğü (inorder ardıl) aranıyor.");
            for (var s = node.Right; s != null; s = s.Left)
            {
                recorder.CountOperation();
                path.Add(s.Value);
                recorder.Add(StepOperationType.Visit, new[] { s.Value }, Root, path, s.Value,
                    s.Left != null
                        ? $"{s.Value} düğümünün solunda daha küçük değer var, sola iniliyor."
                        : $"Inorder ardıl bulundu: {s.Value}.");
            }
            how = $"yerine inorder ardılı {path[^1]} geçti";
        }
        else if (node.Left != null || node.Right != null)
        {
            how = $"yerine tek çocuğu {(node.Left ?? node.Right)!.Value} bağlandı";
        }
        else
        {
            how = "yaprak düğüm olduğu için doğrudan kaldırıldı";
        }

        long ignored = 0;
        Root = RemoveNode(Root!, parent, node, ref ignored);
        recorder.CountOperation();
        recorder.Add(StepOperationType.DeleteNode, new[] { target }, Root, new List<int>(), null,
            $"{target} silindi; {how}.");

        var inorder = Traverse(Root, "Inorder");
        recorder.Add(StepOperationType.Complete, inorder.ToArray(), Root, inorder, null,
            inorder.Count == 0 ? "Silme tamamlandı, ağaç boş." : $"Silme tamamlandı. Inorder sıra: {string.Join(" -> ", inorder)}");
        return recorder.Steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var treeInput = ExtractTreeInput(input);
        int target = ResolveTarget(treeInput);
        var root = BuildTree(treeInput.Values);

        long comparisons = 0, operations = 0;
        var sw = Stopwatch.StartNew();
        var (parent, node) = Find(root, target, ref comparisons);
        if (node != null)
        {
            RemoveNode(root!, parent, node, ref operations);
            operations++;
        }
        sw.Stop();
        return new MetricsSnapshot(comparisons, 0, comparisons + operations, sw.Elapsed.TotalMilliseconds);
    }

    /// <summary>Unlinks the node and returns the new root.</summary>
    private static TreeNode<int>? RemoveNode(TreeNode<int> root, TreeNode<int>? parent, TreeNode<int> node, ref long successorVisits)
    {
        if (node.Left != null && node.Right != null)
        {
            parent = node;
            var successor = node.Right;
            successorVisits++;
            while (successor.Left != null)
            {
                parent = successor;
                successor = successor.Left;
                successorVisits++;
            }
            node.Value = successor.Value;
            node = successor;
        }

        var child = node.Left ?? node.Right;
        if (parent == null) return child;
        if (ReferenceEquals(parent.Left, node)) parent.Left = child;
        else parent.Right = child;
        return root;
    }
}
