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
using AlgoVision.UI.Components;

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
    private readonly ChatView _findingDetail = new() { Dock = DockStyle.Fill };
    private readonly GridControl _gridFunctions = new();
    private readonly GridView _viewFunctions = new();
    private readonly DiagramControl _diagram = new();
    private readonly LabelControl _lblGraph = new();
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly XtraTabPage _tabFunctions = new() { Text = "Riskli Fonksiyonlar" };
    private readonly SimpleButton _btnAnalyze = new() { Text = "Analiz Başlat", Location = new Point(740, 12), Size = new Size(150, 32) };
    private readonly List<(DiagramConnector Connector, string Source, string Target, Color Color)> _connectors = new();

    private static readonly Color EdgeColor = Color.FromArgb(122, 136, 176);
    private static readonly Color CycleColor = Theme.Rose;
    private static readonly Color FadedColor = Color.FromArgb(55, 62, 84);
    private static readonly Dictionary<string, Color> LayerColors = new()
    {
        ["Presentation"] = Theme.Accent,
        ["Application"] = Theme.Lilac,
        ["Business"] = Theme.Sky,
        ["Engine"] = Theme.Mint,
        ["Algorithms"] = Color.FromArgb(188, 210, 146),
        ["AI"] = Color.FromArgb(222, 164, 208),
        ["DataAccess"] = Theme.Peach,
        ["Core"] = Color.FromArgb(176, 186, 208)
    };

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

        var top = new PanelControl { Dock = DockStyle.Top, Height = 128, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        _cboSourceType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboSourceType.Properties.Items.AddRange(new object[] { "Yerel Klasör", "ZIP Arşivi", "Public GitHub URL" });
        _cboSourceType.SelectedIndex = 0;
        _cboSourceType.SetBounds(120, 14, 165, 28);

        _txtProjectName.SetBounds(380, 14, 230, 28);
        _txtProjectName.Text = "AlgoVision Öz-Analiz";

        _txtSource.SetBounds(120, 52, 490, 28);
        _txtSource.Text = SampleProject.Find(AppContext.BaseDirectory).FirstOrDefault()?.Path ?? string.Empty;

        var btnBrowse = new SimpleButton { Text = "Gözat...", Location = new Point(620, 50), Size = new Size(110, 32) }.WithIcon(Glyph.Folder);
        btnBrowse.Click += (_, _) => BrowseSource();

        var btnSamples = new SimpleButton { Text = "Örnekler", Location = new Point(620, 12), Size = new Size(110, 32) }.WithIcon(Glyph.List);
        btnSamples.Click += (_, _) => ShowSamplesMenu(btnSamples);

        _btnAnalyze.AsPrimary(Glyph.Search);
        _btnAnalyze.Click += async (_, _) => await RunAnalysisAsync();

        var btnAskFinding = new SimpleButton { Text = "AI ile Açıkla", Location = new Point(740, 50), Size = new Size(150, 32) }.WithIcon(Glyph.Chat);
        btnAskFinding.Click += (_, _) =>
        {
            if (SelectedForAdvisor() is { } finding) _onAskAdvisorForFinding?.Invoke(finding);
        };

        var btnPdf = new SimpleButton { Text = "PDF", Location = new Point(904, 12), Size = new Size(68, 32) };
        var btnCsv = new SimpleButton { Text = "CSV", Location = new Point(904, 50), Size = new Size(68, 32) };
        var btnHtml = new SimpleButton { Text = "HTML", Location = new Point(980, 12), Size = new Size(76, 32) };
        var btnHistory = new SimpleButton { Text = "Geçmiş", Location = new Point(980, 50), Size = new Size(76, 32) };
        btnHistory.Click += async (_, _) => await OpenHistoryAsync();
        btnPdf.Click += (_, _) => ExportReport("pdf");
        btnCsv.Click += (_, _) => ExportReport("csv");
        btnHtml.Click += (_, _) => ExportReport("html");

        _lblSummary.Location = new Point(22, 96);
        _lblSummary.AllowHtmlString = true;
        _lblSummary.Appearance.ForeColor = Theme.TextMuted;
        _lblSummary.Text = "Güvenlik: Analiz sırasında depo kodu asla çalıştırılmaz; ZIP yolları ve dosya boyutları doğrulanır.";

        top.Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Kaynak türü", Location = new Point(22, 20) }, _cboSourceType,
            new LabelControl { Text = "Proje adı", Location = new Point(305, 20) }, _txtProjectName,
            new LabelControl { Text = "Konum / URL", Location = new Point(22, 58) }, _txtSource,
            btnBrowse, btnSamples, _btnAnalyze, btnAskFinding, btnPdf, btnCsv, btnHtml, btnHistory, _lblSummary
        });

        var tabFindings = new XtraTabPage { Text = "Kanıtlı Bulgular" };
        var splitFindings = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 260 };
        _gridFindings.Dock = DockStyle.Fill;
        _gridFindings.MainView = _viewFindings;
        _viewFindings.OptionsBehavior.Editable = false;
        _viewFindings.OptionsView.ShowGroupPanel = false;
        _viewFindings.CustomDrawCell += (_, e) =>
        {
            if (e.Column.FieldName == nameof(FindingDto.Severity)) DrawRiskBadge(e, e.CellValue?.ToString());
        };
        _viewFindings.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName is nameof(FindingDto.Severity) or nameof(FindingDto.Confidence)) e.DisplayText = RiskText(e.Value?.ToString());
        };
        _viewFindings.FocusedRowChanged += (_, _) => ShowFindingDetail();
        splitFindings.Panel1.Controls.Add(_gridFindings);
        splitFindings.Panel2.Controls.Add(_findingDetail);
        tabFindings.Controls.Add(splitFindings);

        _gridFunctions.Dock = DockStyle.Fill;
        _gridFunctions.MainView = _viewFunctions;
        _viewFunctions.OptionsBehavior.Editable = false;
        _viewFunctions.OptionsView.ShowGroupPanel = false;
        _viewFunctions.CustomDrawCell += (_, e) =>
        {
            if (e.Column.FieldName == nameof(FunctionHotspotModel.RiskLevel)) DrawRiskBadge(e, e.CellValue?.ToString());
        };
        _viewFunctions.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(FunctionHotspotModel.RiskLevel) && e.Value is string level) e.DisplayText = RiskText(level);
        };
        _tabFunctions.Controls.Add(_gridFunctions);

        var tabInventory = new XtraTabPage { Text = "Dil Envanteri" };
        _gridInventory.Dock = DockStyle.Fill;
        _gridInventory.MainView = _viewInventory;
        _viewInventory.OptionsBehavior.Editable = false;
        tabInventory.Controls.Add(_gridInventory);

        var tabGraph = new XtraTabPage { Text = "Bağımlılık Grafiği" };
        _diagram.Dock = DockStyle.Fill;
        _diagram.OptionsBehavior.AllowPropertiesPanel = false;
        _diagram.OptionsProtection.IsReadOnly = true;
        _diagram.OptionsView.ShowRulers = false;
        _diagram.OptionsView.ShowGrid = false;
        _diagram.OptionsView.ShowPageBreaks = false;
        _diagram.OptionsView.CanvasSizeMode = CanvasSizeMode.Fill;
        _diagram.CustomDrawBackground += (_, e) =>
        {
            using var brush = new SolidBrush(Theme.Background);
            e.Graphics.FillRectangle(brush, e.TotalBounds);
        };
        _diagram.SelectionChanged += (_, _) => HighlightSelectedModule();
        _lblGraph.Dock = DockStyle.Bottom;
        _lblGraph.Padding = new Padding(8, 5, 8, 5);
        tabGraph.Controls.Add(_diagram);
        tabGraph.Controls.Add(_lblGraph);

        _tabs.TabPages.AddRange(new[] { tabFindings, _tabFunctions, tabGraph, tabInventory });

        Controls.Add(_tabs);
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

        _btnAnalyze.Enabled = false;
        _btnAnalyze.Text = "Analiz ediliyor...";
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
            var message = sourceType == AnalysisSourceType.GitHubPublicUrl
                ? $"{ex.Message}\n\nGitHub'a ulaşılamıyorsa \"Örnekler\" menüsündeki yerel projeler internet olmadan analiz edilebilir."
                : ex.Message;
            XtraMessageBox.Show(message, "Repository Intelligence", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _btnAnalyze.Text = "Analiz Başlat";
            _btnAnalyze.Enabled = true;
        }
    }

    private void ShowAnalysis(AnalysisResponse analysis, List<FindingDto> findings)
    {
        _lastAnalysis = analysis;
        _lastFindings = findings.OrderByDescending(f => f.Severity).ToList();

        static string Metric(string name, object value, Color? color = null) =>
            $"{name}  <b><color={Theme.Html(color ?? Theme.Text)}>{value}</color></b>";
        double score = analysis.Metrics.QualityScore;
        int cycles = analysis.DependencyGraph.Cycles.Count;
        _lblSummary.Text = string.Join("      ",
            Metric("Kalite", $"{score}/100", score >= 80 ? Theme.Mint : score >= 50 ? Theme.Sand : Theme.Rose),
            Metric("Bulgu", findings.Count),
            Metric("Döngü", cycles, cycles > 0 ? Theme.Rose : Theme.Mint),
            Metric("Ort. McCabe", analysis.Metrics.AverageCyclomaticComplexity),
            Metric("Dosya", analysis.Metrics.TotalFiles),
            Metric("Satır", analysis.Metrics.TotalLines),
            Metric("Motor", analysis.EngineVersion));
        _lblSummary.ToolTip = string.Join("\n", analysis.Warnings.Prepend(
            "Kalite skoru = 100 − (1000 satır başına, önem ve tespit güveniyle ağırlıklı bulgu puanı)."));

        _gridFindings.DataSource = _lastFindings;
        _viewFindings.ShowColumns(
            (nameof(FindingDto.FindingId), "No", 60),
            (nameof(FindingDto.Severity), "Önem", 85),
            (nameof(FindingDto.Title), "Bulgu", 300),
            (nameof(FindingDto.FormattedLocation), "Konum", 355),
            (nameof(FindingDto.Category), "Kategori", 115),
            (nameof(FindingDto.Confidence), "Güven", 60));

        _gridFunctions.DataSource = analysis.Metrics.HotspotFunctions;
        _viewFunctions.ShowColumns(
            (nameof(FunctionHotspotModel.RiskLevel), "Risk", 85),
            (nameof(FunctionHotspotModel.Function), "Fonksiyon", 270),
            (nameof(FunctionHotspotModel.CyclomaticComplexity), "McCabe", 65),
            (nameof(FunctionHotspotModel.HalsteadVolume), "Halstead", 85),
            (nameof(FunctionHotspotModel.NestingDepth), "İç İçe", 55),
            (nameof(FunctionHotspotModel.ParameterCount), "Parametre", 80),
            (nameof(FunctionHotspotModel.LineCount), "Satır", 55),
            (nameof(FunctionHotspotModel.FilePath), "Dosya", 300),
            (nameof(FunctionHotspotModel.StartLine), "Başlangıç", 65));

        _gridInventory.DataSource = analysis.LanguageInventory;
        _viewInventory.ShowColumns(
            (nameof(LanguageInventoryItem.Language), "Dil", 120),
            (nameof(LanguageInventoryItem.FileCount), "Dosya", 80),
            (nameof(LanguageInventoryItem.LineCount), "Satır", 80),
            (nameof(LanguageInventoryItem.AstSupported), "AST", 80),
            (nameof(LanguageInventoryItem.MetricsSupported), "Metrik", 80),
            (nameof(LanguageInventoryItem.DependencySupported), "Bağımlılık", 90),
            (nameof(LanguageInventoryItem.SecuritySupported), "Güvenlik Kuralları", 110));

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
        string Line(string name, string? value) => $"**{name}:** {ChatView.Escape(value)}\n\n";
        _findingDetail.ShowMarkdown(
            $"### {ChatView.Escape(f.Title)}\n\n" +
            Line("Konum", f.FormattedLocation) +
            Line("Kanıt", f.Evidence) +
            Line("Açıklama", f.Description) +
            Line("Öneri", f.Recommendation) +
            Line("Ödünleşim", f.Tradeoffs) +
            Line("Kural", $"{f.RuleId}  |  Kategori: {f.Category}  |  Önem: {RiskText(f.Severity.ToString())}  |  Tespit güveni: {RiskText(f.Confidence.ToString())} ({f.ConfidenceScore:P0})"));
    }

    /// <summary>Layered layout: a module is drawn above everything it depends on, so arrows point down.</summary>
    private void RenderDependencyDiagram(DependencyGraphModel graph)
    {
        _diagram.Items.Clear();
        _connectors.Clear();
        var shapes = new Dictionary<string, DiagramShape>(StringComparer.OrdinalIgnoreCase);
        var cycleEdges = graph.Cycles
            .SelectMany(cycle => cycle.Zip(cycle.Skip(1)))
            .ToHashSet();

        foreach (var node in graph.Nodes)
        {
            var shape = new DiagramShape(BasicShapes.RoundedRectangle, 0, 0, 170, 54)
            {
                Content = $"{node.Label}\n← {node.CouplingIn} kullanan  •  → {node.CouplingOut} bağımlı",
                Tag = node.Id
            };
            shape.Appearance.BackColor = LayerColors.GetValueOrDefault(node.Layer, Color.FromArgb(176, 186, 208));
            shape.Appearance.ForeColor = Theme.OnAccent;
            shape.Appearance.BorderColor = Theme.Background;
            _diagram.Items.Add(shape);
            shapes[node.Id] = shape;
        }

        foreach (var edge in graph.Edges)
        {
            if (!shapes.TryGetValue(edge.Source, out var src) || !shapes.TryGetValue(edge.Target, out var dst)) continue;
            var color = cycleEdges.Contains((edge.Source, edge.Target)) ? CycleColor : EdgeColor;
            var connector = new DiagramConnector(src, dst) { Type = ConnectorType.Straight };
            _diagram.Items.Insert(0, connector); // behind the boxes, so labels stay readable
            _connectors.Add((connector, edge.Source, edge.Target, color));
        }

        HighlightSelectedModule();
        if (graph.Nodes.Count > 0)
        {
            _diagram.ApplySugiyamaLayout();
            FitLayoutToScreenShape(shapes.Values);
            _diagram.FitToDrawing();
        }

        _lblGraph.Text = $"{graph.Nodes.Count} modül, {graph.Edges.Count} bağımlılık, {graph.Cycles.Count} döngü" +
                         (graph.Cycles.Count > 0 ? " (kırmızı)" : "") +
                         "  |  Oklar kullanılan modülü gösterir; kutuya tıklayınca onun bağları vurgulanır.";
    }

    /// <summary>
    /// The automatic layout can be several times wider than tall, which makes the labels tiny when it is fitted.
    /// Squeezes it horizontally as far as neighbours in a row allow and stretches it vertically.
    /// </summary>
    private static void FitLayoutToScreenShape(IReadOnlyCollection<DiagramShape> shapes)
    {
        const float targetWidth = 1150f, targetHeight = 620f, minimumStep = 195f;
        float left = shapes.Min(s => s.X), top = shapes.Min(s => s.Y);
        float width = Math.Max(1f, shapes.Max(s => s.X) - left), height = Math.Max(1f, shapes.Max(s => s.Y) - top);

        var steps = shapes.GroupBy(s => MathF.Round(s.Y))
            .SelectMany(row => { var xs = row.Select(s => s.X).Order().ToList(); return xs.Zip(xs.Skip(1), (a, b) => b - a); })
            .Where(step => step > 0)
            .DefaultIfEmpty(float.MaxValue);
        float scaleX = Math.Min(1f, Math.Max(targetWidth / width, minimumStep / steps.Min()));
        float scaleY = Math.Clamp(targetHeight / height, 1f, 1.6f);

        foreach (var shape in shapes)
            shape.Position = new DevExpress.Utils.PointFloat(left + (shape.X - left) * scaleX, top + (shape.Y - top) * scaleY);
    }

    private void HighlightSelectedModule()
    {
        var selected = _diagram.SelectedItems.OfType<DiagramShape>().Select(s => s.Tag as string).FirstOrDefault();
        foreach (var (connector, source, target, color) in _connectors)
        {
            var active = selected == null || source == selected || target == selected;
            connector.Appearance.BorderColor = active ? color : FadedColor;
            connector.Appearance.BorderSize = active && (selected != null || color == CycleColor) ? 3 : 1;
        }
    }

    /// <summary>The finding or risky function selected in the open tab, in the form the advisor understands.</summary>
    private FindingDto? SelectedForAdvisor()
    {
        if (_tabs.SelectedTabPage != _tabFunctions) return _viewFindings.GetFocusedRow() as FindingDto;
        if (_viewFunctions.GetFocusedRow() is not FunctionHotspotModel f) return null;
        return new FindingDto
        {
            FindingId = "FUNC",
            RuleId = "RISK-FUNCTION",
            Category = FindingCategory.Complexity,
            Title = $"{f.Function}: {RiskText(f.RiskLevel)} riskli fonksiyon",
            FilePath = f.FilePath,
            StartLine = f.StartLine,
            EndLine = f.StartLine + Math.Max(f.LineCount, 1) - 1,
            Severity = f.RiskLevel switch
            {
                "critical" => FindingSeverity.Critical,
                "high" => FindingSeverity.High,
                "moderate" => FindingSeverity.Medium,
                _ => FindingSeverity.Low
            },
            Confidence = ConfidenceLevel.High,
            ConfidenceScore = 0.95,
            Evidence = $"McCabe={f.CyclomaticComplexity}, HalsteadHacmi={f.HalsteadVolume:F0}, Satır={f.LineCount}, İçİçeDerinlik={f.NestingDepth}, Parametre={f.ParameterCount}",
            Description = "Risk, McCabe bantları (10/20/50) ve Halstead hacminden hesaplandı."
        };
    }

    internal static string RiskText(string? level) => level?.ToLowerInvariant() switch
    {
        "critical" => "Kritik",
        "high" => "Yüksek",
        "medium" or "moderate" => "Orta",
        "info" => "Bilgi",
        _ => "Düşük"
    };

    /// <summary>A small tinted label instead of a filled cell, so the colour does not outshout the finding itself.</summary>
    private static void DrawRiskBadge(DevExpress.XtraGrid.Views.Base.RowCellCustomDrawEventArgs e, string? level)
    {
        var color = level?.ToLowerInvariant() switch
        {
            "critical" => Theme.Rose,
            "high" => Theme.Peach,
            "medium" or "moderate" => Theme.Sand,
            _ => Theme.Mint
        };
        e.Appearance.DrawBackground(e.Cache, e.Bounds);
        var badge = new Rectangle(e.Bounds.X + 6, e.Bounds.Y + (e.Bounds.Height - 21) / 2, Math.Min(68, e.Bounds.Width - 10), 21);
        var g = e.Cache.Graphics;
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var path = ModuleCard.RoundedRectangle(badge, 10f))
        using (var fill = new SolidBrush(Theme.Blend(Theme.Surface, color, 0.24f)))
            g.FillPath(fill, path);
        g.SmoothingMode = smoothing;
        TextRenderer.DrawText(g, e.DisplayText, e.Appearance.Font, badge, color,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        e.Handled = true;
    }

    private void ShowSamplesMenu(Control anchor)
    {
        var menu = new ContextMenuStrip();
        foreach (var sample in SampleProject.Find(AppContext.BaseDirectory))
        {
            menu.Items.Add(sample.Name, null, async (_, _) =>
            {
                _cboSourceType.SelectedIndex = 0;
                _txtProjectName.Text = sample.Name;
                _txtSource.Text = sample.Path;
                await RunAnalysisAsync();
            });
        }
        if (menu.Items.Count == 0) menu.Items.Add("Örnek proje klasörü bulunamadı").Enabled = false;
        menu.Show(anchor, new Point(0, anchor.Height));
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
