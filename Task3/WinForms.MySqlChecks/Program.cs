// Separate live-test harness; application sources and historical tests are unchanged.
// AI-assisted verification code, OpenAI ChatGPT, 24 October 2026.
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MusicFestival.Desktop;
using MusicFestival.Models;
using MusicFestival.Repositories;
using MusicFestival.Services;
using MySqlConnector;

namespace WinForms.MySqlChecks;

internal static class Program
{
    private static readonly string[] Tables = ["People", "Performers", "Crew", "Vendors", "Genres", "ProductCategories", "PerformerGenres", "VendorCategories"];
    private static string connection = "", directory = "", phase = "";
    private static readonly List<object> Checks = [];
    private static bool failConnection;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "lifecycle") { LifecycleChecks.Run(args[1]); return; }
        if (args.Length != 2 || args[0] is not ("exercise" or "restart")) { Environment.ExitCode = 2; return; }
        phase = args[0]; directory = Path.GetFullPath(args[1]);
        Directory.CreateDirectory(directory);
        if (File.Exists(Path.Combine(directory, phase + "-results.json"))) { Environment.ExitCode = 3; return; }
        try
        {
            connection = DatabaseSettings.FromEnvironment();
            var settings = new MySqlConnectionStringBuilder(connection);
            string? expected = Environment.GetEnvironmentVariable("CW_TEST_DATABASE");
            if (settings.Database != expected || !Regex.IsMatch(settings.Database, "^comp1551_winforms_test_20261024_[a-f0-9]{8}$") ||
                settings.Server != "127.0.0.1" || settings.Port != 3307 || !Regex.IsMatch(settings.UserID, "^cw_gui_[a-f0-9]{10}$"))
                throw new InvalidOperationException("Safety guard: only the newly created isolated database/account is allowed.");
            Check("Connected to the exact isolated database", Scalar("SELECT DATABASE()") == expected);
            Check("TLS session is active", Rows("SHOW SESSION STATUS LIKE 'Ssl_cipher'").Single()[1].Length > 0);
            var repository = new PersonRepository(ConnectionForApplication);
            var controller = new DesktopController(new FestivalService(repository));
            ApplicationConfiguration.Initialize();
            using var main = new MainForm(controller, false);
            main.Text += " — ISOLATED TEST";
            main.Shown += async (_, _) =>
            {
                string? failure = null;
                try
                {
                    await main.Pending;
                    if (phase == "exercise") await Exercise(main, controller, repository);
                    else await Restart(main, repository);
                }
                catch (Exception ex) { failure = SafeFailure(ex); Environment.ExitCode = 1; }
                finally { WriteResults(failure); main.Close(); }
            };
            Application.Run(main);
        }
        catch (Exception ex) { WriteResults(SafeFailure(ex)); Environment.ExitCode = 1; }
    }

    private static string ConnectionForApplication() => failConnection
        ? new MySqlConnectionStringBuilder(connection) { Port = 1, ConnectionTimeout = 1, Pooling = false }.ConnectionString : connection;
    private static string SafeFailure(Exception ex) => ex is MySqlException sql
        ? $"MySQL error {sql.Number}; driver details omitted to protect credentials."
        : ex is InvalidOperationException ? "InvalidOperationException: " + ex.Message
        : ex is RecordReadException or RecordWriteException or ArgumentException
            ? ex.GetType().Name + ": " + SafeErrors.Describe(ex)
            : ex.GetType().Name + ": see the last completed check; sensitive exception details omitted.";
    private static void Check(string name, bool passed)
    {
        Checks.Add(new { name, passed });
        // Persist progress after each check, never a prefabricated PASS result.
        WriteResults(passed ? "IN_PROGRESS" : "Assertion failed: " + name);
        if (!passed) throw new InvalidOperationException("Assertion failed: " + name);
    }
    private static void WriteResults(string? failure) => File.WriteAllText(Path.Combine(directory, phase + "-results.json"),
        JsonSerializer.Serialize(new { timestamp = DateTimeOffset.Now, processId = Environment.ProcessId, phase,
            scope = "Unchanged WinForms source + unchanged service/repository + isolated live MySQL. In-process control methods; not physical mouse/keyboard automation.", checks = Checks, failure }, Json));
    private static List<string[]> Rows(string sql)
    {
        using var db = new MySqlConnection(connection); db.Open();
        using var cmd = new MySqlCommand(sql, db); using var reader = cmd.ExecuteReader();
        var rows = new List<string[]>();
        while (reader.Read()) rows.Add(Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? "<NULL>" : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture)!).ToArray());
        return rows;
    }
    private static string Scalar(string sql) => Rows(sql).Single().Single();
    private static void Sql(string sql)
    {
        using var db = new MySqlConnection(connection); db.Open(); using var cmd = new MySqlCommand(sql, db); cmd.ExecuteNonQuery();
    }
    private static string Snapshot()
    {
        // Data only: an InnoDB rolled-back insert may consume an auto-increment number.
        string rows = JsonSerializer.Serialize(Tables.Select(t => new { table = t, rows = Rows($"SELECT * FROM `{t}` ORDER BY 1,2") }));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rows)));
    }
    private static void Capture(Form form, string name)
    {
        form.PerformLayout(); form.Refresh();
        using var bitmap = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
        bitmap.Save(Path.Combine(directory, name + ".png"));
    }
    internal static async Task<RecordForm> Editor(MainForm owner, DesktopController controller, IPersonRepository repository, Person? original = null)
    {
        var form = new RecordForm(controller, original, repository.GetGenres(), repository.GetCategories(), false);
        // Show() can return before the posted Shown event initializes the dirty-state baseline.
        // Do not enter test input until the unchanged form has finished that event.
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        form.Shown += (_, _) => ready.TrySetResult();
        form.Confirm = (_, _) => true;
        form.Show(owner);
        try { await ready.Task.WaitAsync(TimeSpan.FromSeconds(10)); }
        catch { form.Dispose(); throw; }
        return form;
    }
    private static void Fill(RecordForm form, Role role)
    {
        form.RoleBox.SelectedItem = role;
        form.Fields["Name"].Text = "MySQL GUI Test " + role;
        form.Fields["Telephone"].Text = "0900002026";
        form.Fields["Email"].Text = "mysql.gui." + role.ToString().ToLowerInvariant() + "@example.com";
        form.Fields["Fee"].Text = "1500.25"; form.Fields["HourlyRate"].Text = "20.50";
        form.Fields["WeeklyHours"].Text = "25"; form.Fields["Business"].Text = "MySQL Test Stall";
        form.EmploymentBox.SelectedItem = EmploymentType.FullTime;
        for (int i = 0; i < form.GenresBox.Items.Count; i++) form.GenresBox.SetItemChecked(i, i < 2);
        for (int i = 0; i < form.CategoriesBox.Items.Count; i++) form.CategoriesBox.SetItemChecked(i, i < 3);
    }
    private static void Stored(Person p)
    {
        string[] common = Rows($"SELECT Name,Telephone,Email,Role FROM People WHERE PersonID={p.PersonId}").Single();
        Check("SQL common fields match ID " + p.PersonId, common.SequenceEqual(new[] { p.Name, p.Telephone, p.Email, p.Role.ToString() }));
        switch (p)
        {
            case Performer f:
                Check("SQL Performer fee and genre links match", decimal.Parse(Scalar($"SELECT Fee FROM Performers WHERE PersonID={f.PersonId}"), CultureInfo.InvariantCulture) == f.Fee &&
                    Rows($"SELECT GenreID FROM PerformerGenres WHERE PersonID={f.PersonId} ORDER BY GenreID").Select(r => int.Parse(r[0])).SequenceEqual(f.Genres.Select(g => g.GenreId).Order()));
                break;
            case Crew c:
                string[] row = Rows($"SELECT HourlyRate,EmploymentType,WeeklyHours FROM Crew WHERE PersonID={c.PersonId}").Single();
                Check("SQL Crew fields match", decimal.Parse(row[0], CultureInfo.InvariantCulture) == c.HourlyRate && row[1] == c.EmploymentType.ToString() && int.Parse(row[2]) == c.WeeklyHours);
                break;
            case Vendor v:
                Check("SQL Vendor business and category links match", Scalar($"SELECT BusinessName FROM Vendors WHERE PersonID={v.PersonId}") == v.BusinessName &&
                    Rows($"SELECT CategoryID FROM VendorCategories WHERE PersonID={v.PersonId} ORDER BY CategoryID").Select(r => int.Parse(r[0])).SequenceEqual(v.Categories.Select(c => c.CategoryId).Order()));
                break;
        }
    }
    private static async Task Exercise(MainForm main, DesktopController controller, PersonRepository repository)
    {
        string seed = Snapshot();
        Check("Initial MySQL list contains six seeded records", main.Grid.Rows.Count == 6);
        Check("Performer fee and genres loaded from MySQL", main.Selected?.PersonId == 101 && main.Details.Text.Contains("1500.00") && main.Details.Text.Contains("Rock, Pop"));
        Check("Genres come from MySQL catalogue", repository.GetGenres().Select(g => g.Name).SequenceEqual(new[] { "Rock", "Pop", "Electronic" }));
        Check("Categories come from MySQL catalogue", repository.GetCategories().Select(c => c.Name).SequenceEqual(new[] { "Food", "Drinks", "Merchandise", "Accessories" }));
        Capture(main, "LIVE01-directory");
        foreach (Role role in Enum.GetValues<Role>())
        {
            await main.FilterAsync(role);
            Check("Filter " + role, main.Grid.Rows.Count == 2 && main.Selected?.Role == role && main.Details.Text.Contains(role + " details"));
        }
        await main.ShowAllAsync();
        foreach (var item in new[] { ("mOrGaN", 1), ("crew@", 2), ("313", 0), ("%", 0), ("_", 0), ("' OR 1=1 --", 0), ("no-such-record", 0) })
        {
            main.SearchBox.Text = item.Item1; await main.SearchAsync();
            Check("Literal name/email search: " + item.Item1, main.Grid.Rows.Count == item.Item2);
        }
        main.SearchBox.Text = "crew@"; await main.SearchAsync(); Capture(main, "LIVE02-email-search");
        await main.FilterAsync(Role.Vendor); Check("Role/search intersection", main.Grid.Rows.Count == 0);
        Capture(main, "LIVE03-no-matches");
        main.SearchBox.Text = " "; await main.SearchAsync(); Check("Blank search is rejected", main.Status.Text.Contains("Enter part"));
        await main.ShowAllAsync(); Check("Clear restores all rows", main.Grid.Rows.Count == 6 && main.SearchBox.Text == "");
        failConnection = true; await main.LoadAsync();
        Check("Connection failure clears stale list/details", main.Grid.Rows.Count == 0 && main.Selected is null && main.Details.Text == "");
        Capture(main, "LIVE04-read-failure");
        failConnection = false; await main.LoadAsync(); Check("Refresh recovers on the same test database", main.Grid.Rows.Count == 6);
        Check("Read-only operations preserved all rows", Snapshot() == seed);

        using (var f = await Editor(main, controller, repository))
        {
            Check("Required fields rejected", f.ReadCandidate() is null);
            Fill(f, Role.Crew); f.Fields["Email"].Text = "bad email@example.com";
            Check("Whitespace email rejected", f.ReadCandidate() is null);
            Fill(f, Role.Crew);
            foreach (var pair in new[] { (EmploymentType.PartTime, new[] { 0, 25, 30 }), (EmploymentType.FullTime, new[] { 24, 41 }) })
            {
                f.EmploymentBox.SelectedItem = pair.Item1;
                foreach (int hours in pair.Item2) { f.Fields["WeeklyHours"].Text = hours.ToString(); Check($"Reject {pair.Item1} hours {hours}", f.ReadCandidate() is null); }
            }
            Capture(f, "LIVE05-hours-validation");
            foreach (var pair in new[] { (EmploymentType.PartTime, new[] { 1, 24 }), (EmploymentType.FullTime, new[] { 25, 40 }) })
            {
                f.EmploymentBox.SelectedItem = pair.Item1;
                foreach (int hours in pair.Item2) { f.Fields["WeeklyHours"].Text = hours.ToString(); Check($"Accept boundary {pair.Item1} {hours}", f.ReadCandidate() is Crew); }
            }
            foreach (string money in new[] { "1.234", "100000000", "not money" })
            { f.Fields["HourlyRate"].Text = money; Check("Reject invalid money " + money, f.ReadCandidate() is null); }
            f.Fields["HourlyRate"].Text = "-1.50"; Check("Existing signed-money rule retained", f.ReadCandidate() is Crew);
            Fill(f, Role.Performer); f.GenresBox.SetItemChecked(1, false); Check("One genre rejected", f.ReadCandidate() is null);
            f.GenresBox.SetItemChecked(1, true); f.GenresBox.SetItemChecked(2, true); Check("Three genres rejected", f.ReadCandidate() is null);
            Fill(f, Role.Vendor); f.CategoriesBox.SetItemChecked(2, false); Check("Two categories rejected", f.ReadCandidate() is null);
            f.CategoriesBox.SetItemChecked(2, true); f.CategoriesBox.SetItemChecked(3, true); Check("Four categories rejected", f.ReadCandidate() is null);
            Fill(f, Role.Vendor); f.Fields["Business"].Clear(); Check("Missing business rejected", f.ReadCandidate() is null);
            Fill(f, Role.Crew); f.Confirm = (_, _) => false; await f.SaveAsync();
            Check("Cancelled Add commits nothing", f.SavedId is null && Snapshot() == seed);
            f.Confirm = (_, _) => true; f.Close();
            Check("Discarding unsaved Add commits nothing", Snapshot() == seed);
        }
        using (var f = await Editor(main, controller, repository))
        {
            Fill(f, Role.Crew); f.Fields["Email"].Text = "TAYLOR.CREW@example.com";
            await f.SaveAsync();
            Check("MySQL case-insensitive duplicate Add rejected", f.SavedId is null && f.Feedback.Text.Contains("already exists") && Snapshot() == seed);
            Capture(f, "LIVE06-duplicate-add"); f.Close();
        }
        using (var f = await Editor(main, controller, repository))
        {
            Fill(f, Role.Crew); failConnection = true; await f.SaveAsync();
            Check("Connection failure does not claim save success", f.SavedId is null && f.Feedback.Text.Contains("refresh before retrying"));
            failConnection = false; await f.SaveAsync();
            Check("Failed save blocks blind retry and preserves data", f.SavedId is null && Snapshot() == seed); f.Close();
        }

        var ids = new List<int>();
        foreach (Role role in Enum.GetValues<Role>())
        {
            Person expected;
            int id;
            using (var f = await Editor(main, controller, repository))
            {
                Fill(f, role); expected = f.ReadCandidate()!; Capture(f, "LIVE07-add-" + role);
                await f.SaveAsync(); id = f.SavedId ?? 0;
                Check("Add committed " + role, id > 302 && repository.GetById(id)?.Role == role);
            }
            ids.Add(id); Person saved = repository.GetById(id)!;
            Check("Added values round-trip " + role, saved.Name == expected.Name && saved.Email == expected.Email && saved.GetRoleDetails() == expected.GetRoleDetails()); Stored(saved);
            using (var f = await Editor(main, controller, repository, saved))
            {
                Check("Edit keeps immutable ID and role " + role, f.IdentityBox.Text == id.ToString() && f.IdentityBox.ReadOnly && !f.RoleBox.Enabled);
                f.Fields["Name"].Text += " Edited"; f.Fields["Telephone"].Text = "0911112026";
                f.Fields["Email"].Text = "edited." + role.ToString().ToLowerInvariant() + "@example.com";
                if (role == Role.Performer) { f.Fields["Fee"].Text = "1750.50"; f.GenresBox.SetItemChecked(0, false); f.GenresBox.SetItemChecked(2, true); }
                if (role == Role.Crew) { f.Fields["HourlyRate"].Text = "22.75"; f.EmploymentBox.SelectedItem = EmploymentType.PartTime; f.Fields["WeeklyHours"].Text = "24"; }
                if (role == Role.Vendor) { f.Fields["Business"].Text = "Updated MySQL Stall"; f.CategoriesBox.SetItemChecked(0, false); f.CategoriesBox.SetItemChecked(3, true); }
                expected = f.ReadCandidate()!; Capture(f, "LIVE08-edit-" + role); await f.SaveAsync();
                Check("Edit committed " + role, f.SavedId == id);
            }
            saved = repository.GetById(id)!; Check("Edited values round-trip " + role, saved.Name == expected.Name && saved.GetRoleDetails() == expected.GetRoleDetails()); Stored(expected);
        }
        string beforeCancel = Snapshot();
        using (var f = await Editor(main, controller, repository, repository.GetById(ids[0])))
        {
            f.Fields["Name"].Text = "Must not persist"; f.Confirm = (_, _) => false; await f.SaveAsync();
            Check("Cancelled Edit preserves stored data", f.SavedId is null && Snapshot() == beforeCancel);
            f.Close(); Check("Keep editing prevents form close", !f.IsDisposed);
            f.Confirm = (_, _) => true; f.Close(); Check("Discard Edit preserves stored data", Snapshot() == beforeCancel);
        }
        using (var f = await Editor(main, controller, repository, repository.GetById(ids[0])))
        {
            f.Fields["Email"].Text = "CASEY.CREW@example.com"; await f.SaveAsync();
            Check("Duplicate Edit preserves all tables", f.SavedId is null && f.Feedback.Text.Contains("already exists") && Snapshot() == beforeCancel);
            Capture(f, "LIVE09-duplicate-edit"); f.Close();
        }
        Person stale = repository.GetById(ids[1])!;
        Sql($"UPDATE People SET Name='MySQL concurrent writer' WHERE PersonID={stale.PersonId}");
        string concurrent = Snapshot(); bool conflict = false;
        try { await controller.SaveAsync(stale, stale); } catch (RecordConflictException) { conflict = true; }
        Check("Stale edit cannot overwrite concurrent writer", conflict && Snapshot() == concurrent);
        conflict = false; try { await controller.DeleteAsync(stale); } catch (RecordConflictException) { conflict = true; }
        Check("Stale delete cannot remove concurrent writer", conflict && Snapshot() == concurrent);

        // Deliberately bypass service catalogue pre-check to exercise a real FK failure
        // after parent/subtype writes, not merely an in-memory exception.
        string beforeFault = Snapshot(); bool failed = false;
        try { repository.Insert(new Performer("Rollback probe", "0900000000", "rollback.probe@example.com", 1, new[] { new Genre(1, "Rock"), new Genre(int.MaxValue, "Missing") })); }
        catch (RecordWriteException) { failed = true; }
        Check("Actual FK failure rolls back parent/subtype/link Add", failed && Snapshot() == beforeFault);
        var old = (Performer)repository.GetById(ids[0])!; failed = false;
        try { repository.Update(old, new Performer("Must roll back", old.Telephone, old.Email, 99, new[] { new Genre(1, "Rock"), new Genre(int.MaxValue, "Missing") }, old.PersonId)); }
        catch (RecordWriteException) { failed = true; }
        Check("Actual FK failure rolls back multi-step Edit", failed && Snapshot() == beforeFault);
        Check("Missing positive ID returns no record", repository.GetById(int.MaxValue) is null);
        await main.ShowAllAsync(); Check("Nine committed rows visible", main.Grid.Rows.Count == 9); Capture(main, "LIVE10-before-process-restart");
        File.WriteAllText(Path.Combine(directory, "restart-manifest.json"), JsonSerializer.Serialize(new { ids, seedHash = seed, persistedHash = Snapshot(), createdByProcess = Environment.ProcessId }, Json));
    }

    private static async Task Restart(MainForm main, PersonRepository repository)
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(directory, "restart-manifest.json")));
        var root = manifest.RootElement;
        var ids = root.GetProperty("ids").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        Check("A new process is reading persisted data", root.GetProperty("createdByProcess").GetInt32() != Environment.ProcessId);
        Check("All committed values survived process restart", Snapshot() == root.GetProperty("persistedHash").GetString() && main.Grid.Rows.Count == 9);
        Capture(main, "LIVE11-after-process-restart");
        foreach (int id in ids)
        {
            Person person = repository.GetById(id) ?? throw new InvalidOperationException("Missing test record.");
            if (id <= 302 || !person.Email.StartsWith("edited.", StringComparison.Ordinal)) throw new InvalidOperationException("Refusing to delete a non-test record.");
            await main.ShowAllAsync(); main.SearchBox.Text = person.Email; await main.SearchAsync();
            Check("Delete targets only exact owned test ID " + id, main.Grid.Rows.Count == 1 && main.Selected?.PersonId == id);
            string before = Snapshot(); main.Confirm = (_, _) => false; await main.DeleteSelectedAsync();
            Check("Cancel Delete preserves " + person.Role, Snapshot() == before && repository.GetById(id) is not null);
            if (id == ids[0])
            {
                using var dialog = new ConfirmationForm($"Test database only\nPerson ID: {id}\n{person.Name}\n{person.Email}", "Confirm deletion", false);
                dialog.Show(main); Check("Confirmation has safe Enter/Escape defaults", dialog.AcceptButton == dialog.SafeButton && dialog.CancelButton == dialog.SafeButton); Capture(dialog, "LIVE12-confirmation"); dialog.Close();
            }
            main.Confirm = (_, _) => true; await main.DeleteSelectedAsync();
            Check("Confirmed Delete removes " + person.Role, repository.GetById(id) is null);
            Check("SQL finds no parent/subtype/link rows for " + id, new[] { "People", "Performers", "Crew", "Vendors", "PerformerGenres", "VendorCategories" }.All(t => Scalar($"SELECT COUNT(*) FROM `{t}` WHERE PersonID={id}") == "0"));
            bool missing = false; try { repository.Delete(person); } catch (RecordNotFoundException) { missing = true; }
            Check("Deleting missing ID reports not found", missing);
        }
        await main.ShowAllAsync();
        Check("Six seed records and all shared catalogues preserved", main.Grid.Rows.Count == 6 && Snapshot() == root.GetProperty("seedHash").GetString());
        Capture(main, "LIVE13-final-six-records");
    }
}
