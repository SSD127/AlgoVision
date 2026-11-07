using System.Text.Json;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;
using AlgoVision.Engine.Benchmark;
using AlgoVision.Engine.Simulation;
using AlgoVision.UI.Components;

namespace AlgoVision.UI.UserControls;

public class SimulationControl : UserControl
{
    private readonly SimulationEngine _engine = new();
    private VisualizerCanvas _canvas = null!;
    private ComboBox _cboAlgorithm = null!;
    private ComboBox _cboDatasetType = null!;
    private NumericUpDown _nudSize = null!;
    private TextBox _txtCustomData = null!;
    private NumericUpDown _nudSearchTarget = null!;
    private Label _lblTarget = null!;

    private Button _btnPlay = null!;
    private Button _btnStepForward = null!;
    private Button _btnStepBackward = null!;
    private Button _btnReset = null!;
    private TrackBar _tbSpeed = null!;
    private Button _btnSave = null!;

    private Label _lblStepCounter = null!;
    private Label _lblComparisons = null!;
    private Label _lblSwaps = null!;
    private Label _lblTime = null!;
    private Label _lblDescription = null!;
    private RichTextBox _rtbPseudocode = null!;

    public SimulationControl()
    {
        InitializeUI();
        WireEvents();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(30, 30, 46);

        // Top Control Panel
        var topPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 110,
            BackColor = Color.FromArgb(37, 37, 56),
            Padding = new Padding(12)
        };

        var lblAlgo = new Label { Text = "Algoritma:", ForeColor = Color.White, Location = new Point(12, 14), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _cboAlgorithm = new ComboBox
        {
            Location = new Point(90, 10),
            Width = 190,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5f)
        };
        _cboAlgorithm.Items.AddRange(new object[]
        {
            "Bubble Sort",
            "Selection Sort",
            "Insertion Sort",
            "Merge Sort",
            "Quick Sort",
            "Heap Sort",
            "Linear Search",
            "Binary Search"
        });
        _cboAlgorithm.SelectedIndex = 0;

        var lblData = new Label { Text = "Veri Tipi:", ForeColor = Color.White, Location = new Point(295, 14), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _cboDatasetType = new ComboBox
        {
            Location = new Point(365, 10),
            Width = 140,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5f)
        };
        _cboDatasetType.Items.AddRange(new object[] { "Rastgele", "Sıralı", "Ters Sıralı", "Neredeyse Sıralı" });
        _cboDatasetType.SelectedIndex = 0;

        var lblSize = new Label { Text = "Boyut:", ForeColor = Color.White, Location = new Point(520, 14), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _nudSize = new NumericUpDown
        {
            Location = new Point(570, 11),
            Width = 65,
            Minimum = 5,
            Maximum = 100,
            Value = 15,
            Font = new Font("Segoe UI", 9.5f)
        };

        _lblTarget = new Label { Text = "Hedef:", ForeColor = Color.White, Location = new Point(650, 14), AutoSize = true, Visible = false, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _nudSearchTarget = new NumericUpDown
        {
            Location = new Point(705, 11),
            Width = 65,
            Minimum = 1,
            Maximum = 1000,
            Value = 42,
            Visible = false,
            Font = new Font("Segoe UI", 9.5f)
        };

        var btnGenerate = new Button
        {
            Text = "Dizi Oluştur",
            Location = new Point(785, 9),
            Size = new Size(110, 30),
            BackColor = Color.FromArgb(108, 92, 231),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnGenerate.FlatAppearance.BorderSize = 0;
        btnGenerate.Click += (s, e) => GenerateNewDataset();

        // Custom data box
        var lblCustom = new Label { Text = "Özel Veri:", ForeColor = Color.LightGray, Location = new Point(12, 58), AutoSize = true };
        _txtCustomData = new TextBox
        {
            Location = new Point(90, 55),
            Width = 680,
            Font = new Font("Consolas", 10f),
            Text = "45, 12, 89, 34, 70, 23, 6, 91, 55, 18, 62, 39, 81, 29, 99"
        };

        var btnLoadCustom = new Button
        {
            Text = "Yükle & Hazırla",
            Location = new Point(785, 53),
            Size = new Size(110, 30),
            BackColor = Color.FromArgb(46, 204, 113),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnLoadCustom.FlatAppearance.BorderSize = 0;
        btnLoadCustom.Click += (s, e) => LoadAndStartSimulation();

        topPanel.Controls.AddRange(new Control[]
        {
            lblAlgo, _cboAlgorithm,
            lblData, _cboDatasetType,
            lblSize, _nudSize,
            _lblTarget, _nudSearchTarget,
            btnGenerate,
            lblCustom, _txtCustomData, btnLoadCustom
        });

        // Bottom Metrics & Controls Panel
        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 135,
            BackColor = Color.FromArgb(37, 37, 56),
            Padding = new Padding(12)
        };

        _btnPlay = CreateButton("▶ Oynat", 12, 12, 90, 34, Color.FromArgb(52, 152, 219));
        _btnStepBackward = CreateButton("◀ Geri", 110, 12, 80, 34, Color.FromArgb(70, 80, 100));
        _btnStepForward = CreateButton("İleri ▶", 198, 12, 80, 34, Color.FromArgb(70, 80, 100));
        _btnReset = CreateButton("⏮ Sıfırla", 286, 12, 85, 34, Color.FromArgb(120, 60, 60));

        var lblSpeed = new Label { Text = "Hız:", ForeColor = Color.White, Location = new Point(390, 20), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _tbSpeed = new TrackBar
        {
            Location = new Point(425, 12),
            Width = 150,
            Minimum = 30,
            Maximum = 1000,
            Value = 300,
            TickStyle = TickStyle.None
        };

        _btnSave = CreateButton("💾 Simülasyonu Kaydet", 600, 12, 170, 34, Color.FromArgb(39, 174, 96));
        _btnSave.Click += async (s, e) => await SaveSimulationAsync();

        // Metrics Banner
        _lblStepCounter = CreateMetricLabel("Adım: 0 / 0", 12, 58, 140);
        _lblComparisons = CreateMetricLabel("Karşılaştırma: 0", 160, 58, 150);
        _lblSwaps = CreateMetricLabel("Yer Değiştirme: 0", 320, 58, 160);
        _lblTime = CreateMetricLabel("Süre: 0.00 ms", 490, 58, 150);

        _lblDescription = new Label
        {
            Text = "Algoritma başlatılmaya hazır.",
            Location = new Point(12, 95),
            AutoSize = false,
            Width = 900,
            Height = 30,
            ForeColor = Color.FromArgb(241, 196, 15),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };

        bottomPanel.Controls.AddRange(new Control[]
        {
            _btnPlay, _btnStepBackward, _btnStepForward, _btnReset,
            lblSpeed, _tbSpeed, _btnSave,
            _lblStepCounter, _lblComparisons, _lblSwaps, _lblTime, _lblDescription
        });

        // Center visualizer canvas
        _canvas = new VisualizerCanvas { Dock = DockStyle.Fill };

        // Right Pseudocode Sidebar
        var rightPanel = new Panel
        {
            Dock = DockStyle.Right,
            Width = 260,
            BackColor = Color.FromArgb(28, 28, 42),
            Padding = new Padding(8)
        };
        var lblCodeTitle = new Label
        {
            Text = "Sözde Kod (Pseudocode)",
            Dock = DockStyle.Top,
            Height = 28,
            ForeColor = Color.FromArgb(108, 92, 231),
            Font = new Font("Segoe UI", 10f, FontStyle.Bold)
        };
        _rtbPseudocode = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(20, 20, 32),
            ForeColor = Color.FromArgb(220, 220, 240),
            Font = new Font("Consolas", 9.5f),
            ReadOnly = true,
            BorderStyle = BorderStyle.None
        };
        rightPanel.Controls.Add(_rtbPseudocode);
        rightPanel.Controls.Add(lblCodeTitle);

        Controls.Add(_canvas);
        Controls.Add(rightPanel);
        Controls.Add(topPanel);
        Controls.Add(bottomPanel);
    }

    private Button CreateButton(string text, int x, int y, int w, int h, Color color)
    {
        var btn = new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(w, h),
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    private Label CreateMetricLabel(string text, int x, int y, int w)
    {
        return new Label
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(w, 26),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            BackColor = Color.FromArgb(48, 48, 70),
            TextAlign = ContentAlignment.MiddleCenter
        };
    }

    private void WireEvents()
    {
        _cboAlgorithm.SelectedIndexChanged += (s, e) =>
        {
            bool isSearch = _cboAlgorithm.Text.Contains("Search");
            _lblTarget.Visible = isSearch;
            _nudSearchTarget.Visible = isSearch;
            UpdatePseudocodeView();
        };

        _tbSpeed.Scroll += (s, e) =>
        {
            // Invert scale: higher slider value = faster (lower delay)
            int delay = 1030 - _tbSpeed.Value;
            _engine.Playback.SpeedDelayMs = delay;
        };

        _btnPlay.Click += async (s, e) =>
        {
            if (_engine.Playback.IsPlaying)
            {
                _engine.Playback.Pause();
            }
            else
            {
                await _engine.Playback.PlayAsync();
            }
        };

        _btnStepForward.Click += (s, e) => _engine.Playback.StepForward();
        _btnStepBackward.Click += (s, e) => _engine.Playback.StepBackward();
        _btnReset.Click += (s, e) => _engine.Playback.Reset();

        _engine.Playback.PlaybackStateChanged += isPlaying =>
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdatePlayButton(isPlaying)));
            }
            else
            {
                UpdatePlayButton(isPlaying);
            }
        };

        _engine.Playback.StepChanged += (step, currentIdx, totalSteps) =>
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => RenderStep(step, currentIdx, totalSteps)));
            }
            else
            {
                RenderStep(step, currentIdx, totalSteps);
            }
        };

        UpdatePseudocodeView();
    }

    private void UpdatePlayButton(bool isPlaying)
    {
        _btnPlay.Text = isPlaying ? "⏸ Duraklat" : "▶ Oynat";
        _btnPlay.BackColor = isPlaying ? Color.FromArgb(230, 126, 34) : Color.FromArgb(52, 152, 219);
    }

    private void RenderStep(SimulationStep step, int currentIdx, int totalSteps)
    {
        _lblStepCounter.Text = $"Adım: {currentIdx + 1} / {totalSteps}";
        _lblComparisons.Text = $"Karşılaştırma: {step.MetricsSnapshot.Comparisons}";
        _lblSwaps.Text = $"Yer Değiştirme: {step.MetricsSnapshot.Swaps}";
        _lblTime.Text = $"Süre: {step.MetricsSnapshot.ElapsedMilliseconds:F2} ms";
        _lblDescription.Text = step.Description;

        // Deserialize state array
        try
        {
            if (!string.IsNullOrWhiteSpace(step.StateData))
            {
                int[] data;
                if (step.StateData.TrimStart().StartsWith("["))
                {
                    data = JsonSerializer.Deserialize<int[]>(step.StateData) ?? Array.Empty<int>();
                }
                else
                {
                    var doc = JsonDocument.Parse(step.StateData);
                    var arrProp = doc.RootElement.GetProperty("Array");
                    data = JsonSerializer.Deserialize<int[]>(arrProp.GetRawText()) ?? Array.Empty<int>();
                }

                _canvas.UpdateState(data, step.AffectedElements, step.OperationType);
            }
        }
        catch
        {
            // Fallback
        }
    }

    private void GenerateNewDataset()
    {
        int size = (int)_nudSize.Value;
        var dist = _cboDatasetType.SelectedIndex switch
        {
            1 => DatasetDistribution.Sorted,
            2 => DatasetDistribution.ReverseSorted,
            3 => DatasetDistribution.NearlySorted,
            _ => DatasetDistribution.Random
        };

        var arr = BenchmarkService.GenerateDataset(size, dist);
        _txtCustomData.Text = string.Join(", ", arr);
        LoadAndStartSimulation();
    }

    private void LoadAndStartSimulation()
    {
        try
        {
            var parts = _txtCustomData.Text.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
            var array = parts.Select(int.Parse).ToArray();

            var algoType = GetSelectedAlgorithmType();

            // If binary search, sort first if needed
            if (algoType == AlgorithmType.BinarySearch)
            {
                Array.Sort(array);
                _txtCustomData.Text = string.Join(", ", array);
            }

            object input = algoType switch
            {
                AlgorithmType.LinearSearch or AlgorithmType.BinarySearch =>
                    new SearchInput(array, (int)_nudSearchTarget.Value),
                _ => array
            };

            _engine.SetupSimulation(algoType, input);
            UpdatePseudocodeView();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private AlgorithmType GetSelectedAlgorithmType()
    {
        return _cboAlgorithm.Text switch
        {
            "Bubble Sort" => AlgorithmType.BubbleSort,
            "Selection Sort" => AlgorithmType.SelectionSort,
            "Insertion Sort" => AlgorithmType.InsertionSort,
            "Merge Sort" => AlgorithmType.MergeSort,
            "Quick Sort" => AlgorithmType.QuickSort,
            "Heap Sort" => AlgorithmType.HeapSort,
            "Linear Search" => AlgorithmType.LinearSearch,
            "Binary Search" => AlgorithmType.BinarySearch,
            _ => AlgorithmType.BubbleSort
        };
    }

    private void UpdatePseudocodeView()
    {
        var type = GetSelectedAlgorithmType();
        try
        {
            var algo = AlgoVision.Algorithms.Abstractions.AlgorithmFactory.Create(type);
            _rtbPseudocode.Text = $"// {algo.Name}\n" +
                                  $"// Karmaşıklık:\n" +
                                  $"// En İyi (Ω): {algo.BestCaseComplexity}\n" +
                                  $"// Ortalama (Θ): {algo.AverageCaseComplexity}\n" +
                                  $"// En Kötü (O): {algo.WorstCaseComplexity}\n" +
                                  $"// Bellek: {algo.SpaceComplexity}\n\n" +
                                  algo.Pseudocode;
        }
        catch
        {
            _rtbPseudocode.Text = "// Algoritma sözde kodu";
        }
    }

    private async Task SaveSimulationAsync()
    {
        if (_engine.Steps.Count == 0)
        {
            MessageBox.Show("Kaydedilecek bir simülasyon bulunamadı. Lütfen önce simülasyonu başlatın.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            using var context = new AlgoVisionDbContext();
            var uow = new UnitOfWork(context);

            var firstUser = (await uow.Users.GetAllAsync()).FirstOrDefault();
            var algoType = GetSelectedAlgorithmType();
            var algoEntity = (await uow.Algorithms.FindAsync(a => a.Type == algoType)).FirstOrDefault();

            var sim = new Simulation(
                userId: firstUser?.Id ?? 1,
                algorithmId: algoEntity?.Id ?? 1,
                note: $"{_cboAlgorithm.Text} - {_engine.Steps.Count} Adım"
            )
            {
                Status = SimulationStatus.Completed
            };

            await uow.Simulations.AddAsync(sim);
            await uow.SaveChangesAsync();

            // Save performance result
            if (_engine.LastPerformance != null)
            {
                var perf = new PerformanceResult(
                    sim.Id,
                    _engine.LastPerformance.ExecutionTimeMs,
                    _engine.LastPerformance.Comparisons,
                    _engine.LastPerformance.Swaps,
                    _engine.LastPerformance.MemoryMetricBytes,
                    _engine.LastPerformance.ElementCount
                );
                await uow.PerformanceResults.AddAsync(perf);
                await uow.SaveChangesAsync();
            }

            MessageBox.Show("Simülasyon ve performans analizi veritabanına başarıyla kaydedildi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Kaydetme hatası: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
