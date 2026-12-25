using AlgoVision.Core.DTOs;
using AlgoVision.Engine.Simulation;
using AlgoVision.Engine.Visualization;
using AlgoVision.UI.Components;
using DevExpress.XtraEditors;

namespace AlgoVision.UI.Forms;

internal sealed class SimulationReplayForm : XtraForm
{
    private readonly PlaybackController _playback = new();
    private readonly VisualizationController _visController = new();
    private readonly VisualizerCanvas _canvas = new() { Dock = DockStyle.Fill };
    private readonly LabelControl _lblDesc = new() { Dock = DockStyle.Top, Padding = new Padding(10), Height = 32 };
    private readonly TrackBarControl _tbSpeed = new() { Location = new Point(420, 12), Width = 180 };

    public SimulationReplayForm(string title, IReadOnlyList<SimulationStep> steps)
    {
        Text = $"Simülasyon Kaydı — {title}";
        ClientSize = new Size(920, 620);
        StartPosition = FormStartPosition.CenterParent;

        _tbSpeed.Properties.Minimum = 30;
        _tbSpeed.Properties.Maximum = 1000;
        _tbSpeed.Value = 250;
        _tbSpeed.ValueChanged += (_, _) => _playback.SpeedDelayMs = _tbSpeed.Value;

        var bottom = new PanelControl { Dock = DockStyle.Bottom, Height = 58 };
        var btnPlay = new SimpleButton { Text = "▶ Oynat", Location = new Point(14, 12), Size = new Size(90, 32) };
        var btnPause = new SimpleButton { Text = "⏸ Duraklat", Location = new Point(112, 12), Size = new Size(90, 32) };
        var btnBack = new SimpleButton { Text = "◀ Geri", Location = new Point(210, 12), Size = new Size(80, 32) };
        var btnFwd = new SimpleButton { Text = "İleri ▶", Location = new Point(298, 12), Size = new Size(80, 32) };

        btnPlay.Click += async (_, _) => await _playback.PlayAsync();
        btnPause.Click += (_, _) => _playback.Pause();
        btnBack.Click += (_, _) => _playback.StepBackward();
        btnFwd.Click += (_, _) => _playback.StepForward();

        bottom.Controls.AddRange(new Control[] { btnPlay, btnPause, btnBack, btnFwd, _tbSpeed });

        Controls.Add(_canvas);
        Controls.Add(_lblDesc);
        Controls.Add(bottom);

        _playback.StepChanged += (_, step) =>
        {
            if (step == null) return;
            _canvas.UpdateFrame(_visController.BuildFrame(step));
            _lblDesc.Text = $"Adım {step.StepNumber}/{_playback.TotalSteps}: {step.Description}";
        };

        _playback.LoadSteps(steps);
    }
}
