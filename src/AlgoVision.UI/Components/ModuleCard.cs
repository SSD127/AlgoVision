using System.Drawing.Drawing2D;

namespace AlgoVision.UI.Components;

/// <summary>A clickable dashboard card: icon, record count and what the module does.</summary>
public sealed class ModuleCard : Control
{
    private readonly string _description;
    private readonly Color _accent;
    private readonly Image _icon;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 15 };
    private float _hover;
    private bool _isHot;
    private string _value = "–";

    public ModuleCard(string title, string description, string glyph, Color accent)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Text = AccessibleName = title;
        AccessibleRole = AccessibleRole.PushButton;
        _description = description;
        _accent = accent;
        _icon = Theme.Icon(glyph, accent, 22);
        Cursor = Cursors.Hand;
        BackColor = Theme.Background;
        _timer.Tick += (_, _) => AnimateHover();
    }

    /// <summary>For example "4 kayıt".</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Value
    {
        get => _value;
        set { _value = value; AccessibleDescription = value; Invalidate(); }
    }

    private void SetHot(bool hot) { _isHot = hot; _timer.Start(); }

    private void AnimateHover()
    {
        float target = _isHot || Focused ? 1f : 0f;
        _hover += (target - _hover) * 0.25f;
        if (Math.Abs(target - _hover) < 0.02f) { _hover = target; _timer.Stop(); }
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); SetHot(true); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); SetHot(false); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); _timer.Start(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); _timer.Start(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) OnClick(EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var bounds = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

        using (var path = RoundedRectangle(bounds, 12f))
        using (var fill = new SolidBrush(Theme.Blend(Theme.Surface, Theme.SurfaceHover, _hover)))
        using (var border = new Pen(Theme.Blend(Theme.Line, _accent, _hover * 0.7f)))
        {
            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }

        g.DrawImage(_icon, 13, 16, 22, 22);
        const TextFormatFlags flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        using var titleFont = new Font("Segoe UI Semibold", 9f);
        using var valueFont = new Font("Segoe UI Semibold", 15f);
        using var textFont = new Font("Segoe UI", 8.75f);
        TextRenderer.DrawText(g, Text, titleFont, new Rectangle(38, 18, Width - 40, 22), Theme.Text, flags);
        TextRenderer.DrawText(g, _value, valueFont, new Rectangle(12, 47, Width - 22, 36), _accent, flags);
        TextRenderer.DrawText(g, _description, textFont, new Rectangle(13, 84, Width - 24, Height - 88), Theme.TextMuted, flags | TextFormatFlags.WordBreak);
    }

    internal static GraphicsPath RoundedRectangle(RectangleF r, float radius)
    {
        float d = Math.Max(0.1f, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _timer.Dispose(); _icon.Dispose(); }
        base.Dispose(disposing);
    }
}
