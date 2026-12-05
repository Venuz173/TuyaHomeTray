using System.Runtime.InteropServices;

namespace TuyaHomeTray;

/// <summary>App colors (warm orange) and small helpers to apply them.</summary>
internal static class Theme
{
    public static readonly Color Accent = Color.FromArgb(249, 115, 22);       // orange
    public static readonly Color AccentDark = Color.FromArgb(234, 88, 12);    // pressed / hover
    public static readonly Color Background = Color.FromArgb(255, 244, 235);  // light orange window
    public static readonly Color Surface = Color.White;                       // device list
    public static readonly Color Text = Color.FromArgb(51, 33, 20);
    public static readonly Color MutedText = Color.FromArgb(160, 140, 125);

    /// <summary>Orange button with white text.</summary>
    public static void StylePrimary(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Accent;
        button.ForeColor = Color.White;
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = AccentDark;
        button.FlatAppearance.MouseDownBackColor = AccentDark;
        button.Cursor = Cursors.Hand;
    }

    /// <summary>White button with an orange border.</summary>
    public static void StyleSecondary(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Color.White;
        button.ForeColor = AccentDark;
        button.FlatAppearance.BorderColor = Accent;
        button.FlatAppearance.MouseOverBackColor = Background;
        button.Cursor = Cursors.Hand;
    }

    /// <summary>Colors the title bar on Windows 11 (ignored on older Windows).</summary>
    public static void ApplyTitleBar(IntPtr handle)
    {
        try
        {
            int caption = ToColorRef(Background);
            int text = ToColorRef(Text);
            DwmSetWindowAttribute(handle, DwmwaCaptionColor, ref caption, sizeof(int));
            DwmSetWindowAttribute(handle, DwmwaTextColor, ref text, sizeof(int));
        }
        catch
        {
            // Not supported on this Windows version: keep the default title bar
        }
    }

    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;

    private static int ToColorRef(Color c) => c.R | (c.G << 8) | (c.B << 16);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}

/// <summary>Menu colors that match the theme (orange highlight instead of blue).</summary>
internal sealed class ThemeColorTable : ProfessionalColorTable
{
    public override Color MenuItemSelected => Color.FromArgb(255, 226, 204);
    public override Color MenuItemSelectedGradientBegin => Color.FromArgb(255, 226, 204);
    public override Color MenuItemSelectedGradientEnd => Color.FromArgb(255, 226, 204);
    public override Color MenuItemPressedGradientBegin => Color.FromArgb(255, 226, 204);
    public override Color MenuItemPressedGradientEnd => Color.FromArgb(255, 226, 204);
    public override Color MenuItemBorder => Theme.Accent;
    public override Color MenuBorder => Color.FromArgb(240, 200, 170);
    public override Color MenuStripGradientBegin => Theme.Background;
    public override Color MenuStripGradientEnd => Theme.Background;
    public override Color ToolStripDropDownBackground => Color.White;
    public override Color ImageMarginGradientBegin => Color.White;
    public override Color ImageMarginGradientMiddle => Color.White;
    public override Color ImageMarginGradientEnd => Color.White;
    public override Color CheckBackground => Color.FromArgb(255, 226, 204);
    public override Color CheckSelectedBackground => Color.FromArgb(255, 210, 180);
    public override Color StatusStripGradientBegin => Theme.Background;
    public override Color StatusStripGradientEnd => Theme.Background;
}
