using AlgoVision.Application.Orchestration;
using AlgoVision.Core.DTOs;
using AlgoVision.UI.Components;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI.UserControls;

public class DashboardControl : XtraUserControl
{
    private readonly IServiceProvider _services;
    private readonly UserDto _currentUser;
    private readonly Action<string> _navigate;
    private readonly TableLayoutPanel _cards = new() { Dock = DockStyle.Top, Height = 152, RowCount = 1, Padding = new Padding(14, 4, 14, 8) };
    private readonly ModuleCard _simulations = new("Algorithm Lab", "Algoritmaları adım adım izleyin", Glyph.Play, Theme.Accent);
    private readonly ModuleCard _ideas = new("Idea-to-Architecture", "Fikirden gereksinim, mimari ve UML", Glyph.Idea, Theme.Sand);
    private readonly ModuleCard _projects = new("Repository Intelligence", "Kaynak kodu ölçün, riskleri görün", Glyph.Code, Theme.Mint);
    private readonly ModuleCard _conversations = new("Teknik Danışman", "Bulguları kanıtıyla tartışın", Glyph.Chat, Theme.Lilac);
    private readonly ModuleCard _reports = new("Raporlama", "PDF, CSV ve HTML çıktıları", Glyph.Report, Theme.Peach);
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

        var header = new PanelControl { Dock = DockStyle.Top, Height = 78, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        var lblTitle = new LabelControl
        {
            Text = $"Hoş geldiniz, {_currentUser.DisplayName ?? _currentUser.Username}",
            Location = new Point(22, 10),
            Appearance = { Font = new Font("Segoe UI Semibold", 15f) }
        };
        _lblStatus.Location = new Point(23, 46);
        _lblStatus.AllowHtmlString = true;
        _lblStatus.Appearance.ForeColor = Theme.TextMuted;
        _lblStatus.Text = "Durum yükleniyor...";
        header.Controls.AddRange(new Control[] { lblTitle, _lblStatus });

        _cards.Controls.AddRange(new Control[]
        {
            AddCard(_simulations, "Simulation"), AddCard(_ideas, "Idea"), AddCard(_projects, "Repository"),
            AddCard(_conversations, "Advisor"), AddCard(_reports, "Reporting")
        });
        _cards.ColumnCount = _cards.Controls.Count;
        for (int i = 0; i < _cards.ColumnCount; i++) _cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / _cards.ColumnCount));
        _cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _chart.Dock = DockStyle.Fill;
        _chart.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False;
        _chart.BackColor = Theme.Background;
        _chart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        _chart.Padding.All = 16;
        _chart.Titles.Add(new ChartTitle { Text = "Çalışma özeti", DXFont = new DevExpress.Drawing.DXFont("Segoe UI Semibold", 12f), Alignment = StringAlignment.Near, TextColor = Theme.Text });

        Controls.Add(_chart);
        Controls.Add(_cards);
        Controls.Add(header);
    }

    private ModuleCard AddCard(ModuleCard card, string routeKey)
    {
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(7, 4, 7, 4);
        card.Click += (_, _) => _navigate(routeKey);
        return card;
    }

    public async Task RefreshAsync()
    {
        try
        {
            using var scope = _services.CreateScope();
            var coordinator = scope.ServiceProvider.GetRequiredService<PlatformCoordinator>();
            var summary = await coordinator.GetDashboardSummaryAsync(_currentUser.Id);

            var dot = Theme.Html(summary.PolyMetricConnected ? Theme.Mint : Theme.Sand);
            _lblStatus.Text = $"<color={dot}>●</color>  PolyMetric Servisi: {(summary.PolyMetricConnected ? "Bağlı" : "Yerel yedek motor etkin")}" +
                              $"      <color={Theme.Html(Theme.Lilac)}>●</color>  AI Sağlayıcı: {summary.ActiveAIProvider}";

            _simulations.Value = $"{summary.TotalAlgorithms} algoritma";
            _ideas.Value = $"{summary.IdeaSessionsCount} fikir";
            _projects.Value = $"{summary.AnalyzedProjectsCount} proje";
            _conversations.Value = $"{summary.ConversationsCount} sohbet";
            _reports.Value = $"{summary.SavedSimulationsCount} kayıt";

            _chart.Series.Clear();
            var series = new Series("Kayıt Sayısı", ViewType.Bar);
            series.Points.Add(new SeriesPoint("Algoritmalar", summary.TotalAlgorithms));
            series.Points.Add(new SeriesPoint("Simülasyonlar", summary.SavedSimulationsCount));
            series.Points.Add(new SeriesPoint("Veri Kümeleri", summary.SavedDatasetsCount));
            series.Points.Add(new SeriesPoint("Analiz Projeleri", summary.AnalyzedProjectsCount));
            series.Points.Add(new SeriesPoint("Fikir Oturumları", summary.IdeaSessionsCount));
            series.Points.Add(new SeriesPoint("AI Sohbetleri", summary.ConversationsCount));
            series.View.Color = Theme.Accent;
            var view = (SideBySideBarSeriesView)series.View;
            view.BarWidth = 0.45;
            view.FillStyle.FillMode = FillMode.Solid;
            view.Border.Visibility = DevExpress.Utils.DefaultBoolean.False;
            series.LabelsVisibility = DevExpress.Utils.DefaultBoolean.True;
            ((SideBySideBarSeriesLabel)series.Label).Position = BarSeriesLabelPosition.Top;
            series.Label.DXFont = new DevExpress.Drawing.DXFont("Segoe UI Semibold", 10f);
            series.Label.BackColor = Color.Transparent;
            series.Label.TextColor = Theme.Text;
            series.Label.Border.Visibility = DevExpress.Utils.DefaultBoolean.False;
            _chart.Series.Add(series);

            var diagram = (XYDiagram)_chart.Diagram;
            diagram.DefaultPane.BackColor = Theme.Background;
            diagram.DefaultPane.BorderVisible = false;
            diagram.AxisY.Visibility = DevExpress.Utils.DefaultBoolean.False;
            diagram.AxisY.GridLines.Visible = false;
            diagram.AxisX.Color = Theme.Line;
            diagram.AxisX.Tickmarks.Visible = diagram.AxisX.Tickmarks.MinorVisible = false;
            diagram.AxisX.Label.TextColor = Theme.TextMuted;
            diagram.AxisX.Label.DXFont = new DevExpress.Drawing.DXFont("Segoe UI", 9f);
        }
        catch (Exception ex)
        {
            _lblStatus.Text = $"Özet yüklenemedi: {ex.Message}";
        }
    }
}
