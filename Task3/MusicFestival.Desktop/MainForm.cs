// AI-assisted implementation: OpenAI ChatGPT, 22 October 2026. See README.md.
// BEGIN AI-GENERATED CODE QUOTATION "
// Explanatory comments added with OpenAI ChatGPT assistance, 26 October 2026.
using MusicFestival.Models;

namespace MusicFestival.Desktop;

internal sealed class MainForm : Form
{
    // The view owns controls and display state; the controller supplies record operations.
    // The mode flag describes the selected repository, not a fallback strategy.
    private readonly DesktopController controller;
    private readonly bool demo;
    // Keep action collections so busy-state changes cover toolbar and role buttons.
    private readonly List<Button> actions = [];
    private readonly List<(Role? Role, Button Button)> roleButtons = [];
    internal readonly TextBox SearchBox = new() { Name = "SearchBox", Dock = DockStyle.Fill, MaxLength = 254, AccessibleName = "Search by name or email" };
    internal readonly DataGridView Grid = new() { Name = "PeopleGrid", Dock = DockStyle.Fill };
    internal readonly Label Status = Theme.Label("Ready");
    internal readonly TextBox Details = new() { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Color.White, AccessibleName = "Selected record details" };
    private readonly Label resultTitle = Theme.Label("Records", 11, true);
    private readonly Label modeLabel;
    private readonly Panel detailPanel = new() { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = Color.White };
    private readonly Button searchButton = Theme.Button("&Search");
    private readonly Button allButton = Theme.Button("&Clear filters");
    private readonly Button refreshButton = Theme.Button("&Refresh");
    private readonly Button addButton = Theme.Button("&Add record", true);
    private readonly Button editButton = Theme.Button("&Edit");
    private readonly Button deleteButton = Theme.Button("&Delete");
    private readonly TableLayoutPanel recordsLayout = new() { Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly TableLayoutPanel detailBody = new() { Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly TextBox contactDetails = new() { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, BackColor = Color.White, AccessibleName = "Selected person contact information" };
    // Separate headings identify selection even when long contact values need scrolling.
    // Full contact and subtype values remain in their own read-only text controls.
    private readonly Label selectedName = Theme.Label("Select a record", 18, true);
    private readonly Label selectedRoleLabel = Theme.Label("", 9, true);
    private readonly Panel listPanel = new() { Dock = DockStyle.Fill, BackColor = Color.White, Margin = Padding.Empty, Padding = new Padding(1) };
    private readonly TableLayoutPanel emptyState = new() { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Visible = false, BackColor = Color.White };
    private readonly Label emptyTitle = Theme.Label("", 16, true);
    private readonly Label emptyText = Theme.Label("", 10);
    private readonly Button recoveryButton = Theme.Button("Retry", true);
    private bool readFailed;
    // Applied search is separate from text being typed but not yet submitted.
    // Selected role combines with that applied term rather than replacing it.
    // Busy prevents overlapping operations from competing to update the same view.
    internal bool CompactLayout { get; private set; }
    private string? appliedSearch;
    private Role? selectedRole;
    private bool busy;
    // Event handlers retain their task for the in-process control checks to await.
    // Production confirmation uses a modal dialog; checks may inject a decision.
    internal Task Pending { get; private set; } = Task.CompletedTask;
    internal Func<string, string, bool> Confirm { get; set; }
    // Bind identity to the row's object, not its displayed index or editable cell text.
    internal Person? Selected => Grid.CurrentRow?.DataBoundItem is PersonRow row ? row.Person : null;

    public MainForm(DesktopController controller, bool demo)
    {
        this.controller = controller; this.demo = demo;
        Confirm = (message, title) => ConfirmationForm.Ask(this, message, title, demo);
        Text = "Music Festival Management System" + (demo ? " — Practice" : " — MySQL");
        Font = Theme.Body(); BackColor = Theme.Paper; ForeColor = Theme.Ink;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(1060, 720); ClientSize = new Size(1440, 800);
        modeLabel = Theme.Label(demo ? "Practice — temporary data" : "MySQL — not verified", 9);
        // Database mode is not labelled successful until a read actually completes.
        // This avoids treating construction of a repository as connection evidence.
        modeLabel.ForeColor = Theme.Accent;
        BuildLayout(); ConfigureGrid(); WireEvents();
        // Controls are built in logical 96-DPI units; scale only after the tree exists.
        AutoScaleDimensions = new SizeF(96, 96); PerformAutoScale(); AdaptLayout();
        // Wait for Shown so the window and its controls exist before the first read.
        Shown += (_, _) => Pending = LoadAsync();
        // Do not close mid-operation and leave an unobserved write outcome.
        FormClosing += (_, e) => { if (busy) { e.Cancel = true; SetStatus("Please wait for the current operation to finish.", true); } };
    }

    private void BuildLayout()
    {
        // Fixed-height header/filter/status rows surround an expanding records area.
        // Layout construction contains no service calls or database access.
        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Absolute, 54)); shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var brand = Theme.BrandBar("");
        // Replace the shared static mode label with this form's read-status label.
        brand.Controls.RemoveByKey("ModeLabel");
        modeLabel.Dock = DockStyle.Right; modeLabel.AutoSize = false; modeLabel.Width = 340; modeLabel.TextAlign = ContentAlignment.MiddleRight;
        brand.Controls.Add(modeLabel); shell.Controls.Add(brand, 0, 0);
        var content = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 16, 24, 8), Margin = Padding.Empty, ColumnCount = 1, RowCount = 4 };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 82)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); content.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        var heading = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); heading.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var titles = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty };
        titles.Controls.Add(Theme.Label("Festival Records", 24, true));
        titles.Controls.Add(Theme.Label(demo ? "Practice data disappears when the application closes." : "Find and manage performers, crew and vendors.", 10));
        heading.Controls.Add(titles, 0, 0);
        // Global Add/Refresh actions remain separate from selected-record actions.
        var topActions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 12, 0, 0) };
        topActions.Controls.AddRange([refreshButton, addButton]); heading.Controls.Add(topActions, 1, 0); content.Controls.Add(heading, 0, 0);
        var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 3, BackColor = Color.White, Padding = new Padding(12, 8, 12, 6), Margin = new Padding(0, 0, 0, 16) };
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 106)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 332)); filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
        filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 24)); filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); filters.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        filters.Controls.Add(Theme.Label("Search by name or email", 9, true), 0, 0); filters.Controls.Add(Theme.Label("Role", 9, true), 2, 0);
        SearchBox.Font = Theme.Body(11); SearchBox.Margin = new Padding(0, 3, 12, 0);
        searchButton.BackColor = Theme.Charcoal; searchButton.ForeColor = Color.White;
        searchButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(58, 61, 53);
        searchButton.FlatAppearance.MouseDownBackColor = Theme.Charcoal;
        filters.Controls.Add(SearchBox, 0, 1); filters.Controls.Add(searchButton, 1, 1); filters.Controls.Add(allButton, 3, 1);
        // Null represents All roles, not an extra domain role stored in a record.
        // Each role button reloads using the existing applied search term.
        var roles = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        foreach (Role? role in new Role?[] { null, Role.Performer, Role.Crew, Role.Vendor })
        {
            var button = Theme.Button(role?.ToString() ?? "All");
            button.AutoSize = false; button.MinimumSize = Size.Empty; button.Size = new Size(80, 34); button.Padding = Padding.Empty; button.Margin = new Padding(0, 0, 2, 0);
            button.AccessibleName = "Filter " + button.Text;
            button.Click += (_, _) => { selectedRole = role; Pending = LoadAsync(); };
            roleButtons.Add((role, button)); actions.Add(button); roles.Controls.Add(button);
        }
        filters.Controls.Add(roles, 2, 1);
        var hint = Theme.Label("Matches part of a name or email, not Person ID. Search and role filters work together.", 8); hint.ForeColor = Theme.Muted;
        filters.Controls.Add(hint, 0, 2); filters.SetColumnSpan(hint, 4); content.Controls.Add(filters, 0, 1);
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = Padding.Empty };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); table.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        resultTitle.Padding = new Padding(12, 6, 0, 0); table.Controls.Add(resultTitle, 0, 0);
        var tableSurface = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        // An overlay shares the table surface for loading, empty and failed-read states.
        // It replaces the visible grid without inventing placeholder record rows.
        tableSurface.Controls.Add(Grid); BuildEmptyState(); tableSurface.Controls.Add(emptyState); table.Controls.Add(tableSurface, 0, 1); listPanel.Controls.Add(table);
        var detailLayout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Margin = Padding.Empty };
        detailLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        detailLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24)); detailLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66));
        detailLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); detailLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        detailLayout.Controls.Add(Theme.Label("Selected record", 10, true), 0, 0);
        var personHeading = new Panel { Dock = DockStyle.Fill };
        selectedName.Dock = DockStyle.Top; selectedName.AutoSize = false; selectedName.Height = 36; selectedName.AutoEllipsis = true;
        selectedRoleLabel.Dock = DockStyle.Bottom; selectedRoleLabel.BackColor = Theme.Selection; selectedRoleLabel.AutoSize = false; selectedRoleLabel.Height = 25;
        personHeading.Controls.Add(selectedName); personHeading.Controls.Add(selectedRoleLabel); detailLayout.Controls.Add(personHeading, 0, 1);
        contactDetails.Font = Details.Font = Theme.Body(10); Details.Margin = new Padding(0, 8, 0, 0);
        // Contact and role-specific detail controls are separate for responsive placement.
        // Read-only detail text cannot bypass the editor's validation or confirmation.
        detailBody.Controls.Add(contactDetails); detailBody.Controls.Add(Details); detailLayout.Controls.Add(detailBody, 0, 2);
        var detailActions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        detailActions.Controls.AddRange([editButton, deleteButton]); detailLayout.Controls.Add(detailActions, 0, 3); detailPanel.Controls.Add(detailLayout);
        recordsLayout.Controls.Add(listPanel); recordsLayout.Controls.Add(detailPanel); content.Controls.Add(recordsLayout, 0, 2);
        Status.Dock = DockStyle.Fill; Status.AutoSize = false; Status.AccessibleName = "Operation status"; Status.Font = Theme.Body(9); content.Controls.Add(Status, 0, 3);
        shell.Controls.Add(content, 0, 1); Controls.Add(shell);
        actions.AddRange([searchButton, allButton, refreshButton, addButton, editButton, deleteButton]);
        // Reuse the same detail controls when resizing; do not recreate record objects.
        Resize += (_, _) => AdaptLayout(); AdaptLayout();
        // Apply the layout immediately as well as on subsequent window-size changes.
    }

    private void AdaptLayout()
    {
        // Normalize physical width before applying the 1,240 logical-pixel breakpoint.
        // Wide layouts put details beside the list; compact layouts put them below it.
        bool compact = ClientSize.Width * 96 / DeviceDpi < 1240;
        CompactLayout = compact;
        // Suspend layout while changing row/column definitions and cell positions.
        // This avoids rendering intermediate arrangements during a resize event.
        recordsLayout.SuspendLayout(); detailBody.SuspendLayout();
        recordsLayout.ColumnStyles.Clear(); recordsLayout.RowStyles.Clear();
        recordsLayout.ColumnCount = compact ? 1 : 2; recordsLayout.RowCount = compact ? 2 : 1;
        recordsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        if (!compact) recordsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 330 * DeviceDpi / 96));
        recordsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        if (compact) recordsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 274 * DeviceDpi / 96));
        recordsLayout.SetCellPosition(listPanel, new TableLayoutPanelCellPosition(0, 0));
        recordsLayout.SetCellPosition(detailPanel, new TableLayoutPanelCellPosition(compact ? 0 : 1, compact ? 1 : 0));
        detailPanel.Margin = compact ? new Padding(0, 12, 0, 0) : new Padding(16, 0, 0, 0);
        // Within compact details, contact and subtype values sit side by side.
        // Both areas remain present, including performer fee and all genre names.
        detailBody.ColumnStyles.Clear(); detailBody.RowStyles.Clear();
        detailBody.ColumnCount = compact ? 2 : 1; detailBody.RowCount = compact ? 1 : 2;
        detailBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, compact ? 50 : 100));
        if (compact) detailBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        detailBody.RowStyles.Add(new RowStyle(compact ? SizeType.Percent : SizeType.Absolute, compact ? 100 : 170 * DeviceDpi / 96));
        if (!compact) detailBody.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        detailBody.SetCellPosition(contactDetails, new TableLayoutPanelCellPosition(0, 0));
        detailBody.SetCellPosition(Details, new TableLayoutPanelCellPosition(compact ? 1 : 0, compact ? 0 : 1));
        detailBody.ResumeLayout(); recordsLayout.ResumeLayout(); UpdateSelection();
        // Refresh detail text to match compact/wide formatting after repositioning.
    }

    private void BuildEmptyState()
    {
        // Flexible spacer rows centre the message within the available list area.
        // The recovery action depends on failure state, not simply on a zero count.
        emptyState.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        emptyState.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); emptyState.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        emptyState.RowStyles.Add(new RowStyle(SizeType.Absolute, 76)); emptyState.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); emptyState.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        emptyTitle.Dock = emptyText.Dock = DockStyle.Fill; emptyTitle.AutoSize = emptyText.AutoSize = false;
        emptyTitle.TextAlign = emptyText.TextAlign = ContentAlignment.MiddleCenter;
        recoveryButton.Anchor = AnchorStyles.None;
        recoveryButton.Click += (_, _) => Pending = readFailed ? LoadAsync() : ShowAllAsync();
        emptyState.Controls.Add(emptyTitle, 0, 1); emptyState.Controls.Add(emptyText, 0, 2); emptyState.Controls.Add(recoveryButton, 0, 3);
    }

    private void ShowListState(string title, string message, bool visible, bool loading = false)
    {
        // Retry preserves the current query after a read error; Clear filters broadens it.
        // Loading hides the recovery button because a request is already in progress.
        emptyTitle.Text = title; emptyTitle.ForeColor = readFailed ? Theme.Error : Theme.Ink; emptyText.Text = message;
        recoveryButton.Text = readFailed ? "Retry" : "Clear filters"; recoveryButton.Visible = !loading;
        Grid.Visible = !visible;
        emptyState.Visible = visible; if (visible) emptyState.BringToFront();
        // Hidden grid rows cannot be mistaken for current results under an error overlay.
    }

    private void ConfigureGrid()
    {
        // The grid is a read-only directory, not a second editing surface.
        // All writes must pass through the existing editor or confirmed Delete path.
        // Explicit columns prevent the bound Person object from being auto-displayed.
        Grid.AutoGenerateColumns = false; Grid.ReadOnly = true;
        Grid.AllowUserToAddRows = false; Grid.AllowUserToDeleteRows = false; Grid.AllowUserToResizeRows = false;
        Grid.MultiSelect = false; Grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        Grid.RowHeadersVisible = false; Grid.BackgroundColor = Color.White; Grid.BorderStyle = BorderStyle.None;
        Grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal; Grid.GridColor = Theme.Line;
        Grid.EnableHeadersVisualStyles = false; Grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        Grid.ColumnHeadersHeight = 40; Grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Soft;
        Grid.ColumnHeadersDefaultCellStyle.ForeColor = Theme.Ink; Grid.ColumnHeadersDefaultCellStyle.Font = new Font(Font, FontStyle.Bold);
        Grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Soft;
        Grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Theme.Ink;
        Grid.DefaultCellStyle.SelectionBackColor = Theme.Selection; Grid.DefaultCellStyle.SelectionForeColor = Theme.Ink;
        Grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0); Grid.RowTemplate.Height = 38;
        Grid.AlternatingRowsDefaultCellStyle.BackColor = Theme.Soft;
        // Fill weights allocate available width while minimum widths protect readability.
        // Sorting is disabled here; this view does not claim a separate sort feature.
        foreach (var col in new[] { ("Id", "ID", 60f), ("Name", "Name", 150f), ("Role", "Role", 90f), ("Email", "Email", 230f), ("Telephone", "Telephone", 120f) })
            Grid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = col.Item1, HeaderText = col.Item2, Name = col.Item1, AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, FillWeight = col.Item3, MinimumWidth = col.Item1 == "Id" ? 55 : 90, SortMode = DataGridViewColumnSortMode.NotSortable });
        Grid.SelectionChanged += (_, _) => UpdateSelection();
        // Ignore header double-clicks and block editing while another operation is busy.
        Grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && !busy) Pending = OpenEditorAsync(true); };
    }

    private void WireEvents()
    {
        // Buttons and keyboard shortcuts call the same asynchronous operation methods.
        // Enter is consumed in Search so it does not also trigger a form-level action.
        searchButton.Click += (_, _) => Pending = SearchAsync();
        SearchBox.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter && !busy) { e.SuppressKeyPress = true; Pending = SearchAsync(); } };
        allButton.Click += (_, _) => Pending = ShowAllAsync();
        refreshButton.Click += (_, _) => Pending = LoadAsync();
        addButton.Click += (_, _) => Pending = OpenEditorAsync(false);
        editButton.Click += (_, _) => Pending = OpenEditorAsync(true);
        deleteButton.ForeColor = Theme.Error;
        deleteButton.Click += (_, _) => Pending = DeleteSelectedAsync();
        KeyPreview = true;
        // Ctrl+F moves focus only; F5 performs a read with the existing filters.
        KeyDown += (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.F) { SearchBox.Focus(); e.SuppressKeyPress = true; }
            if (e.KeyCode == Keys.F5 && !busy) { Pending = LoadAsync(); e.SuppressKeyPress = true; }
        };
    }

    internal Task SearchAsync()
    {
        // Empty input is a validation message, not an implicit request for all records.
        // Keep the previous applied filter until a non-empty term is submitted.
        // Clear filters is the explicit path back to the complete directory.
        if (busy) return Task.CompletedTask;
        // Do not overwrite an in-flight query with partially typed text.
        if (string.IsNullOrWhiteSpace(SearchBox.Text)) { SetStatus("Enter part of a name or email, or choose Clear filters to show all records.", true); SearchBox.Focus(); return Task.CompletedTask; }
        appliedSearch = SearchBox.Text.Trim(); return LoadAsync();
    }
    // Reset both dimensions together so an old role cannot silently restrict All.
    internal Task ShowAllAsync() { if (busy) return Task.CompletedTask; appliedSearch = null; selectedRole = null; SearchBox.Clear(); return LoadAsync(); }
    // Control checks can request a role through the same load path as role buttons.
    internal Task FilterAsync(Role? role) { selectedRole = role; return LoadAsync(); }

    internal async Task LoadAsync()
    {
        // A single active read owns the list and busy indicator until its finally block.
        // The loading overlay prevents previous rows appearing to be fresh results.
        if (busy) return;
        SetBusy(true); SetStatus("Loading records…");
        readFailed = false; ShowListState("Loading records", "Please wait while records are read.", true, true);
        // Capture filters before leaving the UI thread. No stale input is read there.
        string? query = appliedSearch; Role? role = selectedRole;
        // The captured pair describes one request, even though the awaited call is delayed.
        // There is no cancellation token here; busy state guards completion instead.
        try
        {
            var rows = await controller.ReadAsync(query, role);
            // Await resumes on the form's UI context before controls are updated.
            // Do not access disposed controls if the window lifetime has ended.
            if (IsDisposed) return;
            Grid.DataSource = rows.Select(p => new PersonRow(p)).ToList();
            // A successful read validates only this operation, not every database feature.
            // An empty result is still a successful read and has its own recovery hint.
            resultTitle.Text = (role?.ToString() ?? "All people") + $" · {rows.Count} record(s)";
            modeLabel.Text = demo ? "Practice — temporary data" : "MySQL — last read succeeded";
            ShowListState("No matching records", "Try a shorter name or email, or clear the filters.\nNo records match the current search and role.", rows.Count == 0);
            SetStatus(rows.Count == 0 ? "No matching records. Try a shorter name or email, or clear the filters." :
                (query is null ? "List loaded. Select a row to see all role details." : $"Results for \"{query}\". Search matches names and emails, not IDs."));
            // Status describes the returned list, not a measured performance guarantee.
        }
        catch (Exception ex)
        {
            // Discard old rows on failure so stale data cannot be edited as current data.
            // Keep the selected repository mode; never replace MySQL with practice data.
            Grid.DataSource = null; resultTitle.Text = "Records unavailable";
            readFailed = true;
            modeLabel.Text = demo ? "Practice — read failed" : "MySQL — read not confirmed";
            ShowListState("Could not read records", "Current records and details are unavailable.\nRetry to read the list. The data mode has not changed.", true);
            SetStatus(SafeErrors.Describe(ex), true);
            // SafeErrors suppresses unexpected exception details in the visible status.
        }
        finally { if (!IsDisposed) { SetBusy(false); UpdateSelection(); } }
    }

    private async Task OpenEditorAsync(bool edit)
    {
        // Capture the selected snapshot before awaiting catalogue retrieval.
        // Add has no original snapshot; Edit keeps its identity and conflict baseline.
        if (busy || (edit && Selected is null)) return;
        Person? original = edit ? Selected : null;
        SetBusy(true);
        try
        {
            var catalogue = await controller.CataloguesAsync();
            // Show a modal editor only after real catalogue values are available.
            // Disposal releases the editor when the user saves or closes it.
            using var editor = new RecordForm(controller, original, catalogue.Genres, catalogue.Categories, demo);
            // The parent remains busy while its modal child owns the record-editing flow.
            editor.ShowDialog(this);
            // A saved record may no longer match old filters, so clear them on success.
            // Cancelled editors do not clear the user's search or role selection.
            if (editor.SavedId.HasValue) { appliedSearch = null; selectedRole = null; SearchBox.Clear(); }
        }
        catch (Exception ex) { SetStatus(SafeErrors.Describe(ex), true); return; }
        finally { if (!IsDisposed) SetBusy(false); }
        // Reload after the modal editor closes, including cancellation without a write.
        // A catalogue/editor exception returns above after restoring the busy state.
        await LoadAsync();
    }

    internal async Task DeleteSelectedAsync()
    {
        // Show identity and role details before asking to remove the selected snapshot.
        // Cancellation exits before calling any service write method.
        // The repository still checks conflicts; confirmation alone is not authorization
        // to delete a record that changed after it was displayed.
        if (busy || Selected is not Person original) return;
        if (!Confirm($"Delete ID {original.PersonId}: {original.Name}?\n{original.Email}\n{original.GetRoleDetails()}\n\nThis cannot be undone." + (demo ? "\nOffline practice only." : "\nThis changes MySQL."), "Confirm deletion"))
        { SetStatus("Deletion cancelled. No data changed."); return; }
        SetBusy(true);
        try { await controller.DeleteAsync(original); }
        // On write failure, preserve the error and let the user explicitly refresh.
        // Do not automatically retry a deletion whose outcome may be uncertain.
        catch (Exception ex) { SetStatus(SafeErrors.Describe(ex), true); return; }
        finally { if (!IsDisposed) SetBusy(false); }
        await LoadAsync();
        // Do not claim a refreshed list if the post-delete read itself failed.
        if (Grid.DataSource is not null) SetStatus($"Record {original.PersonId} deleted. List refreshed.");
    }

    private void SetBusy(bool value)
    {
        // Disable inputs and actions together to prevent repeated or conflicting requests.
        // Reapply role styling while retaining the current filter selection.
        // UpdateSelection further restricts Edit/Delete when no record is selected.
        busy = value; SearchBox.Enabled = !value;
        foreach (Button action in actions) action.Enabled = !value;
        Grid.Enabled = !value; UseWaitCursor = value;
        // Disabling the grid also prevents the active row changing during a write.
        foreach (var pair in roleButtons)
        {
            pair.Button.BackColor = pair.Role == selectedRole ? Theme.Accent : Color.White;
            pair.Button.ForeColor = Theme.Ink;
            pair.Button.FlatAppearance.BorderSize = pair.Role == selectedRole ? 2 : 1;
        }
        UpdateSelection();
    }
    private void UpdateSelection()
    {
        // A selection is usable only when the form is idle and its last read succeeded.
        // Clear details during failures/loading rather than showing a stale person's data.
        editButton.Enabled = deleteButton.Enabled = !busy && Selected is not null;
        Person? p = busy || readFailed ? null : Selected;
        selectedName.Text = p?.Name ?? (busy || readFailed ? "Details unavailable" : "Select a record");
        selectedRoleLabel.Text = p?.Role.ToString() ?? "No record selected";
        contactDetails.Text = p is null ? "Select a record after the list loads." : CompactLayout
            ? $"Person ID: {p.PersonId}     Role: {p.Role}\r\nEmail: {p.Email}\r\nTelephone: {p.Telephone}"
            : $"Person ID: {p.PersonId}\r\nRole: {p.Role}\r\n\r\nEmail\r\n{p.Email}\r\n\r\nTelephone\r\n{p.Telephone}";
        Details.Text = p switch
        {
            // Display subtype values directly from the selected model, not grid columns.
            // This retains fields such as genres that do not belong in the common table.
            Performer x => $"Performer details\r\nPerformance fee: {x.Fee:0.00}\r\nGenres: {string.Join(", ", x.Genres.Select(g => g.Name))}",
            Crew x => $"Crew details\r\nHourly rate: {x.HourlyRate:0.00}\r\nEmployment: {x.EmploymentType}\r\nWeekly hours: {x.WeeklyHours}",
            Vendor x => $"Vendor details\r\nBusiness: {x.BusinessName}\r\nCategories: {string.Join(", ", x.Categories.Select(c => c.Name))}",
            _ => ""
        };
    }
    // Text carries the outcome; colour adds emphasis but is not the sole status signal.
    private void SetStatus(string message, bool error = false) { Status.Text = message; Status.ForeColor = error ? Theme.Error : Theme.Muted; }
    private sealed class PersonRow(Person person)
    {
        // This projection supplies simple grid properties without changing the model.
        // Retain the original snapshot for details, Edit and conflict-aware Delete.
        public Person Person { get; } = person;
        public int Id => Person.PersonId;
        public string Name => Person.Name;
        public string Role => Person.Role.ToString();
        public string Email => Person.Email;
        public string Telephone => Person.Telephone;
    }
}
// END AI-GENERATED CODE QUOTATION "
