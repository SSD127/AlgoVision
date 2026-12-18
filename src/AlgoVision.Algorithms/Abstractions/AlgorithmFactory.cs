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
        // Sorting
        [AlgorithmType.BubbleSort] = () => new BubbleSort(),
        [AlgorithmType.SelectionSort] = () => new SelectionSort(),
        [AlgorithmType.InsertionSort] = () => new InsertionSort(),
        [AlgorithmType.MergeSort] = () => new MergeSort(),
        [AlgorithmType.QuickSort] = () => new QuickSort(),
        [AlgorithmType.HeapSort] = () => new HeapSort(),

        // Searching
        [AlgorithmType.LinearSearch] = () => new LinearSearch(),
        [AlgorithmType.BinarySearch] = () => new BinarySearch(),

        // Trees
        [AlgorithmType.BinarySearchTree] = () => new BinarySearchTreeAlgorithm(),

        // Graphs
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
        if (_registry.TryGetValue(type, out var factory))
        {
            return factory();
        }

        throw new AlgoVisionException($"'{type}' türündeki algoritma henüz factory'ye kayıtlı değil.");
    }

    public static IEnumerable<IAlgorithm> GetAll()
    {
        return _registry.Values.Select(f => f());
    }
}
