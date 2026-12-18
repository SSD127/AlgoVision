using AlgoVision.UI.UserControls;
using AlgoVision.Core.DTOs;

namespace AlgoVision.UI.Forms;

public partial class MainForm : Form
{
    private Panel _navPanel = null!;
    private Panel _headerPanel = null!;
    private Panel _contentPanel = null!;
    private readonly List<Button> _navButtons = new();

    private SimulationControl _simulationControl = null!;
    private AlgorithmLibraryControl _libraryControl = null!;
    private BenchmarkControl _benchmarkControl = null!;
    private AIAssistantControl _aiAssistantControl = null!;
    private ReportingControl _reportingControl = null!;
    private UserDto _currentUser;
    private Label _lblUser = null!;

    public MainForm(UserDto currentUser)
    {
        _currentUser = currentUser;
        InitializeComponent();
        InitializeModules();
        SelectModule(_simulationControl, _navButtons[0]);
    }

    private void InitializeComponent()
    {
        Text = "AlgoVision - Interactive Algorithm Learning & Analysis Platform";
        Size = new Size(1366, 820);
        MinimumSize = new Size(1280, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(24, 24, 37);

        // Header
        _headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 65,
            BackColor = Color.FromArgb(28, 28, 44),
            Padding = new Padding(20, 10, 20, 10)
        };

        var lblBrand = new Label
        {
            Text = "⚡ ALGOVISION",
            ForeColor = Color.FromArgb(108, 92, 231),
            Font = new Font("Segoe UI", 16f, FontStyle.Bold),
            Location = new Point(15, 16),
            AutoSize = true
        };

        var lblSubtitle = new Label
        {
            Text = "Interactive Algorithm Learning & Analysis Platform",
            ForeColor = Color.FromArgb(140, 145, 175),
            Font = new Font("Segoe UI", 9.5f),
            Location = new Point(200, 22),
            AutoSize = true
        };

        _lblUser = new Label
        {
            Text = $"👤 {_currentUser.DisplayName ?? _currentUser.Username}",
            ForeColor = Color.FromArgb(46, 204, 113),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Dock = DockStyle.Right,
            TextAlign = ContentAlignment.MiddleRight,
            AutoSize = true,
            Padding = new Padding(0, 15, 15, 0)
        };

        _lblUser.Cursor = Cursors.Hand;
        _lblUser.Click += (_, _) => EditProfile();
        _headerPanel.Controls.Add(_lblUser);
        _headerPanel.Controls.Add(lblSubtitle);
        _headerPanel.Controls.Add(lblBrand);

        // Left Navigation Sidebar
        _navPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 230,
            BackColor = Color.FromArgb(20, 20, 32),
            Padding = new Padding(8, 15, 8, 15)
        };

        _navButtons.Add(CreateNavButton("📊  Simülasyon", 0));
        _navButtons.Add(CreateNavButton("📚  Algoritma Kütüphanesi", 1));
        _navButtons.Add(CreateNavButton("⚡  Benchmark & Analiz", 2));
        _navButtons.Add(CreateNavButton("🤖  AI Asistanı", 3));
        _navButtons.Add(CreateNavButton("📑  Raporlar & Geçmiş", 4));

        foreach (var btn in _navButtons)
        {
            _navPanel.Controls.Add(btn);
        }

        // Main Content Panel
        _contentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(24, 24, 37)
        };

        Controls.Add(_contentPanel);
        Controls.Add(_navPanel);
        Controls.Add(_headerPanel);
    }

    private Button CreateNavButton(string text, int index)
    {
        var btn = new Button
        {
            Text = text,
            Dock = DockStyle.Top,
            Height = 48,
            BackColor = Color.FromArgb(20, 20, 32),
            ForeColor = Color.FromArgb(180, 185, 210),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += (s, e) => HandleNavClick(index, btn);
        return btn;
    }

    private void InitializeModules()
    {
        _simulationControl = new SimulationControl(_currentUser) { Dock = DockStyle.Fill };
        _libraryControl = new AlgorithmLibraryControl { Dock = DockStyle.Fill };
        _benchmarkControl = new BenchmarkControl { Dock = DockStyle.Fill };
        _aiAssistantControl = new AIAssistantControl(_currentUser) { Dock = DockStyle.Fill };
        _reportingControl = new ReportingControl(_currentUser) { Dock = DockStyle.Fill };
    }

    private void HandleNavClick(int index, Button clickedBtn)
    {
        UserControl targetControl = index switch
        {
            0 => _simulationControl,
            1 => _libraryControl,
            2 => _benchmarkControl,
            3 => _aiAssistantControl,
            4 => _reportingControl,
            _ => _simulationControl
        };

        SelectModule(targetControl, clickedBtn);
    }

    private void SelectModule(UserControl control, Button activeBtn)
    {
        foreach (var btn in _navButtons)
        {
            btn.BackColor = Color.FromArgb(20, 20, 32);
            btn.ForeColor = Color.FromArgb(180, 185, 210);
        }

        activeBtn.BackColor = Color.FromArgb(108, 92, 231);
        activeBtn.ForeColor = Color.White;

        _contentPanel.Controls.Clear();
        _contentPanel.Controls.Add(control);
    }

    private void EditProfile()
    {
        using var dialog = new ProfileForm(_currentUser);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.UpdatedUser == null) return;
        _currentUser = dialog.UpdatedUser;
        _lblUser.Text = $"👤 {_currentUser.DisplayName ?? _currentUser.Username}";
    }
}
