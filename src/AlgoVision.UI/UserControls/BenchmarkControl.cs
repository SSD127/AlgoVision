using AlgoVision.Application.UseCases;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Reporting.Services;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;
using AlgoVision.UI.Components;

namespace AlgoVision.UI.UserControls;

public class BenchmarkControl : XtraUserControl
{
    private readonly IServiceProvider _services;
    private readonly CheckedListBoxControl _clbAlgos = new();
    private readonly ComboBoxEdit _cboDist = new();
    private readonly TextEdit _txtSizes = new();
    private readonly ChartControl _chart = new();
    private readonly ChartControl _theoryChart = new();
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();
    private readonly LabelControl _lblSummary = new();
    private readonly SimpleButton _btnRun = new() { Text = "Benchmark Çalıştır", Location = new Point(22, 430), Size = new Size(246, 38) };
    private List<BenchmarkResultItemDto> _lastResults = new();

    public BenchmarkControl(IServiceProvider services)
    {
        _services = services;
        InitializeUI();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;

        var left = new PanelControl { Dock = DockStyle.Left, Width = 286, BorderStyle = BorderStyles.NoBorder };
        _clbAlgos.SetBounds(22, 42, 246, 236);
        _clbAlgos.CheckOnClick = true;
        _clbAlgos.ItemHeight = 28;
        foreach (var t in new[]
        {
            AlgorithmType.BubbleSort, AlgorithmType.SelectionSort, AlgorithmType.InsertionSort,
            AlgorithmType.MergeSort, AlgorithmType.QuickSort, AlgorithmType.HeapSort,
            AlgorithmType.LinearSearch, AlgorithmType.BinarySearch
        })
        {
            _clbAlgos.Items.Add(t, t is AlgorithmType.BubbleSort or AlgorithmType.MergeSort or AlgorithmType.QuickSort);
        }

        _cboDist.SetBounds(22, 316, 246, 28);
        _cboDist.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cboDist.Properties.Items.AddRange(new object[] { "Rastgele", "Sıralı", "Ters Sıralı", "Neredeyse Sıralı", "Az Sayıda Farklı Değer" }); // order of DatasetDistribution
        _cboDist.SelectedIndex = 0;

        _txtSizes.SetBounds(22, 384, 246, 28);
        _txtSizes.Text = "100, 500, 1000, 2000";

        _btnRun.AsPrimary(Glyph.Play);
        _btnRun.Click += async (_, _) => await RunBenchmarkAsync();

        var btnExportCsv = new SimpleButton { Text = "CSV", Location = new Point(22, 478), Size = new Size(118, 32) }.WithIcon(Glyph.List);
        btnExportCsv.Click += (_, _) => ExportReport(isPdf: false);

        var btnExportPdf = new SimpleButton { Text = "PDF", Location = new Point(150, 478), Size = new Size(118, 32) }.WithIcon(Glyph.Report);
        btnExportPdf.Click += (_, _) => ExportReport(isPdf: true);

        left.Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Algoritmalar", Location = new Point(22, 18) }, _clbAlgos,
            new LabelControl { Text = "Veri dağılımı", Location = new Point(22, 292) }, _cboDist,
            new LabelControl { Text = "Boyutlar (virgülle ayırın)", Location = new Point(22, 360) }, _txtSizes,
            _btnRun, btnExportCsv, btnExportPdf
        });

        _lblSummary.Dock = DockStyle.Top;
        _lblSummary.AutoSizeMode = LabelAutoSizeMode.None;
        _lblSummary.Height = 44;
        _lblSummary.Padding = new Padding(4, 0, 8, 0);
        _lblSummary.Appearance.ForeColor = Theme.TextMuted;
        _lblSummary.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblSummary.Text = "Testi çalıştırarak algoritmaları aynı veri ve koşullarda karşılaştırın.";

        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 400 };
        _chart.Dock = DockStyle.Fill;
        _chart.Soften("Ölçülen çalışma süresi");

        _grid.Dock = DockStyle.Fill;
        _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false;

        _theoryChart.Dock = DockStyle.Fill;
        _theoryChart.Soften("İşlem sayısı: ölçülen (düz çizgi) ve teorik ortalama durum (kesikli çizgi)",
            "Logaritmik eksende çizgiler paralelse ölçüm teorik büyümeyi izliyor; aradaki boşluk yalnızca sabit çarpandır.");

        var tabs = new XtraTabControl { Dock = DockStyle.Fill };
        var tabTime = new XtraTabPage { Text = "Deneysel Süre" };
        var tabTheory = new XtraTabPage { Text = "Teorik ve Deneysel İşlem Sayısı" };
        tabTime.Controls.Add(_chart);
        tabTheory.Controls.Add(_theoryChart);
        tabs.TabPages.AddRange(new[] { tabTime, tabTheory });
        split.Panel1.Controls.Add(tabs);
        split.Panel2.Controls.Add(_grid);

        Controls.Add(split);
        Controls.Add(_lblSummary);
        Controls.Add(left);
    }

    private async Task RunBenchmarkAsync()
    {
        var selected = _clbAlgos.CheckedItems.Cast<CheckedListBoxItem>().Select(i => (AlgorithmType)i.Value).ToList();
        if (selected.Count == 0)
        {
            XtraMessageBox.Show("En az bir algoritma seçin.", "Benchmark", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int[] sizes;
        try
        {
            sizes = _txtSizes.Text.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => Math.Clamp(int.Parse(s.Trim()), 10, 20000))
                .Distinct()
                .OrderBy(x => x)
                .ToArray();
            if (sizes.Length == 0) sizes = new[] { 100, 500, 1000 };
        }
        catch
        {
            XtraMessageBox.Show("Boyutları virgülle ayrılmış tam sayılar olarak girin.", "Girdi Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var dist = (DatasetDistribution)_cboDist.SelectedIndex;
        _btnRun.Enabled = false;
        _btnRun.Text = "Ölçülüyor...";
        ComparisonResultDto comparison;
        try
        {
            comparison = await Task.Run(() =>
            {
                using var scope = _services.CreateScope();
                var useCase = scope.ServiceProvider.GetRequiredService<AlgorithmLabUseCase>();
                return useCase.RunBenchmarkAndCompare(selected, sizes, dist, repetitions: 3);
            });
        }
        finally
        {
            _btnRun.Text = "Benchmark Çalıştır";
            _btnRun.Enabled = true;
        }

        _lastResults = comparison.Items.ToList();
        _lblSummary.Text = comparison.Summary;
        _grid.DataSource = _lastResults;
        _view.ShowColumns(
            (nameof(BenchmarkResultItemDto.AlgorithmName), "Algoritma", 105),
            (nameof(BenchmarkResultItemDto.DataSize), "N", 50),
            (nameof(BenchmarkResultItemDto.ElapsedMilliseconds), "Süre (ms)", 80),
            (nameof(BenchmarkResultItemDto.Comparisons), "Karşılaştırma", 105),
            (nameof(BenchmarkResultItemDto.Swaps), "Değişim", 75),
            (nameof(BenchmarkResultItemDto.Operations), "İşlem", 75),
            (nameof(BenchmarkResultItemDto.MemoryBytes), "Bellek (B)", 85),
            (nameof(BenchmarkResultItemDto.TheoreticalComplexity), "Teorik", 90),
            (nameof(BenchmarkResultItemDto.TheoreticalOperations), "Teorik işlem", 100),
            (nameof(BenchmarkResultItemDto.OperationRatio), "Oran", 60));
        var time = _view.Columns[nameof(BenchmarkResultItemDto.ElapsedMilliseconds)];
        time.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        time.DisplayFormat.FormatString = "0.0000";

        _chart.Series.Clear();
        int index = 0;
        foreach (var group in _lastResults.GroupBy(r => r.AlgorithmName))
        {
            var s = new Series(group.Key, ViewType.Line) { ArgumentScaleType = ScaleType.Numerical };
            s.SoftenLine(ChartStyle.Series[index++ % ChartStyle.Series.Length]);
            foreach (var pt in group.OrderBy(x => x.DataSize))
            {
                s.Points.Add(new SeriesPoint(pt.DataSize, pt.ElapsedMilliseconds));
            }
            _chart.Series.Add(s);
        }

        if (_chart.Diagram is XYDiagram diagram) diagram.SoftenAxes("Veri boyutu (N)", "Süre (ms)");

        RenderTheoryChart();
    }

    private void RenderTheoryChart()
    {
        _theoryChart.Series.Clear();

        int index = 0;
        foreach (var group in _lastResults.GroupBy(r => r.AlgorithmName))
        {
            var color = ChartStyle.Series[index++ % ChartStyle.Series.Length];
            var points = group.OrderBy(x => x.DataSize).ToList();
            AddLine($"{group.Key} (ölçülen)", color, DashStyle.Solid, points.Select(p => (p.DataSize, (double)p.Operations)));
            AddLine($"{group.Key} ({points[0].TheoreticalComplexity})", color, DashStyle.Dash, points.Select(p => (p.DataSize, p.TheoreticalOperations)));
        }

        if (_theoryChart.Diagram is XYDiagram diagram)
        {
            diagram.AxisX.Logarithmic = diagram.AxisY.Logarithmic = true;
            diagram.SoftenAxes("Veri boyutu (N)", "İşlem sayısı");
        }

        void AddLine(string name, Color color, DashStyle dash, IEnumerable<(int N, double Ops)> points)
        {
            var series = new Series(name, ViewType.Line) { ArgumentScaleType = ScaleType.Numerical };
            foreach (var (n, ops) in points) series.Points.Add(new SeriesPoint(n, Math.Max(1, ops)));
            series.SoftenLine(color, dash);
            _theoryChart.Series.Add(series);
        }
    }

    private void ExportReport(bool isPdf)
    {
        if (_lastResults.Count == 0)
        {
            XtraMessageBox.Show("Önce benchmark çalıştırın.", "Raporlama", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = isPdf ? "PDF Dosyası|*.pdf" : "CSV Dosyası|*.csv",
            FileName = $"AlgoVision_Benchmark_{DateTime.Now:yyyyMMdd_HHmm}"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        var reporting = _services.GetRequiredService<ReportingService>();
        var bytes = isPdf
            ? reporting.ExportBenchmarkPdf("Karşılaştırmalı Performans", _lastResults)
            : reporting.ExportBenchmarkCsv("Karşılaştırmalı Performans", _lastResults);
        System.IO.File.WriteAllBytes(sfd.FileName, bytes);
        XtraMessageBox.Show("Rapor dışa aktarıldı.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
