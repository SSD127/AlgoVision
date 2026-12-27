using System.Text.RegularExpressions;
using DevExpress.XtraRichEdit;
using DevExpress.XtraRichEdit.API.Native;
using Markdig;

namespace AlgoVision.UI.Components;

/// <summary>Read-only conversation view that renders the advisor's Markdown (headings, bold, lists, code, tables).</summary>
public class ChatView : RichEditControl
{
    private static readonly Color Background = Color.FromArgb(38, 38, 38);
    private static readonly Color SpeakerColor = Color.FromArgb(167, 139, 250);
    // Raw HTML in an answer is shown as text, never interpreted.
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UsePipeTables().DisableHtml().Build();
    private static readonly Regex InlineLatex = new(@"(?<code>```[\s\S]*?(?:```|$)|`[^`\n]*`)|\$(?=\S)(?<math>[^$\n]{1,60})(?<=\S)\$(?!\d)", RegexOptions.Compiled);

    public ChatView()
    {
        ReadOnly = true;
        ActiveViewType = RichEditViewType.Simple;
        Views.SimpleView.BackColor = Background;
        Views.SimpleView.Padding = new DevExpress.Portable.PortablePadding(10);
        Options.HorizontalRuler.Visibility = RichEditRulerVisibility.Hidden;
        Options.VerticalRuler.Visibility = RichEditRulerVisibility.Hidden;
    }

    public void Reset(string? notice = null)
    {
        CreateNewDocument();
        Document.DefaultCharacterProperties.FontName = "Segoe UI";
        Document.DefaultCharacterProperties.FontSize = 10f;
        Document.DefaultCharacterProperties.ForeColor = Color.Gainsboro;
        if (notice != null) Document.AppendText(notice + "\n");
    }

    public void Append(string speaker, string markdown)
    {
        var heading = Document.AppendText($"\n{speaker}\n");
        var style = Document.BeginUpdateCharacters(heading);
        style.Bold = true;
        style.ForeColor = SpeakerColor;
        Document.EndUpdateCharacters(style);

        // The rich edit control draws <hr> as a stray double line, and headings already separate the sections.
        Document.AppendHtmlText(Markdown.ToHtml(RemoveLatex(markdown), Pipeline).Replace("<hr />", string.Empty));

        Document.CaretPosition = heading.Start;
        ScrollToCaret(0.03f);
    }

    /// <summary>Models sometimes write complexities as $O(N^2)$ or $\Theta(n \log n)$; shows them as plain text. Code is left alone.</summary>
    internal static string RemoveLatex(string text) => InlineLatex.Replace(text, match =>
    {
        if (match.Groups["code"].Success) return match.Value;
        var body = Regex.Replace(match.Groups["math"].Value, @"\\(?:text|mathrm|mathcal)\{([^}]*)\}", "$1");
        return body.Replace(@"\log", "log").Replace(@"\Theta", "Θ").Replace(@"\Omega", "Ω").Replace(@"\cdot", "·").Replace(@"\times", "×")
            .Replace(@"\leq", "≤").Replace(@"\le", "≤").Replace(@"\geq", "≥").Replace(@"\ge", "≥").Replace(@"\approx", "≈")
            .Replace("^2", "²").Replace("^3", "³").Replace("^{2}", "²").Replace("^{3}", "³");
    });
}
