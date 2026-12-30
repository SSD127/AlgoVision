using AlgoVision.Core.DTOs;
using AlgoVision.UI.Components;
using AlgoVision.UI.UserControls;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;

namespace AlgoVision.UI.Forms;

public class MainForm : XtraForm
{
    private readonly IServiceProvider _services;
    private UserDto _currentUser;

    private readonly AccordionControl _nav = new();
    private readonly NavigationFrame _frame = new();
    private readonly LabelControl _lblUser = new();
    private readonly Dictionary<string, NavigationPage> _pages = new();
    private readonly Dictionary<string, AccordionControlElement> _navItems = new();

    private DashboardControl _dashboard = null!;
    private AlgorithmLibraryControl _library = null!;
    private SimulationControl _simulation = null!;
    private BenchmarkControl _benchmark = null!;
    private IdeaToArchitectureControl _idea = null!;
    private RepositoryIntelligenceControl _repo = null!;
    private EngineeringAdvisorControl _advisor = null!;
    private ReportingControl _reporting = null!;

    public MainForm(IServiceProvider services, UserDto currentUser)
    {
        _services = services;
        _currentUser = currentUser;
        InitializeUI();
    }

    private void InitializeUI()
    {
        Text = "AlgoVision";
        Size = new Size(1400, 860);
        MinimumSize = new Size(1240, 720);
        StartPosition = FormStartPosition.CenterScreen;

        var header = new PanelControl { Dock = DockStyle.Top, Height = 56, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        var lblBrand = new LabelControl
        {
            Text = "AlgoVision",
            Location = new Point(20, 12),
            Appearance = { Font = new Font("Segoe UI Semibold", 15f), ForeColor = Theme.Accent }
        };
        var lblTag = new LabelControl
        {
            Text = "Yazılım mühendisliği öğrenme, analiz ve tasarım platformu",
            Location = new Point(162, 20),
            Appearance = { ForeColor = Theme.TextMuted }
        };

        ShowUserName();
        _lblUser.ImageOptions.Image = Theme.Icon(Glyph.User, Theme.Mint);
        _lblUser.ImageAlignToText = ImageAlignToText.LeftCenter;
        _lblUser.Dock = DockStyle.Right;
        _lblUser.Cursor = Cursors.Hand;
        _lblUser.Appearance.ForeColor = Theme.Mint;
        _lblUser.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);
        _lblUser.Padding = new Padding(0, 16, 24, 0);
        _lblUser.Click += (_, _) => OpenProfile();

        header.Controls.AddRange(new Control[] { _lblUser, lblTag, lblBrand });

        _nav.Dock = DockStyle.Left;
        _nav.Width = 256;
        _nav.ViewType = AccordionControlViewType.Standard;
        _nav.ItemHeight = 42;
        _nav.AllowItemSelection = true;
        _nav.ShowItemExpandButtons = false;
        _nav.ScrollBarMode = ScrollBarMode.Hidden;

        _frame.Dock = DockStyle.Fill;
        _frame.TransitionType = DevExpress.Utils.Animation.Transitions.Fade;
        _frame.TransitionAnimationProperties.FrameCount = 250; // about a quarter of a second

        _advisor = new EngineeringAdvisorControl(_services, _currentUser);
        _dashboard = new DashboardControl(_services, _currentUser, NavigateTo);
        _library = new AlgorithmLibraryControl(_services);
        _simulation = new SimulationControl(_services, _currentUser);
        _benchmark = new BenchmarkControl(_services);
        _idea = new IdeaToArchitectureControl(_services, _currentUser, idea =>
        {
            _advisor.LoadIdeaContext(idea);
            NavigateTo("Advisor");
        });
        _repo = new RepositoryIntelligenceControl(_services, _currentUser, finding =>
        {
            _ = _advisor.ExplainFindingAsync(finding);
            NavigateTo("Advisor");
        });
        _reporting = new ReportingControl(_services, _currentUser);

        RegisterPage("Dashboard", "Ana Panel", _dashboard);
        RegisterPage("Library", "Algoritma Kütüphanesi", _library);
        RegisterPage("Simulation", "Simülasyon Laboratuvarı", _simulation);
        RegisterPage("Benchmark", "Performans & Karşılaştırma", _benchmark);
        RegisterPage("Idea", "Idea-to-Architecture", _idea);
        RegisterPage("Repository", "Repository Intelligence", _repo);
        RegisterPage("Advisor", "Teknik Danışman & AI", _advisor);
        RegisterPage("Reporting", "Raporlama & Geçmiş", _reporting);

        AddNavItem("Dashboard", Glyph.Home, "Ana Panel");
        AddNavItem("Library", Glyph.Library, "Algoritma Kütüphanesi");
        AddNavItem("Simulation", Glyph.Play, "Simülasyon Lab");
        AddNavItem("Benchmark", Glyph.Chart, "Benchmark & Analiz");
        AddNavItem("Idea", Glyph.Idea, "Idea-to-Architecture");
        AddNavItem("Repository", Glyph.Code, "Repository Intelligence");
        AddNavItem("Advisor", Glyph.Chat, "Teknik Danışman");
        AddNavItem("Reporting", Glyph.Report, "Raporlama & Geçmiş");

        Controls.Add(_frame);
        Controls.Add(_nav);
        Controls.Add(header);

        NavigateTo("Dashboard");
    }

    private void RegisterPage(string key, string caption, Control content)
    {
        content.Dock = DockStyle.Fill;
        var page = new NavigationPage { Caption = caption };
        page.Controls.Add(content);
        _frame.Pages.Add(page);
        _pages[key] = page;
    }

    private void AddNavItem(string key, string glyph, string label)
    {
        var item = new AccordionControlElement { Text = label, Style = ElementStyle.Item };
        item.ImageOptions.Image = Theme.Icon(glyph, Theme.Accent, 18);
        item.Click += (_, _) => NavigateTo(key);
        _nav.Elements.Add(item);
        _navItems[key] = item;
    }

    private void NavigateTo(string key)
    {
        if (_pages.TryGetValue(key, out var page))
        {
            _frame.SelectedPage = page;
            _nav.SelectedElement = _navItems[key];
            // The first load is done by the control itself; later visits pick up records saved since then.
            if (key == "Dashboard" && _dashboard.IsHandleCreated) _ = _dashboard.RefreshAsync();
        }
    }

    private void ShowUserName() => _lblUser.Text = $"{_currentUser.DisplayName ?? _currentUser.Username} (Profil)";

    private void OpenProfile()
    {
        using var dlg = new ProfileForm(_services, _currentUser);
        if (dlg.ShowDialog(this) == DialogResult.OK && dlg.UpdatedUser != null)
        {
            _currentUser = dlg.UpdatedUser;
            ShowUserName();
        }
    }
}
