using System.Text.Json;
using AlgoVision.Application.UseCases;
using AlgoVision.Business.Services;
using AlgoVision.Business.Validators;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Engine.Benchmark;
using AlgoVision.Engine.Simulation;
using AlgoVision.Engine.Visualization;
using AlgoVision.UI.Components;
using AlgoVision.UI.Forms;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI.UserControls;

public class SimulationControl : XtraUserControl
{
    private readonly IServiceProvider _services;
    private readonly UserDto _currentUser;
    private readonly SimulationEngine _engine = new();
    private readonly VisualizationController _visController = new();
    private readonly BenchmarkService _dataGen = new();

    private readonly VisualizerCanvas _canvas = new() { Dock = DockStyle.Fill };
    private readonly ComboBoxEdit _cboAlgorithm = new();
    private readonly ComboBoxEdit _cboDist = new();
    private readonly SpinEdit _spSize = new();
    private readonly SpinEdit _spTarget = new();
    private readonly TextEdit _txtData = new();
    private readonly TrackBarControl _tbSpeed = new();
    private readonly MemoEdit _memoPseudocode = new();
    private readonly LabelControl _lblMetrics = new();
    private readonly LabelControl _lblDescription = new();

    private List<AlgorithmType> _algoList = new();
    private int[] _currentArray = new[] { 45, 12, 89, 34, 70, 23, 6, 91, 55, 18, 62, 39 };
    private int? _activeDatasetId;

    public SimulationControl(IServiceProvider services, UserDto currentUser)
    {
        _services = services;
        _currentUser = currentUser;
        InitializeUI();
        WireEvents();
        PrepareCurrentAlgorithm();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;

        var topPanel = new PanelControl { Dock = DockStyle.Top, Height = 96, Padding = new Padding(10) };

        _algoList = Enum.GetValues<AlgorithmType>().ToList();
        _cboAlgorithm.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        foreach (var t in _algoList) _cboAlgorithm.Properties.Items.Add(t);
        _cboAlgorithm.SelectedIndex = 0;
        _cboAlgorithm.SetBounds(85, 12, 200, 26);

        _cboDist.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboDist.Properties.Items.AddRange(new object[] { "Rastgele", "Sıralı", "Ters Sıralı", "Neredeyse Sıralı" });
        _cboDist.SelectedIndex = 0;
        _cboDist.SetBounds(360, 12, 130, 26);

        _spSize.Properties.MinValue = 4;
        _spSize.Properties.MaxValue = 60;
        _spSize.Value = 12;
        _spSize.SetBounds(545, 12, 65, 26);

        _spTarget.Properties.MinValue = -10000;
        _spTarget.Properties.MaxValue = 10000;
        _spTarget.Value = 34;
        _spTarget.SetBounds(675, 12, 70, 26);

        var btnGen = new SimpleButton { Text = "Veri Üret", Location = new Point(756, 11), Size = new Size(95, 28) };
        btnGen.Click += (_, _) => GenerateDataset();

        _txtData.SetBounds(85, 52, 660, 26);
        _txtData.Text = string.Join(", ", _currentArray);

        var btnPrepare = new SimpleButton { Text = "Hazırla", Location = new Point(756, 51), Size = new Size(95, 28) };
        btnPrepare.Click += (_, _) => PrepareCurrentAlgorithm();

        var btnDatasets = new SimpleButton { Text = "Kayıtlı Veri", Location = new Point(860, 51), Size = new Size(105, 28) };
        btnDatasets.Click += async (_, _) => await ManageDatasetsAsync();

        topPanel.Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Algoritma:", Location = new Point(12, 16) }, _cboAlgorithm,
            new LabelControl { Text = "Dağılım:", Location = new Point(298, 16) }, _cboDist,
            new LabelControl { Text = "Boyut:", Location = new Point(500, 16) }, _spSize,
            new LabelControl { Text = "Hedef:", Location = new Point(622, 16) }, _spTarget,
            btnGen,
            new LabelControl { Text = "Girdi:", Location = new Point(12, 56) }, _txtData,
            btnPrepare, btnDatasets
        });

        var bottomPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 112, Padding = new Padding(10) };
        var btnPlay = new SimpleButton { Text = "▶ Oynat", Location = new Point(12, 10), Size = new Size(88, 32) };
        var btnPause = new SimpleButton { Text = "⏸ Duraklat", Location = new Point(108, 10), Size = new Size(92, 32) };
        var btnBack = new SimpleButton { Text = "◀ Geri", Location = new Point(208, 10), Size = new Size(82, 32) };
        var btnFwd = new SimpleButton { Text = "İleri ▶", Location = new Point(298, 10), Size = new Size(82, 32) };
        var btnReset = new SimpleButton { Text = "⏮ Sıfırla", Location = new Point(388, 10), Size = new Size(88, 32) };
        var btnSave = new SimpleButton { Text = "💾 Simülasyonu Kaydet", Location = new Point(745, 10), Size = new Size(165, 32) };

        _tbSpeed.Properties.Minimum = 30;
        _tbSpeed.Properties.Maximum = 1000;
        _tbSpeed.Value = 280;
        _tbSpeed.SetBounds(525, 10, 200, 32);

        btnPlay.Click += async (_, _) => await _engine.Playback.PlayAsync();
        btnPause.Click += (_, _) => _engine.Playback.Pause();
        btnBack.Click += (_, _) => _engine.Playback.StepBackward();
        btnFwd.Click += (_, _) => _engine.Playback.StepForward();
        btnReset.Click += (_, _) => _engine.Playback.Reset();
        btnSave.Click += async (_, _) => await SaveSimulationAsync();

        _lblMetrics.SetBounds(12, 52, 880, 20);
        _lblDescription.SetBounds(12, 78, 880, 22);
        _lblDescription.Appearance.ForeColor = Color.FromArgb(250, 204, 21);
        _lblDescription.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

        bottomPanel.Controls.AddRange(new Control[]
        {
            btnPlay, btnPause, btnBack, btnFwd, btnReset,
            new LabelControl { Text = "Hız:", Location = new Point(490, 18) }, _tbSpeed,
            btnSave, _lblMetrics, _lblDescription
        });

        var rightPanel = new PanelControl { Dock = DockStyle.Right, Width = 280, Padding = new Padding(8) };
        var lblPseudo = new LabelControl { Text = "Sözde Kod (Pseudocode)", Dock = DockStyle.Top, Height = 24 };
        _memoPseudocode.Dock = DockStyle.Fill;
        _memoPseudocode.Properties.ReadOnly = true;
        _memoPseudocode.Font = new Font("Consolas", 9.5f);
        rightPanel.Controls.Add(_memoPseudocode);
        rightPanel.Controls.Add(lblPseudo);

        Controls.Add(_canvas);
        Controls.Add(rightPanel);
        Controls.Add(bottomPanel);
        Controls.Add(topPanel);
    }

    private void WireEvents()
    {
        _cboAlgorithm.SelectedIndexChanged += (_, _) => PrepareCurrentAlgorithm();
        _spTarget.EditValueChanged += (_, _) =>
        {
            if (_algoList[_cboAlgorithm.SelectedIndex] is AlgorithmType.LinearSearch or AlgorithmType.BinarySearch or AlgorithmType.BstSearch or AlgorithmType.BstDelete)
                PrepareCurrentAlgorithm();
        };
        _tbSpeed.ValueChanged += (_, _) => _engine.Playback.SpeedDelayMs = _tbSpeed.Value;
        _engine.Playback.StepChanged += (_, step) =>
        {
            if (step == null) return;
            _canvas.UpdateFrame(_visController.BuildFrame(step));
            _lblMetrics.Text = $"Adım: {step.StepNumber}/{_engine.Playback.TotalSteps}  |  Karşılaştırma: {step.MetricsSnapshot.Comparisons}  |  Yer Değiştirme: {step.MetricsSnapshot.Swaps}  |  İşlem: {step.MetricsSnapshot.Operations}";
            _lblDescription.Text = step.Description;
        };
    }

    private void GenerateDataset()
    {
        var dist = _cboDist.SelectedIndex switch
        {
            1 => DatasetDistribution.Sorted,
            2 => DatasetDistribution.ReverseSorted,
            3 => DatasetDistribution.NearlySorted,
            _ => DatasetDistribution.Random
        };
        _currentArray = _dataGen.GenerateDataset((int)_spSize.Value, dist);
        _txtData.Text = string.Join(", ", _currentArray);
        _activeDatasetId = null;
        PrepareCurrentAlgorithm();
    }

    private void PrepareCurrentAlgorithm()
    {
        if (_cboAlgorithm.SelectedIndex < 0) return;
        var type = _algoList[_cboAlgorithm.SelectedIndex];

        try
        {
            var parsed = InputValidators.ParseIntegerList(_txtData.Text);
            if (!parsed.SequenceEqual(_currentArray)) _activeDatasetId = null;
            _currentArray = parsed;

            object input = type switch
            {
                AlgorithmType.LinearSearch or AlgorithmType.BinarySearch => new SearchInput(_currentArray, (int)_spTarget.Value),
                AlgorithmType.BinarySearchTree or AlgorithmType.BstInorderTraversal or AlgorithmType.BstPreorderTraversal or AlgorithmType.BstPostorderTraversal => new TreeInput(_currentArray),
                AlgorithmType.BstSearch or AlgorithmType.BstDelete => new TreeInput(_currentArray, Target: (int)_spTarget.Value),
                AlgorithmType.BreadthFirstSearch or AlgorithmType.DepthFirstSearch or AlgorithmType.Dijkstra or AlgorithmType.BellmanFord or AlgorithmType.FloydWarshall or AlgorithmType.Prim or AlgorithmType.Kruskal => BuildSampleGraphInput(_currentArray),
                _ => _currentArray
            };

            _canvas.ClearState();
            _engine.SetupSimulation(type, input);
            if (_engine.CurrentAlgorithm != null)
            {
                _memoPseudocode.Text = $"{_engine.CurrentAlgorithm.Name}\r\n" +
                                       $"Best: {_engine.CurrentAlgorithm.BestCaseComplexity} | Worst: {_engine.CurrentAlgorithm.WorstCaseComplexity} | Space: {_engine.CurrentAlgorithm.SpaceComplexity}\r\n\r\n" +
                                       _engine.CurrentAlgorithm.Pseudocode.ReplaceLineEndings("\r\n");
            }
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Simülasyon Hazırlama", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static GraphInput BuildSampleGraphInput(int[] seeds)
    {
        int count = Math.Clamp(seeds.Length, 4, 8);
        var nodes = Enumerable.Range(0, count).ToList();
        var edges = new List<GraphEdgeDto>();
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            edges.Add(new GraphEdgeDto(i, next, Math.Max(1, Math.Abs(seeds[i % seeds.Length]) % 12 + 1)));
            if (i + 2 < count)
                edges.Add(new GraphEdgeDto(i, i + 2, Math.Max(1, Math.Abs(seeds[(i + 1) % seeds.Length]) % 15 + 1)));
        }
        return new GraphInput(nodes, edges, 0);
    }

    private async Task SaveSimulationAsync()
    {
        if (_engine.CurrentAlgorithm == null || _engine.Steps.Count == 0 || _engine.LastPerformance == null)
        {
            XtraMessageBox.Show("Kaydedilecek hazır bir simülasyon yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            using var scope = _services.CreateScope();
            var useCase = scope.ServiceProvider.GetRequiredService<AlgorithmLabUseCase>();
            await useCase.SaveSimulationAsync(
                _currentUser.Id,
                _engine.CurrentAlgorithm.Type,
                _activeDatasetId,
                _engine.Steps,
                _engine.LastPerformance,
                $"Kayıtlı veri ({_currentArray.Length} eleman)");

            XtraMessageBox.Show("Simülasyon ve performans ölçümü kaydedildi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task ManageDatasetsAsync()
    {
        using var dlg = new DatasetManagementForm(_services, _currentUser.Id, _currentArray);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _txtData.Text = string.Join(", ", dlg.SelectedValues);
            PrepareCurrentAlgorithm();
            _activeDatasetId = dlg.SelectedDatasetId;
            return;
        }

        // The loaded dataset may have been edited or deleted in the dialog; the array on screen is then no longer that record.
        if (_activeDatasetId is not { } activeId) return;
        using var scope = _services.CreateScope();
        var datasets = await scope.ServiceProvider.GetRequiredService<DatasetService>().GetUserDatasetsAsync(_currentUser.Id);
        var active = datasets.FirstOrDefault(d => d.Id == activeId);
        if (active == null || active.Data != JsonSerializer.Serialize(_currentArray)) _activeDatasetId = null;
    }
}
