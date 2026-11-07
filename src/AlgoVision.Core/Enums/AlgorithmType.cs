namespace AlgoVision.Core.Enums;

public enum AlgorithmCategoryType
{
    Sorting = 1,
    Searching = 2,
    Trees = 3,
    Graphs = 4
}

public enum AlgorithmType
{
    // Sorting
    BubbleSort = 1,
    SelectionSort = 2,
    InsertionSort = 3,
    MergeSort = 4,
    QuickSort = 5,
    HeapSort = 6,

    // Searching
    LinearSearch = 10,
    BinarySearch = 11,

    // Trees
    BinarySearchTree = 20,

    // Graphs
    BreadthFirstSearch = 30,
    DepthFirstSearch = 31,
    Dijkstra = 32,
    BellmanFord = 33,
    FloydWarshall = 34,
    Prim = 35,
    Kruskal = 36
}
