using AlgoVision.Analysis.Contracts.Models;
using AlgoVision.Analysis.Contracts.Responses;
using AlgoVision.Application.Commands;
using AlgoVision.Application.UseCases;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.Reporting.Services;
using AlgoVision.UI.Forms;
using DevExpress.Diagram.Core;
using DevExpress.XtraDiagram;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI.UserControls;

public class RepositoryIntelligenceControl : XtraUserControl
{
    private readonly IServiceProvider _services;
    private readonly UserDto _currentUser;
    private readonly Action<FindingDto>? _onAskAdvisorForFinding;

    private readonly ComboBoxEdit _cboSourceType = new();
    private readonly TextEdit _txtSource = new();
    private readonly TextEdit _txtProjectName = new();
    private readonly LabelControl _lblSummary = new();
    private readonly GridControl _gridInventory = new();
    private readonly GridView _viewInventory = new();
    private readonly GridControl _gridFindings = new();
    private readonly GridView _viewFindings = new();
    private readonly MemoEdit _memoFindingDetail = new();
    private readonly DiagramControl _diagram = new();

    private AnalysisResponse? _lastAnalysis;
    private List<FindingDto> _lastFindings = new();

    public RepositoryIntelligenceControl(IServiceProvider services, UserDto currentUser, Action<FindingDto>? onAskAdvisorForFinding = null)
    {
        _services = services;
        _currentUser = currentUser;
        _onAskAdvisorForFinding = onAskAdvisorForFinding;
        InitializeUI();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;

        var top = new PanelControl { Dock = DockStyle.Top, Height = 112, Padding = new Padding(10) };

        _cboSourceType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboSourceType.Properties.Items.AddRange(new object[] { "Yerel Klasör", "ZIP Arşivi", "Public GitHub URL" });
        _cboSourceType.SelectedIndex = 0;
        _cboSourceType.SetBounds(115, 10, 160, 26);

        _txtProjectName.SetBounds(375, 10, 230, 26);
        _txtProjectName.Text = "AlgoVision Öz-Analiz";

        _txtSource.SetBounds(115, 44, 490, 26);
        _txtSource.Text = AppDomain.CurrentDomain.BaseDirectory;

        var btnBrowse = new SimpleButton { Text = "Gözat...", Location = new Point(615, 43), Size = new Size(85, 28) };
        btnBrowse.Click += (_, _) => BrowseSource();

        var btnAnalyze = new SimpleButton { Text = "Analiz Başlat", Location = new Point(710, 10), Size = new Size(135, 32) };
        btnAnalyze.Click += async (_, _) => await RunAnalysisAsync();

        var btnAskFinding = new SimpleButton { Text = "Bulguyu Danışmana Sor", Location = new Point(710, 48), Size = new Size(165, 28) };
        btnAskFinding.Click += (_, _) =>
        {
            if (_viewFindings.GetFocusedRow() is FindingDto f) _onAskAdvisorForFinding?.Invoke(f);
        };

        var btnPdf = new SimpleButton { Text = "PDF", Location = new Point(885, 10), Size = new Size(60, 28) };
        var btnCsv = new SimpleButton { Text = "CSV", Location = new Point(885, 48), Size = new Size(60, 28) };
        var btnHtml = new SimpleButton { Text = "HTML", Location = new Point(952, 10), Size = new Size(65, 28) };
        var btnHistory = new SimpleButton { Text = "Geçmiş", Location = new Point(952, 48), Size = new Size(65, 28) };
        btnHistory.Click += async (_, _) => await OpenHistoryAsync();
        btnPdf.Click += (_, _) => ExportReport("pdf");
        btnCsv.Click += (_, _) => ExportReport("csv");
        btnHtml.Click += (_, _) => ExportReport("html");

        _lblSummary.SetBounds(12, 82, 980, 22);
        _lblSummary.Text = "Güvenlik: Analiz sırasında depo kodu asla çalıştırılmaz; ZIP yolları ve dosya boyutları doğrulanır.";

        top.Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Kaynak Türü:", Location = new Point(12, 14) }, _cboSourceType,
            new LabelControl { Text = "Proje Adı:", Location = new Point(295, 14) }, _txtProjectName,
            new LabelControl { Text = "Konum / URL:", Location = new Point(12, 48) }, _txtSource,
            btnBrowse, btnAnalyze, btnAskFinding, btnPdf, btnCsv, btnHtml, btnHistory, _lblSummary
        });

        var tabs = new XtraTabControl { Dock = DockStyle.Fill };

        var tabFindings = new XtraTabPage { Text = "Kanıtlı Bulgular (Severity & Confidence)" };
        var splitFindings = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 260 };
        _gridFindings.Dock = DockStyle.Fill;
        _gridFindings.MainView = _viewFindings;
        _viewFindings.OptionsBehavior.Editable = false;
        _viewFindings.FocusedRowChanged += (_, _) => ShowFindingDetail();
        _memoFindingDetail.Dock = DockStyle.Fill;
        _memoFindingDetail.Properties.ReadOnly = true;
        _memoFindingDetail.Font = new Font("Segoe UI", 9.5f);
        splitFindings.Panel1.Controls.Add(_gridFindings);
        splitFindings.Panel2.Controls.Add(_memoFindingDetail);
        tabFindings.Controls.Add(splitFindings);

        var tabInventory = new XtraTabPage { Text = "Dil Envanteri & Özellik Matrisi" };
        _gridInventory.Dock = DockStyle.Fill;
        _gridInventory.MainView = _viewInventory;
        _viewInventory.OptionsBehavior.Editable = false;
        tabInventory.Controls.Add(_gridInventory);

        var tabGraph = new XtraTabPage { Text = "Bağımlılık Grafiği (DiagramControl)" };
        _diagram.Dock = DockStyle.Fill;
        _diagram.OptionsBehavior.AllowPropertiesPanel = false;
        tabGraph.Controls.Add(_diagram);

        tabs.TabPages.AddRange(new[] { tabFindings, tabInventory, tabGraph });

        Controls.Add(tabs);
        Controls.Add(top);
    }

    private void BrowseSource()
    {
        if (_cboSourceType.SelectedIndex == 1)
        {
            using var ofd = new OpenFileDialog { Filter = "ZIP Arşivi|*.zip" };
            if (ofd.ShowDialog() == DialogResult.OK) _txtSource.Text = ofd.FileName;
        }
        else if (_cboSourceType.SelectedIndex == 0)
        {
            using var fbd = new FolderBrowserDialog();
            if (fbd.ShowDialog() == DialogResult.OK) _txtSource.Text = fbd.SelectedPath;
        }
    }

    private async Task RunAnalysisAsync()
    {
        var sourceType = _cboSourceType.SelectedIndex switch
        {
            1 => AnalysisSourceType.ZipArchive,
            2 => AnalysisSourceType.GitHubPublicUrl,
            _ => AnalysisSourceType.LocalDirectory
        };

        try
        {
            using var scope = _services.CreateScope();
            var useCase = scope.ServiceProvider.GetRequiredService<RepositoryIntelligenceUseCase>();
            var (analysis, findings, _) = await useCase.ExecuteAsync(new AnalyzeRepositoryCommand(
                _currentUser.Id,
                _txtProjectName.Text,
                sourceType,
                _txtSource.Text));

            ShowAnalysis(analysis, findings);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Repository Intelligence", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowAnalysis(AnalysisResponse analysis, List<FindingDto> findings)
    {
        _lastAnalysis = analysis;
        _lastFindings = findings;

        _lblSummary.Text =
            $"Motor: {analysis.EngineVersion} | Kalite Skoru: {analysis.Metrics.QualityScore}/100 | " +
            $"Dosya: {analysis.Metrics.TotalFiles} | Satır: {analysis.Metrics.TotalLines} | " +
            $"Ort. McCabe: {analysis.Metrics.AverageCyclomaticComplexity} | Bulgu: {findings.Count} | " +
            $"Döngü: {analysis.DependencyGraph.Cycles.Count}";

        _gridFindings.DataSource = _lastFindings;
        _viewFindings.PopulateColumns();
        if (_viewFindings.Columns["Description"] != null) _viewFindings.Columns["Description"].Visible = false;
        if (_viewFindings.Columns["Recommendation"] != null) _viewFindings.Columns["Recommendation"].Visible = false;
        if (_viewFindings.Columns["Tradeoffs"] != null) _viewFindings.Columns["Tradeoffs"].Visible = false;

        _gridInventory.DataSource = analysis.LanguageInventory;
        _viewInventory.PopulateColumns();

        RenderDependencyDiagram(analysis.DependencyGraph);
        ShowFindingDetail();
    }

    private async Task OpenHistoryAsync()
    {
        using var dlg = new HistoryForm("Depo Analizi Geçmişi",
            async () =>
            {
                using var scope = _services.CreateScope();
                var list = await scope.ServiceProvider.GetRequiredService<RepositoryIntelligenceUseCase>().GetHistoryAsync(_currentUser.Id);
                return list.Where(x => x.LatestAnalysis != null)
                    .Select(x => new HistoryRow(x.Project.Id, x.Project.Name,
                        $"{x.Project.PrimaryLanguage}, {x.Project.Description}, kalite {x.LatestAnalysis!.QualityScore}/100",
                        HistoryRow.ToLocal(x.LatestAnalysis.CreatedAt)))
                    .ToList();
            },
            async id =>
            {
                using var scope = _services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<RepositoryIntelligenceUseCase>().DeleteAsync(_currentUser.Id, id);
            });
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            using var scope = _services.CreateScope();
            var (project, analysis, findings) = await scope.ServiceProvider.GetRequiredService<RepositoryIntelligenceUseCase>()
                .OpenAsync(_currentUser.Id, dlg.SelectedId);
            _txtProjectName.Text = project.Name;
            _cboSourceType.SelectedIndex = project.SourceType switch
            {
                AnalysisSourceType.ZipArchive => 1,
                AnalysisSourceType.GitHubPublicUrl => 2,
                _ => 0
            };
            _txtSource.Text = project.SourceLocation;
            ShowAnalysis(analysis, findings);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Depo Analizi Geçmişi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void ShowFindingDetail()
    {
        if (_viewFindings.GetFocusedRow() is not FindingDto f) return;
        _memoFindingDetail.Text =
            $"[{f.FindingId}] {f.Title} (Kural: {f.RuleId})\r\n" +
            $"Kategori: {f.Category}  |  Önem (Severity): {f.Severity}  |  Tespit Güveni (Confidence): {f.Confidence} ({f.ConfidenceScore:P0})\r\n" +
            $"Konum: {f.FormattedLocation}\r\n" +
            $"Kanıt: {f.Evidence}\r\n\r\n" +
            $"Açıklama: {f.Description}\r\n" +
            $"Öneri: {f.Recommendation}\r\n" +
            $"Trade-off: {f.Tradeoffs}";
    }

    private void RenderDependencyDiagram(DependencyGraphModel graph)
    {
        _diagram.Items.Clear();
        var shapes = new Dictionary<string, DiagramShape>(StringComparer.OrdinalIgnoreCase);
        int count = Math.Max(1, graph.Nodes.Count);
        float cx = 420f, cy = 240f, r = 175f;

        for (int i = 0; i < graph.Nodes.Count; i++)
        {
            var node = graph.Nodes[i];
            double angle = -Math.PI / 2 + (2 * Math.PI * i / count);
            float x = cx + (float)(r * Math.Cos(angle)) - 75f;
            float y = cy + (float)(r * Math.Sin(angle)) - 26f;

            var shape = new DiagramShape(BasicShapes.RoundedRectangle, x, y, 150, 52)
            {
                Content = $"{node.Label}\n[{node.Layer}]"
            };
            shape.Appearance.BackColor = Color.FromArgb(49, 46, 129);
            shape.Appearance.ForeColor = Color.White;
            _diagram.Items.Add(shape);
            shapes[node.Id] = shape;
        }

        foreach (var edge in graph.Edges)
        {
            if (shapes.TryGetValue(edge.Source, out var src) && shapes.TryGetValue(edge.Target, out var dst))
            {
                var conn = new DiagramConnector(src, dst) { Type = ConnectorType.Straight };
                conn.Appearance.BorderColor = Color.FromArgb(167, 139, 250);
                _diagram.Items.Add(conn);
            }
        }
    }

    private void ExportReport(string format)
    {
        if (_lastAnalysis == null)
        {
            XtraMessageBox.Show("Önce analiz çalıştırın.", "Raporlama", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Filter = format switch
            {
                "pdf" => "PDF Dosyası|*.pdf",
                "csv" => "CSV Dosyası|*.csv",
                _ => "HTML Dosyası|*.html"
            },
            FileName = $"RepoAnalysis_{DateTime.Now:yyyyMMdd_HHmm}.{format}"
        };
        if (sfd.ShowDialog() != DialogResult.OK) return;

        var reporting = _services.GetRequiredService<ReportingService>();
        byte[] bytes = format switch
        {
            "pdf" => reporting.ExportRepositoryPdf(_txtProjectName.Text, _lastAnalysis),
            "csv" => reporting.ExportRepositoryCsv(_txtProjectName.Text, _lastAnalysis),
            _ => reporting.ExportRepositoryHtml(_txtProjectName.Text, _lastAnalysis)
        };
        System.IO.File.WriteAllBytes(sfd.FileName, bytes);
        XtraMessageBox.Show("Analiz raporu kaydedildi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
