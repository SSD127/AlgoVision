using System.Drawing.Drawing2D;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Engine.Benchmark;

namespace AlgoVision.UI.UserControls;

public class BenchmarkControl : UserControl
{
    private CheckedListBox _clbAlgorithms = null!;
    private ComboBox _cboDistribution = null!;
    private TextBox _txtSizes = null!;
    private Button _btnRun = null!;
    private DataGridView _gridResults = null!;
    private BenchmarkChartPanel _chartPanel = null!;
    private readonly BenchmarkService _benchmarkService = new();
    private List<BenchmarkResultItemDto> _currentResults = new();

    public BenchmarkControl()
    {
        InitializeUI();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(30, 30, 46);

        // Left Options Panel
        var leftPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 260,
            BackColor = Color.FromArgb(37, 37, 56),
            Padding = new Padding(12)
        };

        var lblTitle = new Label
        {
            Text = "Algoritma Karşılaştırma",
            ForeColor = Color.FromArgb(108, 92, 231),
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 35
        };

        var lblSelect = new Label
        {
            Text = "Algoritmaları Seçin:",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 25
        };

        _clbAlgorithms = new CheckedListBox
        {
            Dock = DockStyle.Top,
            Height = 150,
            BackColor = Color.FromArgb(24, 24, 37),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 9.5f),
            CheckOnClick = true
        };
        _clbAlgorithms.Items.Add(AlgorithmType.BubbleSort, true);
        _clbAlgorithms.Items.Add(AlgorithmType.SelectionSort, true);
        _clbAlgorithms.Items.Add(AlgorithmType.InsertionSort, true);
        _clbAlgorithms.Items.Add(AlgorithmType.MergeSort, true);
        _clbAlgorithms.Items.Add(AlgorithmType.QuickSort, true);
        _clbAlgorithms.Items.Add(AlgorithmType.HeapSort, true);

        var lblDist = new Label
        {
            Text = "Veri Dağılımı:",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 25
        };

        _cboDistribution = new ComboBox
        {
            Dock = DockStyle.Top,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5f)
        };
        _cboDistribution.Items.AddRange(new object[] { "Rastgele (Random)", "Sıralı (Sorted)", "Ters Sıralı (Reverse)", "Neredeyse Sıralı (Nearly Sorted)", "Az Tekil (Few Unique)" });
        _cboDistribution.SelectedIndex = 0;

        var lblSizes = new Label
        {
            Text = "Veri Boyutları (virgülle ayırın):",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 25
        };

        _txtSizes = new TextBox
        {
            Dock = DockStyle.Top,
            Text = "100, 500, 1000, 2000",
            Font = new Font("Segoe UI", 9.5f)
        };

        _btnRun = new Button
        {
            Text = "🚀 Testi Başlat",
            Dock = DockStyle.Top,
            Height = 42,
            BackColor = Color.FromArgb(108, 92, 231),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 15, 0, 0)
        };
        _btnRun.FlatAppearance.BorderSize = 0;
        _btnRun.Click += (s, e) => RunBenchmark();

        leftPanel.Controls.Add(_btnRun);
        leftPanel.Controls.Add(_txtSizes);
        leftPanel.Controls.Add(lblSizes);
        leftPanel.Controls.Add(_cboDistribution);
        leftPanel.Controls.Add(lblDist);
        leftPanel.Controls.Add(_clbAlgorithms);
        leftPanel.Controls.Add(lblSelect);
        leftPanel.Controls.Add(lblTitle);

        // Right Split: Top Chart, Bottom Grid
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 380,
            BackColor = Color.FromArgb(45, 45, 65)
        };

        _chartPanel = new BenchmarkChartPanel { Dock = DockStyle.Fill };

        _gridResults = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.FromArgb(24, 24, 37),
            ForeColor = Color.White,
            GridColor = Color.FromArgb(50, 50, 75),
            BorderStyle = BorderStyle.None,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false
        };
        _gridResults.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(40, 40, 60);
        _gridResults.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _gridResults.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _gridResults.DefaultCellStyle.BackColor = Color.FromArgb(30, 30, 46);
        _gridResults.DefaultCellStyle.ForeColor = Color.White;

        _gridResults.Columns.Add("Algorithm", "Algoritma");
        _gridResults.Columns.Add("Size", "Veri Boyutu (N)");
        _gridResults.Columns.Add("Time", "Süre (ms)");
        _gridResults.Columns.Add("Comparisons", "Karşılaştırma");
        _gridResults.Columns.Add("Swaps", "Yer Değiştirme");

        split.Panel1.Controls.Add(_chartPanel);
        split.Panel2.Controls.Add(_gridResults);

        Controls.Add(split);
        Controls.Add(leftPanel);
    }

    private void RunBenchmark()
    {
        var selectedAlgos = _clbAlgorithms.CheckedItems.Cast<AlgorithmType>().ToList();
        if (selectedAlgos.Count == 0)
        {
            MessageBox.Show("Lütfen en az bir algoritma seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        int[] sizes;
        try
        {
            sizes = _txtSizes.Text.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                                 .Select(int.Parse)
                                 .OrderBy(x => x)
                                 .ToArray();
            if (sizes.Length == 0) throw new Exception();
        }
        catch
        {
            MessageBox.Show("Lütfen geçerli veri boyutları girin (örnek: 100, 500, 1000).", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var dist = _cboDistribution.SelectedIndex switch
        {
            1 => DatasetDistribution.Sorted,
            2 => DatasetDistribution.ReverseSorted,
            3 => DatasetDistribution.NearlySorted,
            4 => DatasetDistribution.FewUnique,
            _ => DatasetDistribution.Random
        };

        _btnRun.Enabled = false;
        _btnRun.Text = "⏳ Ölçülüyor...";

        Task.Run(() =>
        {
            var results = _benchmarkService.RunBenchmark(selectedAlgos, sizes, dist);
            _currentResults = results;

            Invoke(new Action(() =>
            {
                _gridResults.Rows.Clear();
                foreach (var r in results)
                {
                    _gridResults.Rows.Add(r.AlgorithmName, r.DataSize, $"{r.ElapsedMilliseconds:F4}", r.Comparisons, r.Swaps);
                }

                _chartPanel.SetResults(results, sizes);
                _btnRun.Enabled = true;
                _btnRun.Text = "🚀 Testi Başlat";
            }));
        });
    }
}

public class BenchmarkChartPanel : Control
{
    private List<BenchmarkResultItemDto> _results = new();
    private int[] _sizes = Array.Empty<int>();

    private static readonly Color[] _palette = new[]
    {
        Color.FromArgb(231, 76, 60),   // Red
        Color.FromArgb(52, 152, 219),  // Blue
        Color.FromArgb(46, 204, 113),  // Green
        Color.FromArgb(241, 196, 15),  // Yellow
        Color.FromArgb(155, 89, 182),  // Purple
        Color.FromArgb(230, 126, 34)   // Orange
    };

    public BenchmarkChartPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(24, 24, 37);
    }

    public void SetResults(List<BenchmarkResultItemDto> results, int[] sizes)
    {
        _results = results;
        _sizes = sizes;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_results.Count == 0 || _sizes.Length == 0)
        {
            using var font = new Font("Segoe UI", 11f);
            using var brush = new SolidBrush(Color.Gray);
            var msg = "Benchmark sonuç grafiği burada görüntülenecektir.";
            var sz = g.MeasureString(msg, font);
            g.DrawString(msg, font, brush, (Width - sz.Width) / 2, (Height - sz.Height) / 2);
            return;
        }

        int padLeft = 60;
        int padBottom = 40;
        int padTop = 30;
        int padRight = 160;

        int plotW = Width - padLeft - padRight;
        int plotH = Height - padTop - padBottom;
        if (plotW <= 50 || plotH <= 50) return;

        double maxTime = _results.Max(r => r.ElapsedMilliseconds);
        if (maxTime <= 0) maxTime = 1;

        // Draw axes
        using (var axisPen = new Pen(Color.FromArgb(80, 80, 110), 1.5f))
        {
            g.DrawLine(axisPen, padLeft, padTop, padLeft, padTop + plotH);
            g.DrawLine(axisPen, padLeft, padTop + plotH, padLeft + plotW, padTop + plotH);
        }

        // Draw Title
        using (var titleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
        using (var titleBrush = new SolidBrush(Color.White))
        {
            g.DrawString("Çalışma Süresi (ms) vs Veri Boyutu (N)", titleFont, titleBrush, padLeft, 8);
        }

        // Group by algorithm
        var groups = _results.GroupBy(r => r.AlgorithmName).ToList();
        int colorIdx = 0;

        using var fontLabel = new Font("Segoe UI", 8.5f);

        for (int i = 0; i < groups.Count; i++)
        {
            var group = groups[i];
            var color = _palette[colorIdx % _palette.Length];
            colorIdx++;

            var points = new List<PointF>();
            var sortedItems = group.OrderBy(x => x.DataSize).ToList();

            for (int sIdx = 0; sIdx < sortedItems.Count; sIdx++)
            {
                var item = sortedItems[sIdx];
                float x = padLeft + ((float)sIdx / Math.Max(1, _sizes.Length - 1)) * plotW;
                float y = padTop + plotH - (float)((item.ElapsedMilliseconds / maxTime) * plotH);
                points.Add(new PointF(x, y));
            }

            if (points.Count > 1)
            {
                using var linePen = new Pen(color, 2.5f);
                g.DrawLines(linePen, points.ToArray());
            }

            // Draw point dots & legend
            using var ptBrush = new SolidBrush(color);
            foreach (var pt in points)
            {
                g.FillEllipse(ptBrush, pt.X - 4, pt.Y - 4, 8, 8);
            }

            // Legend item
            int legendY = padTop + (i * 22);
            g.FillRectangle(ptBrush, Width - padRight + 15, legendY + 3, 14, 10);
            using var legBrush = new SolidBrush(Color.White);
            g.DrawString(group.Key, fontLabel, legBrush, Width - padRight + 35, legendY);
        }

        // Draw X-axis labels
        using var xBrush = new SolidBrush(Color.FromArgb(160, 160, 190));
        for (int sIdx = 0; sIdx < _sizes.Length; sIdx++)
        {
            float x = padLeft + ((float)sIdx / Math.Max(1, _sizes.Length - 1)) * plotW;
            string label = _sizes[sIdx].ToString();
            var sz = g.MeasureString(label, fontLabel);
            g.DrawString(label, fontLabel, xBrush, x - sz.Width / 2, padTop + plotH + 8);
        }
    }
}
