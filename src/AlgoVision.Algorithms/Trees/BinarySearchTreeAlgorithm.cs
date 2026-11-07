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
    public override string Description => "Her düğümün solunda kendisinden küçük, sağında kendisinden büyük değerlerin bulunduğu ikili arama ağacı veri yapısı ve dolaşma algoritmaları.";
    public override string Pseudocode =>
@"Insert(node, val):
    if node is null: return Node(val)
    if val < node.val: node.left = Insert(node.left, val)
    else: node.right = Insert(node.right, val)
    return node";

    public override string BestCaseComplexity => "Ω(log n)";
    public override string AverageCaseComplexity => "Θ(log n)";
    public override string WorstCaseComplexity => "O(n)";
    public override string SpaceComplexity => "O(h)";

    public TreeNode<int>? Root { get; private set; }

    public void Insert(int value)
    {
        Root = InsertRec(Root, value);
    }

    private TreeNode<int> InsertRec(TreeNode<int>? node, int value)
    {
        if (node == null) return new TreeNode<int>(value);
        if (value < node.Value) node.Left = InsertRec(node.Left, value);
        else if (value > node.Value) node.Right = InsertRec(node.Right, value);
        return node;
    }

    public List<int> InorderTraversal()
    {
        var result = new List<int>();
        void Traverse(TreeNode<int>? node)
        {
            if (node == null) return;
            Traverse(node.Left);
            result.Add(node.Value);
            Traverse(node.Right);
        }
        Traverse(Root);
        return result;
    }

    public List<int> PreorderTraversal()
    {
        var result = new List<int>();
        void Traverse(TreeNode<int>? node)
        {
            if (node == null) return;
            result.Add(node.Value);
            Traverse(node.Left);
            Traverse(node.Right);
        }
        Traverse(Root);
        return result;
    }

    public List<int> PostorderTraversal()
    {
        var result = new List<int>();
        void Traverse(TreeNode<int>? node)
        {
            if (node == null) return;
            Traverse(node.Left);
            Traverse(node.Right);
            result.Add(node.Value);
        }
        Traverse(Root);
        return result;
    }

    public override IReadOnlyList<SimulationStep> GenerateSteps(object input)
    {
        var values = input switch
        {
            int[] arr => arr,
            IEnumerable<int> list => list.ToArray(),
            _ => new[] { 50, 30, 70, 20, 40, 60, 80 }
        };

        var steps = new List<SimulationStep>();
        int stepNum = 1;
        long comparisons = 0;
        long ops = 0;

        Root = null;

        steps.Add(new SimulationStep(
            stepNum++,
            StepOperationType.Highlight,
            Array.Empty<int>(),
            "",
            $"BST oluşturma başlatıldı. Eklenecek elemanlar: {string.Join(", ", values)}",
            new MetricsSnapshot(0, 0, 0, 0)
        ));

        foreach (var val in values)
        {
            ops++;
            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.PivotSelect,
                new[] { val },
                JsonSerializer.Serialize(InorderTraversal()),
                $"Değer {val} ağaca ekleniyor...",
                new MetricsSnapshot(comparisons, 0, ops, 0)
            ));

            Insert(val);

            steps.Add(new SimulationStep(
                stepNum++,
                StepOperationType.MarkSorted,
                new[] { val },
                JsonSerializer.Serialize(InorderTraversal()),
                $"Değer {val} BST kuralına uygun konuma yerleştirildi.",
                new MetricsSnapshot(comparisons, 0, ops, 0)
            ));
        }

        var inorder = InorderTraversal();
        steps.Add(new SimulationStep(
            stepNum,
            StepOperationType.Complete,
            inorder.ToArray(),
            JsonSerializer.Serialize(inorder),
            $"Ağaç oluşturuldu. Inorder Dolaşma (Sıralı): {string.Join(" -> ", inorder)}",
            new MetricsSnapshot(comparisons, 0, ops, 0)
        ));

        return steps;
    }

    public override MetricsSnapshot Benchmark(object input)
    {
        var values = input switch
        {
            int[] arr => arr,
            IEnumerable<int> list => list.ToArray(),
            _ => new[] { 50, 30, 70, 20, 40, 60, 80 }
        };

        var sw = Stopwatch.StartNew();
        var tree = new BinarySearchTreeAlgorithm();
        foreach (var v in values) tree.Insert(v);
        var _ = tree.InorderTraversal();
        sw.Stop();

        return new MetricsSnapshot(values.Length, 0, values.Length, sw.Elapsed.TotalMilliseconds);
    }
}
