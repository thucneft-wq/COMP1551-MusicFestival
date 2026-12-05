// AI-assisted implementation: OpenAI ChatGPT, 22 October 2026. See README.md.
// BEGIN AI-GENERATED CODE QUOTATION "
// Explanatory comments added with OpenAI ChatGPT assistance, 26 October 2026.
using System.Globalization;
using MusicFestival.Models;
using MusicFestival.Repositories;

namespace MusicFestival.Desktop;

internal sealed class RecordForm : Form
{
    // Original is the read snapshot for Edit, or null for a new record.
    // User input is collected into a separate candidate, never written into original.
    private readonly DesktopController controller;
    private readonly Person? original;
    private readonly bool demo;
    private readonly Panel editorContent;
    // Busy covers an outstanding save; saved suppresses the discard prompt on success.
    // MustReload prevents retrying a write whose outcome cannot safely be assumed.
    // InitialState supports an unsaved-input warning, not database concurrency control.
    private bool busy;
    private bool saved;
    private bool mustReload;
    private string initialState = "";
    internal int? SavedId { get; private set; }
    // Stable field keys let validation target the corresponding input and error label.
    // Drop-down lists restrict role/employment selection to supported enum values.
    internal readonly Dictionary<string, TextBox> Fields = [];
    internal readonly ComboBox RoleBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    internal readonly ComboBox EmploymentBox = new() { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
    internal readonly CheckedListBox GenresBox = new() { CheckOnClick = true, Height = 90, Dock = DockStyle.Fill };
    internal readonly CheckedListBox CategoriesBox = new() { CheckOnClick = true, Height = 110, Dock = DockStyle.Fill };
    internal readonly Label Feedback = Theme.Label("");
    private readonly ErrorProvider errors = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };
    // Pair icon feedback with visible text rather than relying on icons alone.
    private readonly Button saveButton = Theme.Button("&Save record", true);
    private readonly Button cancelButton = Theme.Button("&Cancel");
    private readonly TableLayoutPanel performerPanel = Section();
    private readonly TableLayoutPanel crewPanel = Section();
    private readonly TableLayoutPanel vendorPanel = Section();
    private readonly Dictionary<Control, Label> fieldErrors = [];
    private readonly Label genreCount = Theme.Label("0 of 2 selected", 9);
    private readonly Label categoryCount = Theme.Label("0 of 3 selected", 9);
    // Counters guide selection; they do not replace validation before Save.
    private readonly Label roleHeading = Theme.Label("Performer details", 12, true);
    private readonly Label roleBadge = Theme.Label("Performer", 10, true);
    internal readonly TextBox IdentityBox = new() { ReadOnly = true, BackColor = Theme.Soft, Dock = DockStyle.Fill, AccessibleName = "Person ID, read-only" };
    internal Func<string, string, bool> Confirm { get; set; }

    public RecordForm(DesktopController controller, Person? original, IReadOnlyList<Genre> genres, IReadOnlyList<ProductCategory> categories, bool demo)
    {
        // Catalogues are supplied by the controller before the editor opens.
        // The constructor builds controls without reading or writing the database.
        this.controller = controller; this.original = original; this.demo = demo;
        Confirm = (message, title) => ConfirmationForm.Ask(this, message, title, demo);
        Text = original is null ? "Add festival record" : $"Edit record {original.PersonId}";
        Font = Theme.Body(); BackColor = Theme.Paper; StartPosition = FormStartPosition.CenterParent;
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1000, 780); MinimumSize = new Size(960, 720);
        MaximizeBox = false; errors.ContainerControl = this;
        // Associate validation icons with this editor, not with the main list window.
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Margin = Padding.Empty };
        // Reserve stable rows for branding, feedback and actions around flexible inputs.
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 98));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        root.Controls.Add(Theme.BrandBar(demo ? "Practice — temporary data" : "MySQL mode"), 0, 0);
        var title = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 14, 24, 0), Margin = Padding.Empty };
        var heading = Theme.Label(original is null ? "Add Record" : "Edit Record", 24, true); heading.Dock = DockStyle.Top;
        var subtitle = Theme.Label(original is null ? "Enter a new festival personnel record." : $"Update {original.Name} · Person ID {original.PersonId}.", 10);
        subtitle.Dock = DockStyle.Bottom; subtitle.Height = 30; subtitle.AutoSize = false;
        roleBadge.Dock = DockStyle.Right; roleBadge.AutoSize = false; roleBadge.Width = 120; roleBadge.TextAlign = ContentAlignment.MiddleRight;
        title.Controls.Add(heading); title.Controls.Add(subtitle); title.Controls.Add(roleBadge); root.Controls.Add(title, 0, 1);
        Feedback.Dock = DockStyle.Fill; Feedback.AutoSize = false; Feedback.ForeColor = Theme.Error; Feedback.AccessibleName = "Validation and save status";
        Feedback.Padding = new Padding(10); Feedback.BackColor = Theme.Soft; Feedback.Margin = new Padding(24, 8, 24, 8);
        // Summary feedback stays above the scrolling inputs so save errors remain visible.
        root.Controls.Add(Feedback, 0, 2);
        var columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(24, 4, 24, 0), Margin = Padding.Empty };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        editorContent = columns;
        // Independent scrolling keeps common and role-specific fields reachable.
        // Saving disables this shared input container while the request is pending.
        var commonScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White, Padding = new Padding(18), Margin = new Padding(0, 0, 8, 0) };
        var roleScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White, Padding = new Padding(18), Margin = new Padding(8, 0, 0, 0) };
        var common = Section();
        AddHeading(common, Theme.Label("Person details", 12, true));
        IdentityBox.Text = original is null ? "Assigned on save" : original.PersonId.ToString(CultureInfo.InvariantCulture);
        // Identity is display-only; the repository generates it for a successful Add.
        // Edit locks role to prevent moving an existing ID between subtype tables.
        AddRow(common, "Person ID — read-only", IdentityBox);
        RoleBox.Items.AddRange(Enum.GetValues<Role>().Cast<object>().ToArray()); RoleBox.SelectedIndex = 0;
        RoleBox.Enabled = original is null; RoleBox.AccessibleName = "Role";
        AddRow(common, "Role", RoleBox);
        AddText(common, "Name", "Name", 150); AddText(common, "Telephone", "Telephone", 30); AddText(common, "Email", "Email", 254);
        commonScroll.Controls.Add(common); columns.Controls.Add(commonScroll, 0, 0);
        AddText(performerPanel, "Fee", "Performance fee", 32);
        // Bind catalogue objects, displaying names while retaining their real identities.
        // The selection count follows the existing domain rule, not a new UI-only rule.
        GenresBox.DisplayMember = nameof(Genre.Name); GenresBox.Items.AddRange(genres.Cast<object>().ToArray()); GenresBox.AccessibleName = "Choose exactly two genres";
        AddRow(performerPanel, "Genres (choose 2)", GenresBox);
        AddHeading(performerPanel, genreCount);
        AddText(crewPanel, "HourlyRate", "Hourly rate", 32);
        EmploymentBox.Items.AddRange(Enum.GetValues<EmploymentType>().Cast<object>().ToArray()); EmploymentBox.SelectedIndex = 0; EmploymentBox.AccessibleName = "Employment type";
        AddRow(crewPanel, "Employment type", EmploymentBox); AddText(crewPanel, "WeeklyHours", "Hours per week", 8);
        var hours = Theme.Label("FullTime: 25–40 hours. PartTime: 1–24 hours.", 9); hours.ForeColor = Theme.Muted;
        // The range hint is explanatory; ReadCandidate and the domain enforce validity.
        AddRow(crewPanel, "Valid range", hours);
        AddText(vendorPanel, "Business", "Business name", 200);
        CategoriesBox.DisplayMember = nameof(ProductCategory.Name); CategoriesBox.Items.AddRange(categories.Cast<object>().ToArray()); CategoriesBox.AccessibleName = "Choose exactly three categories";
        AddRow(vendorPanel, "Categories (choose 3)", CategoriesBox);
        AddHeading(vendorPanel, categoryCount);
        var stack = Section(); AddHeading(stack, roleHeading);
        AddHeading(stack, performerPanel); AddHeading(stack, crewPanel); AddHeading(stack, vendorPanel);
        // All role sections exist once; visibility chooses the active section.
        // Preserving controls avoids losing typed values when an Add user changes roles.
        roleScroll.Controls.Add(stack); columns.Controls.Add(roleScroll, 1, 0); root.Controls.Add(columns, 0, 3);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(24, 14, 24, 10) };
        saveButton.Text = "&Save";
        buttons.Controls.Add(saveButton); buttons.Controls.Add(cancelButton); root.Controls.Add(buttons, 0, 4); Controls.Add(root);
        // ItemCheck fires before CheckedItems reflects the new state.
        // Adjust the displayed count using both old and proposed check values.
        GenresBox.ItemCheck += (_, e) => genreCount.Text = $"{GenresBox.CheckedItems.Count + (e.NewValue == CheckState.Checked ? 1 : 0) - (e.CurrentValue == CheckState.Checked ? 1 : 0)} of 2 selected";
        CategoriesBox.ItemCheck += (_, e) => categoryCount.Text = $"{CategoriesBox.CheckedItems.Count + (e.NewValue == CheckState.Checked ? 1 : 0) - (e.CurrentValue == CheckState.Checked ? 1 : 0)} of 3 selected";
        FillOriginal(); UpdateRole();
        // Fill values before recording the baseline so untouched edits are not dirty.
        // The Shown baseline also avoids treating initial selection setup as user input.
        RoleBox.SelectedIndexChanged += (_, _) => UpdateRole();
        // Role changes affect presentation only; no new record is created at this point.
        saveButton.Click += async (_, _) => await SaveAsync(); cancelButton.Click += (_, _) => Close();
        CancelButton = cancelButton;
        // Escape follows Close and therefore still respects the unsaved-input warning.
        Shown += (_, _) => { initialState = Snapshot(); Fields["Name"].Focus(); };
        FormClosing += (_, e) =>
        {
            // A pending save must finish before the window may close.
            // After input changes, Keep editing cancels closing without invoking Save.
            // Successful saves bypass this warning through the saved flag.
            if (busy) { e.Cancel = true; Feedback.Text = "Please wait for the save result."; }
            else if (!saved && initialState.Length > 0 && Snapshot() != initialState && !Confirm("Discard these unsaved changes?", "Discard changes")) e.Cancel = true;
        };
        AutoScaleDimensions = new SizeF(96, 96); PerformAutoScale();
    }

    private static TableLayoutPanel Section()
    {
        // Auto-sized rows grow with labels and validation text inside the scroll panels.
        var table = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1, RowCount = 0, Margin = Padding.Empty };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); return table;
    }
    private void AddText(TableLayoutPanel panel, string key, string label, int length)
    {
        // MaxLength limits typing, but model/service validation remains authoritative.
        // Keep the control in Fields so reading and error feedback use the same instance.
        var box = new TextBox { Name = key, MaxLength = length, Dock = DockStyle.Fill, AccessibleName = label };
        Fields[key] = box; AddRow(panel, label, box);
    }
    private static void AddHeading(TableLayoutPanel panel, Control control)
    {
        // Append a new automatic-height row instead of fixing text to a clipped height.
        int row = panel.RowCount++; panel.RowStyles.Add(new RowStyle(SizeType.AutoSize)); panel.Controls.Add(control, 0, row);
    }
    private void AddRow(TableLayoutPanel panel, string text, Control control)
    {
        // Each field consists of a label, input and reserved inline-error label.
        // Tab order follows insertion order through the common/role sections.
        AddHeading(panel, Theme.Label(text, 9, true));
        control.Margin = new Padding(0, 0, 20, 2); control.TabIndex = panel.RowCount;
        if (control is CheckedListBox list) { list.BorderStyle = BorderStyle.FixedSingle; list.BackColor = Theme.Soft; list.IntegralHeight = false; }
        // Allow selection lists to use the specified available height without rounding
        // their control size to a whole number of items during layout.
        AddHeading(panel, control);
        var error = Theme.Label("", 8); error.ForeColor = Theme.Error; error.AutoSize = true;
        error.MaximumSize = new Size(370, 0); error.Margin = new Padding(0, 0, 20, 8);
        fieldErrors[control] = error; AddHeading(panel, error);
    }
    private void ClearFieldErrors()
    {
        // Clear icon and text channels together so an old validation error cannot linger.
        errors.Clear(); foreach (Label label in fieldErrors.Values) label.Text = "";
    }
    private void MarkError(Control control, string message)
    {
        // Keep the same message beside the input and in its ErrorProvider tooltip.
        errors.SetError(control, message);
        if (fieldErrors.TryGetValue(control, out Label? label)) label.Text = message;
    }
    private void UpdateRole()
    {
        // Only the selected role's section is visible and relevant to candidate creation.
        // Switching roles clears old feedback, not the values in hidden fields.
        Role role = (Role)RoleBox.SelectedItem!;
        performerPanel.Visible = role == Role.Performer; crewPanel.Visible = role == Role.Crew; vendorPanel.Visible = role == Role.Vendor;
        roleHeading.Text = role + " details"; roleBadge.Text = role.ToString();
        ClearFieldErrors(); Feedback.Text = demo ? "Practice mode: all changes are temporary; no database connection." : original is null ? "Person ID is assigned on save. Select a role to show its fields." : "Person ID and Role are locked. Saving requires confirmation.";
        // Mode-specific guidance keeps temporary practice edits distinct from MySQL writes.
        Feedback.ForeColor = Theme.Muted;
    }
    private void FillOriginal()
    {
        // Add starts with neutral monetary defaults and a valid FullTime hour default.
        // Edit formats stored numbers invariantly so decimal parsing is predictable.
        if (original is null) { Fields["Fee"].Text = "0.00"; Fields["HourlyRate"].Text = "0.00"; Fields["WeeklyHours"].Text = "25"; return; }
        RoleBox.SelectedItem = original.Role; Fields["Name"].Text = original.Name;
        Fields["Telephone"].Text = original.Telephone; Fields["Email"].Text = original.Email;
        switch (original)
        {
            // Restore catalogue selections by ID, not by text or current list position.
            // Each subtype supplies only the additional values appropriate to its role.
            case Performer p:
                Fields["Fee"].Text = p.Fee.ToString("0.00", CultureInfo.InvariantCulture);
                for (int i = 0; i < GenresBox.Items.Count; i++) GenresBox.SetItemChecked(i, p.Genres.Any(g => g.GenreId == ((Genre)GenresBox.Items[i]).GenreId)); break;
            case Crew c:
                Fields["HourlyRate"].Text = c.HourlyRate.ToString("0.00", CultureInfo.InvariantCulture); EmploymentBox.SelectedItem = c.EmploymentType;
                Fields["WeeklyHours"].Text = c.WeeklyHours.ToString(CultureInfo.InvariantCulture); break;
            case Vendor v:
                Fields["Business"].Text = v.BusinessName;
                for (int i = 0; i < CategoriesBox.Items.Count; i++) CategoriesBox.SetItemChecked(i, v.Categories.Any(c => c.CategoryId == ((ProductCategory)CategoriesBox.Items[i]).CategoryId)); break;
        }
    }
    // This lightweight UI snapshot detects changed text and checked selections.
    // It is not a persistence hash and is not used to resolve database conflicts.
    private string Snapshot() => string.Join("|", Fields.Values.Select(b => b.Text)) + RoleBox.SelectedItem + EmploymentBox.SelectedItem +
        string.Join(",", GenresBox.CheckedIndices.Cast<int>()) + ";" + string.Join(",", CategoriesBox.CheckedIndices.Cast<int>());

    internal Person? ReadCandidate()
    {
        // Validate on the UI thread, where reading control values is safe.
        // Collect visible field errors in one pass, then focus the first invalid input.
        // A null result stops Save before confirmation or a repository call.
        ClearFieldErrors(); Feedback.Text = ""; Feedback.ForeColor = Theme.Error;
        Control? first = null;
        void Invalid(Control box, string message) { MarkError(box, message); first ??= box; }
        // Keep the first error for focus while still marking later invalid fields.
        foreach (string key in new[] { "Name", "Telephone", "Email" })
            if (string.IsNullOrWhiteSpace(Fields[key].Text)) Invalid(Fields[key], "This field is required.");
        if (Fields["Email"].Text.Trim().Any(char.IsWhiteSpace)) Invalid(Fields["Email"], "Email must not contain spaces.");
        // Local format checks do not establish email uniqueness against stored records.
        // The existing service/repository performs that check when saving.
        Role role = (Role)RoleBox.SelectedItem!;
        decimal money = 0; int hours = 0;
        if (role != Role.Vendor)
        {
            // Accept a signed invariant decimal, with the existing two-decimal precision.
            // Reject out-of-range values rather than silently rounding them for storage.
            // The existing implementation permits negative amounts; do not imply otherwise.
            TextBox box = Fields[role == Role.Performer ? "Fee" : "HourlyRate"];
            if (!decimal.TryParse(box.Text.Trim(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out money) ||
                money < -99999999.99m || money > 99999999.99m || decimal.Round(money, 2) != money)
                Invalid(box, "Use -99999999.99 to 99999999.99, with at most two decimal places.");
        }
        if (role == Role.Performer && GenresBox.CheckedItems.Count != 2) Invalid(GenresBox, "Choose two distinct genres.");
        if (role == Role.Vendor)
        {
            // Vendor input needs business/category values but no monetary field.
            // Hidden Fee/HourlyRate inputs must not prevent a valid Vendor candidate.
            if (string.IsNullOrWhiteSpace(Fields["Business"].Text)) Invalid(Fields["Business"], "Business name is required.");
            if (CategoriesBox.CheckedItems.Count != 3) Invalid(CategoriesBox, "Choose three distinct categories.");
        }
        if (role == Role.Crew)
        {
            // Use the selected employment type to choose inclusive hour boundaries.
            // Parsing failure and a value outside that type's range both mark this field.
            bool full = (EmploymentType)EmploymentBox.SelectedItem! == EmploymentType.FullTime;
            if (!int.TryParse(Fields["WeeklyHours"].Text.Trim(), out hours) || (full ? hours is < 25 or > 40 : hours is < 1 or > 24))
                Invalid(Fields["WeeklyHours"], full ? "FullTime requires 25–40 hours." : "PartTime requires 1–24 hours.");
        }
        if (first is not null) { Feedback.Text = "Check the marked fields. " + errors.GetError(first); first.Focus(); return null; }
        // Construct a replacement only after the form-level checks pass.
        // Domain constructors recheck their invariants; the UI is not the sole validator.
        try
        {
            string name = Fields["Name"].Text, phone = Fields["Telephone"].Text, email = Fields["Email"].Text;
            int id = original?.PersonId ?? 0;
            // Zero denotes an unsaved candidate; Edit retains the original identity.
            // Checked objects carry catalogue IDs through to the business layer.
            return role switch
            {
                Role.Performer => new Performer(name, phone, email, money, GenresBox.CheckedItems.Cast<Genre>(), id),
                Role.Crew => new Crew(name, phone, email, money, (EmploymentType)EmploymentBox.SelectedItem!, hours, id),
                Role.Vendor => new Vendor(name, phone, email, Fields["Business"].Text, CategoriesBox.CheckedItems.Cast<ProductCategory>(), id),
                _ => throw new ArgumentException("Choose a supported role.")
            };
        }
        catch (ArgumentException ex) { Feedback.Text = SafeErrors.Describe(ex); return null; }
        // Constructor rejection is displayed safely and never reaches SaveAsync's write.
    }

    internal async Task SaveAsync()
    {
        // Ignore duplicate requests while busy or after an outcome requiring a reload.
        // A validation failure or declined confirmation performs no write.
        if (busy || mustReload) return;
        Person? candidate = ReadCandidate(); if (candidate is null) return;
        if (!Confirm($"Save {candidate.Name} ({candidate.Role})?\n{candidate.Email}\n{candidate.GetRoleDetails()}\n\n" +
            (demo ? "Offline practice only; no MySQL write." : "This will save the record to MySQL."), "Confirm save"))
        { Feedback.Text = "Save cancelled. No data changed."; return; }
        // Confirmation previews the validated candidate, including its role-specific data.
        // Choosing Cancel keeps the editor open so the user can revise or discard input.
        // Capture the candidate before awaiting; worker code receives no form controls.
        // Disable Cancel as well as Save until the outstanding result is observed.
        busy = true; editorContent.Enabled = saveButton.Enabled = cancelButton.Enabled = false; UseWaitCursor = true;
        try
        {
            // Only a completed service call sets SavedId and closes the editor as saved.
            // The owner uses SavedId to decide whether to clear filters on its next read.
            SavedId = await controller.SaveAsync(original, candidate); saved = true; busy = false; DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex)
        {
            // Duplicate email is a known rejection and can be corrected in this editor.
            // Other argument errors also leave a retry possible after input correction.
            Feedback.Text = SafeErrors.Describe(ex);
            if (ex is DuplicateEmailException) { MarkError(Fields["Email"], Feedback.Text); Fields["Email"].Focus(); }
            // Unknown/failed writes require a reload, not an accidental double save.
            else if (ex is not ArgumentException) { mustReload = true; Feedback.Text += " Close this form and refresh before retrying."; }
            // The reload instruction does not assert a rollback or a committed write.
            // Only later readback can establish the actual stored state after uncertainty.
        }
        // Re-enable closing after a failed save, but keep Save blocked when reload is required.
        // Skip control updates after a successful close has disposed this modal form.
        finally { busy = false; if (!IsDisposed) { editorContent.Enabled = true; saveButton.Enabled = !mustReload; cancelButton.Enabled = true; UseWaitCursor = false; } }
    }
    // ErrorProvider is created directly, so release it with the form's other resources.
    protected override void Dispose(bool disposing) { if (disposing) errors.Dispose(); base.Dispose(disposing); }
}
// END AI-GENERATED CODE QUOTATION "
