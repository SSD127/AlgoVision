using System.Drawing.Drawing2D;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Engine.Visualization;

namespace AlgoVision.UI.Components;

public class VisualizerCanvas : Control
{
    private static readonly Color Idle = Color.FromArgb(112, 134, 196);
    private static readonly Color Done = Color.FromArgb(122, 190, 158);

    /// <summary>What is drawn for one array element: where it stands, how tall it is and its colour.</summary>
    private readonly record struct Bar(float Slot, float Value, Color Color);

    private VisualFrame? _frame;
    private HashSet<int> _sortedIndices = new();
    private Bar[] _from = Array.Empty<Bar>();
    private Bar[] _to = Array.Empty<Bar>();
    private Dictionary<int, Color> _nodeFrom = new();
    private Dictionary<int, Color> _nodeTo = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private readonly System.Diagnostics.Stopwatch _clock = new();
    private int _durationMs;

    public VisualizerCanvas()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = Theme.Background;
        _timer.Tick += (_, _) =>
        {
            if (Progress >= 1f) _timer.Stop();
            Invalidate();
        };
    }

    /// <summary>Time between two steps of the playback; a transition always ends before the next step arrives.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int StepDelayMs { get; set; } = 300;

    private float Progress
    {
        get
        {
            float t = _durationMs <= 0 ? 1f : Math.Min(1f, _clock.ElapsedMilliseconds / (float)_durationMs);
            return t * t * (3f - 2f * t);
        }
    }

    /// <summary>Shows a step. <paramref name="steps"/> are all steps of the run, so going back also takes back finished elements.</summary>
    public void UpdateFrame(VisualFrame frame, IReadOnlyList<SimulationStep> steps, int stepIndex)
    {
        var bars = CurrentBars();
        var nodes = _nodeTo.ToDictionary(n => n.Key, n => CurrentNodeColor(n.Key, n.Value));
        _frame = frame;
        _nodeFrom = nodes;
        _nodeTo = NodeColors(frame);

        if (frame.VisualMode == "Array")
        {
            _sortedIndices = SortedIndices(steps, stepIndex, frame.ArrayData.Length);
            var active = frame.AffectedElements.ToHashSet();
            var target = frame.ArrayData.Select((v, i) => new Bar(i, v, GetArrayColor(i, active, frame.OperationType))).ToArray();
            _from = StartingBars(bars, target);
            _to = target;
        }
        else
        {
            _from = _to = Array.Empty<Bar>();
        }

        _durationMs = IsHandleCreated && Visible && SystemInformation.UIEffectsEnabled ? Math.Min(260, StepDelayMs * 3 / 4) : 0;
        if (_durationMs < 40) _durationMs = 0;
        _clock.Restart();
        if (_durationMs > 0) _timer.Start();
        Invalidate();
    }

    public void ClearState()
    {
        _timer.Stop();
        _durationMs = 0;
        _frame = null;
        _sortedIndices.Clear();
        _from = _to = Array.Empty<Bar>();
        _nodeFrom = new();
        _nodeTo = new();
        Invalidate();
    }

    internal static HashSet<int> SortedIndices(IReadOnlyList<SimulationStep> steps, int stepIndex, int length)
    {
        var sorted = new HashSet<int>();
        for (int s = 0; s <= stepIndex && s < steps.Count; s++)
        {
            if (steps[s].OperationType == StepOperationType.MarkSorted) sorted.UnionWith(steps[s].AffectedElements);
            else if (steps[s].OperationType == StepOperationType.Complete) sorted = Enumerable.Range(0, length).ToHashSet();
        }
        return sorted;
    }

    /// <summary>When exactly two values changed places, each bar starts from its old place and slides; otherwise bars grow or shrink in place.</summary>
    private static Bar[] StartingBars(Bar[] shown, Bar[] target)
    {
        if (shown.Length != target.Length) return target;
        var start = (Bar[])shown.Clone();
        // Undone or skipped slides may leave a bar between two places; it always belongs to its own index.
        var changed = Enumerable.Range(0, target.Length).Where(i => Math.Abs(shown[i].Value - target[i].Value) > 0.01f).ToArray();
        if (changed.Length == 2)
        {
            int a = changed[0], b = changed[1];
            if (Math.Abs(shown[a].Value - target[b].Value) < 0.01f && Math.Abs(shown[b].Value - target[a].Value) < 0.01f)
                (start[a], start[b]) = (shown[b], shown[a]);
        }
        return start;
    }

    private Bar[] CurrentBars()
    {
        float t = Progress;
        if (t >= 1f || _from.Length != _to.Length) return _to;
        return _to.Select((to, i) => new Bar(
            _from[i].Slot + (to.Slot - _from[i].Slot) * t,
            _from[i].Value + (to.Value - _from[i].Value) * t,
            Theme.Blend(_from[i].Color, to.Color, t))).ToArray();
    }

    private Color CurrentNodeColor(int node, Color target) =>
        _nodeFrom.TryGetValue(node, out var from) ? Theme.Blend(from, target, Progress) : target;

    private static Dictionary<int, Color> NodeColors(VisualFrame frame)
    {
        var colors = new Dictionary<int, Color>();
        if (frame.TreeState is { } tree)
        {
            var visited = tree.TraversalOrder.ToHashSet();
            foreach (var n in tree.Nodes)
                colors[n.Value] = tree.ActiveValue == n.Value ? Theme.Sand : visited.Contains(n.Value) ? Done : Idle;
        }
        if (frame.GraphState is { } graph)
        {
            foreach (var n in graph.Nodes)
                colors[n] = frame.AffectedElements.Contains(n) ? Theme.Sand
                    : graph.VisitedNodes.Contains(n) ? Done
                    : graph.FrontierNodes.Contains(n) ? Theme.Sky
                    : Idle;
        }
        return colors;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_frame == null)
        {
            DrawCenteredText(g, "Simülasyon başlatmak için algoritma seçip Hazırla veya Oynat düğmesine tıklayın.");
            return;
        }

        switch (_frame.VisualMode)
        {
            case "Tree":
                DrawTree(g, _frame.TreeState);
                break;
            case "Graph":
                DrawGraph(g, _frame.GraphState);
                break;
            default:
                DrawArray(g, CurrentBars());
                break;
        }
    }

    private void DrawCenteredText(Graphics g, string text)
    {
        using var font = new Font("Segoe UI", 11f);
        using var brush = new SolidBrush(Theme.TextMuted);
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, Math.Max(10, (Width - size.Width) / 2), Math.Max(10, (Height - size.Height) / 2));
    }

    private void DrawArray(Graphics g, Bar[] bars)
    {
        if (bars.Length == 0)
        {
            DrawCenteredText(g, "Boş veri kümesi.");
            return;
        }

        int n = bars.Length;
        float maxVal = Math.Max(1f, _to.Max(b => Math.Abs(b.Value)));
        int pad = 24, topPad = 34, bottomPad = 42;
        float barW = Math.Max(2f, (float)Math.Max(40, Width - 2 * pad) / n);
        int availH = Math.Max(40, Height - topPad - bottomPad);
        float gap = barW > 24f ? 10f : barW > 12f ? 4f : barW > 6f ? 2f : 0f;
        float effW = Math.Max(2f, barW - gap);
        float bottom = Height - bottomPad;

        using var labelFont = new Font("Segoe UI Semibold", 9f);
        using var valueBrush = new SolidBrush(Theme.Text);
        using var idxBrush = new SolidBrush(Theme.TextMuted);

        // A bar that is moving is drawn last, so it passes in front of the others.
        foreach (int i in Enumerable.Range(0, n).OrderBy(i => Math.Abs(bars[i].Slot - i) > 0.001f))
        {
            var bar = bars[i];
            float barH = Math.Max(6f, Math.Abs(bar.Value) / maxVal * availH);
            float x = pad + bar.Slot * barW + gap / 2f;
            float y = bottom - barH;

            using (var brush = new SolidBrush(bar.Color))
            {
                if (effW >= 8f)
                {
                    using var path = ModuleCard.RoundedRectangle(new RectangleF(x, y, effW, barH), Math.Min(6f, effW / 4f));
                    g.FillPath(brush, path);
                    if (Math.Abs(bar.Slot - i) > 0.001f)
                    {
                        using var edge = new Pen(BackColor, 2f); // keeps two passing bars apart
                        g.DrawPath(edge, path);
                    }
                }
                else
                {
                    g.FillRectangle(brush, x, y, effW, barH);
                }
            }

            if (effW < 18f) continue;
            string value = ((int)_to[i].Value).ToString();
            var valueSize = g.MeasureString(value, labelFont);
            g.DrawString(value, labelFont, valueBrush, x + (effW - valueSize.Width) / 2, y - 20);
            string index = i.ToString();
            var indexSize = g.MeasureString(index, labelFont);
            g.DrawString(index, labelFont, idxBrush, pad + i * barW + (barW - indexSize.Width) / 2, bottom + 8);
        }
    }

    private Color GetArrayColor(int index, HashSet<int> active, StepOperationType op)
    {
        if (_sortedIndices.Contains(index)) return Done;
        if (!active.Contains(index)) return Idle;
        return op switch
        {
            StepOperationType.Compare => Theme.Sand,
            StepOperationType.Swap or StepOperationType.Overwrite => Theme.Peach,
            StepOperationType.PivotSelect => Theme.Lilac,
            StepOperationType.Found => Theme.Mint,
            StepOperationType.NotFound => Theme.Rose,
            _ => Theme.Sky
        };
    }

    private void DrawTree(Graphics g, TreeVisualStateDto? tree)
    {
        if (tree == null || tree.Nodes.Count == 0)
        {
            DrawCenteredText(g, "Ağaç düğümü henüz eklenmedi.");
            return;
        }

        var map = tree.Nodes.ToDictionary(n => n.Value);
        var referenced = new HashSet<int>();
        foreach (var n in tree.Nodes)
        {
            if (n.LeftValue.HasValue) referenced.Add(n.LeftValue.Value);
            if (n.RightValue.HasValue) referenced.Add(n.RightValue.Value);
        }
        var root = tree.Nodes.FirstOrDefault(n => !referenced.Contains(n.Value)) ?? tree.Nodes[0];

        var positions = new Dictionary<int, PointF>();
        int maxDepth = 1;
        void Layout(int val, float xMin, float xMax, int depth)
        {
            if (!map.TryGetValue(val, out var node)) return;
            maxDepth = Math.Max(maxDepth, depth);
            float x = (xMin + xMax) / 2f;
            float y = 45 + (depth - 1) * 72f;
            positions[val] = new PointF(x, y);
            if (node.LeftValue.HasValue) Layout(node.LeftValue.Value, xMin, x, depth + 1);
            if (node.RightValue.HasValue) Layout(node.RightValue.Value, x, xMax, depth + 1);
        }
        Layout(root.Value, 30, Math.Max(180, Width - 30), 1);

        using var edgePen = new Pen(Color.FromArgb(86, 97, 128), 2f);
        foreach (var n in tree.Nodes)
        {
            if (!positions.TryGetValue(n.Value, out var p)) continue;
            if (n.LeftValue.HasValue && positions.TryGetValue(n.LeftValue.Value, out var lp)) g.DrawLine(edgePen, p, lp);
            if (n.RightValue.HasValue && positions.TryGetValue(n.RightValue.Value, out var rp)) g.DrawLine(edgePen, p, rp);
        }

        using var font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        using var textBrush = new SolidBrush(Theme.OnAccent);
        foreach (var n in tree.Nodes)
        {
            if (!positions.TryGetValue(n.Value, out var p)) continue;
            Color fill = CurrentNodeColor(n.Value, _nodeTo[n.Value]);
            float r = 22f;
            using var b = new SolidBrush(fill);
            g.FillEllipse(b, p.X - r, p.Y - r, r * 2, r * 2);
            var txt = n.Value.ToString();
            var sz = g.MeasureString(txt, font);
            g.DrawString(txt, font, textBrush, p.X - sz.Width / 2, p.Y - sz.Height / 2);
        }

        if (tree.TraversalOrder.Count > 0)
        {
            using var orderBrush = new SolidBrush(Theme.Sand);
            g.DrawString($"Sıra: {string.Join(" → ", tree.TraversalOrder)}", font, orderBrush, 16, Height - 30);
        }
    }

    private void DrawGraph(Graphics g, GraphVisualStateDto? graph)
    {
        if (graph == null || graph.Nodes.Count == 0)
        {
            DrawCenteredText(g, "Graf verisi bulunmuyor.");
            return;
        }

        int n = graph.Nodes.Count;
        float cx = Width / 2f;
        float cy = (Height - 28) / 2f;
        float radius = Math.Max(60f, Math.Min(Width, Height - 40) * 0.36f);
        var pos = new Dictionary<int, PointF>();
        for (int i = 0; i < n; i++)
        {
            double angle = -Math.PI / 2 + (2 * Math.PI * i / n);
            pos[graph.Nodes[i]] = new PointF(cx + (float)(radius * Math.Cos(angle)), cy + (float)(radius * Math.Sin(angle)));
        }

        bool IsHighlightedEdge(GraphEdgeDto e) =>
            graph.HighlightedEdges.Any(h => (h.Source == e.Source && h.Target == e.Target) || (!graph.IsDirected && h.Source == e.Target && h.Target == e.Source));

        using var weightFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        using var weightBg = new SolidBrush(Theme.Background);
        using var weightText = new SolidBrush(Theme.Text);

        foreach (var edge in graph.Edges)
        {
            if (!pos.TryGetValue(edge.Source, out var p1) || !pos.TryGetValue(edge.Target, out var p2)) continue;
            bool hi = IsHighlightedEdge(edge);
            using var pen = new Pen(hi ? Done : Color.FromArgb(86, 97, 128), hi ? 3.2f : 1.6f);
            if (graph.IsDirected)
            {
                pen.CustomEndCap = new AdjustableArrowCap(5, 6);
            }
            g.DrawLine(pen, p1, p2);

            float mx = (p1.X + p2.X) / 2f;
            float my = (p1.Y + p2.Y) / 2f;
            var wStr = edge.Weight.ToString("0.#");
            var sz = g.MeasureString(wStr, weightFont);
            g.FillRectangle(weightBg, mx - sz.Width / 2 - 2, my - sz.Height / 2 - 1, sz.Width + 4, sz.Height + 2);
            g.DrawString(wStr, weightFont, weightText, mx - sz.Width / 2, my - sz.Height / 2);
        }

        using var nodeFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        using var nodeText = new SolidBrush(Theme.OnAccent);
        using var centered = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        foreach (var node in graph.Nodes)
        {
            var p = pos[node];
            Color fill = CurrentNodeColor(node, _nodeTo[node]);

            float r = 25f;
            using var b = new SolidBrush(fill);
            g.FillEllipse(b, p.X - r, p.Y - r, r * 2, r * 2);
            var label = graph.Distances.TryGetValue(node, out var d) ? $"{node}\n({d})" : node.ToString();
            g.DrawString(label, nodeFont, nodeText, p, centered);
        }

        if (graph.VisitedNodes.Count > 0)
        {
            using var footBrush = new SolidBrush(Theme.Mint);
            g.DrawString($"Ziyaret Sırası: {string.Join(" → ", graph.VisitedNodes)}", nodeFont, footBrush, 16, Height - 26);
        }
    }
}
