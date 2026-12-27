using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using AlgoVision.Reporting.Services;
using AlgoVision.UI.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraPrinting.Preview;
using Microsoft.Extensions.DependencyInjection;
using AlgoVision.UI.Components;

namespace AlgoVision.UI.UserControls;

public class ReportingControl : XtraUserControl
{
    private readonly IServiceProvider _services;
    private readonly UserDto _currentUser;
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly DocumentViewer _viewer = new();
    private List<SimulationListRow> _rows = new();

    public record SimulationListRow(int Id, string Algorithm, AlgorithmType Type, DateTime CreatedAt, long Comparisons, long Swaps, double TimeMs, string Note);

    public ReportingControl(IServiceProvider services, UserDto currentUser)
    {
        _services = services;
        _currentUser = currentUser;
        InitializeUI();
        Load += async (_, _) => await LoadSimulationsAsync();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;

        var topBar = new PanelControl { Dock = DockStyle.Top, Height = 60, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        var btnRefresh = new SimpleButton { Text = "Yenile", Location = new Point(747, 14), Size = new Size(100, 32) }.WithIcon(Glyph.Restart);
        var btnPreview = new SimpleButton { Text = "Raporu Önizle", Location = new Point(192, 14), Size = new Size(140, 32) }.WithIcon(Glyph.Report);
        var btnPdf = new SimpleButton { Text = "PDF Kaydet", Location = new Point(342, 14), Size = new Size(125, 32) }.WithIcon(Glyph.Save);
        var btnCsv = new SimpleButton { Text = "CSV / Excel", Location = new Point(477, 14), Size = new Size(125, 32) }.WithIcon(Glyph.List);
        var btnReplay = new SimpleButton { Text = "Kaydı Yeniden Aç", Location = new Point(22, 14), Size = new Size(160, 32) }.AsPrimary(Glyph.Play);
        var btnDelete = new SimpleButton { Text = "Sil", Location = new Point(647, 14), Size = new Size(90, 32) }.WithIcon(Glyph.Delete);

        btnRefresh.Click += async (_, _) => await LoadSimulationsAsync();
        btnPreview.Click += async (_, _) => await PreviewSelectedAsync();
        btnPdf.Click += async (_, _) => await ExportSelectedAsync(isPdf: true);
        btnCsv.Click += async (_, _) => await ExportSelectedAsync(isPdf: false);
        btnDelete.Click += async (_, _) => await DeleteSelectedAsync();
        btnReplay.Click += async (_, _) => await ReplaySelectedAsync();

        topBar.Controls.AddRange(new Control[] { btnRefresh, btnPreview, btnPdf, btnCsv, btnReplay, btnDelete });

        var split = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 520 };
        _grid.Dock = DockStyle.Fill;
        _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false;
        _view.FocusedRowChanged += async (_, _) => await PreviewSelectedAsync();

        _viewer.Dock = DockStyle.Fill;
        _viewer.ShowPageMargins = false;
        split.Panel1.Controls.Add(_grid);
        split.Panel2.Controls.Add(_viewer);

        Controls.Add(split);
        Controls.Add(topBar);
    }

    public async Task LoadSimulationsAsync()
    {
        using var scope = _services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<SimulationHistoryService>();
        var data = await svc.GetUserSimulationsAsync(_currentUser.Id);

        _rows = data.Select(x => new SimulationListRow(
            x.Sim.Id,
            x.AlgorithmName,
            x.Type,
            HistoryRow.ToLocal(x.Sim.CreatedAt),
            x.Perf?.Comparisons ?? 0,
            x.Perf?.Swaps ?? 0,
            x.Perf?.ExecutionTimeMs ?? 0,
            x.Sim.Note ?? string.Empty)).ToList();

        _grid.DataSource = _rows;
        _view.ShowColumns(
            (nameof(SimulationListRow.Id), "No", 40),
            (nameof(SimulationListRow.Algorithm), "Algoritma", 100),
            (nameof(SimulationListRow.CreatedAt), "Tarih", 130),
            (nameof(SimulationListRow.Comparisons), "Karşılaştırma", 100),
            (nameof(SimulationListRow.Swaps), "Değişim", 70),
            (nameof(SimulationListRow.TimeMs), "Süre (ms)", 80));
        _view.Columns[nameof(SimulationListRow.TimeMs)].DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _view.Columns[nameof(SimulationListRow.TimeMs)].DisplayFormat.FormatString = "0.0000";
    }

    private async Task PreviewSelectedAsync()
    {
        if (_view.GetFocusedRow() is not SimulationListRow row) return;
        using var scope = _services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<SimulationHistoryService>();
        var steps = await svc.LoadSimulationStepsAsync(row.Id, InferVisualMode(row.Type));
        var reporting = _services.GetRequiredService<ReportingService>();

        var report = reporting.BuildSimulationXtraReport(
            row.Algorithm,
            steps,
            new MetricsSnapshot(row.Comparisons, row.Swaps, row.Comparisons + row.Swaps, row.TimeMs));
        report.CreateDocument();
        _viewer.DocumentSource = report;
        _viewer.ExecCommand(DevExpress.XtraPrinting.PrintingSystemCommand.ZoomToPageWidth);
    }

    private async Task ExportSelectedAsync(bool isPdf)
    {
        if (_view.GetFocusedRow() is not SimulationListRow row) return;
        using var sfd = new SaveFileDialog
        {
            Filter = isPdf ? "PDF Dosyası|*.pdf" : "CSV Dosyası|*.csv",
            FileName = $"Simulation_{row.Id}_{DateTime.Now:yyyyMMdd_HHmm}"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        using var scope = _services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<SimulationHistoryService>();
        var steps = await svc.LoadSimulationStepsAsync(row.Id, InferVisualMode(row.Type));
        var reporting = _services.GetRequiredService<ReportingService>();
        var summary = new MetricsSnapshot(row.Comparisons, row.Swaps, row.Comparisons + row.Swaps, row.TimeMs);

        var bytes = isPdf
            ? reporting.ExportSimulationPdf(row.Algorithm, steps, summary)
            : reporting.ExportSimulationCsv(row.Algorithm, steps, summary);
        System.IO.File.WriteAllBytes(sfd.FileName, bytes);
        XtraMessageBox.Show("Rapor dışa aktarıldı.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task DeleteSelectedAsync()
    {
        if (_view.GetFocusedRow() is not SimulationListRow row) return;
        if (XtraMessageBox.Show($"'{row.Algorithm}' simülasyon kaydı (#{row.Id}) kalıcı olarak silinsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        try
        {
            using var scope = _services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<SimulationHistoryService>().DeleteSimulationAsync(row.Id);
            _viewer.DocumentSource = null;
            await LoadSimulationsAsync();
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Silme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task ReplaySelectedAsync()
    {
        if (_view.GetFocusedRow() is not SimulationListRow row) return;
        using var scope = _services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<SimulationHistoryService>();
        var steps = await svc.LoadSimulationStepsAsync(row.Id, InferVisualMode(row.Type));
        if (steps.Count == 0)
        {
            XtraMessageBox.Show("Bu simülasyon için saklanmış adım bulunmuyor.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var replay = new SimulationReplayForm(row.Algorithm, steps);
        replay.ShowDialog(this);
    }

    private static string InferVisualMode(AlgorithmType type) => type switch
    {
        AlgorithmType.BinarySearchTree or AlgorithmType.BstInorderTraversal or AlgorithmType.BstPreorderTraversal or AlgorithmType.BstPostorderTraversal or AlgorithmType.BstSearch or AlgorithmType.BstDelete => "Tree",
        AlgorithmType.BreadthFirstSearch or AlgorithmType.DepthFirstSearch or AlgorithmType.Dijkstra or AlgorithmType.BellmanFord or AlgorithmType.FloydWarshall or AlgorithmType.Prim or AlgorithmType.Kruskal => "Graph",
        _ => "Array"
    };
}
