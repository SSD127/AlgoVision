using System.Drawing.Drawing2D;
using AlgoVision.Core.Enums;

namespace AlgoVision.UI.Components;

public class VisualizerCanvas : Control
{
    private int[] _data = Array.Empty<int>();
    private readonly HashSet<int> _highlightedIndices = new();
    private readonly HashSet<int> _sortedIndices = new();
    private StepOperationType _currentOperation = StepOperationType.None;

    public VisualizerCanvas()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);

        BackColor = Color.FromArgb(24, 24, 37); // Modern dark theme background
    }

    public void UpdateState(int[] data, int[]? activeIndices, StepOperationType operation)
    {
        _data = data;
        _highlightedIndices.Clear();
        if (activeIndices != null)
        {
            foreach (var idx in activeIndices)
            {
                if (idx >= 0 && idx < _data.Length) _highlightedIndices.Add(idx);
            }
        }

        _currentOperation = operation;

        if (operation == StepOperationType.MarkSorted && activeIndices != null)
        {
            foreach (var idx in activeIndices) _sortedIndices.Add(idx);
        }
        else if (operation == StepOperationType.Complete)
        {
            _sortedIndices.Clear();
            for (int i = 0; i < _data.Length; i++) _sortedIndices.Add(i);
        }

        Invalidate();
    }

    public void ClearState()
    {
        _data = Array.Empty<int>();
        _highlightedIndices.Clear();
        _sortedIndices.Clear();
        _currentOperation = StepOperationType.None;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_data == null || _data.Length == 0)
        {
            using var font = new Font("Segoe UI", 12f, FontStyle.Regular);
            using var brush = new SolidBrush(Color.FromArgb(140, 145, 170));
            var text = "Simülasyon için algoritma ve veri seti seçip 'Başlat'a tıklayın.";
            var size = g.MeasureString(text, font);
            g.DrawString(text, font, brush, (Width - size.Width) / 2, (Height - size.Height) / 2);
            return;
        }

        int n = _data.Length;
        int maxVal = _data.Max();
        if (maxVal <= 0) maxVal = 1;

        int padding = 20;
        int bottomPadding = 45;
        int availableWidth = Width - (2 * padding);
        int availableHeight = Height - padding - bottomPadding;

        float barWidth = Math.Max(2f, (float)availableWidth / n);
        float barSpacing = barWidth > 12f ? 4f : (barWidth > 6f ? 2f : 0f);
        float effectiveBarWidth = Math.Max(2f, barWidth - barSpacing);

        using var fontLabel = new Font("Segoe UI", 8.5f, FontStyle.Bold);

        for (int i = 0; i < n; i++)
        {
            int val = _data[i];
            float barHeight = Math.Max(6f, ((float)val / maxVal) * availableHeight);
            float x = padding + (i * barWidth) + (barSpacing / 2f);
            float y = Height - bottomPadding - barHeight;

            Color barColor = GetBarColor(i);

            // Draw Bar
            using (var brush = new LinearGradientBrush(
                new RectangleF(x, y, effectiveBarWidth, barHeight),
                barColor,
                ControlPaint.Dark(barColor, 0.15f),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(brush, x, y, effectiveBarWidth, barHeight);
            }

            // Draw border
            using (var pen = new Pen(ControlPaint.Light(barColor, 0.2f), 1f))
            {
                g.DrawRectangle(pen, x, y, effectiveBarWidth, barHeight);
            }

            // Draw value text if width permits
            if (effectiveBarWidth >= 16f)
            {
                string valStr = val.ToString();
                var textSize = g.MeasureString(valStr, fontLabel);
                if (textSize.Width <= effectiveBarWidth + 4)
                {
                    using var textBrush = new SolidBrush(Color.White);
                    g.DrawString(valStr, fontLabel, textBrush, x + (effectiveBarWidth - textSize.Width) / 2, y - 18);
                }

                // Draw index at bottom
                using var idxBrush = new SolidBrush(Color.FromArgb(120, 130, 155));
                string idxStr = i.ToString();
                var idxSize = g.MeasureString(idxStr, fontLabel);
                g.DrawString(idxStr, fontLabel, idxBrush, x + (effectiveBarWidth - idxSize.Width) / 2, Height - bottomPadding + 6);
            }
        }
    }

    private Color GetBarColor(int index)
    {
        if (_sortedIndices.Contains(index))
        {
            return Color.FromArgb(46, 204, 113); // Emerald Green
        }

        if (_highlightedIndices.Contains(index))
        {
            return _currentOperation switch
            {
                StepOperationType.Compare => Color.FromArgb(243, 156, 18),    // Orange/Amber
                StepOperationType.Swap => Color.FromArgb(231, 76, 60),        // Red/Crimson
                StepOperationType.Overwrite => Color.FromArgb(231, 76, 60),   // Red
                StepOperationType.PivotSelect => Color.FromArgb(155, 89, 182),// Purple
                StepOperationType.Found => Color.FromArgb(241, 196, 15),      // Yellow/Gold
                StepOperationType.NotFound => Color.FromArgb(192, 57, 43),    // Dark Red
                StepOperationType.Visit => Color.FromArgb(52, 152, 219),      // Blue
                _ => Color.FromArgb(52, 152, 219)
            };
        }

        return Color.FromArgb(63, 81, 181); // Slate Indigo / Default
    }
}
