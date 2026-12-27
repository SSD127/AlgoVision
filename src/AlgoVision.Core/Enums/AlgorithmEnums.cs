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
    // Sorting (6)
    BubbleSort = 1,
    SelectionSort = 2,
    InsertionSort = 3,
    MergeSort = 4,
    QuickSort = 5,
    HeapSort = 6,

    // Searching (2)
    LinearSearch = 10,
    BinarySearch = 11,

    // Trees (6: BST build + 3 traversals + search + delete)
    BinarySearchTree = 20,
    BstInorderTraversal = 21,
    BstPreorderTraversal = 22,
    BstPostorderTraversal = 23,
    BstSearch = 24,
    BstDelete = 25,

    // Graphs (7)
    BreadthFirstSearch = 30,
    DepthFirstSearch = 31,
    Dijkstra = 32,
    BellmanFord = 33,
    FloydWarshall = 34,
    Prim = 35,
    Kruskal = 36
}

public enum StepOperationType
{
    None = 0,
    Compare = 1,
    Swap = 2,
    Overwrite = 3,
    PivotSelect = 4,
    MarkSorted = 5,
    Visit = 6,
    Enqueue = 7,
    Push = 8,
    RelaxEdge = 9,
    AddMstEdge = 10,
    Found = 11,
    NotFound = 12,
    Highlight = 13,
    InsertNode = 14,
    DeleteNode = 15,
    Complete = 99
}

public enum SimulationStatus
{
    Created = 0,
    Running = 1,
    Paused = 2,
    Completed = 3,
    Saved = 4
}

public enum DatasetDistribution
{
    Random = 0,
    Sorted = 1,
    ReverseSorted = 2,
    NearlySorted = 3,
    FewUnique = 4
}
