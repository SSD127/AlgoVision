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

        var topPanel = new PanelControl { Dock = DockStyle.Top, Height = 100, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        _algoList = Enum.GetValues<AlgorithmType>().ToList();
        _cboAlgorithm.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        foreach (var t in _algoList) _cboAlgorithm.Properties.Items.Add(t);
        _cboAlgorithm.SelectedIndex = 0;
        _cboAlgorithm.SetBounds(96, 12, 186, 28);

        _cboDist.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboDist.Properties.Items.AddRange(new object[] { "Rastgele", "Sıralı", "Ters Sıralı", "Neredeyse Sıralı" });
        _cboDist.SelectedIndex = 0;
        _cboDist.SetBounds(360, 12, 126, 28);

        _spSize.Properties.MinValue = 4;
        _spSize.Properties.MaxValue = 60;
        _spSize.Value = 12;
        _spSize.SetBounds(542, 12, 66, 28);

        _spTarget.Properties.MinValue = -10000;
        _spTarget.Properties.MaxValue = 10000;
        _spTarget.Value = 34;
        _spTarget.SetBounds(668, 12, 74, 28);

        var btnGen = new SimpleButton { Text = "Veri Üret", Location = new Point(754, 10), Size = new Size(110, 32) }.WithIcon(Glyph.Data);
        btnGen.Click += (_, _) => GenerateDataset();

        _txtData.SetBounds(96, 54, 646, 28);
        _txtData.Text = string.Join(", ", _currentArray);

        var btnPrepare = new SimpleButton { Text = "Hazırla", Location = new Point(754, 52), Size = new Size(110, 32) }.WithIcon(Glyph.Restart);
        btnPrepare.Click += (_, _) => PrepareCurrentAlgorithm();

        var btnDatasets = new SimpleButton { Text = "Kayıtlı Veri", Location = new Point(872, 52), Size = new Size(118, 32) }.WithIcon(Glyph.Folder);
        btnDatasets.Click += async (_, _) => await ManageDatasetsAsync();

        topPanel.Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Algoritma", Location = new Point(22, 18) }, _cboAlgorithm,
            new LabelControl { Text = "Dağılım", Location = new Point(298, 18) }, _cboDist,
            new LabelControl { Text = "Boyut", Location = new Point(498, 18) }, _spSize,
            new LabelControl { Text = "Hedef", Location = new Point(621, 18) }, _spTarget,
            btnGen,
            new LabelControl { Text = "Girdi", Location = new Point(22, 60) }, _txtData,
            btnPrepare, btnDatasets
        });

        var bottomPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 124, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        var btnPlay = new SimpleButton { Text = "Oynat", Location = new Point(20, 10), Size = new Size(96, 34) }.AsPrimary(Glyph.Play);
        var btnPause = new SimpleButton { Text = "Duraklat", Location = new Point(124, 10), Size = new Size(104, 34) }.WithIcon(Glyph.Pause);
        var btnBack = new SimpleButton { Text = "Geri", Location = new Point(236, 10), Size = new Size(84, 34) }.WithIcon(Glyph.Previous);
        var btnFwd = new SimpleButton { Text = "İleri", Location = new Point(328, 10), Size = new Size(84, 34) }.WithIcon(Glyph.Next);
        var btnReset = new SimpleButton { Text = "Sıfırla", Location = new Point(420, 10), Size = new Size(94, 34) }.WithIcon(Glyph.Restart);
        var btnSave = new SimpleButton { Text = "Simülasyonu Kaydet", Location = new Point(790, 10), Size = new Size(180, 34) }.WithIcon(Glyph.Save);

        _tbSpeed.Properties.Minimum = 30;
        _tbSpeed.Properties.Maximum = 1000;
        _tbSpeed.Properties.TickStyle = TickStyle.None;
        _tbSpeed.Value = 750;
        _tbSpeed.SetBounds(562, 12, 210, 32);

        btnPlay.Click += async (_, _) => await _engine.Playback.PlayAsync();
        btnPause.Click += (_, _) => _engine.Playback.Pause();
        btnBack.Click += (_, _) => _engine.Playback.StepBackward();
        btnFwd.Click += (_, _) => _engine.Playback.StepForward();
        btnReset.Click += (_, _) => _engine.Playback.Reset();
        btnSave.Click += async (_, _) => await SaveSimulationAsync();

        _lblMetrics.Location = new Point(22, 88);
        _lblMetrics.AllowHtmlString = true;
        _lblMetrics.Appearance.ForeColor = Theme.TextMuted;
        _lblDescription.Location = new Point(22, 58);
        _lblDescription.Appearance.ForeColor = Theme.Sand;
        _lblDescription.Appearance.Font = new Font("Segoe UI Semibold", 11f);

        bottomPanel.Controls.AddRange(new Control[]
        {
            btnPlay, btnPause, btnBack, btnFwd, btnReset,
            new LabelControl { Text = "Hız", Location = new Point(530, 20) }, _tbSpeed,
            btnSave, _lblMetrics, _lblDescription
        });

        var rightPanel = new PanelControl { Dock = DockStyle.Right, Width = 330, Padding = new Padding(14, 8, 14, 8), BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        var lblPseudo = new LabelControl { Text = "Sözde kod", Dock = DockStyle.Top, Padding = new Padding(2, 4, 0, 8) };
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
        void ApplySpeed() => _engine.Playback.SpeedDelayMs = _canvas.StepDelayMs =
            _tbSpeed.Properties.Minimum + _tbSpeed.Properties.Maximum - _tbSpeed.Value; // right is faster
        _tbSpeed.ValueChanged += (_, _) => ApplySpeed();
        ApplySpeed();
        _engine.Playback.StepChanged += (_, step) =>
        {
            if (step == null) return;
            _canvas.UpdateFrame(_visController.BuildFrame(step), _engine.Steps, _engine.Playback.CurrentStepIndex);
            string Metric(string name, object value) => $"{name}  <b><color={Theme.Html(Theme.Text)}>{value}</color></b>";
            _lblMetrics.Text = string.Join("      ",
                Metric("Adım", $"{step.StepNumber}/{_engine.Playback.TotalSteps}"),
                Metric("Karşılaştırma", step.MetricsSnapshot.Comparisons),
                Metric("Yer değiştirme", step.MetricsSnapshot.Swaps),
                Metric("İşlem", step.MetricsSnapshot.Operations));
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
