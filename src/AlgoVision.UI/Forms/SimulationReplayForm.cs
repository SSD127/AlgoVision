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
    private readonly LabelControl _lblDesc = new() { Dock = DockStyle.Top, Padding = new Padding(10), Height = 44, AutoSizeMode = LabelAutoSizeMode.None };
    private readonly TrackBarControl _tbSpeed = new() { Location = new Point(500, 14), Width = 200 };

    public SimulationReplayForm(string title, IReadOnlyList<SimulationStep> steps)
    {
        Text = $"Simülasyon Kaydı — {title}";
        ClientSize = new Size(920, 620);
        StartPosition = FormStartPosition.CenterParent;

        _tbSpeed.Properties.Minimum = 30;
        _tbSpeed.Properties.Maximum = 1000;
        _tbSpeed.Properties.TickStyle = TickStyle.None;
        void ApplySpeed() => _playback.SpeedDelayMs = _canvas.StepDelayMs =
            _tbSpeed.Properties.Minimum + _tbSpeed.Properties.Maximum - _tbSpeed.Value; // right is faster
        _tbSpeed.ValueChanged += (_, _) => ApplySpeed();
        _tbSpeed.Value = 780;

        var bottom = new PanelControl { Dock = DockStyle.Bottom, Height = 62, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        var btnPlay = new SimpleButton { Text = "Oynat", Location = new Point(16, 14), Size = new Size(96, 34) }.AsPrimary(Glyph.Play);
        var btnPause = new SimpleButton { Text = "Duraklat", Location = new Point(120, 14), Size = new Size(104, 34) }.WithIcon(Glyph.Pause);
        var btnBack = new SimpleButton { Text = "Geri", Location = new Point(232, 14), Size = new Size(84, 34) }.WithIcon(Glyph.Previous);
        var btnFwd = new SimpleButton { Text = "İleri", Location = new Point(324, 14), Size = new Size(84, 34) }.WithIcon(Glyph.Next);

        btnPlay.Click += async (_, _) => await _playback.PlayAsync();
        btnPause.Click += (_, _) => _playback.Pause();
        btnBack.Click += (_, _) => _playback.StepBackward();
        btnFwd.Click += (_, _) => _playback.StepForward();

        bottom.Controls.AddRange(new Control[] { btnPlay, btnPause, btnBack, btnFwd, new LabelControl { Text = "Hız", Location = new Point(468, 23) }, _tbSpeed });

        Controls.Add(_canvas);
        Controls.Add(_lblDesc);
        Controls.Add(bottom);

        _playback.StepChanged += (_, step) =>
        {
            if (step == null) return;
            _canvas.UpdateFrame(_visController.BuildFrame(step), steps, _playback.CurrentStepIndex);
            _lblDesc.Text = $"Adım {step.StepNumber}/{_playback.TotalSteps}: {step.Description}";
        };

        _playback.LoadSteps(steps);
    }
}
