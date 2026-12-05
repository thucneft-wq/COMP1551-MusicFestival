// AI-assisted implementation: OpenAI ChatGPT, 23 October 2026. See README.md.
// BEGIN AI-GENERATED CODE QUOTATION "
// Explanatory comments added with OpenAI ChatGPT assistance, 26 October 2026.
namespace MusicFestival.Desktop;

// Presentation only: the caller still decides whether to invoke the existing service.
internal sealed class ConfirmationForm : Form
{
    internal readonly Button SafeButton = Theme.Button("Cancel");
    internal readonly Button ProceedButton = Theme.Button("Save", true);
    internal ConfirmationForm(string message, string title, bool demo)
    {
        // Internal caller titles select the Save, Delete or Discard presentation.
        // This changes labels and emphasis only; no persistence occurs in the dialog.
        bool delete = title.Contains("delet", StringComparison.OrdinalIgnoreCase);
        bool discard = title.Contains("discard", StringComparison.OrdinalIgnoreCase);
        Text = title + " — Festival Records"; Font = Theme.Body(); BackColor = Theme.Paper;
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(560, 400); MinimumSize = new Size(540, 400);
        StartPosition = FormStartPosition.CenterParent; MinimizeBox = MaximizeBox = false; ShowInTaskbar = false;
        // A flexible body row absorbs size changes while actions remain at the bottom.
        // The owner keeps the confirmation associated with the originating editor/list.
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Margin = Padding.Empty };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        root.Controls.Add(Theme.BrandBar(demo ? "Practice" : "MySQL"), 0, 0);
        var heading = Theme.Label(delete ? "Delete this record?" : discard ? "Discard changes?" : "Save this record?", 21, true);
        heading.Margin = new Padding(22, 18, 16, 0); root.Controls.Add(heading, 0, 1);
        // Read-only, scrollable details keep longer previews available for inspection.
        // The message is provided by the caller and includes the selected record.
        var body = new TextBox { Text = message, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Theme.Paper, Margin = new Padding(24, 0, 24, 12), AccessibleName = "Confirmation details", TabStop = true };
        root.Controls.Add(body, 0, 2);
        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 12) };
        ProceedButton.Text = delete ? "Delete" : discard ? "Discard changes" : "Save";
        SafeButton.Text = discard ? "Keep editing" : "Cancel";
        // Destructive confirmation is visually distinct from the normal Save action.
        // Colour is supplementary: the button and heading also name the operation.
        if (delete)
        {
            ProceedButton.BackColor = Theme.Error; ProceedButton.ForeColor = Color.White;
            ProceedButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(120, 43, 34);
            ProceedButton.FlatAppearance.MouseDownBackColor = Theme.Error;
        }
        // Only an explicit OK result authorizes the caller to proceed.
        // Closing the window does not turn into an affirmative confirmation.
        SafeButton.DialogResult = DialogResult.Cancel; ProceedButton.DialogResult = DialogResult.OK;
        SafeButton.TabIndex = 0; ProceedButton.TabIndex = 1;
        // Tab order favours safety even though the visual button flow is right-to-left.
        buttons.Controls.Add(ProceedButton); buttons.Controls.Add(SafeButton); root.Controls.Add(buttons, 0, 3);
        // Both Enter and Escape default to the safe action, including Keep editing.
        // Initial focus reinforces that default instead of highlighting deletion.
        Controls.Add(root); CancelButton = SafeButton; AcceptButton = SafeButton;
        Shown += (_, _) => { body.Select(0, 0); SafeButton.Focus(); };
        AutoScaleDimensions = new SizeF(96, 96); PerformAutoScale();
        // Scaling is applied after the complete control tree has been constructed.
    }
    internal static bool Ask(IWin32Window owner, string message, string title, bool demo)
    {
        // Modal display blocks the caller's decision until the dialog is dismissed.
        // Dispose the temporary form after translating its result into a Boolean.
        using var dialog = new ConfirmationForm(message, title, demo);
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }
}
// END AI-GENERATED CODE QUOTATION "
