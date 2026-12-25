namespace AlgoVision.Core.DataStructures;

public class Vertex<T> where T : notnull
{
    public T Value { get; }

    public Vertex(T value)
    {
        Value = value;
    }

    public override bool Equals(object? obj) => obj is Vertex<T> other && EqualityComparer<T>.Default.Equals(Value, other.Value);
    public override int GetHashCode() => EqualityComparer<T>.Default.GetHashCode(Value);
    public override string ToString() => Value?.ToString() ?? string.Empty;
}

public class Edge<T> where T : notnull
{
    public Vertex<T> Source { get; }
    public Vertex<T> Target { get; }
    public double Weight { get; }

    public Edge(Vertex<T> source, Vertex<T> target, double weight = 1.0)
    {
        Source = source;
        Target = target;
        Weight = weight;
    }
}

public class Graph<T> where T : notnull
{
    private readonly Dictionary<T, Vertex<T>> _vertices = new();
    private readonly Dictionary<T, List<Edge<T>>> _adjacencyList = new();
    private readonly List<Edge<T>> _edges = new();

    public bool IsDirected { get; }
    public IReadOnlyCollection<Vertex<T>> Vertices => _vertices.Values;
    public IReadOnlyList<Edge<T>> Edges => _edges;

    public Graph(bool isDirected = false)
    {
        IsDirected = isDirected;
    }

    public Vertex<T> AddVertex(T value)
    {
        if (_vertices.TryGetValue(value, out var existing))
        {
            return existing;
        }

        var vertex = new Vertex<T>(value);
        _vertices[value] = vertex;
        _adjacencyList[value] = new List<Edge<T>>();
        return vertex;
    }

    public void AddEdge(T sourceValue, T targetValue, double weight = 1.0)
    {
        var source = AddVertex(sourceValue);
        var target = AddVertex(targetValue);

        var forward = new Edge<T>(source, target, weight);
        _adjacencyList[sourceValue].Add(forward);
        _edges.Add(forward);

        if (!IsDirected)
        {
            var backward = new Edge<T>(target, source, weight);
            _adjacencyList[targetValue].Add(backward);
        }
    }

    public IReadOnlyList<Edge<T>> GetNeighbors(T value) =>
        _adjacencyList.TryGetValue(value, out var edges) ? edges : Array.Empty<Edge<T>>();

    public bool ContainsVertex(T value) => _vertices.ContainsKey(value);
}

public class DisjointSet
{
    private readonly int[] _parent;
    private readonly int[] _rank;

    public DisjointSet(int size)
    {
        _parent = new int[size];
        _rank = new int[size];
        for (int i = 0; i < size; i++)
        {
            _parent[i] = i;
        }
    }

    public int Find(int x)
    {
        if (_parent[x] != x)
        {
            _parent[x] = Find(_parent[x]);
        }
        return _parent[x];
    }

    public bool Union(int x, int y)
    {
        var rootX = Find(x);
        var rootY = Find(y);
        if (rootX == rootY) return false;

        if (_rank[rootX] < _rank[rootY])
        {
            _parent[rootX] = rootY;
        }
        else if (_rank[rootX] > _rank[rootY])
        {
            _parent[rootY] = rootX;
        }
        else
        {
            _parent[rootY] = rootX;
            _rank[rootX]++;
        }

        return true;
    }
}
