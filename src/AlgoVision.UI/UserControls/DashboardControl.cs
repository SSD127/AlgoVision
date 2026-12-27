using AlgoVision.Application.Orchestration;
using AlgoVision.Core.DTOs;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI.UserControls;

public class DashboardControl : XtraUserControl
{
    private readonly IServiceProvider _services;
    private readonly UserDto _currentUser;
    private readonly Action<string> _navigate;
    private readonly TileBar _tileBar = new();
    private readonly TileBarGroup _tileGroup = new();
    private readonly ChartControl _chart = new();
    private readonly LabelControl _lblStatus = new();

    public DashboardControl(IServiceProvider services, UserDto currentUser, Action<string> navigate)
    {
        _services = services;
        _currentUser = currentUser;
        _navigate = navigate;
        InitializeUI();
        Load += async (_, _) => await RefreshAsync();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;

        var header = new PanelControl { Dock = DockStyle.Top, Height = 72, Padding = new Padding(16, 12, 16, 8) };
        var lblTitle = new LabelControl
        {
            Text = $"Hoş Geldiniz, {_currentUser.DisplayName ?? _currentUser.Username} — AlgoVision Mühendislik Platformu",
            Location = new Point(16, 12),
            Appearance = { Font = new Font("Segoe UI", 13f, FontStyle.Bold) }
        };
        _lblStatus.Location = new Point(16, 40);
        _lblStatus.Text = "Durum yükleniyor...";
        var btnRefresh = new SimpleButton { Text = "Yenile", Location = new Point(820, 18), Size = new Size(95, 32), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        btnRefresh.Click += async (_, _) => await RefreshAsync();
        header.Controls.AddRange(new Control[] { lblTitle, _lblStatus, btnRefresh });

        _tileBar.Dock = DockStyle.Top;
        _tileBar.Height = 135;
        _tileBar.ItemSize = 185;
        _tileBar.AllowDrag = false;
        _tileBar.Groups.Add(_tileGroup);

        AddTile("Algorithm Lab", "21 Algoritma & Görselleştirme", Color.FromArgb(99, 102, 241), "Simulation");
        AddTile("Idea-to-Architecture", "Fikirden Mimariye & UML", Color.FromArgb(16, 185, 129), "Idea");
        AddTile("Repository Intelligence", "AST, Metrik & SOLID Analizi", Color.FromArgb(59, 130, 246), "Repository");
        AddTile("Engineering Advisor", "Kanıta Dayalı Teknik Danışman", Color.FromArgb(245, 158, 11), "Advisor");
        AddTile("Raporlama", "XtraReport / PDF / CSV / HTML", Color.FromArgb(239, 68, 68), "Reporting");

        _chart.Dock = DockStyle.Fill;
        _chart.Titles.Add(new ChartTitle { Text = "Platform Modül ve Çalışma Özeti" });

        Controls.Add(_chart);
        Controls.Add(_tileBar);
        Controls.Add(header);
    }

    private void AddTile(string title, string subtitle, Color backColor, string routeKey)
    {
        var item = new TileBarItem { ItemSize = TileBarItemSize.Wide };
        item.AppearanceItem.Normal.BackColor = backColor;
        item.Elements.Add(new TileItemElement { Text = title, TextAlignment = TileItemContentAlignment.TopLeft });
        item.Elements.Add(new TileItemElement { Text = subtitle, TextAlignment = TileItemContentAlignment.BottomLeft });
        item.ItemClick += (_, _) => _navigate(routeKey);
        _tileGroup.Items.Add(item);
    }

    public async Task RefreshAsync()
    {
        try
        {
            using var scope = _services.CreateScope();
            var coordinator = scope.ServiceProvider.GetRequiredService<PlatformCoordinator>();
            var summary = await coordinator.GetDashboardSummaryAsync(_currentUser.Id);

            _lblStatus.Text = $"AI Sağlayıcı: {summary.ActiveAIProvider}  |  PolyMetric Servisi: {(summary.PolyMetricConnected ? "Bağlı (Python/FastAPI)" : "Yerel Yedek Motor Aktif")}";

            _chart.Series.Clear();
            var series = new Series("Kayıt Sayısı", ViewType.Bar);
            series.Points.Add(new SeriesPoint("Algoritmalar", summary.TotalAlgorithms));
            series.Points.Add(new SeriesPoint("Simülasyonlar", summary.SavedSimulationsCount));
            series.Points.Add(new SeriesPoint("Veri Kümeleri", summary.SavedDatasetsCount));
            series.Points.Add(new SeriesPoint("Analiz Projeleri", summary.AnalyzedProjectsCount));
            series.Points.Add(new SeriesPoint("Fikir Oturumları", summary.IdeaSessionsCount));
            series.Points.Add(new SeriesPoint("AI Sohbetleri", summary.ConversationsCount));
            _chart.Series.Add(series);
        }
        catch (Exception ex)
        {
            _lblStatus.Text = $"Özet yüklenemedi: {ex.Message}";
        }
    }
}
