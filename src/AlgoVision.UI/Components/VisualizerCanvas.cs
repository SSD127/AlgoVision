using System.Drawing.Drawing2D;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Engine.Visualization;

namespace AlgoVision.UI.Components;

public class VisualizerCanvas : Control
{
    private VisualFrame? _frame;
    private readonly HashSet<int> _sortedIndices = new();

    public VisualizerCanvas()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);
        BackColor = Color.FromArgb(24, 24, 37);
    }

    public void UpdateFrame(VisualFrame frame)
    {
        _frame = frame;
        if (frame.VisualMode == "Array")
        {
            if (frame.OperationType == StepOperationType.MarkSorted)
            {
                foreach (var idx in frame.AffectedElements) _sortedIndices.Add(idx);
            }
            else if (frame.OperationType == StepOperationType.Complete)
            {
                _sortedIndices.Clear();
                for (int i = 0; i < frame.ArrayData.Length; i++) _sortedIndices.Add(i);
            }
        }
        Invalidate();
    }

    public void ClearState()
    {
        _frame = null;
        _sortedIndices.Clear();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_frame == null)
        {
            DrawCenteredText(g, "Simülasyon başlatmak için algoritma seçip 'Hazırla' veya 'Oynat' düğmesine tıklayın.");
            return;
        }

        switch (_frame.VisualMode)
        {
            case "Tree":
                DrawTree(g, _frame.TreeState);
                break;
            case "Graph":
                DrawGraph(g, _frame.GraphState, _frame.AffectedElements);
                break;
            default:
                DrawArray(g, _frame.ArrayData, _frame.AffectedElements, _frame.OperationType);
                break;
        }
    }

    private void DrawCenteredText(Graphics g, string text)
    {
        using var font = new Font("Segoe UI", 11f);
        using var brush = new SolidBrush(Color.FromArgb(140, 145, 170));
        var size = g.MeasureString(text, font);
        g.DrawString(text, font, brush, Math.Max(10, (Width - size.Width) / 2), Math.Max(10, (Height - size.Height) / 2));
    }

    private void DrawArray(Graphics g, int[] data, int[] active, StepOperationType op)
    {
        if (data.Length == 0)
        {
            DrawCenteredText(g, "Boş veri kümesi.");
            return;
        }

        int n = data.Length;
        int maxVal = Math.Max(1, data.Max());
        int pad = 20, bottomPad = 42;
        int availW = Math.Max(40, Width - 2 * pad);
        int availH = Math.Max(40, Height - pad - bottomPad);
        float barW = Math.Max(2f, (float)availW / n);
        float gap = barW > 12f ? 4f : (barW > 6f ? 2f : 0f);
        float effW = Math.Max(2f, barW - gap);
        var activeSet = active.ToHashSet();

        using var labelFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        using var whiteBrush = new SolidBrush(Color.White);
        using var idxBrush = new SolidBrush(Color.FromArgb(130, 140, 165));

        for (int i = 0; i < n; i++)
        {
            float barH = Math.Max(6f, ((float)Math.Abs(data[i]) / maxVal) * availH);
            float x = pad + i * barW + gap / 2f;
            float y = Height - bottomPad - barH;
            var color = GetArrayColor(i, activeSet, op);

            using (var brush = new LinearGradientBrush(new RectangleF(x, y, effW, barH), color, ControlPaint.Dark(color, 0.15f), LinearGradientMode.Vertical))
                g.FillRectangle(brush, x, y, effW, barH);
            using (var pen = new Pen(ControlPaint.Light(color, 0.2f)))
                g.DrawRectangle(pen, x, y, effW, barH);

            if (effW >= 18f)
            {
                string vs = data[i].ToString();
                var ts = g.MeasureString(vs, labelFont);
                g.DrawString(vs, labelFont, whiteBrush, x + (effW - ts.Width) / 2, y - 17);
                string isStr = i.ToString();
                var isSz = g.MeasureString(isStr, labelFont);
                g.DrawString(isStr, labelFont, idxBrush, x + (effW - isSz.Width) / 2, Height - bottomPad + 5);
            }
        }
    }

    private Color GetArrayColor(int index, HashSet<int> active, StepOperationType op)
    {
        if (_sortedIndices.Contains(index)) return Color.FromArgb(46, 204, 113);
        if (active.Contains(index))
        {
            return op switch
            {
                StepOperationType.Compare => Color.FromArgb(243, 156, 18),
                StepOperationType.Swap or StepOperationType.Overwrite => Color.FromArgb(231, 76, 60),
                StepOperationType.PivotSelect => Color.FromArgb(155, 89, 182),
                StepOperationType.Found => Color.FromArgb(241, 196, 15),
                StepOperationType.NotFound => Color.FromArgb(192, 57, 43),
                _ => Color.FromArgb(52, 152, 219)
            };
        }
        return Color.FromArgb(63, 81, 181);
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

        using var edgePen = new Pen(Color.FromArgb(110, 120, 160), 2f);
        foreach (var n in tree.Nodes)
        {
            if (!positions.TryGetValue(n.Value, out var p)) continue;
            if (n.LeftValue.HasValue && positions.TryGetValue(n.LeftValue.Value, out var lp)) g.DrawLine(edgePen, p, lp);
            if (n.RightValue.HasValue && positions.TryGetValue(n.RightValue.Value, out var rp)) g.DrawLine(edgePen, p, rp);
        }

        var visitedSet = tree.TraversalOrder.ToHashSet();
        using var font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        using var textBrush = new SolidBrush(Color.White);
        foreach (var n in tree.Nodes)
        {
            if (!positions.TryGetValue(n.Value, out var p)) continue;
            Color fill = tree.ActiveValue == n.Value
                ? Color.FromArgb(243, 156, 18)
                : visitedSet.Contains(n.Value) ? Color.FromArgb(46, 204, 113) : Color.FromArgb(63, 81, 181);
            float r = 20f;
            using var b = new SolidBrush(fill);
            using var pen = new Pen(Color.White, 1.5f);
            g.FillEllipse(b, p.X - r, p.Y - r, r * 2, r * 2);
            g.DrawEllipse(pen, p.X - r, p.Y - r, r * 2, r * 2);
            var txt = n.Value.ToString();
            var sz = g.MeasureString(txt, font);
            g.DrawString(txt, font, textBrush, p.X - sz.Width / 2, p.Y - sz.Height / 2);
        }

        if (tree.TraversalOrder.Count > 0)
        {
            using var orderBrush = new SolidBrush(Color.FromArgb(241, 196, 15));
            g.DrawString($"Sıra: {string.Join(" → ", tree.TraversalOrder)}", font, orderBrush, 16, Height - 30);
        }
    }

    private void DrawGraph(Graphics g, GraphVisualStateDto? graph, int[] active)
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
        using var weightBg = new SolidBrush(Color.FromArgb(220, 24, 24, 37));
        using var weightText = new SolidBrush(Color.FromArgb(241, 196, 15));

        foreach (var edge in graph.Edges)
        {
            if (!pos.TryGetValue(edge.Source, out var p1) || !pos.TryGetValue(edge.Target, out var p2)) continue;
            bool hi = IsHighlightedEdge(edge);
            using var pen = new Pen(hi ? Color.FromArgb(46, 204, 113) : Color.FromArgb(95, 105, 140), hi ? 3.2f : 1.6f);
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

        var visitedSet = graph.VisitedNodes.ToHashSet();
        var frontierSet = graph.FrontierNodes.ToHashSet();
        var activeSet = active.ToHashSet();
        using var nodeFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        using var white = new SolidBrush(Color.White);

        foreach (var node in graph.Nodes)
        {
            var p = pos[node];
            Color fill = activeSet.Contains(node)
                ? Color.FromArgb(243, 156, 18)
                : visitedSet.Contains(node) ? Color.FromArgb(46, 204, 113)
                : frontierSet.Contains(node) ? Color.FromArgb(52, 152, 219)
                : Color.FromArgb(63, 81, 181);

            float r = 21f;
            using var b = new SolidBrush(fill);
            using var border = new Pen(Color.White, 1.6f);
            g.FillEllipse(b, p.X - r, p.Y - r, r * 2, r * 2);
            g.DrawEllipse(border, p.X - r, p.Y - r, r * 2, r * 2);
            var label = graph.Distances.TryGetValue(node, out var d) ? $"{node}\n({d})" : node.ToString();
            var sz = g.MeasureString(label, nodeFont);
            g.DrawString(label, nodeFont, white, p.X - sz.Width / 2, p.Y - sz.Height / 2);
        }

        if (graph.VisitedNodes.Count > 0)
        {
            using var footBrush = new SolidBrush(Color.FromArgb(46, 204, 113));
            g.DrawString($"Ziyaret Sırası: {string.Join(" → ", graph.VisitedNodes)}", nodeFont, footBrush, 16, Height - 26);
        }
    }
}
