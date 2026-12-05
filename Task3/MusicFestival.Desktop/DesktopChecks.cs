// AI-assisted implementation: OpenAI ChatGPT, 22 October 2026. See README.md.
// BEGIN AI-GENERATED CODE QUOTATION "
using System.Text.Json;
using MusicFestival.Models;
using MusicFestival.Repositories;
using MusicFestival.Services;

namespace MusicFestival.Desktop;

// Real WinForms controls and service, but an explicit in-memory repository.
// These checks are NOT evidence of MySQL integration, durability or performance.
internal static class DesktopChecks
{
    internal static void Run(string directory)
    {
        Directory.CreateDirectory(directory);
        var results = new List<object>();
        var repository = new PracticeRepository();
        var controller = new DesktopController(new FestivalService(repository));
        using var main = new MainForm(controller, true);
        void Check(string name, bool passed)
        {
            results.Add(new { name, passed });
            if (!passed) throw new InvalidOperationException(name);
        }
        void Capture(Form form, string name)
        {
            form.Refresh();
            using var bitmap = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(bitmap, form.ClientRectangle with { Width = form.Width, Height = form.Height });
            bitmap.Save(Path.Combine(directory, name + ".png"));
        }
        RecordForm Editor(Person? person = null)
        {
            var form = new RecordForm(controller, person, repository.GetGenres(), repository.GetCategories(), true);
            form.Confirm = (_, _) => true; form.Show(main); return form;
        }
        void Fill(RecordForm form, Role role, string email)
        {
            form.RoleBox.SelectedItem = role;
            form.Fields["Name"].Text = "GUI Test " + role;
            form.Fields["Telephone"].Text = "0900000000"; form.Fields["Email"].Text = email;
            form.Fields["Fee"].Text = "1500.00"; form.Fields["HourlyRate"].Text = "20.00";
            form.Fields["WeeklyHours"].Text = "25"; form.Fields["Business"].Text = "GUI Test Stall";
            form.GenresBox.SetItemChecked(0, true); form.GenresBox.SetItemChecked(1, true);
            for (int i = 0; i < 3; i++) form.CategoriesBox.SetItemChecked(i, true);
        }
        main.Shown += async (_, _) =>
        {
            string? failure = null;
            try
            {
                await main.Pending;
                Check("Initial list contains six fixture records", main.Grid.Rows.Count == 6);
                Check("Selected record shows role-specific details", main.Details.Text.Contains("Genres:"));
                Capture(main, "GUI01-directory");
                main.SearchBox.Text = "mOrGaN"; await main.SearchAsync();
                Check("Partial name search ignores case", main.Grid.Rows.Count == 1 && main.Selected?.PersonId == 101);
                main.SearchBox.Text = "crew@"; await main.SearchAsync();
                Check("Partial email search", main.Grid.Rows.Count == 2);
                Capture(main, "GUI02-search");
                await main.FilterAsync(Role.Vendor);
                Check("Search and role filters intersect", main.Grid.Rows.Count == 0);
                await main.ShowAllAsync(); await main.FilterAsync(Role.Vendor);
                Check("Role filter shows only vendors", main.Grid.Rows.Count == 2 && main.Selected?.Role == Role.Vendor);
                await main.ShowAllAsync();
                foreach (string query in new[] { "313", "%", "_", "no-such-person" })
                {
                    main.SearchBox.Text = query; await main.SearchAsync();
                    Check("Literal or absent search: " + query, main.Grid.Rows.Count == 0 && main.Status.Text.Contains("No matching"));
                }
                main.SearchBox.Text = " "; await main.SearchAsync();
                Check("Blank search rejected with guidance", main.Status.Text.Contains("Enter part"));
                await main.ShowAllAsync();
                Check("Clear restores all records and clears query", main.Grid.Rows.Count == 6 && main.SearchBox.Text == "");
                repository.FailReads = true; await main.LoadAsync();
                Check("Read failure clears stale rows and reports error", main.Grid.Rows.Count == 0 && main.Status.Text.Contains("failure"));
                repository.FailReads = false; await main.LoadAsync();
                Check("Refresh recovers after read failure", main.Grid.Rows.Count == 6);
                using (var form = Editor())
                {
                    Check("Missing required fields rejected", form.ReadCandidate() is null);
                    Fill(form, Role.Crew, "gui.crew@example.com");
                    form.EmploymentBox.SelectedItem = EmploymentType.PartTime; form.Fields["WeeklyHours"].Text = "30";
                    Check("PartTime 30 hours rejected", form.ReadCandidate() is null);
                    Capture(form, "GUI03-validation");
                    foreach (int hours in new[] { 1, 24 }) { form.Fields["WeeklyHours"].Text = hours.ToString(); Check("PartTime boundary " + hours, form.ReadCandidate() is Crew); }
                    form.EmploymentBox.SelectedItem = EmploymentType.FullTime;
                    foreach (int hours in new[] { 25, 40 }) { form.Fields["WeeklyHours"].Text = hours.ToString(); Check("FullTime boundary " + hours, form.ReadCandidate() is Crew); }
                    form.Fields["HourlyRate"].Text = "1.234";
                    Check("Money with excess decimal precision rejected", form.ReadCandidate() is null);
                    form.Fields["HourlyRate"].Text = "-1.50";
                    Check("Signed money remains compatible with existing domain rules", form.ReadCandidate() is Crew);
                    Fill(form, Role.Performer, "gui.performer@example.com"); form.GenresBox.SetItemChecked(1, false);
                    Check("Performer needs two genres", form.ReadCandidate() is null);
                    Fill(form, Role.Vendor, "gui.vendor@example.com"); form.CategoriesBox.SetItemChecked(2, false);
                    Check("Vendor needs three categories", form.ReadCandidate() is null);
                    Fill(form, Role.Crew, "gui.cancel@example.com"); form.Confirm = (_, _) => false;
                    await form.SaveAsync();
                    Check("Declined save writes nothing", repository.Writes == 0 && form.SavedId is null);
                    form.Confirm = (_, _) => true; form.Close();
                    Check("Closing unsaved form writes nothing", repository.Writes == 0);
                }
                foreach (Role role in Enum.GetValues<Role>())
                {
                    int id;
                    using (var form = Editor())
                    {
                        Fill(form, role, $"gui.{role}@example.com");
                        if (role == Role.Vendor) Capture(form, "GUI04-add-vendor");
                        await form.SaveAsync(); id = form.SavedId ?? 0;
                        Check("Add " + role, id > 302 && repository.GetById(id)?.Role == role);
                    }
                    using (var form = Editor(repository.GetById(id)))
                    {
                        Check("Edit locks role and retains ID: " + role, !form.RoleBox.Enabled && form.ReadCandidate()?.PersonId == id);
                        form.Fields["Name"].Text += " Updated";
                        await form.SaveAsync();
                        Check("Edit " + role, repository.GetById(id)!.Name.EndsWith("Updated"));
                    }
                }
                using (var form = Editor())
                {
                    Fill(form, Role.Crew, "TAYLOR.CREW@example.com"); int before = repository.Writes;
                    await form.SaveAsync();
                    Check("Duplicate email rejected without write", form.SavedId is null && repository.Writes == before && form.Feedback.Text.Length > 0);
                    form.Close();
                }
                using (var form = Editor(repository.GetById(201)))
                {
                    form.Fields["Email"].Text = "casey.crew@example.com"; int before = repository.Writes;
                    await form.SaveAsync();
                    Check("Duplicate email on edit rejected", form.SavedId is null && repository.Writes == before);
                    form.Close();
                }
                using (var form = Editor())
                {
                    Fill(form, Role.Crew, "gui.failure@example.com"); int before = repository.Writes;
                    repository.FailWrites = true; await form.SaveAsync();
                    Check("Unconfirmed save shows reload guidance", form.SavedId is null && form.Feedback.Text.Contains("refresh before retrying"));
                    repository.FailWrites = false; await form.SaveAsync();
                    Check("Unconfirmed save blocks blind retry", repository.Writes == before && form.SavedId is null);
                    form.Close();
                }
                await main.ShowAllAsync(); int count = repository.GetAll().Count;
                main.Confirm = (_, _) => false; await main.DeleteSelectedAsync();
                Check("Declined deletion preserves data", repository.GetAll().Count == count);
                // Test fixture confirmation seam, not a native UI automation deletion.
                main.Confirm = (_, _) => true; await main.DeleteSelectedAsync();
                Check("Confirmed fixture deletion refreshes list", repository.GetAll().Count == count - 1 && main.Grid.Rows.Count == count - 1);
                Person stale = repository.GetById(201)!;
                repository.Update(stale, new Crew("Concurrent edit", stale.Telephone, stale.Email, 20, EmploymentType.FullTime, 25, 201));
                bool conflict = false;
                try { await controller.DeleteAsync(stale); } catch (RecordConflictException) { conflict = true; }
                Check("Stale snapshot conflict preserved", conflict && repository.GetById(201) is not null);
                Check("Unexpected exception does not expose secrets", !SafeErrors.Describe(new Exception("password=secret" )).Contains("secret"));
                Check("Fixture restart resets temporary data", new PracticeRepository().GetAll().Count == 6);
            }
            catch (Exception ex) { failure = ex.ToString(); Environment.ExitCode = 1; }
            finally
            {
                File.WriteAllText(Path.Combine(directory, "results.json"), JsonSerializer.Serialize(new
                { timestamp = DateTimeOffset.Now, scope = "WinForms controls + unchanged service + in-memory fixture; no MySQL connection", checks = results, failure }, new JsonSerializerOptions { WriteIndented = true }));
                main.Close();
            }
        };
        Application.Run(main);
    }
}
// END AI-GENERATED CODE QUOTATION "
