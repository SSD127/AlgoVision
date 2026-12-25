using System.Drawing;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;

namespace AlgoVision.Reporting.Templates;

public class AlgoVisionReportTemplate : XtraReport
{
    public AlgoVisionReportTemplate(string reportTitle, string subtitle, IEnumerable<(string Col1, string Col2, string Col3, string Col4)> rows,
        (string H1, string H2, string H3, string H4) headers)
    {
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(40, 40, 40, 40);

        var reportHeader = new ReportHeaderBand { HeightF = 82 };
        var lblTitle = new XRLabel
        {
            Text = reportTitle,
            Font = new DXFont("Segoe UI", 16, DXFontStyle.Bold),
            ForeColor = Color.FromArgb(40, 55, 110),
            BoundsF = new RectangleF(0, 0, 720, 32)
        };
        var lblSub = new XRLabel
        {
            Text = $"{subtitle}  |  Tarih: {DateTime.Now:yyyy-MM-dd HH:mm}",
            Font = new DXFont("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(90, 95, 115),
            BoundsF = new RectangleF(0, 36, 720, 22)
        };
        reportHeader.Controls.AddRange(new XRControl[] { lblTitle, lblSub });

        var pageHeader = new PageHeaderBand { HeightF = 30 };
        var headerTable = new XRTable
        {
            BoundsF = new RectangleF(0, 0, 720, 28),
            BackColor = Color.FromArgb(40, 55, 110),
            ForeColor = Color.White,
            Font = new DXFont("Segoe UI", 9, DXFontStyle.Bold),
            Borders = BorderSide.All
        };
        var hRow = new XRTableRow();
        hRow.Cells.AddRange(new[]
        {
            new XRTableCell { Text = headers.H1, WidthF = 160, Padding = new PaddingInfo(4, 4, 2, 2, 100f) },
            new XRTableCell { Text = headers.H2, WidthF = 120, Padding = new PaddingInfo(4, 4, 2, 2, 100f) },
            new XRTableCell { Text = headers.H3, WidthF = 140, Padding = new PaddingInfo(4, 4, 2, 2, 100f) },
            new XRTableCell { Text = headers.H4, WidthF = 300, Padding = new PaddingInfo(4, 4, 2, 2, 100f) }
        });
        headerTable.Rows.Add(hRow);
        pageHeader.Controls.Add(headerTable);

        var detail = new DetailBand { HeightF = 24 };
        var detailTable = new XRTable
        {
            BoundsF = new RectangleF(0, 0, 720, 24),
            Font = new DXFont("Segoe UI", 8.5f),
            Borders = BorderSide.Bottom | BorderSide.Left | BorderSide.Right,
            BorderColor = Color.LightGray
        };
        var dRow = new XRTableRow();
        var c1 = new XRTableCell { WidthF = 160, Padding = new PaddingInfo(4, 4, 2, 2, 100f) };
        var c2 = new XRTableCell { WidthF = 120, Padding = new PaddingInfo(4, 4, 2, 2, 100f) };
        var c3 = new XRTableCell { WidthF = 140, Padding = new PaddingInfo(4, 4, 2, 2, 100f) };
        var c4 = new XRTableCell { WidthF = 300, Padding = new PaddingInfo(4, 4, 2, 2, 100f), Multiline = true };

        c1.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", "[Col1]"));
        c2.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", "[Col2]"));
        c3.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", "[Col3]"));
        c4.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", "[Col4]"));

        dRow.Cells.AddRange(new[] { c1, c2, c3, c4 });
        detailTable.Rows.Add(dRow);
        detail.Controls.Add(detailTable);

        Bands.AddRange(new Band[] { reportHeader, pageHeader, detail });
        DataSource = rows.Select(r => new ReportRowItem(r.Col1, r.Col2, r.Col3, r.Col4)).ToList();
    }

    public record ReportRowItem(string Col1, string Col2, string Col3, string Col4);
}
