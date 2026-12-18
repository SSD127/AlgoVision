using AlgoVision.AI.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;
using AlgoVision.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlgoVision.UI.UserControls;

public class AIAssistantControl : UserControl
{
    private readonly UserDto _currentUser;
    private int? _conversationId;
    private readonly AIService _aiService = new();
    private RichTextBox _rtbChat = null!;
    private TextBox _txtPrompt = null!;
    private Button _btnSend = null!;
    private ComboBox _cboSelectedAlgo = null!;

    public AIAssistantControl(UserDto currentUser)
    {
        _currentUser = currentUser;
        InitializeUI();
        LoadLatestConversationAsync();
    }

    private void InitializeUI()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(30, 30, 46);

        // Top Action Bar
        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 70,
            BackColor = Color.FromArgb(37, 37, 56),
            Padding = new Padding(12)
        };

        var lblAlgo = new Label { Text = "Konu Algoritma:", ForeColor = Color.White, Location = new Point(12, 14), AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _cboSelectedAlgo = new ComboBox
        {
            Location = new Point(120, 10),
            Width = 170,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9.5f)
        };
        _cboSelectedAlgo.Items.AddRange(new object[]
        {
            "Bubble Sort",
            "Selection Sort",
            "Insertion Sort",
            "Merge Sort",
            "Quick Sort",
            "Heap Sort",
            "Linear Search",
            "Binary Search",
            "Binary Search Tree",
            "BFS (Breadth-First Search)",
            "DFS (Depth-First Search)",
            "Dijkstra",
            "Bellman-Ford",
            "Floyd-Warshall",
            "Prim (MST)",
            "Kruskal (MST)"
        });
        _cboSelectedAlgo.SelectedIndex = 0;

        var btnExplain = CreateQuickButton("📖 Çalışma Mantığı", 305, 9, 135, Color.FromArgb(108, 92, 231));
        btnExplain.Click += async (s, e) => await ExplainSelectedAlgorithm();

        var btnComplexity = CreateQuickButton("⏱ Karmaşıklık Analizi", 448, 9, 150, Color.FromArgb(52, 152, 219));
        btnComplexity.Click += async (s, e) => await ExplainComplexity();

        var btnQuiz = CreateQuickButton("🎯 Mini Quiz", 606, 9, 110, Color.FromArgb(46, 204, 113));
        btnQuiz.Click += async (s, e) => await GenerateQuiz();
        var btnNewChat = CreateQuickButton("＋ Yeni Sohbet", 724, 9, 115, Color.FromArgb(70, 80, 100));
        btnNewChat.Click += async (_, _) => await StartNewConversationAsync();
        var btnHistory = CreateQuickButton("Geçmiş", 846, 9, 90, Color.FromArgb(70, 80, 100));

        btnHistory.Click += async (_, _) => await ChooseConversationAsync();
        topBar.Controls.AddRange(new Control[] { lblAlgo, _cboSelectedAlgo, btnExplain, btnComplexity, btnQuiz, btnNewChat, btnHistory });

        // Bottom Input Panel
        var bottomPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 65,
            BackColor = Color.FromArgb(37, 37, 56),
            Padding = new Padding(12)
        };

        _txtPrompt = new TextBox
        {
            Location = new Point(12, 16),
            Width = 720,
            Font = new Font("Segoe UI", 10.5f),
            PlaceholderText = "AlgoVision AI Asistanına soru sorun (örneğin: Quick Sort neden en kötü durumda O(n²) olur?)..."
        };
        _txtPrompt.KeyDown += async (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await SendUserPrompt();
            }
        };

        _btnSend = new Button
        {
            Text = "Gönder ➤",
            Location = new Point(745, 14),
            Size = new Size(110, 33),
            BackColor = Color.FromArgb(108, 92, 231),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnSend.FlatAppearance.BorderSize = 0;
        _btnSend.Click += async (s, e) => await SendUserPrompt();

        bottomPanel.Controls.Add(_txtPrompt);
        bottomPanel.Controls.Add(_btnSend);

        // Center Chat History
        _rtbChat = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(24, 24, 37),
            ForeColor = Color.FromArgb(230, 230, 245),
            Font = new Font("Segoe UI", 10.5f),
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            Padding = new Padding(15)
        };

        AppendSystemMessage("👋 Merhaba! Ben AlgoVision Yapay Zekâ Öğrenme Asistanıyım. Algoritmaların mantığı, Big O karmaşıklıkları veya pseudocode satırları hakkında sorularınızı yanıtlayabilirim.");

        Controls.Add(_rtbChat);
        Controls.Add(topBar);
        Controls.Add(bottomPanel);
    }

    private Button CreateQuickButton(string text, int x, int y, int w, Color color)
    {
        var btn = new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(w, 32),
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    private void AppendUserMessage(string msg)
    {
        _rtbChat.SelectionStart = _rtbChat.TextLength;
        _rtbChat.SelectionLength = 0;
        _rtbChat.SelectionColor = Color.FromArgb(108, 92, 231);
        _rtbChat.SelectionFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        _rtbChat.AppendText($"\n👤 Siz ({DateTime.Now:HH:mm}):\n");

        _rtbChat.SelectionColor = Color.White;
        _rtbChat.SelectionFont = new Font("Segoe UI", 10f);
        _rtbChat.AppendText($"{msg}\n");
        _rtbChat.ScrollToCaret();
    }

    private void AppendAssistantMessage(string msg)
    {
        _rtbChat.SelectionStart = _rtbChat.TextLength;
        _rtbChat.SelectionLength = 0;
        _rtbChat.SelectionColor = Color.FromArgb(46, 204, 113);
        _rtbChat.SelectionFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        _rtbChat.AppendText($"\n🤖 AlgoVision AI ({DateTime.Now:HH:mm}):\n");

        _rtbChat.SelectionColor = Color.FromArgb(220, 225, 240);
        _rtbChat.SelectionFont = new Font("Segoe UI", 10f);
        _rtbChat.AppendText($"{msg}\n");
        _rtbChat.ScrollToCaret();
    }

    private void AppendSystemMessage(string msg)
    {
        _rtbChat.SelectionColor = Color.FromArgb(241, 196, 15);
        _rtbChat.SelectionFont = new Font("Segoe UI", 10f, FontStyle.Italic);
        _rtbChat.AppendText($"{msg}\n");
    }

    private async Task SendUserPrompt()
    {
        var text = _txtPrompt.Text.Trim();
        if (string.IsNullOrWhiteSpace(text)) return;

        _txtPrompt.Clear();
        AppendUserMessage(text);

        _btnSend.Enabled = false;
        _btnSend.Text = "Yanıtlanıyor...";

        var response = await _aiService.SendPromptAsync(new AIRequest
        {
            Prompt = text,
            AlgorithmName = _cboSelectedAlgo.Text
        });

        AppendAssistantMessage(response.Content);
        await PersistMessagesAsync(text, response.Content);

        _btnSend.Enabled = true;
        _btnSend.Text = "Gönder ➤";
    }

    private async Task ExplainSelectedAlgorithm()
    {
        var algo = _cboSelectedAlgo.Text;
        AppendUserMessage($"'{algo}' algoritmasının çalışma mantığını açıklar mısın?");
        var metadata = FindAlgorithm(algo);
        var response = await _aiService.ExplainAlgorithmAsync(algo, metadata?.Pseudocode ?? "Algoritma açıklaması mevcut değil.");
        AppendAssistantMessage(response.Content);
        await PersistMessagesAsync($"'{algo}' algoritmasının çalışma mantığını açıklar mısın?", response.Content);
    }

    private async Task ExplainComplexity()
    {
        var algo = _cboSelectedAlgo.Text;
        AppendUserMessage($"'{algo}' için Big O karmaşıklığı detayları nelerdir?");
        var metadata = FindAlgorithm(algo);
        var response = await _aiService.ExplainComplexityAsync(algo, metadata?.WorstCaseComplexity ?? "bilinmiyor", metadata?.SpaceComplexity ?? "bilinmiyor");
        AppendAssistantMessage(response.Content);
        await PersistMessagesAsync($"'{algo}' için karmaşıklık analizi", response.Content);
    }

    private static AlgoVision.Core.Interfaces.IAlgorithm? FindAlgorithm(string name) =>
        AlgoVision.Algorithms.Abstractions.AlgorithmFactory.GetAll()
            .FirstOrDefault(a => a.Name.Contains(name, StringComparison.OrdinalIgnoreCase) || name.Contains(a.Name, StringComparison.OrdinalIgnoreCase));

    private async Task GenerateQuiz()
    {
        var algo = _cboSelectedAlgo.Text;
        AppendUserMessage($"'{algo}' ile ilgili kendimi test edebileceğim bir mini quiz hazırlar mısın?");
        var response = await _aiService.GenerateQuizAsync(algo);
        AppendAssistantMessage(response.Content);
        await PersistMessagesAsync($"'{algo}' mini quiz", response.Content);
    }

    private async Task LoadLatestConversationAsync()
    {
        try
        {
            using var context = new AlgoVisionDbContext();
            var uow = new UnitOfWork(context);
            var conversation = (await uow.AIConversations.FindAsync(c => c.UserId == _currentUser.Id))
                .OrderByDescending(c => c.CreatedAt).FirstOrDefault();
            if (conversation == null) return;
            _conversationId = conversation.Id;
            var messages = (await uow.AIConversationMessages.FindAsync(m => m.ConversationId == conversation.Id)).OrderBy(m => m.CreatedAt);
            foreach (var message in messages)
            {
                if (message.Role == "user") AppendUserMessage(message.Content);
                else if (message.Role == "assistant") AppendAssistantMessage(message.Content);
            }
        }
        catch (Exception ex)
        {
            AppendSystemMessage($"Konuşma geçmişi yüklenemedi: {ex.Message}");
        }
    }

    private async Task StartNewConversationAsync()
    {
        try
        {
            using var context = new AlgoVisionDbContext();
            var conversation = new AIConversation(_currentUser.Id, $"{_cboSelectedAlgo.Text} sohbeti - {DateTime.Now:yyyy-MM-dd HH:mm}");
            await context.AIConversations.AddAsync(conversation);
            await context.SaveChangesAsync();
            _conversationId = conversation.Id;
            _rtbChat.Clear();
            AppendSystemMessage("Yeni sohbet başladı. Algoritma veya karmaşıklık hakkında soru sorabilirsiniz.");
        }
        catch (Exception ex) { AppendSystemMessage($"Yeni sohbet başlatılamadı: {ex.Message}"); }
    }

    private async Task ChooseConversationAsync()
    {
        try
        {
            using var context = new AlgoVisionDbContext();
            var conversations = await context.AIConversations.AsNoTracking()
                .Where(c => c.UserId == _currentUser.Id).OrderByDescending(c => c.CreatedAt).ToListAsync();
            if (conversations.Count == 0)
            {
                MessageBox.Show("Kayıtlı sohbet bulunmuyor.", "Sohbet geçmişi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using var picker = new Form { Text = "Sohbet geçmişi", ClientSize = new Size(480, 340), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
            var list = new ListBox { Dock = DockStyle.Fill, DisplayMember = nameof(AIConversation.Title), DataSource = conversations };
            var open = new Button { Text = "Aç", Width = 90, DialogResult = DialogResult.OK };
            var cancel = new Button { Text = "Kapat", Width = 90, DialogResult = DialogResult.Cancel };
            var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft };
            actions.Controls.Add(open);
            actions.Controls.Add(cancel);
            picker.Controls.Add(list);
            picker.Controls.Add(actions);
            picker.AcceptButton = open;
            picker.CancelButton = cancel;
            if (picker.ShowDialog(this) != DialogResult.OK || list.SelectedItem is not AIConversation selected) return;

            var messages = await context.AIConversationMessages.AsNoTracking().Where(m => m.ConversationId == selected.Id).OrderBy(m => m.CreatedAt).ToListAsync();
            _conversationId = selected.Id;
            _rtbChat.Clear();
            AppendSystemMessage(selected.Title);
            foreach (var message in messages)
            {
                if (message.Role == "user") AppendUserMessage(message.Content);
                else if (message.Role == "assistant") AppendAssistantMessage(message.Content);
            }
        }
        catch (Exception ex) { AppendSystemMessage($"Sohbet geçmişi açılamadı: {ex.Message}"); }
    }

    private async Task PersistMessagesAsync(string userText, string assistantText)
    {
        try
        {
            using var context = new AlgoVisionDbContext();
            var uow = new UnitOfWork(context);
            if (_conversationId is null)
            {
                var conversation = new AIConversation(_currentUser.Id, $"{_cboSelectedAlgo.Text} sohbeti");
                await uow.AIConversations.AddAsync(conversation);
                await uow.SaveChangesAsync();
                _conversationId = conversation.Id;
            }
            await uow.AIConversationMessages.AddRangeAsync(new[]
            {
                new AIConversationMessage(_conversationId.Value, "user", userText),
                new AIConversationMessage(_conversationId.Value, "assistant", assistantText)
            });
            await uow.SaveChangesAsync();
        }
        catch (Exception ex) { AppendSystemMessage($"Konuşma kaydedilemedi: {ex.Message}"); }
    }
}
