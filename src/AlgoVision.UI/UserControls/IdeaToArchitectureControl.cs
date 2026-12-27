using AlgoVision.Application.Commands;
using AlgoVision.Application.UseCases;
using AlgoVision.Core.DTOs;
using AlgoVision.Reporting.Services;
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
    private readonly MemoEdit _memoRequirements = new();
    private readonly GridControl _gridOptions = new();
    private readonly GridView _viewOptions = new();
    private readonly MemoEdit _memoOptionDetail = new();
    private readonly MemoEdit _memoUml = new();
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

        var topInput = new PanelControl { Dock = DockStyle.Top, Height = 190, Padding = new Padding(10) };
        topInput.Controls.Add(new LabelControl { Text = "Proje Başlığı:", Location = new Point(12, 14) });
        _txtTitle.SetBounds(115, 10, 420, 26);
        _txtTitle.Text = "Çoklu Kargo Takip ve Rota Platformu";

        topInput.Controls.Add(new LabelControl { Text = "Proje Fikri:", Location = new Point(12, 46) });
        _memoIdea.SetBounds(115, 42, 540, 66);
        _memoIdea.Text = "Birden fazla kargo firmasıyla çalışabilen, gönderi takibi yapan ve yeni firmaların kolayca eklenebildiği bir platform geliştirmek istiyorum.";

        topInput.Controls.Add(new LabelControl { Text = "Ek Bağlam / Kısıt:", Location = new Point(12, 118) });
        _memoClarifications.SetBounds(115, 114, 540, 56);
        _memoClarifications.Properties.NullValuePrompt = "İsteğe bağlı: günlük işlem hacmi, hedef platform (masaüstü/web), gerçek zaman gereksinimleri...";

        var btnAnalyze = new SimpleButton { Text = "Fikri Analiz Et ve Tasarla", Location = new Point(675, 42), Size = new Size(185, 36) };
        btnAnalyze.Click += async (_, _) => await AnalyzeIdeaAsync();

        var btnAskAdvisor = new SimpleButton { Text = "Danışmana Sor", Location = new Point(675, 86), Size = new Size(185, 32) };
        btnAskAdvisor.Click += (_, _) =>
        {
            if (_currentResult != null) _onSendToAdvisor?.Invoke(_currentResult);
        };

        var btnExportHtml = new SimpleButton { Text = "HTML Taslak Aktar", Location = new Point(675, 126), Size = new Size(185, 32) };
        btnExportHtml.Click += (_, _) => ExportHtml();

        var btnHistory = new SimpleButton { Text = "Geçmiş", Location = new Point(870, 42), Size = new Size(110, 36) };
        btnHistory.Click += async (_, _) => await OpenHistoryAsync();

        topInput.Controls.AddRange(new Control[] { _txtTitle, _memoIdea, _memoClarifications, btnAnalyze, btnAskAdvisor, btnExportHtml, btnHistory });

        var tabs = new XtraTabControl { Dock = DockStyle.Fill };

        var tabReq = new XtraTabPage { Text = "Gereksinimler ve Belirsizlikler" };
        _memoRequirements.Dock = DockStyle.Fill;
        _memoRequirements.Properties.ReadOnly = true;
        _memoRequirements.Font = new Font("Segoe UI", 9.5f);
        tabReq.Controls.Add(_memoRequirements);

        var tabOptions = new XtraTabPage { Text = "Teknik Tasarım Seçenekleri" };
        var splitOpt = new SplitContainerControl { Dock = DockStyle.Fill, Horizontal = false, SplitterPosition = 170 };
        _gridOptions.Dock = DockStyle.Fill;
        _gridOptions.MainView = _viewOptions;
        _viewOptions.OptionsBehavior.Editable = false;
        _viewOptions.FocusedRowChanged += (_, _) => RenderSelectedOption();
        _memoOptionDetail.Dock = DockStyle.Fill;
        _memoOptionDetail.Properties.ReadOnly = true;
        _memoOptionDetail.Font = new Font("Segoe UI", 9.5f);
        splitOpt.Panel1.Controls.Add(_gridOptions);
        splitOpt.Panel2.Controls.Add(_memoOptionDetail);
        tabOptions.Controls.Add(splitOpt);

        var tabUml = new XtraTabPage { Text = "UML Diyagramları (Mermaid)" };
        _memoUml.Dock = DockStyle.Fill;
        _memoUml.Properties.ReadOnly = true;
        _memoUml.Font = new Font("Consolas", 9.5f);
        tabUml.Controls.Add(_memoUml);

        tabs.TabPages.AddRange(new[] { tabReq, tabOptions, tabUml });

        Controls.Add(tabs);
        Controls.Add(topInput);
    }

    private async Task AnalyzeIdeaAsync()
    {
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
    }

    private void ShowResult(IdeaAnalysisResultDto result)
    {
        _currentResult = result;
        _memoRequirements.Text =
            "=== Fonksiyonel Gereksinimler ===\r\n" + string.Join("\r\n", result.FunctionalRequirements) +
            "\r\n\r\n=== Fonksiyonel Olmayan Gereksinimler ===\r\n" + string.Join("\r\n", result.NonFunctionalRequirements) +
            "\r\n\r\n=== Belirsizlikler & Açıklayıcı Sorular ===\r\n" + string.Join("\r\n", result.AmbiguitiesAndQuestions);

        _gridOptions.DataSource = result.Options;
        _viewOptions.PopulateColumns();
        foreach (var colName in new[] { "UmlClassMermaid", "UmlSequenceMermaid", "UmlComponentMermaid", "RecommendedAlgorithms", "RecommendedDataStructures", "RecommendedPatterns", "ApiDrafts", "Pros", "Cons", "Assumptions", "Risks", "RoadmapSteps" })
        {
            if (_viewOptions.Columns[colName] != null) _viewOptions.Columns[colName].Visible = false;
        }
        RenderSelectedOption();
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

        _memoOptionDetail.Text =
            $"{opt.OptionName} (Güven: {opt.Confidence})\r\n{opt.Summary}\r\n\r\n" +
            $"Algoritmalar:\r\n- {string.Join("\r\n- ", opt.RecommendedAlgorithms)}\r\n\r\n" +
            $"Veri Yapıları:\r\n- {string.Join("\r\n- ", opt.RecommendedDataStructures)}\r\n\r\n" +
            $"Tasarım Desenleri & Gerekçe:\r\n- {string.Join("\r\n- ", opt.RecommendedPatterns)}\r\nNot: {opt.PatternJustification}\r\n\r\n" +
            $"API Taslağı:\r\n- {string.Join("\r\n- ", opt.ApiDrafts)}\r\n\r\n" +
            $"Veri Modeli: {opt.DataModelSummary}\r\n\r\n" +
            $"Artılar: {string.Join(" | ", opt.Pros)}\r\n" +
            $"Eksiler: {string.Join(" | ", opt.Cons)}\r\n" +
            $"Varsayımlar: {string.Join(" | ", opt.Assumptions)}\r\n" +
            $"Riskler: {string.Join(" | ", opt.Risks)}\r\n" +
            $"Yol Haritası: {string.Join(" -> ", opt.RoadmapSteps)}";

        _memoUml.Text =
            $"--- Class Diagram (Mermaid) ---\r\n{opt.UmlClassMermaid}\r\n\r\n" +
            $"--- Sequence Diagram (Mermaid) ---\r\n{opt.UmlSequenceMermaid}\r\n\r\n" +
            $"--- Component Diagram (Mermaid) ---\r\n{opt.UmlComponentMermaid}";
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
