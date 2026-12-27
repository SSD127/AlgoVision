using AlgoVision.Application.Commands;
using AlgoVision.Application.UseCases;
using AlgoVision.Business.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.Core.Enums;
using AlgoVision.UI.Forms;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;

namespace AlgoVision.UI.UserControls;

public class EngineeringAdvisorControl : XtraUserControl
{
    private readonly IServiceProvider _services;
    private readonly UserDto _currentUser;
    private readonly ComboBoxEdit _cboContext = new();
    private readonly ComboBoxEdit _cboAlgo = new();
    private readonly MemoEdit _memoChat = new();
    private readonly MemoEdit _memoPrompt = new();

    private int? _conversationId;
    private FindingDto? _activeFinding;
    private IdeaAnalysisResultDto? _activeIdea;

    public EngineeringAdvisorControl(IServiceProvider services, UserDto currentUser)
    {
        _services = services;
        _currentUser = currentUser;
        InitializeUI();
        Load += async (_, _) =>
        {
            // Opened from a finding or an idea: keep that context instead of the last conversation.
            if (_activeFinding == null && _activeIdea == null) await LoadLatestConversationAsync();
        };
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;

        var topBar = new PanelControl { Dock = DockStyle.Top, Height = 56, Padding = new Padding(10) };

        _cboContext.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboContext.Properties.Items.AddRange(Enum.GetValues<AdvisorContextType>().Cast<object>().ToArray());
        _cboContext.SelectedItem = AdvisorContextType.Algorithm;
        _cboContext.SetBounds(85, 13, 145, 26);

        _cboAlgo.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cboAlgo.Properties.Items.AddRange(new object[]
        {
            "Bubble Sort", "Selection Sort", "Insertion Sort", "Merge Sort", "Quick Sort", "Heap Sort",
            "Linear Search", "Binary Search", "Binary Search Tree (BST)", "BST Search", "BST Delete", "BFS", "DFS", "Dijkstra", "Bellman-Ford", "Floyd-Warshall", "Prim", "Kruskal"
        });
        _cboAlgo.SelectedIndex = 0;
        _cboAlgo.SetBounds(240, 13, 170, 26);

        var btnExplain = new SimpleButton { Text = "Algoritma Açıkla", Location = new Point(422, 12), Size = new Size(125, 28) };
        var btnBigO = new SimpleButton { Text = "Big O / Ω / Θ", Location = new Point(555, 12), Size = new Size(110, 28) };
        var btnQuiz = new SimpleButton { Text = "Mini Quiz", Location = new Point(673, 12), Size = new Size(90, 28) };
        var btnNew = new SimpleButton { Text = "+ Yeni Sohbet", Location = new Point(772, 12), Size = new Size(105, 28) };
        var btnHistory = new SimpleButton { Text = "Geçmiş", Location = new Point(885, 12), Size = new Size(85, 28) };

        btnExplain.Click += async (_, _) => await SendQuickAsync($"'{_cboAlgo.Text}' algoritmasının çalışma mantığını ve sözde kodunu açıkla.");
        btnBigO.Click += async (_, _) => await SendQuickAsync($"'{_cboAlgo.Text}' algoritmasının Best, Average ve Worst karmaşıklıklarını açıkla.");
        btnQuiz.Click += async (_, _) => await SendQuickAsync($"'{_cboAlgo.Text}' algoritması hakkında 3 soruluk mini quiz hazırla.");
        btnNew.Click += (_, _) => StartNewConversation();
        btnHistory.Click += async (_, _) => await OpenHistoryAsync();

        topBar.Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Bağlam:", Location = new Point(14, 17) }, _cboContext,
            _cboAlgo, btnExplain, btnBigO, btnQuiz, btnNew, btnHistory
        });

        var bottom = new PanelControl { Dock = DockStyle.Bottom, Height = 82, Padding = new Padding(10) };
        _memoPrompt.SetBounds(12, 10, 740, 60);
        _memoPrompt.Properties.NullValuePrompt = "Algoritma, mimari seçenek veya analiz bulgusu hakkında teknik soru sorun...";
        var btnSend = new SimpleButton { Text = "Gönder ➤", Location = new Point(764, 16), Size = new Size(120, 44) };
        btnSend.Click += async (_, _) => await SendFromBoxAsync();
        bottom.Controls.AddRange(new Control[] { _memoPrompt, btnSend });

        _memoChat.Dock = DockStyle.Fill;
        _memoChat.Properties.ReadOnly = true;
        _memoChat.Font = new Font("Segoe UI", 10f);

        Controls.Add(_memoChat);
        Controls.Add(bottom);
        Controls.Add(topBar);
    }

    /// <summary>Opens a new conversation about the finding and asks for an explanation right away.</summary>
    public Task ExplainFindingAsync(FindingDto finding)
    {
        StartNewConversation();
        _activeFinding = finding;
        _activeIdea = null;
        _cboContext.SelectedItem = AdvisorContextType.RepositoryFinding;
        return SendQuickAsync($"'{finding.Title}' ({finding.FormattedLocation}) bulgusunu açıkla, refactoring seçenekleri ve birim test senaryosu öner.");
    }

    public void LoadIdeaContext(IdeaAnalysisResultDto idea)
    {
        StartNewConversation();
        _activeIdea = idea;
        _cboContext.SelectedItem = AdvisorContextType.IdeaSession;
        _memoPrompt.Text = $"'{idea.Title}' projesi için üretilen mimari seçeneklerin artı/eksilerini karşılaştır.";
    }

    private async Task LoadLatestConversationAsync()
    {
        using var scope = _services.CreateScope();
        var convSvc = scope.ServiceProvider.GetRequiredService<ConversationService>();
        var list = await convSvc.GetUserConversationsAsync(_currentUser.Id);
        if (list.Count == 0)
        {
            _memoChat.Text = "AlgoVision Etkileşimli Teknik Danışman hazır.\r\nAlgoritma soruları, fikir analizi veya kod bulguları hakkında soru sorabilirsiniz.\r\n\r\n";
            return;
        }

        await OpenConversationAsync(list[0].Id);
    }

    private void StartNewConversation()
    {
        _conversationId = null;
        _memoChat.Text = "Yeni teknik danışman oturumu başlatıldı.\r\n\r\n";
    }

    private async Task OpenConversationAsync(int conversationId)
    {
        using var scope = _services.CreateScope();
        var full = await scope.ServiceProvider.GetRequiredService<ConversationService>().GetConversationWithMessagesAsync(conversationId);
        if (full == null) return;
        _conversationId = full.Id;
        // The finding or idea held in memory belongs to another conversation and must not be sent as evidence here.
        _activeFinding = null;
        _activeIdea = null;
        _cboContext.SelectedItem = full.ContextType;
        _memoChat.Text = string.Concat(full.Messages.Select(m => $"[{(m.Role == "user" ? "Siz" : "Danışman")}]\r\n{m.Content.ReplaceLineEndings("\r\n")}\r\n\r\n"));
    }

    private async Task OpenHistoryAsync()
    {
        using var dlg = new HistoryForm("AI Sohbet Geçmişi",
            async () =>
            {
                using var scope = _services.CreateScope();
                var list = await scope.ServiceProvider.GetRequiredService<ConversationService>().GetUserConversationsAsync(_currentUser.Id);
                return list.Select(c => new HistoryRow(c.Id, c.Title, c.ContextType.ToString(), HistoryRow.ToLocal(c.CreatedAt))).ToList();
            },
            async id =>
            {
                using var scope = _services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ConversationService>().DeleteConversationAsync(_currentUser.Id, id);
            });

        var open = dlg.ShowDialog(this) == DialogResult.OK;
        if (_conversationId is { } current && dlg.DeletedIds.Contains(current)) StartNewConversation();
        if (open) await OpenConversationAsync(dlg.SelectedId);
    }

    private async Task SendFromBoxAsync()
    {
        var text = _memoPrompt.Text.Trim();
        if (string.IsNullOrWhiteSpace(text)) return;
        _memoPrompt.Text = string.Empty;
        await SendQuickAsync(text);
    }

    private async Task SendQuickAsync(string prompt)
    {
        var ctx = _cboContext.SelectedItem is AdvisorContextType c ? c : AdvisorContextType.General;
        AppendChat("Siz", prompt);

        try
        {
            using var scope = _services.CreateScope();
            var useCase = scope.ServiceProvider.GetRequiredService<EngineeringAdvisorUseCase>();
            var (convId, response) = await useCase.AskAsync(new AskAdvisorCommand(
                _currentUser.Id,
                _conversationId,
                prompt,
                ctx,
                _cboAlgo.Text,
                null,
                null,
                _activeFinding,
                _activeIdea));

            _conversationId = convId;
            AppendChat($"Danışman ({response.ProviderName})", response.Content);
        }
        catch (Exception ex)
        {
            AppendChat("Hata", ex.Message);
        }
    }

    private void AppendChat(string speaker, string message)
    {
        _memoChat.Text += $"[{speaker}]\r\n{message.ReplaceLineEndings("\r\n")}\r\n\r\n";
        _memoChat.SelectionStart = _memoChat.Text.Length;
        _memoChat.ScrollToCaret();
    }
}
