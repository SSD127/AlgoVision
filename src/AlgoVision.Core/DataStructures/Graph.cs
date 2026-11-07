namespace AlgoVision.Core.DataStructures;

public class Vertex<T> where T : notnull
{
    public int Id { get; set; }
    public T Value { get; set; }
    public string Label { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public bool IsVisited { get; set; }

    public Vertex(int id, T value, string? label = null, double x = 0, double y = 0)
    {
        Id = id;
        Value = value;
        Label = label ?? value.ToString() ?? id.ToString();
        X = x;
        Y = y;
    }

    public override string ToString() => Label;
}

public class Edge<T> where T : notnull
{
    public Vertex<T> Source { get; set; }
    public Vertex<T> Destination { get; set; }
    public double Weight { get; set; }
    public bool IsDirected { get; set; }
    public bool IsSelected { get; set; }

    public Edge(Vertex<T> source, Vertex<T> destination, double weight = 1.0, bool isDirected = false)
    {
        Source = source;
        Destination = destination;
        Weight = weight;
        IsDirected = isDirected;
    }

    public override string ToString() => $"{Source.Label} -({Weight})-> {Destination.Label}";
}

public class Graph<T> where T : notnull
{
    public List<Vertex<T>> Vertices { get; } = new();
    public List<Edge<T>> Edges { get; } = new();
    public bool IsDirected { get; }

    public Graph(bool isDirected = false)
    {
        IsDirected = isDirected;
    }

    public Vertex<T> AddVertex(int id, T value, string? label = null, double x = 0, double y = 0)
    {
        var existing = Vertices.FirstOrDefault(v => v.Id == id);
        if (existing != null) return existing;

        var vertex = new Vertex<T>(id, value, label, x, y);
        Vertices.Add(vertex);
        return vertex;
    }

    public Edge<T> AddEdge(int sourceId, int destId, double weight = 1.0)
    {
        var src = Vertices.First(v => v.Id == sourceId);
        var dest = Vertices.First(v => v.Id == destId);
        var edge = new Edge<T>(src, dest, weight, IsDirected);
        Edges.Add(edge);
        return edge;
    }

    public IEnumerable<Edge<T>> GetOutgoingEdges(Vertex<T> vertex)
    {
        return Edges.Where(e => e.Source.Id == vertex.Id || (!IsDirected && e.Destination.Id == vertex.Id));
    }

    public void ResetState()
    {
        foreach (var v in Vertices) v.IsVisited = false;
        foreach (var e in Edges) e.IsSelected = false;
    }
}
