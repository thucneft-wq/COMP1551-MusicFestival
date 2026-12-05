// AI-assisted implementation: OpenAI ChatGPT, 22 October 2026. See README.md.
// BEGIN AI-GENERATED CODE QUOTATION "
// Explanatory comments added with OpenAI ChatGPT assistance, 26 October 2026.
namespace MusicFestival.Desktop;

// A small shared palette keeps forms consistent without third-party UI packages.
internal static class Theme
{
    // Figma Backstage Operations, approved 23 October 2026.
    // Semantic colours separate surface, selection, action and error treatments.
    // Shared values keep list, editor and confirmation forms visually consistent.
    public static readonly Color Charcoal = Color.FromArgb(32, 34, 31);
    public static readonly Color Accent = Color.FromArgb(214, 239, 104);
    public static readonly Color Paper = Color.FromArgb(244, 241, 233);
    public static readonly Color Ink = Charcoal;
    public static readonly Color Muted = Color.FromArgb(89, 94, 83);
    public static readonly Color Line = Color.FromArgb(214, 216, 206);
    public static readonly Color Soft = Color.FromArgb(246, 247, 240);
    public static readonly Color Selection = Color.FromArgb(237, 244, 209);
    public static readonly Color Error = Color.FromArgb(147, 60, 48);
    // Create fonts at the requested point size rather than scaling pixel text manually.
    public static Font Body(float size = 10) => new("Segoe UI", size);
    // Auto-sized labels accommodate their text; callers can override docking or size.
    // Bold is reserved for headings or emphasis through the explicit argument.
    public static Label Label(string text, float size = 10, bool bold = false) => new()
    {
        Text = text, AutoSize = true, ForeColor = Ink,
        Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        Margin = new Padding(0, 3, 8, 6)
    };
    // Primary actions use the accent surface; secondary actions retain a white surface.
    // Shared padding and minimum size keep the action areas usable across forms.
    // Explicit hover/press colours prevent platform visual styles replacing the palette.
    public static Button Button(string text, bool primary = false) => new()
    {
        Text = text, AutoSize = true, MinimumSize = new Size(100, 36),
        Padding = new Padding(12, 4, 12, 4), FlatStyle = FlatStyle.Flat,
        FlatAppearance = { BorderColor = Line, MouseOverBackColor = Selection, MouseDownBackColor = Accent },
        BackColor = primary ? Accent : Color.White, ForeColor = Ink,
        Font = Body(), Cursor = Cursors.Hand, Margin = new Padding(0, 0, 8, 0),
        UseVisualStyleBackColor = false
    };

    public static Panel BrandBar(string mode)
    {
        // Mode is supplied by the caller, distinguishing temporary practice from MySQL.
        // The shared bar is a presentation component and never checks connectivity.
        var bar = new Panel { Dock = DockStyle.Fill, BackColor = Charcoal, Margin = Padding.Empty, Padding = new Padding(22, 10, 22, 10) };
        var title = Label("BACKSTAGE OPERATIONS  |  Festival staff records", 11, true);
        title.ForeColor = Color.White; title.Dock = DockStyle.Fill; title.AutoSize = false; title.TextAlign = ContentAlignment.MiddleLeft;
        var state = Label(mode, 9); state.Name = "ModeLabel"; state.ForeColor = Accent;
        state.Dock = DockStyle.Right; state.Width = 320; state.AutoSize = false; state.TextAlign = ContentAlignment.MiddleRight;
        // Naming ModeLabel lets MainForm replace it with a live read-status control.
        // Other dialogs retain this simple mode label without duplicating the header.
        bar.Controls.Add(title); bar.Controls.Add(state);
        // Compare widths in logical 96-DPI units, independent of current monitor scale.
        // Compact text leaves room for the mode label rather than hiding that context.
        // Convert the chosen logical label width back to device pixels for layout.
        bar.Resize += (_, _) => { bool compact = bar.Width * 96 / bar.DeviceDpi < 800; title.Text = compact ? "BACKSTAGE OPERATIONS" : "BACKSTAGE OPERATIONS  |  Festival staff records"; state.Width = (compact ? 160 : 320) * bar.DeviceDpi / 96; };
        return bar;
    }
}
// END AI-GENERATED CODE QUOTATION "
