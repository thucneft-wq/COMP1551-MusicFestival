// AI-assisted implementation: OpenAI ChatGPT, 23 October 2026. See README.md.
// BEGIN AI-GENERATED CODE QUOTATION "
using System.Text.Json;
using MusicFestival.Models;
using MusicFestival.Services;

namespace MusicFestival.Desktop;

// Additive design checks: the historical 44-check harness is not modified.
// All data is isolated in memory; renders are not live MySQL evidence.
internal static class BackstageChecks
{
    internal static void Run(string directory)
    {
        if (Directory.Exists(directory) && Directory.EnumerateFileSystemEntries(directory).Any())
            throw new InvalidOperationException("Use a new evidence directory; do not overwrite historical results.");
        Directory.CreateDirectory(directory);
        var checks = new List<object>();
        var repository = new PracticeRepository();
        var controller = new DesktopController(new FestivalService(repository));
        using var main = new MainForm(controller, true);
        void Check(string name, bool passed)
        {
            checks.Add(new { name, passed });
            if (!passed) throw new InvalidOperationException(name);
        }
        void Capture(Form form, string name)
        {
            form.PerformLayout(); form.Refresh();
            using var bitmap = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
            bitmap.Save(Path.Combine(directory, name + ".png"));
            File.WriteAllText(Path.Combine(directory, name + "-layout.json"), JsonSerializer.Serialize(new {
                form.ClientSize, form.Size, form.DeviceDpi,
                controls = Descendants(form).Where(c => c.Visible).Select(c => new { type = c.GetType().Name, c.Text, c.Bounds, parent = c.Parent?.ClientRectangle })
            }));
        }
        IEnumerable<Control> Descendants(Control control) => control.Controls.Cast<Control>().SelectMany(c => new[] { c }.Concat(Descendants(c)));
        RecordForm Editor(Person? original)
        {
            var form = new RecordForm(controller, original, repository.GetGenres(), repository.GetCategories(), true);
            form.Confirm = (_, _) => true; form.Show(main); return form;
        }
        main.Shown += async (_, _) =>
        {
            string? failure = null;
            try
            {
                await main.Pending;
                main.ClientSize = new Size(1440 * main.DeviceDpi / 96, 800 * main.DeviceDpi / 96); await Task.Delay(80);
                Capture(main, "BS00-initial-layout");
                Check("Desktop uses side-by-side details", !main.CompactLayout);
                Check("Desktop Performer details include fee and all genres", main.Details.Text.Contains("1500.00") && main.Details.Text.Contains("Rock, Pop"));
                Check("Initial list remains six existing fixtures", main.Grid.Rows.Count == 6);
                Check("Palette matches Figma", Theme.Paper.ToArgb() == ColorTranslator.FromHtml("#F4F1E9").ToArgb() && Theme.Accent.ToArgb() == ColorTranslator.FromHtml("#D6EF68").ToArgb());
                Capture(main, "BS01-desktop-performer");
                Check("Desktop actions fit their containers", Descendants(main).OfType<Button>().Where(b => b.Visible).All(b => b.Parent!.ClientRectangle.Contains(b.Bounds)));
                main.ClientSize = new Size(1100 * main.DeviceDpi / 96, 720 * main.DeviceDpi / 96); await Task.Delay(80);
                Check("Compact uses below-table details", main.CompactLayout);
                Check("Compact retains Performer fee and genres", main.Details.Text.Contains("1500.00") && main.Details.Text.Contains("Rock, Pop"));
                Check("Compact grid still usable", main.Grid.Height >= 110 && main.Grid.Width >= 900);
                Check("Compact role details are not clipped", main.Details.Height >= TextRenderer.MeasureText(main.Details.Text, main.Details.Font, new Size(main.Details.Width - 24, int.MaxValue), TextFormatFlags.WordBreak).Height);
                Capture(main, "BS02-compact-performer");
                Check("Compact actions fit their containers", Descendants(main).OfType<Button>().Where(b => b.Visible).All(b => b.Parent!.ClientRectangle.Contains(b.Bounds)));
                main.ClientSize = new Size(1440 * main.DeviceDpi / 96, 800 * main.DeviceDpi / 96);
                foreach (Role role in Enum.GetValues<Role>())
                {
                    await main.FilterAsync(role);
                    Check("Directory filters " + role, main.Grid.Rows.Count == 2 && main.Selected?.Role == role);
                    Check("Role details remain available: " + role, main.Details.Text.Contains(role + " details"));
                    Capture(main, "BS03-selected-" + role);
                }
                await main.ShowAllAsync(); main.SearchBox.Text = "morgan"; await main.SearchAsync();
                Check("Name search retained", main.Grid.Rows.Count == 1 && main.Selected?.PersonId == 101);
                main.SearchBox.Text = "crew@"; await main.SearchAsync();
                Check("Email search retained", main.Grid.Rows.Count == 2);
                await main.FilterAsync(Role.Vendor);
                Check("Role and search intersect", main.Grid.Rows.Count == 0);
                Check("No-match state replaces the empty grid", !main.Grid.Visible && Descendants(main).OfType<Label>().Any(l => l.Visible && l.Text == "No matching records"));
                Capture(main, "BS04-no-matches");
                repository.FailReads = true; await main.LoadAsync();
                Check("Failed read hides stale details", main.Grid.Rows.Count == 0 && main.Details.Text == "");
                Check("Read failure presents retry state", !main.Grid.Visible && Descendants(main).OfType<Button>().Any(b => b.Visible && b.Text == "Retry"));
                Capture(main, "BS05-read-failure");
                repository.FailReads = false; await main.ShowAllAsync();
                Check("Read recovery restores fixtures", main.Grid.Rows.Count == 6);
                foreach (Role role in Enum.GetValues<Role>())
                {
                    using var form = Editor(null); form.RoleBox.SelectedItem = role;
                    Check("Add ID is read-only and assigned on save: " + role, form.IdentityBox.ReadOnly && form.IdentityBox.Text == "Assigned on save");
                    Check("Genre options exactly match repository: " + role, form.GenresBox.Items.Cast<Genre>().Select(g => g.Name).SequenceEqual(repository.GetGenres().Select(g => g.Name)));
                    Check("Category options exactly match repository: " + role, form.CategoriesBox.Items.Cast<ProductCategory>().Select(c => c.Name).SequenceEqual(repository.GetCategories().Select(c => c.Name)));
                    form.Fields["Name"].Text = "Design preview " + role; form.Fields["Email"].Text = "preview@example.com";
                    form.Fields["Telephone"].Text = "0900000000"; form.Fields["Fee"].Text = "1500.00"; form.Fields["Business"].Text = "Festival Kitchen";
                    form.GenresBox.SetItemChecked(0, true); form.GenresBox.SetItemChecked(1, true);
                    for (int i = 0; i < 3; i++) form.CategoriesBox.SetItemChecked(i, true);
                    Check("Selection counters reflect data: " + role, Descendants(form).OfType<Label>().Any(l => l.Text == "2 of 2 selected") && Descendants(form).OfType<Label>().Any(l => l.Text == "3 of 3 selected"));
                    await Task.Delay(50); Capture(form, "BS06-add-" + role);
                    if (role == Role.Crew)
                    {
                        form.Fields["WeeklyHours"].Text = "24";
                        Check("FullTime 24 is still invalid", form.ReadCandidate() is null);
                        Check("Hours error is visible inline", Descendants(form).OfType<Label>().Any(l => l.Visible && l.Text == "FullTime requires 25–40 hours."));
                        Capture(form, "BS07-crew-validation");
                    }
                    form.Close();
                }
                foreach (int id in new[] { 101, 201, 301 })
                {
                    using var form = Editor(repository.GetById(id));
                    Check("Edit identity and role stay locked: " + id, form.IdentityBox.ReadOnly && form.IdentityBox.Text == id.ToString() && !form.RoleBox.Enabled);
                    Check("Editor retains existing domain data: " + id, form.ReadCandidate()?.GetRoleDetails() == repository.GetById(id)!.GetRoleDetails());
                    Capture(form, "BS08-edit-" + id);
                    if (id == 101)
                    {
                        form.Fields["Email"].Text = "taylor.crew@example.com"; await form.SaveAsync();
                        Check("Duplicate email still blocks save", form.SavedId is null && repository.Writes == 0);
                        Capture(form, "BS09-duplicate-email");
                    }
                    form.Close();
                }
                using (var confirm = new ConfirmationForm("Person ID: 101\r\nAlex Morgan — Performer\r\n\r\nThis action cannot be undone. Practice data only.", "Confirm deletion", true))
                {
                    confirm.Show(main);
                    Check("Confirmation defaults to safe action", confirm.AcceptButton == confirm.SafeButton && confirm.CancelButton == confirm.SafeButton);
                    Check("Confirmation action remains explicit", confirm.ProceedButton.Text == "Delete");
                    Capture(confirm, "BS10-delete-confirmation"); confirm.Close();
                }
                Check("Design checks did not mutate fixture records", repository.Writes == 0 && repository.GetAll().Count == 6);
            }
            catch (Exception ex) { failure = ex.ToString(); Environment.ExitCode = 1; }
            finally
            {
                File.WriteAllText(Path.Combine(directory, "results.json"), JsonSerializer.Serialize(new
                { timestamp = DateTimeOffset.Now, dpi = main.DeviceDpi, clientWidth = main.ClientSize.Width, clientHeight = main.ClientSize.Height, scope = "Backstage WinForms rendering and controls; isolated fixture only; no MySQL", checks, failure }, new JsonSerializerOptions { WriteIndented = true }));
                main.Close();
            }
        };
        Application.Run(main);
    }
}
// END AI-GENERATED CODE QUOTATION "
