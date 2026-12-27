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
    private List<BenchmarkResultItemDto> _lastResults = new();

    public BenchmarkControl(IServiceProvider services)
    {
        _services = services;
        InitializeUI();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;

        var left = new PanelControl { Dock = DockStyle.Left, Width = 270, Padding = new Padding(10) };
        _clbAlgos.Dock = DockStyle.Top;
        _clbAlgos.Height = 190;
        _clbAlgos.CheckOnClick = true;
        foreach (var t in new[]
        {
            AlgorithmType.BubbleSort, AlgorithmType.SelectionSort, AlgorithmType.InsertionSort,
            AlgorithmType.MergeSort, AlgorithmType.QuickSort, AlgorithmType.HeapSort,
            AlgorithmType.LinearSearch, AlgorithmType.BinarySearch
        })
        {
            _clbAlgos.Items.Add(t, t is AlgorithmType.BubbleSort or AlgorithmType.MergeSort or AlgorithmType.QuickSort);
        }

        _cboDist.Dock = DockStyle.Top;
        _cboDist.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboDist.Properties.Items.AddRange(Enum.GetValues<DatasetDistribution>().Cast<object>().ToArray());
        _cboDist.SelectedIndex = 0;

        _txtSizes.Dock = DockStyle.Top;
        _txtSizes.Text = "100, 500, 1000, 2000";

        var btnRun = new SimpleButton { Text = "Benchmark Çalıştır", Dock = DockStyle.Top, Height = 36 };
        btnRun.Click += async (_, _) => await RunBenchmarkAsync();

        var btnExportCsv = new SimpleButton { Text = "CSV / Excel Aktar", Dock = DockStyle.Top, Height = 32 };
        btnExportCsv.Click += (_, _) => ExportReport(isPdf: false);

        var btnExportPdf = new SimpleButton { Text = "PDF Aktar (XtraReport)", Dock = DockStyle.Top, Height = 32 };
        btnExportPdf.Click += (_, _) => ExportReport(isPdf: true);

        left.Controls.AddRange(new Control[]
        {
            btnExportPdf, btnExportCsv, btnRun,
            _txtSizes, new LabelControl { Text = "Boyutlar (virgüllü):", Dock = DockStyle.Top, Height = 22 },
            _cboDist, new LabelControl { Text = "Veri Dağılımı:", Dock = DockStyle.Top, Height = 22 },
            _clbAlgos, new LabelControl { Text = "Algoritmalar:", Dock = DockStyle.Top, Height = 22 }
        });

        _lblSummary.Dock = DockStyle.Top;
        _lblSummary.Height = 28;
        _lblSummary.Padding = new Padding(8, 6, 8, 4);
        _lblSummary.Text = "Testi çalıştırarak algoritmaları aynı veri ve koşullarda karşılaştırın.";

        var split = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 320 };
        _chart.Dock = DockStyle.Fill;
        _chart.Titles.Add(new ChartTitle { Text = "Deneysel Çalışma Süresi (ms) vs Veri Boyutu (N)" });

        _grid.Dock = DockStyle.Fill;
        _grid.MainView = _view;
        _view.OptionsBehavior.Editable = false;

        _theoryChart.Dock = DockStyle.Fill;
        _theoryChart.Titles.Add(new ChartTitle { Text = "İşlem Sayısı: ölçülen (düz çizgi) ve teorik ortalama durum (kesikli çizgi)" });
        _theoryChart.Titles.Add(new ChartTitle
        {
            Text = "Logaritmik eksende çizgiler paralelse ölçüm teorik büyümeyi izliyor; aradaki boşluk yalnızca sabit çarpandır.",
            Font = new Font("Segoe UI", 9f)
        });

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

        var dist = (DatasetDistribution)_cboDist.SelectedItem!;
        var comparison = await Task.Run(() =>
        {
            using var scope = _services.CreateScope();
            var useCase = scope.ServiceProvider.GetRequiredService<AlgorithmLabUseCase>();
            return useCase.RunBenchmarkAndCompare(selected, sizes, dist, repetitions: 3);
        });

        _lastResults = comparison.Items.ToList();
        _lblSummary.Text = comparison.Summary;
        _grid.DataSource = _lastResults;
        _view.ShowColumns(
            (nameof(BenchmarkResultItemDto.AlgorithmName), "Algoritma", 95),
            (nameof(BenchmarkResultItemDto.DataSize), "N", 50),
            (nameof(BenchmarkResultItemDto.ElapsedMilliseconds), "Süre (ms)", 75),
            (nameof(BenchmarkResultItemDto.Comparisons), "Karşılaştırma", 85),
            (nameof(BenchmarkResultItemDto.Swaps), "Yer Değiştirme", 90),
            (nameof(BenchmarkResultItemDto.Operations), "Toplam İşlem", 85),
            (nameof(BenchmarkResultItemDto.MemoryBytes), "Ek Bellek (B)", 85),
            (nameof(BenchmarkResultItemDto.TheoreticalComplexity), "Teorik", 75),
            (nameof(BenchmarkResultItemDto.TheoreticalOperations), "Teorik İşlem", 85),
            (nameof(BenchmarkResultItemDto.OperationRatio), "Ölçülen / Teorik", 95));
        var time = _view.Columns[nameof(BenchmarkResultItemDto.ElapsedMilliseconds)];
        time.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        time.DisplayFormat.FormatString = "0.0000";

        _chart.Series.Clear();
        foreach (var group in _lastResults.GroupBy(r => r.AlgorithmName))
        {
            var s = new Series(group.Key, ViewType.Line);
            foreach (var pt in group.OrderBy(x => x.DataSize))
            {
                s.Points.Add(new SeriesPoint(pt.DataSize, pt.ElapsedMilliseconds));
            }
            _chart.Series.Add(s);
        }

        RenderTheoryChart();
    }

    private void RenderTheoryChart()
    {
        _theoryChart.Series.Clear();
        var palette = new[]
        {
            Color.FromArgb(96, 165, 250), Color.FromArgb(251, 146, 60), Color.FromArgb(52, 211, 153), Color.FromArgb(244, 114, 182),
            Color.FromArgb(250, 204, 21), Color.FromArgb(167, 139, 250), Color.FromArgb(248, 113, 113), Color.FromArgb(45, 212, 191)
        };

        int index = 0;
        foreach (var group in _lastResults.GroupBy(r => r.AlgorithmName))
        {
            var color = palette[index++ % palette.Length];
            var points = group.OrderBy(x => x.DataSize).ToList();
            AddLine($"{group.Key} (ölçülen)", color, DashStyle.Solid, points.Select(p => (p.DataSize, (double)p.Operations)));
            AddLine($"{group.Key} ({points[0].TheoreticalComplexity})", color, DashStyle.Dash, points.Select(p => (p.DataSize, p.TheoreticalOperations)));
        }

        if (_theoryChart.Diagram is XYDiagram diagram)
        {
            diagram.AxisX.Logarithmic = diagram.AxisY.Logarithmic = true;
            diagram.AxisX.Title.Text = "Veri boyutu (N)";
            diagram.AxisY.Title.Text = "İşlem sayısı";
            diagram.AxisX.Title.Visibility = diagram.AxisY.Title.Visibility = DevExpress.Utils.DefaultBoolean.True;
        }

        void AddLine(string name, Color color, DashStyle dash, IEnumerable<(int N, double Ops)> points)
        {
            var series = new Series(name, ViewType.Line) { ArgumentScaleType = ScaleType.Numerical };
            foreach (var (n, ops) in points) series.Points.Add(new SeriesPoint(n, Math.Max(1, ops)));
            var view = (LineSeriesView)series.View;
            view.Color = color;
            view.LineStyle.DashStyle = dash;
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
