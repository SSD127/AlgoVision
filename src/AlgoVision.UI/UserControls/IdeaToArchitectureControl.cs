using AlgoVision.Application.Commands;
using AlgoVision.Application.UseCases;
using AlgoVision.Core.DTOs;
using AlgoVision.Reporting.Services;
using AlgoVision.UI.Components;
using AlgoVision.UI.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI.UserControls;

public class IdeaToArchitectureControl : XtraUserControl
{
    private readonly IServiceProvider _services;
    private readonly UserDto _currentUser;
    private readonly Action<IdeaAnalysisResultDto>? _onSendToAdvisor;

    private readonly TextEdit _txtTitle = new();
    private readonly MemoEdit _memoIdea = new();
    private readonly MemoEdit _memoClarifications = new();
    private readonly ChatView _requirements = new() { Dock = DockStyle.Fill };
    private readonly GridControl _gridOptions = new();
    private readonly GridView _viewOptions = new();
    private readonly ChatView _optionDetail = new() { Dock = DockStyle.Fill };
    private readonly UmlDiagramView _diagram = new() { Dock = DockStyle.Fill };
    private readonly MemoEdit _memoUml = new();
    private readonly RadioGroup _umlKind = new();
    private readonly CheckButton _btnUmlCode = new() { Text = "Mermaid kodu", Location = new Point(410, 9), Size = new Size(130, 32) };
    private readonly SimpleButton _btnAnalyze = new() { Text = "Fikri Analiz Et", Location = new Point(740, 14), Size = new Size(170, 36) };
    private IdeaAnalysisResultDto? _currentResult;

    public IdeaToArchitectureControl(IServiceProvider services, UserDto currentUser, Action<IdeaAnalysisResultDto>? onSendToAdvisor = null)
    {
        _services = services;
        _currentUser = currentUser;
        _onSendToAdvisor = onSendToAdvisor;
        InitializeUI();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;

        var topInput = new PanelControl { Dock = DockStyle.Top, Height = 196, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        topInput.Controls.Add(new LabelControl { Text = "Proje başlığı", Location = new Point(22, 20) });
        _txtTitle.SetBounds(130, 14, 590, 28);
        _txtTitle.Text = "Çoklu Kargo Takip ve Rota Platformu";

        topInput.Controls.Add(new LabelControl { Text = "Proje fikri", Location = new Point(22, 58) });
        _memoIdea.SetBounds(130, 52, 590, 66);
        _memoIdea.Text = "Birden fazla kargo firmasıyla çalışabilen, gönderi takibi yapan ve yeni firmaların kolayca eklenebildiği bir platform geliştirmek istiyorum.";

        topInput.Controls.Add(new LabelControl { Text = "Ek bağlam", Location = new Point(22, 134) });
        _memoClarifications.SetBounds(130, 128, 590, 54);
        _memoClarifications.Properties.NullValuePrompt = "İsteğe bağlı: günlük işlem hacmi, hedef platform (masaüstü/web), gerçek zaman gereksinimleri...";

        _btnAnalyze.AsPrimary(Glyph.Idea);
        _btnAnalyze.Click += async (_, _) => await AnalyzeIdeaAsync();

        var btnAskAdvisor = new SimpleButton { Text = "Danışmana Sor", Location = new Point(740, 58), Size = new Size(170, 32) }.WithIcon(Glyph.Chat);
        btnAskAdvisor.Click += (_, _) =>
        {
            if (_currentResult != null) _onSendToAdvisor?.Invoke(_currentResult);
        };

        var btnExportHtml = new SimpleButton { Text = "HTML Aktar", Location = new Point(740, 98), Size = new Size(170, 32) }.WithIcon(Glyph.Save);
        btnExportHtml.Click += (_, _) => ExportHtml();

        var btnHistory = new SimpleButton { Text = "Geçmiş", Location = new Point(740, 138), Size = new Size(170, 32) }.WithIcon(Glyph.History);
        btnHistory.Click += async (_, _) => await OpenHistoryAsync();

        topInput.Controls.AddRange(new Control[] { _txtTitle, _memoIdea, _memoClarifications, _btnAnalyze, btnAskAdvisor, btnExportHtml, btnHistory });

        var tabs = new XtraTabControl { Dock = DockStyle.Fill };

        var tabReq = new XtraTabPage { Text = "Gereksinimler ve Belirsizlikler" };
        _requirements.Reset("Fikrinizi yazıp \"Fikri Analiz Et\" düğmesine basın.");
        tabReq.Controls.Add(_requirements);

        var tabOptions = new XtraTabPage { Text = "Teknik Tasarım Seçenekleri" };
        var splitOpt = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 170 };
        _gridOptions.Dock = DockStyle.Fill;
        _gridOptions.MainView = _viewOptions;
        _viewOptions.OptionsBehavior.Editable = false;
        _viewOptions.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(DesignOptionDto.Confidence)) e.DisplayText = RepositoryIntelligenceControl.RiskText(e.Value?.ToString());
        };
        _viewOptions.FocusedRowChanged += (_, _) => RenderSelectedOption();
        splitOpt.Panel1.Controls.Add(_gridOptions);
        splitOpt.Panel2.Controls.Add(_optionDetail);
        tabOptions.Controls.Add(splitOpt);

        var tabUml = new XtraTabPage { Text = "UML Diyagramları" };
        _memoUml.Dock = DockStyle.Fill;
        _memoUml.Properties.ReadOnly = true;
        _memoUml.Font = new Font("Consolas", 9.5f);
        var umlBar = new PanelControl { Dock = DockStyle.Top, Height = 50, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _umlKind.SetBounds(16, 9, 380, 32);
        _umlKind.Properties.Columns = 3;
        _umlKind.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        foreach (var kind in new[] { "Sınıf", "Sıralama", "Bileşen" })
            _umlKind.Properties.Items.Add(new DevExpress.XtraEditors.Controls.RadioGroupItem(kind, kind));
        _umlKind.SelectedIndex = 0;
        _umlKind.SelectedIndexChanged += (_, _) => RenderUml();
        _btnUmlCode.CheckedChanged += (_, _) => RenderUml();
        umlBar.Controls.AddRange(new Control[] { _umlKind, _btnUmlCode });
        tabUml.Controls.Add(_diagram);
        tabUml.Controls.Add(_memoUml);
        tabUml.Controls.Add(umlBar);

        tabs.TabPages.AddRange(new[] { tabReq, tabOptions, tabUml });

        Controls.Add(tabs);
        Controls.Add(topInput);
    }

    private async Task AnalyzeIdeaAsync()
    {
        _btnAnalyze.Enabled = false;
        _btnAnalyze.Text = "Çözümleniyor...";
        try
        {
            using var scope = _services.CreateScope();
            var useCase = scope.ServiceProvider.GetRequiredService<IdeaToArchitectureUseCase>();
            var (result, _) = await useCase.ExecuteAsync(new AnalyzeIdeaCommand(
                _currentUser.Id,
                _txtTitle.Text,
                _memoIdea.Text,
                _memoClarifications.Text));

            ShowResult(result);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Idea-to-Architecture", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            _btnAnalyze.Text = "Fikri Analiz Et";
            _btnAnalyze.Enabled = true;
        }
    }

    private void ShowResult(IdeaAnalysisResultDto result)
    {
        _currentResult = result;
        _requirements.ShowMarkdown(
            Section("Fonksiyonel gereksinimler", result.FunctionalRequirements) +
            Section("Fonksiyonel olmayan gereksinimler", result.NonFunctionalRequirements) +
            Section("Belirsizlikler ve açıklayıcı sorular", result.AmbiguitiesAndQuestions));

        _gridOptions.DataSource = result.Options;
        _viewOptions.ShowColumns(
            (nameof(DesignOptionDto.OptionName), "Seçenek", 300),
            (nameof(DesignOptionDto.ArchitectureStyle), "Mimari", 130),
            (nameof(DesignOptionDto.Summary), "Özet", 560),
            (nameof(DesignOptionDto.Confidence), "Güven", 70));
        RenderSelectedOption();
    }

    private static string Section(string title, IEnumerable<string> items)
    {
        var lines = items.Where(i => !string.IsNullOrWhiteSpace(i)).Select(i => "- " + ChatView.Escape(i.ReplaceLineEndings(" "))).ToList();
        return lines.Count == 0 ? string.Empty : $"#### {title}\n\n{string.Join("\n", lines)}\n\n";
    }

    private async Task OpenHistoryAsync()
    {
        using var dlg = new HistoryForm("Fikir Analizi Geçmişi",
            async () =>
            {
                using var scope = _services.CreateScope();
                var list = await scope.ServiceProvider.GetRequiredService<IdeaToArchitectureUseCase>().GetHistoryAsync(_currentUser.Id);
                return list.Select(i => new HistoryRow(i.Id, i.Title, i.ProblemStatement, HistoryRow.ToLocal(i.CreatedAt))).ToList();
            },
            async id =>
            {
                using var scope = _services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<IdeaToArchitectureUseCase>().DeleteAsync(_currentUser.Id, id);
            });
        if (dlg.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            using var scope = _services.CreateScope();
            var result = await scope.ServiceProvider.GetRequiredService<IdeaToArchitectureUseCase>().OpenAsync(_currentUser.Id, dlg.SelectedId);
            _txtTitle.Text = result.Title;
            _memoIdea.Text = result.ProblemStatement;
            _memoClarifications.Text = string.Empty;
            ShowResult(result);
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Fikir Analizi Geçmişi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RenderSelectedOption()
    {
        if (_viewOptions.GetFocusedRow() is not DesignOptionDto opt) return;

        _optionDetail.ShowMarkdown(
            $"### {ChatView.Escape(opt.OptionName)}\n\n{ChatView.Escape(opt.Summary)}\n\n" +
            Section("Algoritmalar", opt.RecommendedAlgorithms) +
            Section("Veri yapıları", opt.RecommendedDataStructures) +
            Section("Tasarım desenleri", opt.RecommendedPatterns) +
            Section("Desen gerekçesi", new[] { opt.PatternJustification }) +
            Section("API taslağı", opt.ApiDrafts) +
            Section("Veri modeli", new[] { opt.DataModelSummary }) +
            Section("Artılar", opt.Pros) +
            Section("Eksiler", opt.Cons) +
            Section("Varsayımlar", opt.Assumptions) +
            Section("Riskler", opt.Risks) +
            Section("Yol haritası", opt.RoadmapSteps));

        RenderUml();
    }

    private void RenderUml()
    {
        if (_viewOptions.GetFocusedRow() is not DesignOptionDto opt) return;
        var mermaid = _umlKind.SelectedIndex switch
        {
            1 => opt.UmlSequenceMermaid,
            2 => opt.UmlComponentMermaid,
            _ => opt.UmlClassMermaid
        };
        _memoUml.Text = mermaid.ReplaceLineEndings("\r\n");
        // The source is also the fallback for a diagram that cannot be drawn.
        var drawn = _diagram.Show(mermaid) && !_btnUmlCode.Checked;
        _diagram.Visible = drawn;
        _memoUml.Visible = !drawn;
    }

    private void ExportHtml()
    {
        if (_currentResult == null)
        {
            XtraMessageBox.Show("Önce fikir analizi çalıştırın.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var sfd = new SaveFileDialog { Filter = "HTML Dosyası|*.html", FileName = $"IdeaDesign_{DateTime.Now:yyyyMMdd_HHmm}.html" };
        if (sfd.ShowDialog() != DialogResult.OK) return;
        var reporting = _services.GetRequiredService<ReportingService>();
        System.IO.File.WriteAllBytes(sfd.FileName, reporting.ExportIdeaHtml(_currentResult));
        XtraMessageBox.Show("Taslak HTML olarak kaydedildi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
