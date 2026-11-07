using AlgoVision.AI.Services;
using AlgoVision.Core.DTOs;
using AlgoVision.DataAccess.Context;
using AlgoVision.DataAccess.Repositories;

namespace AlgoVision.UI.UserControls;

public class AIAssistantControl : UserControl
{
    private readonly AIService _aiService = new();
    private RichTextBox _rtbChat = null!;
    private TextBox _txtPrompt = null!;
    private Button _btnSend = null!;
    private ComboBox _cboSelectedAlgo = null!;

    public AIAssistantControl()
    {
        InitializeUI();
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
            "Dijkstra"
        });
        _cboSelectedAlgo.SelectedIndex = 0;

        var btnExplain = CreateQuickButton("📖 Çalışma Mantığı", 305, 9, 135, Color.FromArgb(108, 92, 231));
        btnExplain.Click += async (s, e) => await ExplainSelectedAlgorithm();

        var btnComplexity = CreateQuickButton("⏱ Karmaşıklık Analizi", 448, 9, 150, Color.FromArgb(52, 152, 219));
        btnComplexity.Click += async (s, e) => await ExplainComplexity();

        var btnQuiz = CreateQuickButton("🎯 Mini Quiz", 606, 9, 110, Color.FromArgb(46, 204, 113));
        btnQuiz.Click += async (s, e) => await GenerateQuiz();

        topBar.Controls.AddRange(new Control[] { lblAlgo, _cboSelectedAlgo, btnExplain, btnComplexity, btnQuiz });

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

        _btnSend.Enabled = true;
        _btnSend.Text = "Gönder ➤";
    }

    private async Task ExplainSelectedAlgorithm()
    {
        var algo = _cboSelectedAlgo.Text;
        AppendUserMessage($"'{algo}' algoritmasının çalışma mantığını açıklar mısın?");
        var response = await _aiService.ExplainAlgorithmAsync(algo, "// Sözde kod");
        AppendAssistantMessage(response.Content);
    }

    private async Task ExplainComplexity()
    {
        var algo = _cboSelectedAlgo.Text;
        AppendUserMessage($"'{algo}' için Big O karmaşıklığı detayları nelerdir?");
        var response = await _aiService.ExplainComplexityAsync(algo, "O(n log n)", "O(1)");
        AppendAssistantMessage(response.Content);
    }

    private async Task GenerateQuiz()
    {
        var algo = _cboSelectedAlgo.Text;
        AppendUserMessage($"'{algo}' ile ilgili kendimi test edebileceğim bir mini quiz hazırlar mısın?");
        var response = await _aiService.GenerateQuizAsync(algo);
        AppendAssistantMessage(response.Content);
    }
}
