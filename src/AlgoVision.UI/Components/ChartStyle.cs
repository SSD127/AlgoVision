using DevExpress.Drawing;
using DevExpress.Utils;
using DevExpress.XtraCharts;

namespace AlgoVision.UI.Components;

/// <summary>Gives line charts the colours of the theme.</summary>
public static class ChartStyle
{
    public static readonly Color[] Series = { Theme.Accent, Theme.Peach, Theme.Mint, Theme.Lilac, Theme.Sand, Theme.Rose, Theme.Sky, Color.FromArgb(188, 210, 146) };

    public static void Soften(this ChartControl chart, string title, string? note = null)
    {
        chart.BackColor = Theme.Background;
        chart.BorderOptions.Visibility = DefaultBoolean.False;
        chart.Padding.All = 12;
        chart.Legend.BackColor = Theme.Background;
        chart.Legend.Border.Visibility = DefaultBoolean.False;
        chart.Legend.TextColor = Theme.Text;
        chart.Legend.DXFont = new DXFont("Segoe UI", 9f);
        chart.Titles.Add(new ChartTitle { Text = title, Alignment = StringAlignment.Near, TextColor = Theme.Text, DXFont = new DXFont("Segoe UI Semibold", 11.5f) });
        if (note != null)
            chart.Titles.Add(new ChartTitle { Text = note, Alignment = StringAlignment.Near, TextColor = Theme.TextMuted, DXFont = new DXFont("Segoe UI", 9f) });
    }

    /// <summary>The diagram exists only after the first series was added.</summary>
    public static void SoftenAxes(this XYDiagram diagram, string xTitle, string yTitle)
    {
        diagram.DefaultPane.BackColor = Theme.Background;
        diagram.DefaultPane.BorderVisible = false;
        foreach (var (axis, title) in new (AxisBase, string)[] { (diagram.AxisX, xTitle), (diagram.AxisY, yTitle) })
        {
            var a = (Axis)axis;
            a.Color = Theme.Line;
            a.GridLines.Color = Theme.Line;
            a.GridLines.MinorVisible = false;
            a.Interlaced = false;
            a.Tickmarks.Visible = a.Tickmarks.MinorVisible = false;
            a.Label.TextColor = Theme.TextMuted;
            a.Label.DXFont = new DXFont("Segoe UI", 9f);
            a.Title.Text = title;
            a.Title.TextColor = Theme.TextMuted;
            a.Title.DXFont = new DXFont("Segoe UI", 9.5f);
            a.Title.Visibility = DefaultBoolean.True;
        }
    }

    public static void SoftenLine(this Series series, Color color, DashStyle dash = DashStyle.Solid)
    {
        var view = (LineSeriesView)series.View;
        view.Color = color;
        view.LineStyle.DashStyle = dash;
        view.LineStyle.Thickness = 2;
        // Without point markers the legend draws every line in the same grey.
        view.MarkerVisibility = DefaultBoolean.True;
        view.LineMarkerOptions.Size = 7;
        view.LineMarkerOptions.Color = color;
        view.LineMarkerOptions.BorderVisible = false;
    }
}
