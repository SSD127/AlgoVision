namespace AlgoVision.Core.Enums;

public enum StepOperationType
{
    None = 0,
    Compare = 1,
    Swap = 2,
    Overwrite = 3,
    Highlight = 4,
    PivotSelect = 5,
    MarkSorted = 6,
    Visit = 7,
    Enqueue = 8,
    Dequeue = 9,
    Found = 10,
    NotFound = 11,
    UpdateDistance = 12,
    SelectEdge = 13,
    Complete = 14
}

public enum SimulationStatus
{
    Created = 0,
    Running = 1,
    Paused = 2,
    Completed = 3,
    Cancelled = 4,
    Failed = 5
}

public enum TreeTraversalType
{
    Inorder = 1,
    Preorder = 2,
    Postorder = 3,
    LevelOrder = 4
}
