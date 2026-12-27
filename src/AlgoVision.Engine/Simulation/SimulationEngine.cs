using AlgoVision.Algorithms.Abstractions;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Entities;
using AlgoVision.Core.Enums;
using AlgoVision.Core.Exceptions;
using AlgoVision.Core.Interfaces;
using AlgoVision.Engine.Benchmark;

namespace AlgoVision.Engine.Simulation;

public class StepGenerator
{
    public IReadOnlyList<SimulationStep> Generate(IAlgorithm algorithm, object input) =>
        algorithm.GenerateSteps(input);
}

public class PlaybackController
{
    private IReadOnlyList<SimulationStep> _steps = Array.Empty<SimulationStep>();
    private int _currentIndex = -1;
    private bool _isPlaying;
    private CancellationTokenSource? _cts;

    public int CurrentStepIndex => _currentIndex;
    public int TotalSteps => _steps.Count;
    public bool IsPlaying => _isPlaying;
    public int SpeedDelayMs { get; set; } = 300;
    public SimulationStep? CurrentStep => (_currentIndex >= 0 && _currentIndex < _steps.Count) ? _steps[_currentIndex] : null;

    public event EventHandler<SimulationStep?>? StepChanged;
    public event EventHandler<bool>? PlaybackStateChanged;

    public void LoadSteps(IReadOnlyList<SimulationStep> steps)
    {
        Pause();
        _steps = steps ?? Array.Empty<SimulationStep>();
        _currentIndex = _steps.Count > 0 ? 0 : -1;
        StepChanged?.Invoke(this, CurrentStep);
    }

    public async Task PlayAsync()
    {
        if (_steps.Count == 0 || _isPlaying) return;
        if (_currentIndex >= _steps.Count - 1) _currentIndex = 0;

        _isPlaying = true;
        PlaybackStateChanged?.Invoke(this, true);
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        try
        {
            while (_currentIndex < _steps.Count - 1 && !token.IsCancellationRequested)
            {
                await Task.Delay(Math.Clamp(SpeedDelayMs, 15, 2500), token);
                if (token.IsCancellationRequested) break;
                _currentIndex++;
                StepChanged?.Invoke(this, CurrentStep);
            }
        }
        catch (TaskCanceledException)
        {
            // Expected on pause/reset
        }
        finally
        {
            _isPlaying = false;
            PlaybackStateChanged?.Invoke(this, false);
        }
    }

    public void Pause()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }
        _isPlaying = false;
        PlaybackStateChanged?.Invoke(this, false);
    }

    public bool StepForward()
    {
        Pause();
        if (_currentIndex >= _steps.Count - 1) return false;
        _currentIndex++;
        StepChanged?.Invoke(this, CurrentStep);
        return true;
    }

    /// <summary>
    /// Undo/back-step restores the exact previous state snapshot rather than decrementing counters.
    /// </summary>
    public bool StepBackward()
    {
        Pause();
        if (_currentIndex <= 0) return false;
        _currentIndex--;
        StepChanged?.Invoke(this, CurrentStep);
        return true;
    }

    public void JumpToStep(int index)
    {
        Pause();
        if (_steps.Count == 0) return;
        _currentIndex = Math.Clamp(index, 0, _steps.Count - 1);
        StepChanged?.Invoke(this, CurrentStep);
    }

    public void Reset()
    {
        Pause();
        _currentIndex = _steps.Count > 0 ? 0 : -1;
        StepChanged?.Invoke(this, CurrentStep);
    }
}

public class SimulationEngine : ISimulationService
{
    private const int MeasurementRuns = 5;
    private readonly StepGenerator _stepGenerator = new();

    public PlaybackController Playback { get; } = new();
    public IAlgorithm? CurrentAlgorithm { get; private set; }
    public IReadOnlyList<SimulationStep> Steps { get; private set; } = Array.Empty<SimulationStep>();
    public PerformanceResult? LastPerformance { get; private set; }

    public IReadOnlyList<SimulationStep> RunAndRecord(AlgorithmType algorithmType, object input) =>
        SetupSimulation(algorithmType, input);

    public IReadOnlyList<SimulationStep> SetupSimulation(AlgorithmType algorithmType, object input)
    {
        CurrentAlgorithm = AlgorithmFactory.Create(algorithmType);

        try
        {
            Steps = _stepGenerator.Generate(CurrentAlgorithm, input);

            var last = Steps.LastOrDefault();
            var metrics = last?.MetricsSnapshot ?? new MetricsSnapshot(0, 0, 0, 0);
            int count = input switch
            {
                int[] arr => arr.Length,
                SearchInput si => si.Array.Length,
                TreeInput ti => ti.Values.Length,
                GraphInput gi => gi.Nodes.Count,
                IEnumerable<int> seq => seq.Count(),
                _ => 0
            };

            LastPerformance = new PerformanceResult(0, MeasureExecutionMs(CurrentAlgorithm, input), metrics.Comparisons, metrics.Swaps,
                metrics.MemoryBytes > 0 ? metrics.MemoryBytes : MemoryAnalyzer.EstimateAuxiliaryBytes(algorithmType, count), count);
            Playback.LoadSteps(Steps);
            return Steps;
        }
        catch (Exception ex) when (ex is not AlgoVisionException)
        {
            throw new AlgorithmExecutionException(CurrentAlgorithm.Name, ex.Message, ex);
        }
    }

    /// <summary>
    /// Times the bare algorithm. Step generation copies and serializes the state at every step,
    /// so its duration says nothing about the algorithm itself.
    /// </summary>
    private static double MeasureExecutionMs(IAlgorithm algorithm, object input)
    {
        _ = algorithm.Benchmark(input); // JIT warm-up
        double total = 0;
        for (int i = 0; i < MeasurementRuns; i++) total += algorithm.Benchmark(input).ElapsedMilliseconds;
        return total / MeasurementRuns;
    }
}
