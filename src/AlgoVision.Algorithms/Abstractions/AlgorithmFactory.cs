using AlgoVision.Algorithms.Graphs;
using AlgoVision.Algorithms.Searching;
using AlgoVision.Algorithms.Sorting;
using AlgoVision.Algorithms.Trees;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using AlgoVision.Core.Interfaces;

namespace AlgoVision.Algorithms.Abstractions;

public static class AlgorithmFactory
{
    private static readonly Dictionary<AlgorithmType, Func<IAlgorithm>> _registry = new()
    {
        [AlgorithmType.BubbleSort] = () => new BubbleSort(),
        [AlgorithmType.SelectionSort] = () => new SelectionSort(),
        [AlgorithmType.InsertionSort] = () => new InsertionSort(),
        [AlgorithmType.MergeSort] = () => new MergeSort(),
        [AlgorithmType.QuickSort] = () => new QuickSort(),
        [AlgorithmType.HeapSort] = () => new HeapSort(),

        [AlgorithmType.LinearSearch] = () => new LinearSearch(),
        [AlgorithmType.BinarySearch] = () => new BinarySearch(),

        [AlgorithmType.BinarySearchTree] = () => new BinarySearchTreeAlgorithm(),
        [AlgorithmType.BstInorderTraversal] = () => new BstInorderTraversalAlgorithm(),
        [AlgorithmType.BstPreorderTraversal] = () => new BstPreorderTraversalAlgorithm(),
        [AlgorithmType.BstPostorderTraversal] = () => new BstPostorderTraversalAlgorithm(),
        [AlgorithmType.BstSearch] = () => new BstSearchAlgorithm(),
        [AlgorithmType.BstDelete] = () => new BstDeleteAlgorithm(),

        [AlgorithmType.BreadthFirstSearch] = () => new BreadthFirstSearchAlgorithm(),
        [AlgorithmType.DepthFirstSearch] = () => new DepthFirstSearchAlgorithm(),
        [AlgorithmType.Dijkstra] = () => new DijkstraAlgorithm(),
        [AlgorithmType.BellmanFord] = () => new BellmanFordAlgorithm(),
        [AlgorithmType.FloydWarshall] = () => new FloydWarshallAlgorithm(),
        [AlgorithmType.Prim] = () => new PrimAlgorithm(),
        [AlgorithmType.Kruskal] = () => new KruskalAlgorithm()
    };

    public static IAlgorithm Create(AlgorithmType type)
    {
        if (_registry.TryGetValue(type, out var creator))
        {
            return creator();
        }
        throw new AlgoVisionException($"'{type}' algoritması factory'de kayıtlı değil.");
    }

    public static IReadOnlyList<IAlgorithm> GetAll() => _registry.Values.Select(f => f()).ToList();
}
