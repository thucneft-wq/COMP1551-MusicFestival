// AI attribution: OpenAI ChatGPT, 20 October 2026.
// BEGIN AI-GENERATED CODE QUOTATION "
// This is an optional evidence tool, NOT the coursework application.
// Writes go through the unmodified application's actual menu in child processes.
// The verifier executes SELECT only. Credentials are never written to evidence.
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using MySqlConnector;

namespace MusicFestival.Evidence;

internal sealed partial class Program
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    private static readonly string[] Tables = ["People", "Performers", "Crew", "Vendors",
        "Genres", "ProductCategories", "PerformerGenres", "VendorCategories"];
    private static readonly int[] Counts = [6, 2, 2, 2, 3, 4, 4, 6];
    private readonly List<object> results = [];
    private readonly List<Trial> trials = [];
    private readonly string app;
    private readonly string folder;
    private string password = "";
    private string connectionString = "";
    private Snapshot? baseline;
    private Snapshot? last;
    private int sequence;
    private string phase = "Preflight";
    private bool completed;
    private readonly string runId = DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N")[..8];

    private Program(string app, string outputRoot)
    {
        this.app = Path.GetFullPath(app);
        folder = Path.Combine(Path.GetFullPath(outputRoot), runId);
    }

    private static async Task<int> Main(string[] args)
    {
        try
        {
            string app = Path.GetFullPath(GetArgument(args, "--app"));
            if (!File.Exists(app)) throw new InvalidOperationException("Application DLL not found. Run Run-Evidence.ps1 first.");
            if (args.Contains("--self-test")) return await SelfTest(app);
            var run = new Program(app, GetArgument(args, "--out"));
            return await run.Execute();
        }
        catch (Exception error)
        {
            Console.WriteLine("STOP: " + SafeError(error));
            return 1;
        }
    }

    private static string GetArgument(string[] args, string name)
    {
        int index = Array.IndexOf(args, name);
        if (index < 0 || index + 1 >= args.Length) throw new InvalidOperationException("Missing argument " + name);
        return args[index + 1];
    }

    private async Task<int> Execute()
    {
        Console.WriteLine("LIVE EVIDENCE RUN - comp1551_festival at 127.0.0.1:3307");
        Console.WriteLine("Uses festival_app and required TLS. Do not run another editing session during this test.");
        Console.WriteLine("Creates, edits and permanently deletes ONLY three uniquely tagged test records.");
        Console.WriteLine("The existing six records and catalogue rows must remain unchanged.");
        Console.WriteLine("AUTO_INCREMENT will advance; it is NOT reset. Logs include stored sample contact details.");
        Console.WriteLine("On failure: stop; inspect the evidence before attempting cleanup or another run.");
        Console.Write("Type RUN TESTS to consent, or Enter to cancel: ");
        if (Console.ReadLine() != "RUN TESTS") { Console.WriteLine("Cancelled; no database connection attempted."); return 2; }
        Console.Write("MySQL password for festival_app (hidden, local only): ");
        password = ReadPassword();
        if (password.Length == 0) { Console.WriteLine("Cancelled; empty password."); return 2; }
        connectionString = new MySqlConnectionStringBuilder
        {
            Server = "127.0.0.1", Port = 3307, Database = "comp1551_festival",
            UserID = "festival_app", Password = password, SslMode = MySqlSslMode.Required,
            AllowPublicKeyRetrieval = false, PersistSecurityInfo = false,
            ConnectionTimeout = 5, DefaultCommandTimeout = 10, Pooling = false
        }.ConnectionString;
        Directory.CreateDirectory(folder);
        Save("run-info.json", new { runId, StartedAt = DateTimeOffset.Now, Application = app,
            Sha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(app))),
            Mode = "Actual console application child processes with redirected stdin/stdout; not screenshots",
            Target = "festival_app / 127.0.0.1:3307 / comp1551_festival / TLS Required" });
        try
        {
            baseline = ReadSnapshot();
            last = baseline;
            Save("baseline.json", baseline);
            for (int i = 0; i < Tables.Length; i++) Require(baseline.Rows[Tables[i]].Count == Counts[i], "Baseline count mismatch: " + Tables[i]);
            foreach (string role in new[] { "Performer", "Crew", "Vendor" })
                Require(baseline.Rows["People"].Count(r => r["Role"] == role) == 2, "Baseline role count mismatch.");
            Require(baseline.Orphans.Values.All(n => n == 0), "Baseline contains orphan rows.");
            Require(baseline.Rows["Genres"].Select(r => r["GenreID"]).Order().SequenceEqual(new[] { "1", "2", "3" }), "Unexpected genre IDs.");
            Require(baseline.Rows["ProductCategories"].Select(r => r["CategoryID"]).Order().SequenceEqual(new[] { "1", "2", "3", "4" }), "Unexpected category IDs.");
            Pass("BASELINE", "Eight expected table counts; six people, two per role; no orphans.");

            await Step("READ_ALL", ["2", "", "0"], (text, _) => RequireListing(text, baseline.Rows["People"]));
            for (int role = 1; role <= 3; role++)
            {
                string name = new[] { "Performer", "Crew", "Vendor" }[role - 1];
                await Step("FILTER_" + name, ["3", S(role), "", "0"], (text, _) =>
                    RequireListing(text, baseline.Rows["People"].Where(r => r["Role"] == name).ToList()));
            }
            await Unchanged("INVALID_MENU", ["abc", "9", "0"], "Invalid choice. Enter a whole number from 0 to 6.");
            await Unchanged("CANCEL_ADD", ["1", "2", "/cancel", "0"], "Add cancelled. No record was saved.");
            string existingEmail = baseline.Rows["People"][0]["Email"]!;
            await Unchanged("DUPLICATE_EMAIL_ADD", ["1", "2", "Evidence Duplicate", "0900000000", existingEmail,
                "20.00", "1", "25", "Y", "/cancel", "0"], "This email already exists.");

            foreach (string role in new[] { "Crew", "Performer", "Vendor" })
            {
                var trial = new Trial(role, "Evidence " + role + " " + runId, "evidence." + role.ToLowerInvariant() + "." + runId + "@example.com");
                trials.Add(trial); // Record the unique identity BEFORE a possible insert.
                SaveManifest();
                List<string> inputs = AddInputs(trial);
                await Step("ADD_" + role, inputs, (text, snapshot) =>
                {
                    var rows = snapshot.Rows["People"].Where(r => r["Email"] == trial.Email).ToList();
                    Require(rows.Count == 1, "Expected exactly one newly saved test identity.");
                    trial.Id = int.Parse(rows[0]["PersonID"]!, CultureInfo.InvariantCulture);
                    Require(!baseline.Rows["People"].Any(r => r["PersonID"] == S(trial.Id)), "New ID overlaps baseline.");
                    Require(text.Contains("Record saved successfully. PersonID: " + trial.Id), "Application did not confirm Add.");
                    Require(text.Contains("Invalid input:"), "Blank-name validation not observed.");
                    if (role != "Vendor") Require(text.Contains("Enter a decimal using '.'"), "Invalid decimal was not rejected.");
                    Require(text.Contains(role == "Crew" ? "FullTime requires 25-40 hours" : "different catalogue IDs"), "Role-specific invalid input not rejected.");
                    VerifyTrial(snapshot, trial, false);
                });
                SaveManifest();
                await CheckRestart("RESTART_AFTER_ADD_" + role);

                List<string> edit = EditInputs(trial);
                await Step("EDIT_" + role, edit, (text, snapshot) =>
                {
                    Require(text.Contains("Changes saved successfully. PersonID: " + trial.Id), "Application did not confirm Edit.");
                    VerifyTrial(snapshot, trial, true);
                    trial.Edited = true;
                });
                SaveManifest();
                await CheckRestart("RESTART_AFTER_EDIT_" + role);

                // Blank edit fields keep current values, including the person's own email.
                List<string> keep = KeepInputs(trial);
                await Unchanged("CANCEL_EDIT_" + role, keep.Concat(new[] { "N", "0" }).ToList(), "Edit cancelled. No data changed.");
                await Unchanged("NOOP_EDIT_" + role, keep.Concat(new[] { "Y", "", "0" }).ToList(), "Changes saved successfully.");
                await Unchanged("CANCEL_DELETE_" + role, ["5", S(trial.Id), "N", "0"], "Deletion cancelled. No data changed.");
            }

            Trial crew = trials.Single(t => t.Role == "Crew");
            await Unchanged("DUPLICATE_EMAIL_EDIT", ["4", S(crew.Id), "", "", existingEmail, "", "", "", "Y", "/cancel", "0"], "This email already exists.");
            foreach (Trial trial in trials)
            {
                // Only delete a tracked ID whose name, email, role and details still match.
                Snapshot beforeDelete = ReadSnapshot();
                Require(Same(last!, beforeDelete), "Database changed outside this evidence run. Stopping before Delete.");
                VerifyTrial(beforeDelete, trial, true);
                await Step("DELETE_" + trial.Role, ["5", S(trial.Id), "Y", "", "0"], (text, snapshot) =>
                {
                    Require(text.Contains("Record deleted successfully. PersonID: " + trial.Id), "Application did not confirm Delete.");
                    foreach (string table in Tables.Where(t => t != "Genres" && t != "ProductCategories"))
                        Require(!snapshot.Rows[table].Any(r => r["PersonID"] == S(trial.Id)), "Test row/link remains in " + table);
                    trial.Deleted = true;
                });
                SaveManifest();
                await CheckRestart("RESTART_AFTER_DELETE_" + trial.Role);
                await Unchanged("MISSING_ID_" + trial.Role, ["5", S(trial.Id), "", "0"], "PersonID was not found. No data was changed.");
            }
            phase = "FINAL_RESTORE";
            Snapshot final = ReadSnapshot();
            Save("final.json", final);
            Require(Same(baseline, final), "Final table contents differ from baseline. Inspect evidence; do not reseed.");
            Pass("FINAL_RESTORE", "All eight table contents equal baseline; six people remain; no orphans. AUTO_INCREMENT excluded.");
            completed = true;
        }
        catch (Exception error)
        {
            string reason = SafeError(error);
            results.Add(new { Test = phase, Status = "FAIL / STOPPED", Detail = reason });
            Console.WriteLine("STOP: " + reason);
            Console.WriteLine("No further writes will be attempted. Keep this folder and inspect run-manifest.json before cleanup.");
        }
        finally
        {
            try { Save("observed-at-end.json", ReadSnapshot()); }
            catch { Console.WriteLine("Final database read unavailable; cleanup status is UNKNOWN."); }
            SaveManifest();
            Save("results.json", new { runId, CompletedAt = DateTimeOffset.Now,
                Status = completed ? "PASS" : "STOPPED - inspect evidence; test rows may remain", Results = results,
                Limitations = "Not screenshots. No server restart, outage, permission-denial, forced rollback or concurrency tests. Auto-increment counters are not restored." });
            File.WriteAllText(Path.Combine(folder, "READ-ME.txt"),
                "REAL EXECUTION EVIDENCE - not screenshots or recreated console images.\n" +
                "Each session starts the actual application DLL as a new process.\n" +
                "*.console.txt = captured stdout/stderr; *.input.json = ordered input lines (no password).\n" +
                "*.database.json = SELECT-only verification after that session.\n" +
                "results.json is the verdict; console success messages alone are not sufficient.\n" +
                "If STOPPED, do not rerun blindly or reload sampledata.sql. Inspect remaining exact IDs/emails.\n" +
                "Evidence includes sample database contact details. Review before sharing.\n");
            password = "";
            connectionString = "";
        }
        Console.WriteLine(completed ? "PASS - original table contents restored; six people remain." : "STOPPED - live testing is incomplete.");
        Console.WriteLine("Evidence folder: " + folder);
        return completed ? 0 : 1;
    }

    private async Task Step(string name, IReadOnlyList<string> input, Action<string, Snapshot> verify)
    {
        phase = name;
        Require(Same(last!, ReadSnapshot()), "Database changed outside this evidence run; no action submitted.");
        string stem = (++sequence).ToString("D2") + "-" + name;
        Save(stem + ".input.json", input);
        // Save captured output even if the child exits abnormally or times out.
        string text = await RunApp(app, input, password,
            output => File.WriteAllText(Path.Combine(folder, stem + ".console.txt"), output));
        Snapshot after = ReadSnapshot();
        Save(stem + ".database.json", after);
        verify(text, after);
        VerifyOriginalRows(after);
        Require(after.Orphans.Values.All(n => n == 0), "An orphan row was detected.");
        last = after;
        Pass(name, "Expected application output and database assertions passed. Evidence: " + stem);
    }

    private Task Unchanged(string name, IReadOnlyList<string> input, string message)
    {
        Snapshot expected = last!;
        return Step(name, input, (text, after) =>
        {
            Require(text.Contains(message), "Expected message missing: " + message);
            Require(Same(expected, after), "A rejected/cancelled/no-op operation changed database contents.");
        });
    }

    private Task CheckRestart(string name) => Step(name, ["2", "", "0"], (text, snapshot) =>
    {
        Require(Same(last!, snapshot), "Restart/read unexpectedly changed database contents.");
        RequireListing(text, snapshot.Rows["People"]);
        foreach (Trial trial in trials.Where(t => t.Id > 0 && !t.Deleted))
        {
            VerifyTrial(snapshot, trial, trial.Edited);
            string details = trial.Role switch
            {
                "Crew" => trial.Edited ? "Hourly rate: 18.50; Employment: PartTime; Weekly hours: 20" : "Hourly rate: 20.00; Employment: FullTime; Weekly hours: 25",
                "Performer" => trial.Edited ? "Fee: 1350.00;" : "Fee: 1200.00;",
                _ => trial.Edited ? "Business: Evidence Booth Updated;" : "Business: Evidence Booth;"
            };
            string block = PersonBlock(text, trial.Id);
            Require(block.Contains(details), "Restart listing has wrong role-specific values.");
            if (trial.Role != "Crew")
            {
                string catalogue = trial.Role == "Performer" ? "Genres" : "ProductCategories";
                string key = trial.Role == "Performer" ? "GenreID" : "CategoryID";
                string[] ids = trial.Role == "Performer" ? (trial.Edited ? ["2", "3"] : ["1", "2"]) : (trial.Edited ? ["2", "3", "4"] : ["1", "2", "3"]);
                foreach (string id in ids) Require(block.Contains(snapshot.Rows[catalogue].Single(r => r[key] == id)["Name"]!), "Linked catalogue name missing from restart listing.");
            }
        }
    });

    private void VerifyOriginalRows(Snapshot snapshot)
    {
        // Ignore ONLY known test IDs, never an email/name prefix or a broad ID range.
        var ids = trials.Where(t => t.Id > 0).Select(t => S(t.Id)).ToHashSet();
        foreach (string table in Tables)
        {
            var original = snapshot.Rows[table].Where(r => !r.ContainsKey("PersonID") || !ids.Contains(r["PersonID"]!)).ToList();
            Require(JsonSerializer.Serialize(original) == JsonSerializer.Serialize(baseline!.Rows[table]), "Original or unexpected rows changed in " + table);
        }
    }

    private static void VerifyTrial(Snapshot snapshot, Trial trial, bool edited)
    {
        var person = snapshot.Rows["People"].SingleOrDefault(r => r["PersonID"] == S(trial.Id));
        Require(person is not null && person["Email"] == trial.Email && person["Role"] == trial.Role &&
            person["Name"] == trial.Name + (edited ? " Updated" : "") && person["Telephone"] == (edited ? "0900000002" : "0900000001"), "Test identity/contact mismatch; refusing unsafe continuation.");
        string table = trial.Role == "Crew" ? "Crew" : trial.Role + "s";
        foreach (string other in new[] { "Crew", "Performers", "Vendors" }.Where(t => t != table))
            Require(!snapshot.Rows[other].Any(r => r["PersonID"] == S(trial.Id)), "Unexpected additional subtype for test identity.");
        if (trial.Role != "Performer") Require(!snapshot.Rows["PerformerGenres"].Any(r => r["PersonID"] == S(trial.Id)), "Unexpected genre links.");
        if (trial.Role != "Vendor") Require(!snapshot.Rows["VendorCategories"].Any(r => r["PersonID"] == S(trial.Id)), "Unexpected category links.");
        var row = snapshot.Rows[table].Single(r => r["PersonID"] == S(trial.Id));
        if (trial.Role == "Crew") Require(decimal.Parse(row["HourlyRate"]!, CultureInfo.InvariantCulture) == (edited ? 18.50m : 20m) && row["EmploymentType"] == (edited ? "PartTime" : "FullTime") && row["WeeklyHours"] == (edited ? "20" : "25"), "Crew details mismatch.");
        else
        {
            if (trial.Role == "Performer") Require(decimal.Parse(row["Fee"]!, CultureInfo.InvariantCulture) == (edited ? 1350m : 1200m), "Performer fee mismatch.");
            else Require(row["BusinessName"] == (edited ? "Evidence Booth Updated" : "Evidence Booth"), "Vendor business mismatch.");
            string links = trial.Role == "Performer" ? "PerformerGenres" : "VendorCategories";
            string key = trial.Role == "Performer" ? "GenreID" : "CategoryID";
            string[] expected = trial.Role == "Performer" ? (edited ? ["2", "3"] : ["1", "2"]) : (edited ? ["2", "3", "4"] : ["1", "2", "3"]);
            Require(snapshot.Rows[links].Where(r => r["PersonID"] == S(trial.Id)).Select(r => r[key]!).Order().SequenceEqual(expected), "Link rows mismatch (old links retained or new links missing).");
        }
    }

    private Snapshot ReadSnapshot()
    {
        using var connection = new MySqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction(IsolationLevel.RepeatableRead);
        var snapshot = new Snapshot();
        foreach (string table in Tables)
        {
            // Table names come exclusively from the fixed allow-list above.
            using var command = new MySqlCommand("SELECT * FROM `" + table + "`", connection, transaction);
            using var reader = command.ExecuteReader();
            var rows = new List<SortedDictionary<string, string?>>();
            while (reader.Read())
            {
                var row = new SortedDictionary<string, string?>(StringComparer.Ordinal);
                for (int i = 0; i < reader.FieldCount; i++) row[reader.GetName(i)] = reader.IsDBNull(i) ? null : Convert.ToString(reader.GetValue(i), CultureInfo.InvariantCulture);
                rows.Add(row);
            }
            snapshot.Rows[table] = rows.OrderBy(r => JsonSerializer.Serialize(r), StringComparer.Ordinal).ToList();
        }
        // Check both ends of both junction tables, not just the person reference.
        foreach (var item in new[] { ("PerformerGenres", "Performers", "Genres", "GenreID"), ("VendorCategories", "Vendors", "ProductCategories", "CategoryID") })
        {
            string sql = $"SELECT COUNT(*) FROM `{item.Item1}` l LEFT JOIN `{item.Item2}` p ON p.PersonID=l.PersonID LEFT JOIN `{item.Item3}` c ON c.`{item.Item4}`=l.`{item.Item4}` WHERE p.PersonID IS NULL OR c.`{item.Item4}` IS NULL";
            using var command = new MySqlCommand(sql, connection, transaction);
            snapshot.Orphans[item.Item1] = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        }
        transaction.Commit();
        return snapshot;
    }

    private static async Task<string> RunApp(string app, IReadOnlyList<string> input, string? password, Action<string>? capture = null)
    {
        var info = new ProcessStartInfo("dotnet") { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            WorkingDirectory = Path.GetDirectoryName(app)!, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        info.ArgumentList.Add(app);
        foreach (string suffix in new[] { "USER", "PASSWORD", "HOST", "PORT", "NAME" }) info.Environment.Remove("MUSICFESTIVAL_DB_" + suffix);
        if (password is not null)
        {
            info.Environment["MUSICFESTIVAL_DB_USER"] = "festival_app";
            info.Environment["MUSICFESTIVAL_DB_PASSWORD"] = password;
            info.Environment["MUSICFESTIVAL_DB_HOST"] = "127.0.0.1";
            info.Environment["MUSICFESTIVAL_DB_PORT"] = "3307";
            info.Environment["MUSICFESTIVAL_DB_NAME"] = "comp1551_festival";
        }
        using var process = Process.Start(info) ?? throw new InvalidOperationException("Application did not start.");
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        try
        {
            foreach (string line in input) await process.StandardInput.WriteLineAsync(line);
            process.StandardInput.Close();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
            await process.WaitForExitAsync(timeout.Token);
        }
        catch
        {
            if (!process.HasExited) { process.Kill(true); await process.WaitForExitAsync(); }
            capture?.Invoke(Redact((await stdout) + "\n[stderr]\n" + (await stderr), password));
            throw new InvalidOperationException("Application session interrupted/timed out. Outcome may be uncertain; inspect database. No retry.");
        }
        string text = await stdout;
        string errors = await stderr;
        capture?.Invoke(Redact(text + (errors.Length == 0 ? "" : "\n[stderr]\n" + errors), password));
        Require(process.ExitCode == 0 && string.IsNullOrWhiteSpace(errors), "Application exited abnormally. Database outcome may be uncertain.");
        Require(text.Contains("Goodbye."), "Session did not reach a normal menu exit.");
        return text;
    }

    private static void RequireListing(string text, List<SortedDictionary<string, string?>> people)
    {
        Require(text.Contains("Total records: " + people.Count), "Listing total mismatch.");
        var ids = Regex.Matches(text, @"(?m)^([0-9]+) \| ").Select(m => m.Groups[1].Value).Order().ToArray();
        Require(ids.SequenceEqual(people.Select(r => r["PersonID"]!).Order()), "Listing identities mismatch.");
        foreach (var person in people)
        {
            string block = PersonBlock(text, int.Parse(person["PersonID"]!, CultureInfo.InvariantCulture));
            Require(block.Contains(person["Name"]!) && block.Contains(" | " + person["Role"]) && block.Contains("Email: " + person["Email"]) && block.Contains("Telephone: " + person["Telephone"]), "Listing contact/role mismatch.");
        }
    }

    private static string PersonBlock(string text, int id)
    {
        Match match = Regex.Match(text, @"(?ms)^" + id + @" \| .*?(?=\r?\n\r?\n|\z)");
        Require(match.Success, "Person missing from listing.");
        return match.Value;
    }

    private static string ReadPassword()
    {
        if (Console.IsInputRedirected) throw new InvalidOperationException("Run interactively; password input must not come from a file or command argument.");
        var value = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); return value.ToString(); }
            if (key.Key == ConsoleKey.Escape) { Console.WriteLine(); return ""; }
            if (key.Key == ConsoleKey.Backspace) { if (value.Length > 0) value.Length--; }
            else if (!char.IsControl(key.KeyChar)) value.Append(key.KeyChar);
        }
    }

    private void Save(string name, object value) => File.WriteAllText(Path.Combine(folder, name), JsonSerializer.Serialize(value, Json));
    private void SaveManifest() => Save("run-manifest.json", new { runId, TestRecords = trials });
    private void Pass(string name, string detail) { results.Add(new { Test = name, Status = "PASS", Detail = detail }); Console.WriteLine("PASS " + name); }
    private static bool Same(Snapshot a, Snapshot b) => JsonSerializer.Serialize(a) == JsonSerializer.Serialize(b);
    private static string S(int value) => value.ToString(CultureInfo.InvariantCulture);
    private static string Redact(string text, string? secret) => string.IsNullOrEmpty(secret) ? text : text.Replace(secret, "[REDACTED]", StringComparison.Ordinal);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static string SafeError(Exception error) => error is MySqlException sql ? "MySQL error " + sql.Number + ". Check server, local credentials, TLS and table permissions; password not logged."
        : error is InvalidOperationException ? error.Message : error.GetType().Name + ": execution stopped; inspect saved evidence.";

    private static async Task<int> SelfTest(string app)
    {
        // Offline only: credentials are stripped and no database menu option is used.
        string text = await RunApp(app, ["abc", "9", "3", "8", "0", "0"], null);
        Require(text.Contains("Invalid choice.") && text.Contains("Invalid role choice."), "Offline real-process menu check failed.");
        var a = new Snapshot(); var b = new Snapshot();
        Require(Same(a, b), "Snapshot equality failed.");
        b.Orphans["PerformerGenres"] = 1;
        Require(!Same(a, b), "Snapshot difference missed.");
        string listing = "\n101 | Test Person | Crew\nTelephone: 000\nEmail: test@example.com\nHourly rate: 20.00\n\nTotal records: 1\n";
        RequireListing(listing, [new() { ["PersonID"] = "101", ["Name"] = "Test Person", ["Role"] = "Crew", ["Telephone"] = "000", ["Email"] = "test@example.com" }]);
        RunScenarioSelfTests();
        Console.WriteLine("SELF-TEST PASS: child-process menu, snapshot/listing checks, all role input plans and safety guards with in-memory fixtures. NO MYSQL CONNECTION.");
        return 0;
    }

    private static List<string> AddInputs(Trial trial)
    {
        List<string> inputs = ["1", S(trial.Menu), "", trial.Name, "0900000001", trial.Email];
        inputs.AddRange(trial.Role switch { "Crew" => new[] { "abc", "20.00", "1", "24", "25" },
            "Performer" => new[] { "abc", "1200.00", "1,1", "1,2" }, _ => new[] { "Evidence Booth", "1,1,2", "1,2,3" } });
        inputs.AddRange(["Y", "", "0"]);
        return inputs;
    }

    private static List<string> EditInputs(Trial trial)
    {
        List<string> inputs = ["4", S(trial.Id), trial.Name + " Updated", "0900000002", ""];
        inputs.AddRange(trial.Role switch { "Crew" => new[] { "18.50", "2", "20" },
            "Performer" => new[] { "1350.00", "2,3" }, _ => new[] { "Evidence Booth Updated", "2,3,4" } });
        inputs.AddRange(["Y", "", "0"]);
        return inputs;
    }

    private static List<string> KeepInputs(Trial trial)
    {
        List<string> inputs = ["4", S(trial.Id)];
        inputs.AddRange(Enumerable.Repeat("", trial.Role == "Crew" ? 6 : 5));
        return inputs;
    }

    private sealed class Snapshot
    {
        public SortedDictionary<string, List<SortedDictionary<string, string?>>> Rows { get; } = new(StringComparer.Ordinal);
        public SortedDictionary<string, int> Orphans { get; } = new(StringComparer.Ordinal);
    }
    private sealed class Trial(string role, string name, string email)
    {
        public string Role { get; } = role;
        public string Name { get; } = name;
        public string Email { get; } = email;
        public int Id { get; set; }
        public bool Edited { get; set; }
        public bool Deleted { get; set; }
        public int Menu => Role == "Performer" ? 1 : Role == "Crew" ? 2 : 3;
    }
}
// END AI-GENERATED CODE QUOTATION "
