using AlgoVision.Core.DTOs;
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
        Text = "AlgoVision — AI-Powered Software Engineering Learning, Analysis and Design Platform";
        Size = new Size(1400, 860);
        MinimumSize = new Size(1240, 720);
        StartPosition = FormStartPosition.CenterScreen;

        var header = new PanelControl { Dock = DockStyle.Top, Height = 52, Padding = new Padding(14, 10, 14, 10) };
        var lblBrand = new LabelControl
        {
            Text = "ALGOVISION",
            Location = new Point(16, 12),
            Appearance = { Font = new Font("Segoe UI", 15f, FontStyle.Bold), ForeColor = Color.FromArgb(139, 92, 246) }
        };
        var lblTag = new LabelControl
        {
            Text = "Algorithm Lab  •  Idea-to-Architecture  •  Repository Intelligence  •  Engineering Advisor",
            Location = new Point(165, 18),
            Appearance = { ForeColor = Color.Gray }
        };

        _lblUser.Text = $"👤 {_currentUser.DisplayName ?? _currentUser.Username} (Profil)";
        _lblUser.Dock = DockStyle.Right;
        _lblUser.Cursor = Cursors.Hand;
        _lblUser.Appearance.ForeColor = Color.FromArgb(52, 211, 153);
        _lblUser.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _lblUser.Padding = new Padding(0, 6, 14, 0);
        _lblUser.Click += (_, _) => OpenProfile();

        header.Controls.AddRange(new Control[] { _lblUser, lblTag, lblBrand });

        _nav.Dock = DockStyle.Left;
        _nav.Width = 230;
        _nav.ViewType = AccordionControlViewType.Standard;

        _frame.Dock = DockStyle.Fill;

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

        var grpCore = new AccordionControlElement { Text = "Platform Modülleri", Style = ElementStyle.Group, Expanded = true };
        AddNavItem(grpCore, "Dashboard", "🏠  Ana Panel");
        AddNavItem(grpCore, "Library", "📚  Algoritma Kütüphanesi");
        AddNavItem(grpCore, "Simulation", "▶  Simülasyon Lab");
        AddNavItem(grpCore, "Benchmark", "⚡  Benchmark & Analiz");
        AddNavItem(grpCore, "Idea", "💡  Idea-to-Architecture");
        AddNavItem(grpCore, "Repository", "🔍  Repository Intelligence");
        AddNavItem(grpCore, "Advisor", "🤖  Teknik Danışman");
        AddNavItem(grpCore, "Reporting", "📑  Raporlama & Geçmiş");
        _nav.Elements.Add(grpCore);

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

    private void AddNavItem(AccordionControlElement group, string key, string label)
    {
        var item = new AccordionControlElement { Text = label, Style = ElementStyle.Item };
        item.Click += (_, _) => NavigateTo(key);
        group.Elements.Add(item);
    }

    private void NavigateTo(string key)
    {
        if (_pages.TryGetValue(key, out var page))
        {
            _frame.SelectedPage = page;
        }
    }

    private void OpenProfile()
    {
        using var dlg = new ProfileForm(_services, _currentUser);
        if (dlg.ShowDialog(this) == DialogResult.OK && dlg.UpdatedUser != null)
        {
            _currentUser = dlg.UpdatedUser;
            _lblUser.Text = $"👤 {_currentUser.DisplayName ?? _currentUser.Username} (Profil)";
        }
    }
}
