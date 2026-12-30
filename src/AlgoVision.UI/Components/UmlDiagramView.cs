using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Text.RegularExpressions;

namespace AlgoVision.UI.Components;

/// <summary>
/// Draws the Mermaid subset that the idea analysis produces (classDiagram, sequenceDiagram, flowchart).
/// The drawing is scaled to the control, so it needs no browser and no internet connection.
/// </summary>
public class UmlDiagramView : Control
{
    private const float MaxScale = 1.6f;
    private static readonly Font TitleFont = new("Segoe UI Semibold", 15f, GraphicsUnit.Pixel);
    private static readonly Font BodyFont = new("Segoe UI", 13f, GraphicsUnit.Pixel);
    private static readonly Font NoteFont = new("Segoe UI", 12f, FontStyle.Italic, GraphicsUnit.Pixel);

    private Action<Graphics>? _paint;
    private SizeF _size;

    public UmlDiagramView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Background;
    }

    /// <summary>Returns false when the text is not a diagram this control can draw.</summary>
    public bool Show(string? mermaid)
    {
        _paint = null;
        var lines = (mermaid ?? string.Empty).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        using var bitmap = new Bitmap(1, 1);
        using var g = Graphics.FromImage(bitmap);
        if (lines.Count > 1)
        {
            if (lines[0] == "classDiagram") LayOutGraph(g, ParseClasses(lines.Skip(1)));
            else if (lines[0].StartsWith("flowchart")) LayOutGraph(g, ParseFlow(lines.Skip(1)));
            else if (lines[0] == "sequenceDiagram") LayOutSequence(g, lines.Skip(1));
        }
        Invalidate();
        return _paint != null;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_paint == null) return;
        const int margin = 28;
        var scale = Math.Min(MaxScale * DeviceDpi / 96f, Math.Min((Width - 2 * margin) / _size.Width, (Height - 2 * margin) / _size.Height));
        if (scale <= 0) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.TranslateTransform((Width - _size.Width * scale) / 2, (Height - _size.Height * scale) / 2);
        g.ScaleTransform(scale, scale);
        _paint(g);
    }

    private sealed class Node(string id)
    {
        public string Id { get; } = id;
        public string Label { get; set; } = id;
        public string? Stereotype { get; set; }
        public List<string> Members { get; } = [];
        public bool IsStore { get; set; }
        public bool IsClass { get; set; }
        public int Layer { get; set; }
        public Node? Parent { get; set; }
        public RectangleF Box { get; set; }
    }

    private sealed record Edge(Node From, Node To, bool Dashed, bool Inherits);

    private sealed class Graph
    {
        public List<Node> Nodes { get; } = [];
        public List<Edge> Edges { get; } = [];

        public Node Get(string id)
        {
            var node = Nodes.FirstOrDefault(n => n.Id == id);
            if (node == null) Nodes.Add(node = new Node(id));
            return node;
        }
    }

    private static Graph ParseClasses(IEnumerable<string> lines)
    {
        var graph = new Graph();
        Node? open = null;
        foreach (var line in lines)
        {
            if (open != null)
            {
                if (line == "}") open = null;
                else if (line.StartsWith("<<")) open.Stereotype = line.Trim('<', '>');
                else open.Members.Add(line);
            }
            else if (Regex.Match(line, @"^class\s+(\w+)\s*(\{)?$") is { Success: true } type)
            {
                var node = graph.Get(type.Groups[1].Value);
                if (type.Groups[2].Success) open = node;
            }
            else if (Regex.Match(line, @"^(\w+)\s+(<\|--|<\|\.\.|-->|\.\.>|--)\s+(\w+)") is { Success: true } link)
            {
                var arrow = link.Groups[2].Value;
                graph.Edges.Add(new Edge(graph.Get(link.Groups[1].Value), graph.Get(link.Groups[3].Value), arrow.Contains(".."), arrow.StartsWith("<|")));
            }
        }
        graph.Nodes.ForEach(n => n.IsClass = true);
        return graph;
    }

    private static Graph ParseFlow(IEnumerable<string> lines)
    {
        var graph = new Graph();
        Node Read(string text)
        {
            var match = Regex.Match(text.Trim(), @"^(\w+)(?:\[(\()?""(.+?)""\)?\])?$");
            if (!match.Success) return graph.Get(text.Trim());
            var node = graph.Get(match.Groups[1].Value);
            if (match.Groups[3].Success) node.Label = match.Groups[3].Value;
            node.IsStore |= match.Groups[2].Success;
            return node;
        }
        foreach (var line in lines)
        {
            var parts = line.Split("-->");
            for (int i = 1; i < parts.Length; i++) graph.Edges.Add(new Edge(Read(parts[i - 1]), Read(parts[i]), false, false));
        }
        return graph;
    }

    private void LayOutGraph(Graphics g, Graph graph)
    {
        if (graph.Nodes.Count == 0) return;

        // Longest path from a root; the pass limit keeps a cyclic diagram from looping forever.
        for (int pass = 0; pass < graph.Nodes.Count; pass++)
        {
            foreach (var edge in graph.Edges.Where(e => e.From != e.To && e.To.Layer <= e.From.Layer && e.From.Layer + 1 < graph.Nodes.Count))
            {
                edge.To.Layer = edge.From.Layer + 1;
                edge.To.Parent = edge.From;
            }
        }
        var layers = graph.Nodes.GroupBy(n => n.Layer).OrderBy(l => l.Key).Select(l => l.ToList()).ToList();
        foreach (var node in graph.Nodes) node.Box = new RectangleF(PointF.Empty, Measure(g, node));

        // Diagrams are read top-down; the panel is wide and low, so a deep one is turned on its side.
        var horizontal = graph.Nodes.Any(n => !n.IsClass) || layers.Count > 3 || layers.All(l => l.Count == 1);
        if (horizontal)
        {
            // Equal widths in a column make the connectors turn at the same place.
            foreach (var layer in layers)
            {
                var width = layer.Max(n => n.Box.Width);
                layer.ForEach(n => n.Box = new RectangleF(0, 0, width, n.Box.Height));
            }
        }
        Arrange(graph, layers, horizontal);
        _size = new SizeF(graph.Nodes.Max(n => n.Box.Right), graph.Nodes.Max(n => n.Box.Bottom));
        _paint = canvas =>
        {
            foreach (var edge in graph.Edges) DrawEdge(canvas, edge, horizontal);
            foreach (var node in graph.Nodes) DrawNode(canvas, node);
        };
    }

    private static void Arrange(Graph graph, List<List<Node>> layers, bool horizontal)
    {
        float layerGap = horizontal ? 74 : 62;
        float siblingGap = horizontal ? 24 : 44;
        float Across(Node n) => horizontal ? n.Box.Height : n.Box.Width;
        float Along(Node n) => horizontal ? n.Box.Width : n.Box.Height;

        var start = new float[layers.Count];
        for (int i = 1; i < layers.Count; i++) start[i] = start[i - 1] + layers[i - 1].Max(Along) + layerGap;

        // Children sit side by side and are centred on their parent.
        var placed = new HashSet<Node>();
        float Span(Node n)
        {
            var children = graph.Nodes.Where(c => c.Parent == n).ToList();
            return Math.Max(Across(n), children.Sum(Span) + siblingGap * Math.Max(0, children.Count - 1));
        }
        void Place(Node n, float from)
        {
            if (!placed.Add(n)) return;
            var span = Span(n);
            var across = from + (span - Across(n)) / 2;
            var along = start[n.Layer] + (layers[n.Layer].Max(Along) - Along(n)) / 2;
            n.Box = new RectangleF(horizontal ? new PointF(along, across) : new PointF(across, along), n.Box.Size);
            var children = graph.Nodes.Where(c => c.Parent == n).ToList();
            var next = from + (span - children.Sum(Span) - siblingGap * Math.Max(0, children.Count - 1)) / 2;
            foreach (var child in children)
            {
                Place(child, next);
                next += Span(child) + siblingGap;
            }
        }
        float offset = 0;
        foreach (var root in graph.Nodes.Where(n => n.Parent == null).ToList())
        {
            Place(root, offset);
            offset += Span(root) + siblingGap;
        }
        foreach (var node in layers.Where(l => l.Count == 1).Select(l => l[0]))
        {
            var sources = graph.Edges.Where(e => e.To == node).Select(e => e.From.Box).ToList();
            if (sources.Count < 2) continue;
            var box = node.Box;
            if (horizontal) box.Y = sources.Average(b => b.Y + b.Height / 2) - box.Height / 2;
            else box.X = sources.Average(b => b.X + b.Width / 2) - box.Width / 2;
            node.Box = box;
        }
    }

    private static SizeF Measure(Graphics g, Node node)
    {
        if (!node.IsClass)
        {
            var text = g.MeasureString(node.Label, TitleFont, 210);
            return new SizeF(Math.Max(130, text.Width + 34), Math.Max(64, text.Height + (node.IsStore ? 46 : 30)));
        }
        var width = node.Members.Select(m => g.MeasureString(m, BodyFont).Width).Append(g.MeasureString(node.Label, TitleFont).Width).Max() + 32;
        return new SizeF(Math.Max(170, width), HeaderHeight(node) + 14 + 21 * Math.Max(1, node.Members.Count));
    }

    private static float HeaderHeight(Node node) => node.Stereotype == null ? 36 : 52;

    private static void DrawNode(Graphics g, Node node)
    {
        var box = node.Box;
        var color = node.IsStore ? Theme.Mint : node.Stereotype != null ? Theme.Lilac : Theme.Accent;
        using var border = new Pen(color, 1.5f);
        using var fill = new SolidBrush(Theme.Surface);
        using var tint = new SolidBrush(Color.FromArgb(46, color));
        using var strong = new SolidBrush(Theme.Text);
        using var muted = new SolidBrush(Theme.TextMuted);
        using var centre = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        if (node.IsStore)
        {
            const float cap = 16;
            using var body = new GraphicsPath();
            body.AddArc(box.X, box.Y, box.Width, cap, 180, 180);
            body.AddArc(box.X, box.Bottom - cap, box.Width, cap, 0, 180);
            body.CloseFigure();
            g.FillPath(fill, body);
            g.FillPath(tint, body);
            g.DrawPath(border, body);
            g.DrawArc(border, box.X, box.Y, box.Width, cap, 0, 180);
            g.DrawString(node.Label, TitleFont, strong, new RectangleF(box.X + 6, box.Y + cap, box.Width - 12, box.Height - cap - 6), centre);
            return;
        }

        using var shape = Rounded(box, 9);
        g.FillPath(fill, shape);
        if (!node.IsClass)
        {
            g.FillPath(tint, shape);
            g.DrawPath(border, shape);
            g.DrawString(node.Label, TitleFont, strong, RectangleF.Inflate(box, -8, -4), centre);
            return;
        }

        var header = HeaderHeight(node);
        var clip = g.Save();
        g.SetClip(shape, CombineMode.Intersect);
        g.FillRectangle(tint, box.X, box.Y, box.Width, header);
        g.Restore(clip);
        g.DrawPath(border, shape);
        g.DrawLine(border, box.X, box.Y + header, box.Right, box.Y + header);
        if (node.Stereotype != null) g.DrawString($"«{node.Stereotype}»", NoteFont, muted, new RectangleF(box.X, box.Y + 5, box.Width, 18), centre);
        g.DrawString(node.Label, TitleFont, strong, new RectangleF(box.X, box.Y + header - 31, box.Width, 26), centre);
        for (int i = 0; i < node.Members.Count; i++)
            g.DrawString(node.Members[i], BodyFont, strong, box.X + 13, box.Y + header + 7 + i * 21);
    }

    private static void DrawEdge(Graphics g, Edge edge, bool horizontal)
    {
        RectangleF a = edge.From.Box, b = edge.To.Box;
        PointF from = horizontal ? new(a.Right, a.Y + a.Height / 2) : new(a.X + a.Width / 2, a.Bottom);
        PointF to = horizontal ? new(b.X, b.Y + b.Height / 2) : new(b.X + b.Width / 2, b.Y);
        var middle = horizontal ? (from.X + to.X) / 2 : (from.Y + to.Y) / 2;
        PointF turn1 = horizontal ? new(middle, from.Y) : new(from.X, middle);
        PointF turn2 = horizontal ? new(middle, to.Y) : new(to.X, middle);

        using var pen = new Pen(Theme.TextMuted, 1.6f) { LineJoin = LineJoin.Round };
        if (edge.Dashed) pen.DashPattern = [5, 3];
        g.DrawLines(pen, [from, turn1, turn2, to]);
        if (edge.Inherits) DrawTriangle(g, from, horizontal ? new(-1, 0) : new(0, -1), hollow: true);
        else DrawTriangle(g, to, horizontal ? new(1, 0) : new(0, 1), hollow: false);
    }

    private static void DrawTriangle(Graphics g, PointF tip, PointF direction, bool hollow)
    {
        float length = hollow ? 15 : 10, half = hollow ? 9 : 5;
        var basePoint = new PointF(tip.X - direction.X * length, tip.Y - direction.Y * length);
        PointF[] points =
        [
            tip,
            new(basePoint.X - direction.Y * half, basePoint.Y + direction.X * half),
            new(basePoint.X + direction.Y * half, basePoint.Y - direction.X * half)
        ];
        using var fill = new SolidBrush(hollow ? Theme.Background : Theme.TextMuted);
        using var pen = new Pen(Theme.TextMuted, 1.6f) { LineJoin = LineJoin.Round };
        g.FillPolygon(fill, points);
        g.DrawPolygon(pen, points);
    }

    private void LayOutSequence(Graphics g, IEnumerable<string> lines)
    {
        var names = new List<string>();
        var messages = new List<(int From, int To, bool Reply, string Text)>();
        int Column(string name)
        {
            if (!names.Contains(name)) names.Add(name);
            return names.IndexOf(name);
        }
        foreach (var line in lines)
        {
            if (Regex.Match(line, @"^(?:participant|actor)\s+(\w+)$") is { Success: true } who) Column(who.Groups[1].Value);
            else if (Regex.Match(line, @"^(\w+?)(--?>>?)(\w+)\s*:\s*(.+)$") is { Success: true } m)
                messages.Add((Column(m.Groups[1].Value), Column(m.Groups[3].Value), m.Groups[2].Value.StartsWith("--"), m.Groups[4].Value));
        }
        if (names.Count == 0 || messages.Count == 0) return;

        const float boxHeight = 42, row = 45;
        var widths = names.Select(n => Math.Max(110, g.MeasureString(n, TitleFont).Width + 28)).ToArray();
        var x = new float[names.Count];
        x[0] = widths[0] / 2;
        for (int i = 1; i < x.Length; i++)
        {
            x[i] = x[i - 1] + (widths[i - 1] + widths[i]) / 2 + 34;
            foreach (var m in messages.Where(m => Math.Max(m.From, m.To) == i && m.From != m.To))
                x[i] = Math.Max(x[i], x[Math.Min(m.From, m.To)] + g.MeasureString(m.Text, BodyFont).Width + 34);
        }
        var bottom = boxHeight + row * (messages.Count + 0.6f);
        _size = new SizeF(x[^1] + widths[^1] / 2, bottom);
        _paint = canvas =>
        {
            using var life = new Pen(Theme.Line, 1.5f) { DashPattern = [5, 4] };
            using var border = new Pen(Theme.Accent, 1.5f);
            using var fill = new SolidBrush(Theme.Surface);
            using var tint = new SolidBrush(Color.FromArgb(46, Theme.Accent));
            using var strong = new SolidBrush(Theme.Text);
            using var centre = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            for (int i = 0; i < names.Count; i++)
            {
                var box = new RectangleF(x[i] - widths[i] / 2, 0, widths[i], boxHeight);
                canvas.DrawLine(life, x[i], boxHeight, x[i], bottom);
                using var shape = Rounded(box, 9);
                canvas.FillPath(fill, shape);
                canvas.FillPath(tint, shape);
                canvas.DrawPath(border, shape);
                canvas.DrawString(names[i], TitleFont, strong, box, centre);
            }
            for (int i = 0; i < messages.Count; i++)
            {
                var (from, to, reply, text) = messages[i];
                var y = boxHeight + row * (i + 1);
                using var pen = new Pen(reply ? Theme.Mint : Theme.TextMuted, 1.6f);
                if (reply) pen.DashPattern = [5, 3];
                var end = from == to ? x[from] + 30 : x[to];
                canvas.DrawLine(pen, x[from], y, end, y);
                DrawTriangle(canvas, new PointF(end, y), new PointF(end >= x[from] ? 1 : -1, 0), hollow: false);
                var left = Math.Min(x[from], end);
                canvas.DrawString(text, BodyFont, strong, new RectangleF(left - 40, y - 24, Math.Abs(end - x[from]) + 80, 20), centre);
            }
        };
    }

    private static GraphicsPath Rounded(RectangleF box, float radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2;
        path.AddArc(box.X, box.Y, d, d, 180, 90);
        path.AddArc(box.Right - d, box.Y, d, d, 270, 90);
        path.AddArc(box.Right - d, box.Bottom - d, d, d, 0, 90);
        path.AddArc(box.X, box.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
