namespace AlgoVision.Engine.Benchmark;

public class OperationCounter
{
    public long Comparisons { get; private set; }
    public long Swaps { get; private set; }
    public long ArrayAccesses { get; private set; }
    public long OtherOperations { get; private set; }

    public void IncrementComparison(long count = 1) => Comparisons += count;
    public void IncrementSwap(long count = 1) => Swaps += count;
    public void IncrementAccess(long count = 1) => ArrayAccesses += count;
    public void IncrementOther(long count = 1) => OtherOperations += count;

    public void Reset()
    {
        Comparisons = 0;
        Swaps = 0;
        ArrayAccesses = 0;
        OtherOperations = 0;
    }
}
