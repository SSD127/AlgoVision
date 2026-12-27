using System.Diagnostics;
using System.Text.Json;
using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DataStructures;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Algorithms.Trees;

public class BinarySearchTreeAlgorithm : AlgorithmBase
{
    public override string Name => "Binary Search Tree (BST)";
    public override AlgorithmType Type => AlgorithmType.BinarySearchTree;
    public override AlgorithmCategoryType Category => AlgorithmCategoryType.Trees;
    public override string Description => "Sol alt ağaçta küçük, sağ alt ağaçta büyük değerleri saklayan ikili arama ağacı ekleme ve arama işlemleri.";
    public override string Pseudocode =>
@"Insert(node, val):
    if node == null: return Node(val)
    if val < node.val: node.left = Insert(node.left, val)
    else if val > node.val: node.right = Insert(node.right, val)
    return node";
    public override string BestCaseComplexity => "Ω(log n)";
    public override string AverageCaseComplexity => "Θ(log n)";
    public override string WorstCaseComplexity => "O(n)";
    public override string SpaceComplexity => "O(h)";

    public TreeNode<int>? Root { get; protected set; }

    public void Insert(int value) => Root = InsertRec(Root, value);

    private static TreeNode<int> InsertRec(TreeNode<int>? node, int value)
    {
        if (node == null) return new TreeNode<int>(value);
        if (value < node.Value) node.Left = InsertRec(node.Left, value);
        else if (value > node.Value) node.Right = InsertRec(node.Right, value);
        return node;
    }

    public static List<TreeVisualNodeDto> SnapshotTree(TreeNode<int>? root)
    {
        var nodes = new List<TreeVisualNodeDto>();
        void Collect(TreeNode<int>? node)
        {
            if (node == null) return;
            nodes.Add(new TreeVisualNodeDto(node.Value, node.Left != null ? node.Left.Value : null, node.Right != null ? node.Right.Value : null));
            Collect(node.Left);
            Collect(node.Right);
        }
        Collect(root);
        return nodes;
    }

    public static List<int> Traverse(TreeNode<int>? root, string mode)
    {
        var order = new List<int>();
        void Walk(TreeNode<int>? node)
        {
            if (node == null) return;
            if (mode == "Preorder") order.Add(node.Value);
            Walk(node.Left);
            if (mode == "Inorder") order.Add(node.Value);
            Walk(node.Right);
            if (mode == "Postorder") order.Add(node.Value);
        }
        Walk(root);
        return order;
    }

    protected static TreeInput ExtractTreeInput(object input, string defaultMode = "Insert")
    {
        return input switch
        {
            TreeInput ti => ti,
            int[] arr => new TreeInput(arr, defaultMode),
            IEnumerable<int> seq => new TreeInput(seq.ToArray(), defaultMode),
            _ => new TreeInput(new[] { 50, 30, 70, 20, 40, 60, 80 }, defaultMode)
        };
    }

    protected static string SerializeTreeState(TreeNode<int>? root, List<int> order, int? active) =>
        JsonSerializer.Serialize(new TreeVisualStateDto
        {
            Nodes = SnapshotTree(root),
            TraversalOrder = new List<int>(order),
            ActiveValue = active
        });

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var treeInput = ExtractTreeInput(input);
        var values = treeInput.Values;
        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0, ops = 0;
        Root = null;

        if (values.Length == 0)
        {
            steps.Add(new SimulationStep(1, StepOperationType.Complete, Array.Empty<int>(),
                SerializeTreeState(null, new List<int>(), null), "Boş BST tamamlandı.",
                new MetricsSnapshot(0, 0, 0, 0), "Tree"));
            return steps;
        }

        foreach (var val in values)
        {
            var cur = Root;
            bool duplicate = false;
            while (cur != null)
            {
                comparisons++;
                steps.Add(new SimulationStep(stepNum++, StepOperationType.Compare, new[] { cur.Value, val },
                    SerializeTreeState(Root, new List<int>(), cur.Value),
                    $"{val} değeri düğüm {cur.Value} ile karşılaştırılıyor ({(val == cur.Value ? "zaten var" : val < cur.Value ? "sola" : "sağa")}).",
                    new MetricsSnapshot(comparisons, 0, ops + comparisons, 0), "Tree"));
                if (val == cur.Value)
                {
                    duplicate = true;
                    break;
                }
                cur = val < cur.Value ? cur.Left : cur.Right;
            }

            Insert(val);
            if (!duplicate) ops++;
            steps.Add(new SimulationStep(stepNum++, duplicate ? StepOperationType.Highlight : StepOperationType.InsertNode, new[] { val },
                SerializeTreeState(Root, Traverse(Root, "Inorder"), val),
                duplicate ? $"{val} ağaçta zaten var, tekrar eklenmedi." : $"{val} değeri BST yapısına eklendi.",
                new MetricsSnapshot(comparisons, 0, ops + comparisons, 0), "Tree"));
        }

        var inorder = Traverse(Root, "Inorder");
        steps.Add(new SimulationStep(stepNum, StepOperationType.Complete, inorder.ToArray(),
            SerializeTreeState(Root, inorder, null),
            $"BST oluşturuldu. Inorder sıra: {string.Join(" -> ", inorder)}",
            new MetricsSnapshot(comparisons, 0, ops + comparisons, 0, values.Length * 32L), "Tree"));
        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var values = ExtractTreeInput(input).Values;
        var sw = Stopwatch.StartNew();
        var bst = new BinarySearchTreeAlgorithm();
        foreach (var v in values) bst.Insert(v);
        _ = Traverse(bst.Root, "Inorder");
        sw.Stop();
        return new MetricsSnapshot(values.Length, 0, values.Length, sw.Elapsed.TotalMilliseconds, values.Length * 32L);
    }
}

public abstract class BstTraversalAlgorithmBase : BinarySearchTreeAlgorithm
{
    protected abstract string TraversalMode { get; }

    public override MetricsSnapshot Benchmark(object input)
    {
        // The tree is built outside the measurement: only the traversal is timed.
        var values = ExtractTreeInput(input, TraversalMode).Values;
        var bst = new BinarySearchTreeAlgorithm();
        foreach (var v in values) bst.Insert(v);

        var sw = Stopwatch.StartNew();
        var order = Traverse(bst.Root, TraversalMode);
        sw.Stop();
        return new MetricsSnapshot(0, 0, order.Count, sw.Elapsed.TotalMilliseconds, values.Length * 32L);
    }

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var treeInput = ExtractTreeInput(input, TraversalMode);
        Root = null;
        foreach (var v in treeInput.Values) Insert(v);

        var steps = new List<SimulationStep>();
        var visited = new List<int>();
        int stepNum = 1;
        long ops = 0;

        void Walk(TreeNode<int>? node)
        {
            if (node == null) return;
            if (TraversalMode == "Preorder")
            {
                visited.Add(node.Value);
                ops++;
                steps.Add(new SimulationStep(stepNum++, StepOperationType.Visit, new[] { node.Value },
                    SerializeTreeState(Root, visited, node.Value),
                    $"Preorder ziyaret: {node.Value}", new MetricsSnapshot(0, 0, ops, 0), "Tree"));
            }

            Walk(node.Left);

            if (TraversalMode == "Inorder")
            {
                visited.Add(node.Value);
                ops++;
                steps.Add(new SimulationStep(stepNum++, StepOperationType.Visit, new[] { node.Value },
                    SerializeTreeState(Root, visited, node.Value),
                    $"Inorder ziyaret: {node.Value}", new MetricsSnapshot(0, 0, ops, 0), "Tree"));
            }

            Walk(node.Right);

            if (TraversalMode == "Postorder")
            {
                visited.Add(node.Value);
                ops++;
                steps.Add(new SimulationStep(stepNum++, StepOperationType.Visit, new[] { node.Value },
                    SerializeTreeState(Root, visited, node.Value),
                    $"Postorder ziyaret: {node.Value}", new MetricsSnapshot(0, 0, ops, 0), "Tree"));
            }
        }

        Walk(Root);
        steps.Add(new SimulationStep(stepNum, StepOperationType.Complete, visited.ToArray(),
            SerializeTreeState(Root, visited, null),
            $"{TraversalMode} dolaşma tamamlandı: {string.Join(" -> ", visited)}",
            new MetricsSnapshot(0, 0, ops, 0, treeInput.Values.Length * 32L), "Tree"));
        return steps;
    }
}

public class BstInorderTraversalAlgorithm : BstTraversalAlgorithmBase
{
    public override string Name => "BST Inorder Traversal";
    public override AlgorithmType Type => AlgorithmType.BstInorderTraversal;
    public override string Description => "Ağacı Sol → Kök → Sağ sırasıyla dolaşarak elemanları sıralı biçimde elde eder.";
    public override string Pseudocode => "Inorder(node):\n    Inorder(node.left)\n    visit(node)\n    Inorder(node.right)";
    public override string BestCaseComplexity => "Ω(n)";
    public override string AverageCaseComplexity => "Θ(n)";
    public override string WorstCaseComplexity => "O(n)";
    public override string SpaceComplexity => "O(h)";
    protected override string TraversalMode => "Inorder";
}

public class BstPreorderTraversalAlgorithm : BstTraversalAlgorithmBase
{
    public override string Name => "BST Preorder Traversal";
    public override AlgorithmType Type => AlgorithmType.BstPreorderTraversal;
    public override string Description => "Ağacı Kök → Sol → Sağ sırasıyla dolaşarak ağaç yapısını kopyalama/serileştirme için kullanır.";
    public override string Pseudocode => "Preorder(node):\n    visit(node)\n    Preorder(node.left)\n    Preorder(node.right)";
    public override string BestCaseComplexity => "Ω(n)";
    public override string AverageCaseComplexity => "Θ(n)";
    public override string WorstCaseComplexity => "O(n)";
    public override string SpaceComplexity => "O(h)";
    protected override string TraversalMode => "Preorder";
}

public class BstPostorderTraversalAlgorithm : BstTraversalAlgorithmBase
{
    public override string Name => "BST Postorder Traversal";
    public override AlgorithmType Type => AlgorithmType.BstPostorderTraversal;
    public override string Description => "Ağacı Sol → Sağ → Kök sırasıyla dolaşarak alt ağaçların önce işlenmesini sağlar.";
    public override string Pseudocode => "Postorder(node):\n    Postorder(node.left)\n    Postorder(node.right)\n    visit(node)";
    public override string BestCaseComplexity => "Ω(n)";
    public override string AverageCaseComplexity => "Θ(n)";
    public override string WorstCaseComplexity => "O(n)";
    public override string SpaceComplexity => "O(h)";
    protected override string TraversalMode => "Postorder";
}
