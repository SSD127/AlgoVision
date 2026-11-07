namespace AlgoVision.Core.DataStructures;

public class TreeNode<T> where T : IComparable<T>
{
    public T Value { get; set; }
    public TreeNode<T>? Left { get; set; }
    public TreeNode<T>? Right { get; set; }
    public int Height { get; set; } = 1;
    public int X { get; set; }
    public int Y { get; set; }

    public TreeNode(T value)
    {
        Value = value;
    }

    public bool IsLeaf => Left == null && Right == null;
}
