using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.UI.Components;

namespace AlgoVision.UI.Forms;

internal sealed class SimulationReplayForm : Form
{
    private readonly IReadOnlyList<SimulationStep> _steps;
    private readonly VisualizerCanvas _canvas = new() { Dock = DockStyle.Fill };
    private readonly Label _status = new() { AutoSize = true };
    private int _index;

    public SimulationReplayForm(string title, IReadOnlyList<SimulationStep> steps)
    {
        _steps = steps;
        Text = $"Simülasyon kaydı: {title}";
        ClientSize = new Size(920, 600);
        StartPosition = FormStartPosition.CenterParent;
        var controls = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(10) };
        var previous = new Button { Text = "◀ Önceki", Width = 100 };
        var next = new Button { Text = "Sonraki ▶", Width = 100 };
        previous.Click += (_, _) => ShowStep(Math.Max(0, _index - 1));
        next.Click += (_, _) => ShowStep(Math.Min(_steps.Count - 1, _index + 1));
        controls.Controls.Add(previous);
        controls.Controls.Add(next);
        controls.Controls.Add(_status);
        Controls.Add(_canvas);
        Controls.Add(controls);
        ShowStep(0);
    }

    private void ShowStep(int index)
    {
        if (_steps.Count == 0) return;
        _index = index;
        var step = _steps[_index];
        int[] values;
        try
        {
            if (step.StateData.TrimStart().StartsWith("[")) values = System.Text.Json.JsonSerializer.Deserialize<int[]>(step.StateData) ?? Array.Empty<int>();
            else
            {
                using var doc = System.Text.Json.JsonDocument.Parse(step.StateData);
                values = System.Text.Json.JsonSerializer.Deserialize<int[]>(doc.RootElement.GetProperty("Array").GetRawText()) ?? Array.Empty<int>();
            }
            _canvas.UpdateState(values, step.AffectedElements, step.OperationType);
        }
        catch { _canvas.UpdateState(Array.Empty<int>(), Array.Empty<int>(), StepOperationType.Complete); }
        _status.Text = $"   Adım {_index + 1}/{_steps.Count}: {step.Description}";
    }
}
