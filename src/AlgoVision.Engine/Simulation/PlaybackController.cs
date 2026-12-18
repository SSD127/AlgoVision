using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;

namespace AlgoVision.Engine.Simulation;

public class PlaybackController : IDisposable
{
    private readonly List<SimulationStep> _steps = new();
    private int _currentStepIndex = -1;
    private bool _isPlaying;
    private CancellationTokenSource? _playCts;
    private int _delayMilliseconds = 300;

    public int CurrentStepIndex => _currentStepIndex;
    public int TotalSteps => _steps.Count;
    public bool IsPlaying => _isPlaying;
    public bool CanStepForward => _currentStepIndex < _steps.Count - 1;
    public bool CanStepBackward => _currentStepIndex > 0;
    public int SpeedDelayMs
    {
        get => _delayMilliseconds;
        set => _delayMilliseconds = Math.Clamp(value, 20, 2000);
    }

    public SimulationStep? CurrentStep =>
        _currentStepIndex >= 0 && _currentStepIndex < _steps.Count
            ? _steps[_currentStepIndex]
            : null;

    // Events
    public event Action<SimulationStep, int, int>? StepChanged;
    public event Action<bool>? PlaybackStateChanged;
    public event Action? PlaybackCompleted;

    public void LoadSteps(IEnumerable<SimulationStep> steps)
    {
        Stop();
        _steps.Clear();
        _steps.AddRange(steps);
        _currentStepIndex = _steps.Count > 0 ? 0 : -1;

        if (CurrentStep != null)
        {
            StepChanged?.Invoke(CurrentStep, _currentStepIndex, _steps.Count);
        }
    }

    public async Task PlayAsync()
    {
        if (_isPlaying || _steps.Count == 0) return;

        _isPlaying = true;
        var playCts = new CancellationTokenSource();
        _playCts = playCts;
        PlaybackStateChanged?.Invoke(true);

        try
        {
            while (CanStepForward && !playCts.Token.IsCancellationRequested)
            {
                StepForward();
                await Task.Delay(_delayMilliseconds, playCts.Token);
            }

            if (!CanStepForward)
            {
                PlaybackCompleted?.Invoke();
            }
        }
        catch (OperationCanceledException)
        {
            // Normal pause/stop cancellation
        }
        finally
        {
            if (ReferenceEquals(_playCts, playCts))
            {
                _isPlaying = false;
                _playCts = null;
                PlaybackStateChanged?.Invoke(false);
            }
            playCts.Dispose();
        }
    }

    public void Pause()
    {
        if (!_isPlaying) return;
        _playCts?.Cancel();
        _isPlaying = false;
        PlaybackStateChanged?.Invoke(false);
    }

    public void Stop()
    {
        Pause();
        Reset();
    }

    public bool StepForward()
    {
        if (!CanStepForward) return false;

        _currentStepIndex++;
        StepChanged?.Invoke(_steps[_currentStepIndex], _currentStepIndex, _steps.Count);
        return true;
    }

    public bool StepBackward()
    {
        if (!CanStepBackward) return false;

        _currentStepIndex--;
        // Safely rolls back state to the previous snapshot
        StepChanged?.Invoke(_steps[_currentStepIndex], _currentStepIndex, _steps.Count);
        return true;
    }

    public void JumpTo(int index)
    {
        if (index < 0 || index >= _steps.Count) return;
        _currentStepIndex = index;
        StepChanged?.Invoke(_steps[_currentStepIndex], _currentStepIndex, _steps.Count);
    }

    public void Reset()
    {
        _currentStepIndex = _steps.Count > 0 ? 0 : -1;
        if (CurrentStep != null)
        {
            StepChanged?.Invoke(CurrentStep, _currentStepIndex, _steps.Count);
        }
    }

    public void Dispose()
    {
        _playCts?.Cancel();
        _playCts?.Dispose();
    }
}
