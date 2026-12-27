using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.XtraEditors;

namespace AlgoVision.UI.Components;

/// <summary>The soft dark look of the whole application: slate-blue surfaces, off-white text, pastel accents.</summary>
public static class Theme
{
    public static readonly Color Background = Color.FromArgb(35, 40, 56);
    public static readonly Color Surface = Color.FromArgb(43, 49, 68);
    public static readonly Color SurfaceHover = Color.FromArgb(52, 59, 81);
    public static readonly Color Line = Color.FromArgb(58, 66, 90);
    public static readonly Color Text = Color.FromArgb(221, 226, 238);
    public static readonly Color TextMuted = Color.FromArgb(152, 161, 184);
    public static readonly Color OnAccent = Color.FromArgb(30, 35, 51);

    public static readonly Color Accent = Color.FromArgb(143, 168, 232);
    public static readonly Color Mint = Color.FromArgb(140, 207, 176);
    public static readonly Color Sky = Color.FromArgb(134, 197, 222);
    public static readonly Color Sand = Color.FromArgb(230, 199, 138);
    public static readonly Color Peach = Color.FromArgb(232, 170, 140);
    public static readonly Color Rose = Color.FromArgb(227, 144, 158);
    public static readonly Color Lilac = Color.FromArgb(185, 165, 226);

    /// <summary>Recolours the DevExpress skin, so every form and control follows the same palette.</summary>
    public static void Apply()
    {
        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.25f);
        WindowsFormsSettings.CompactUIMode = DevExpress.Utils.DefaultBoolean.True;
        UserLookAndFeel.Default.SetSkinStyle("WXI", "Darkness");

        // The colours of the active dark palette are changed in place: assigning a new palette object makes the skin
        // drop "Darkness", and every control that has no colours of its own then falls back to the light theme.
        var palette = CommonSkins.GetSkin(UserLookAndFeel.Default).SvgPalettes[Skin.DefaultSkinPaletteName];
        void Set(string name, Color color)
        {
            foreach (var entry in palette.Colors.Where(c => c.Name == name)) entry.Value = color;
        }
        Set("Background 200", Surface);
        Set("Background 100", Color.FromArgb(39, 45, 62));
        Set("Background 0", Background);
        Set("Background -100", SurfaceHover);
        Set("Background -200", Color.FromArgb(61, 69, 94));
        Set("Foreground 100", Text);
        Set("Foreground 50", TextMuted);
        Set("Foreground 25", Color.FromArgb(98, 107, 132));
        Set("Edit Background 0", Surface);
        Set("Edit Background -50", Color.FromArgb(39, 45, 62));
        Set("Edit Background -100", SurfaceHover);
        Set("Edit Background -200", Color.FromArgb(64, 74, 104));
        Set("Edit Background -300", Color.FromArgb(56, 64, 88));
        Set("Edit Foreground 100", Text);
        Set("Edit Foreground 50", TextMuted);
        Set("Edit Foreground 25", Color.FromArgb(98, 107, 132));
        Set("Line 100", Color.FromArgb(92, 102, 130));
        Set("Line 50", Line);
        Set("Line 25", Color.FromArgb(50, 57, 78));
        Set("Primary Background 100", Color.FromArgb(172, 191, 240));
        Set("Primary Background 0", Accent);
        Set("Primary Background -100", Color.FromArgb(128, 153, 218));
        Set("Primary Background -200", Color.FromArgb(114, 139, 204));
        Set("Primary Foreground 100", OnAccent);
        Set("Primary Foreground 25", Color.FromArgb(84, 100, 146));
        Set("Secondary Background 0", Background);
        Set("Secondary Background -100", SurfaceHover);
        Set("Secondary Background -200", Color.FromArgb(61, 69, 94));
        Set("Secondary Foreground 100", Text);
        Set("Secondary Foreground 25", Color.FromArgb(98, 107, 132));
        Set("Red", Rose);
        Set("Green", Mint);
        Set("Blue", Accent);
        Set("Yellow", Sand);
        Set("Purple", Lilac);
        Set("Black", Text);
        Set("Gray", Color.FromArgb(98, 107, 132));
        Set("White", Surface);

        LookAndFeelHelper.ForceDefaultLookAndFeelChanged();
    }

    /// <summary>A flat icon from the font that ships with Windows; unlike emoji, all icons share one size and colour.</summary>
    public static Image Icon(string glyph, Color color, int size = 16)
    {
        var bitmap = new Bitmap(size, size);
        using var g = Graphics.FromImage(bitmap);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var font = new Font("Segoe MDL2 Assets", size * 0.94f, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(glyph, font, brush, new RectangleF(0, 0, size, size), format);
        return bitmap;
    }

    public static SimpleButton WithIcon(this SimpleButton button, string glyph)
    {
        button.ImageOptions.Image = Icon(glyph, Text);
        button.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        button.ImageOptions.ImageToTextIndent = 6;
        return button;
    }

    /// <summary>Marks the main action of a screen.</summary>
    public static SimpleButton AsPrimary(this SimpleButton button, string glyph)
    {
        button.Appearance.BackColor = DXSkinColors.FillColors.Primary;
        button.Appearance.ForeColor = OnAccent;
        button.Appearance.Options.UseBackColor = button.Appearance.Options.UseForeColor = true;
        button.ImageOptions.Image = Icon(glyph, OnAccent);
        button.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        button.ImageOptions.ImageToTextIndent = 6;
        return button;
    }

    public static Color Blend(Color from, Color to, float amount) => Color.FromArgb(
        (int)(from.R + (to.R - from.R) * amount),
        (int)(from.G + (to.G - from.G) * amount),
        (int)(from.B + (to.B - from.B) * amount));

    public static string Html(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";
}

/// <summary>Glyphs of "Segoe MDL2 Assets".</summary>
public static class Glyph
{
    public const string Home = "\uE80F", Library = "\uE8F1", Play = "\uE768", Pause = "\uE769", Previous = "\uE892", Next = "\uE893",
        Restart = "\uE72C", Chart = "\uE9D2", Idea = "\uEA80", Code = "\uE943", Chat = "\uE8BD", Report = "\uE8A5",
        Save = "\uE74E", User = "\uE77B", Folder = "\uE838", History = "\uE81C", Search = "\uE721", List = "\uE8FD", Add = "\uE710", Edit = "\uE70F", Delete = "\uE74D", Send = "\uE724", Quiz = "\uE9CE", Check = "\uE73E", Data = "\uE8B1";
}
