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
using DevExpress.XtraGrid.Columns;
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
    private readonly GridControl _gridFunctions = new();
    private readonly GridView _viewFunctions = new();
    private readonly DiagramControl _diagram = new();
    private readonly LabelControl _lblGraph = new();
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly XtraTabPage _tabFunctions = new() { Text = "Riskli Fonksiyonlar" };
    private readonly SimpleButton _btnAnalyze = new() { Text = "Analiz Başlat", Location = new Point(710, 10), Size = new Size(135, 32) };
    private readonly List<(DiagramConnector Connector, string Source, string Target, Color Color)> _connectors = new();

    private static readonly Color EdgeColor = Color.FromArgb(109, 40, 217);
    private static readonly Color CycleColor = Color.FromArgb(220, 38, 38);
    private static readonly Color FadedColor = Color.FromArgb(214, 219, 228);
    private static readonly Dictionary<string, Color> LayerColors = new()
    {
        ["Presentation"] = Color.FromArgb(30, 64, 175),
        ["Application"] = Color.FromArgb(91, 33, 182),
        ["Business"] = Color.FromArgb(21, 94, 117),
        ["Engine"] = Color.FromArgb(19, 78, 74),
        ["Algorithms"] = Color.FromArgb(63, 98, 18),
        ["AI"] = Color.FromArgb(134, 25, 143),
        ["DataAccess"] = Color.FromArgb(146, 64, 14),
        ["Core"] = Color.FromArgb(51, 65, 85)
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

        var top = new PanelControl { Dock = DockStyle.Top, Height = 112, Padding = new Padding(10) };

        _cboSourceType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboSourceType.Properties.Items.AddRange(new object[] { "Yerel Klasör", "ZIP Arşivi", "Public GitHub URL" });
        _cboSourceType.SelectedIndex = 0;
        _cboSourceType.SetBounds(115, 10, 160, 26);

        _txtProjectName.SetBounds(375, 10, 230, 26);
        _txtProjectName.Text = "AlgoVision Öz-Analiz";

        _txtSource.SetBounds(115, 44, 490, 26);
        _txtSource.Text = SampleProject.Find(AppContext.BaseDirectory).FirstOrDefault()?.Path ?? string.Empty;

        var btnBrowse = new SimpleButton { Text = "Gözat...", Location = new Point(615, 43), Size = new Size(85, 28) };
        btnBrowse.Click += (_, _) => BrowseSource();

        var btnSamples = new SimpleButton { Text = "Örnekler ▾", Location = new Point(615, 9), Size = new Size(85, 28) };
        btnSamples.Click += (_, _) => ShowSamplesMenu(btnSamples);

        _btnAnalyze.Click += async (_, _) => await RunAnalysisAsync();

        var btnAskFinding = new SimpleButton { Text = "✨ AI ile Açıkla", Location = new Point(710, 48), Size = new Size(165, 28) };
        btnAskFinding.Click += (_, _) =>
        {
            if (SelectedForAdvisor() is { } finding) _onAskAdvisorForFinding?.Invoke(finding);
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
            btnBrowse, btnSamples, _btnAnalyze, btnAskFinding, btnPdf, btnCsv, btnHtml, btnHistory, _lblSummary
        });

        var tabFindings = new XtraTabPage { Text = "Kanıtlı Bulgular" };
        var splitFindings = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 260 };
        _gridFindings.Dock = DockStyle.Fill;
        _gridFindings.MainView = _viewFindings;
        _viewFindings.OptionsBehavior.Editable = false;
        _viewFindings.OptionsView.ShowGroupPanel = false;
        _viewFindings.RowCellStyle += (_, e) =>
        {
            if (_viewFindings.GetRow(e.RowHandle) is FindingDto f) PaintRisk(e, nameof(FindingDto.Severity), f.Severity.ToString());
        };
        _viewFindings.FocusedRowChanged += (_, _) => ShowFindingDetail();
        _memoFindingDetail.Dock = DockStyle.Fill;
        _memoFindingDetail.Properties.ReadOnly = true;
        _memoFindingDetail.Font = new Font("Segoe UI", 9.5f);
        splitFindings.Panel1.Controls.Add(_gridFindings);
        splitFindings.Panel2.Controls.Add(_memoFindingDetail);
        tabFindings.Controls.Add(splitFindings);

        _gridFunctions.Dock = DockStyle.Fill;
        _gridFunctions.MainView = _viewFunctions;
        _viewFunctions.OptionsBehavior.Editable = false;
        _viewFunctions.OptionsView.ShowGroupPanel = false;
        _viewFunctions.RowCellStyle += (_, e) =>
        {
            if (_viewFunctions.GetRow(e.RowHandle) is FunctionHotspotModel f) PaintRisk(e, nameof(FunctionHotspotModel.RiskLevel), f.RiskLevel);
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

        _lblSummary.Text =
            $"Motor: {analysis.EngineVersion} | Kalite Skoru: {analysis.Metrics.QualityScore}/100 | " +
            $"Dosya: {analysis.Metrics.TotalFiles} | Satır: {analysis.Metrics.TotalLines} | " +
            $"Ort. McCabe: {analysis.Metrics.AverageCyclomaticComplexity} | Bulgu: {findings.Count} | " +
            $"Döngü: {analysis.DependencyGraph.Cycles.Count}";
        _lblSummary.ToolTip = string.Join("\n", analysis.Warnings.Prepend(
            "Kalite skoru = 100 − (1000 satır başına, önem ve tespit güveniyle ağırlıklı bulgu puanı)."));

        _gridFindings.DataSource = _lastFindings;
        ShowColumns(_viewFindings,
            (nameof(FindingDto.FindingId), "No", 60),
            (nameof(FindingDto.Severity), "Önem", 70),
            (nameof(FindingDto.Title), "Bulgu", 300),
            (nameof(FindingDto.FormattedLocation), "Konum", 380),
            (nameof(FindingDto.Category), "Kategori", 90),
            (nameof(FindingDto.Confidence), "Güven", 60));

        _gridFunctions.DataSource = analysis.Metrics.HotspotFunctions;
        ShowColumns(_viewFunctions,
            (nameof(FunctionHotspotModel.RiskLevel), "Risk", 65),
            (nameof(FunctionHotspotModel.Function), "Fonksiyon", 270),
            (nameof(FunctionHotspotModel.CyclomaticComplexity), "McCabe", 65),
            (nameof(FunctionHotspotModel.HalsteadVolume), "Halstead Hacmi", 95),
            (nameof(FunctionHotspotModel.NestingDepth), "İç İçe", 55),
            (nameof(FunctionHotspotModel.ParameterCount), "Parametre", 70),
            (nameof(FunctionHotspotModel.LineCount), "Satır", 55),
            (nameof(FunctionHotspotModel.FilePath), "Dosya", 300),
            (nameof(FunctionHotspotModel.StartLine), "Başlangıç", 65));

        _gridInventory.DataSource = analysis.LanguageInventory;
        ShowColumns(_viewInventory,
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
        _memoFindingDetail.Text =
            $"[{f.FindingId}] {f.Title} (Kural: {f.RuleId})\r\n" +
            $"Kategori: {f.Category}  |  Önem (Severity): {f.Severity}  |  Tespit Güveni (Confidence): {f.Confidence} ({f.ConfidenceScore:P0})\r\n" +
            $"Konum: {f.FormattedLocation}\r\n" +
            $"Kanıt: {f.Evidence}\r\n\r\n" +
            $"Açıklama: {f.Description}\r\n" +
            $"Öneri: {f.Recommendation}\r\n" +
            $"Trade-off: {f.Tradeoffs}";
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
            shape.Appearance.BackColor = LayerColors.GetValueOrDefault(node.Layer, Color.FromArgb(71, 85, 105));
            shape.Appearance.ForeColor = Color.White;
            shape.Appearance.BorderColor = Color.FromArgb(148, 163, 184);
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

        var layers = graph.Nodes.Select(n => n.Layer).Distinct().Where(l => l != "Module").ToList();
        _lblGraph.Text = $"{graph.Nodes.Count} modül, {graph.Edges.Count} bağımlılık, {graph.Cycles.Count} döngü" +
                         (graph.Cycles.Count > 0 ? " (kırmızı)" : "") +
                         $"  |  Oklar, kullanılan modülü gösterir. Bir kutuya tıklayınca yalnızca onun bağları vurgulanır." +
                         (layers.Count > 0 ? $"  |  Katmanlar: {string.Join(", ", layers)}" : "");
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

    private static string RiskText(string level) => level switch
    {
        "critical" => "Kritik",
        "high" => "Yüksek",
        "moderate" => "Orta",
        _ => "Düşük"
    };

    private static void ShowColumns(GridView view, params (string Field, string Caption, int Width)[] columns)
    {
        view.PopulateColumns();
        foreach (GridColumn column in view.Columns) column.Visible = false;
        for (int i = 0; i < columns.Length; i++)
        {
            var column = view.Columns[columns[i].Field];
            column.Caption = columns[i].Caption;
            column.Width = columns[i].Width;
            column.VisibleIndex = i;
        }
    }

    private static void PaintRisk(RowCellStyleEventArgs e, string field, string level)
    {
        if (e.Column.FieldName != field) return;
        e.Appearance.BackColor = level.ToLowerInvariant() switch
        {
            "critical" => Color.FromArgb(153, 27, 27),
            "high" => Color.FromArgb(194, 65, 12),
            "medium" or "moderate" => Color.FromArgb(161, 98, 7),
            _ => Color.FromArgb(22, 101, 52)
        };
        e.Appearance.ForeColor = Color.White;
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
