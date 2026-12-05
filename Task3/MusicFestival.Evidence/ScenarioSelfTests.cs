// AI attribution: OpenAI ChatGPT, 20 October 2026.
// BEGIN AI-GENERATED CODE QUOTATION "
using System.Globalization;
using MusicFestival.Controllers;
using MusicFestival.Models;
using MusicFestival.Repositories;
using MusicFestival.Services;
using MusicFestival.Views;

namespace MusicFestival.Evidence;

internal sealed partial class Program
{
    private static void RunScenarioSelfTests()
    {
        // Prove that the exact live input plans match the real view/controller.
        // This repository is deliberately in-memory: NOT evidence of MySQL success.
        var repository = new FixtureRepository();
        repository.Insert(new Crew("Existing Fixture", "000", "existing@example.com", 20m, EmploymentType.FullTime, 25));
        string Session(IEnumerable<string> lines)
        {
            using var input = new StringReader(string.Join("\n", lines) + "\n");
            using var output = new StringWriter(CultureInfo.InvariantCulture);
            new FestivalController(new ConsoleView(input, output), new FestivalService(repository)).Run();
            string text = output.ToString();
            Require(text.Contains("Goodbye.") && !text.Contains("Input ended."), "Input plan exhausted before intended exit.");
            return text;
        }
        Require(Session(new[] { "1", "2", "/cancel", "0" }).Contains("Add cancelled."), "Cancel Add plan failed.");
        Require(Session(new[] { "1", "2", "Duplicate", "000", "existing@example.com", "20.00", "1", "25", "Y", "/cancel", "0" }).Contains("This email already exists."), "Duplicate Add plan failed.");
        Require(repository.GetAll().Count == 1, "Duplicate or cancelled Add saved data.");
        foreach (string role in new[] { "Crew", "Performer", "Vendor" })
        {
            var trial = new Trial(role, "Evidence " + role, role.ToLowerInvariant() + "@example.com");
            Require(Session(AddInputs(trial)).Contains("Record saved successfully."), "Add input plan failed: " + role);
            trial.Id = repository.GetAll().Single(p => p.Email == trial.Email).PersonId;
            Require(Session(EditInputs(trial)).Contains("Changes saved successfully."), "Edit input plan failed: " + role);
            Person before = repository.GetById(trial.Id)!;
            Require(before.Name.EndsWith(" Updated", StringComparison.Ordinal), "Updated name missing.");
            if (role == "Crew")
            {
                Require(Session(new[] { "4", S(trial.Id), "", "", "existing@example.com", "", "", "", "Y", "/cancel", "0" }).Contains("This email already exists."), "Duplicate Edit plan failed.");
                Require(repository.GetById(trial.Id)!.Email == trial.Email, "Duplicate Edit changed email.");
            }
            Require(Session(KeepInputs(trial).Concat(new[] { "N", "0" })).Contains("Edit cancelled."), "Cancel edit plan failed.");
            Require(ReferenceEquals(before, repository.GetById(trial.Id)), "Cancel mutated fixture.");
            Require(Session(KeepInputs(trial).Concat(new[] { "Y", "", "0" })).Contains("Changes saved successfully."), "No-op plan failed.");
            Require(Session(new[] { "5", S(trial.Id), "N", "0" }).Contains("Deletion cancelled."), "Cancel delete plan failed.");
            Require(repository.GetById(trial.Id) is not null, "Cancel deleted fixture.");
            Require(Session(new[] { "5", S(trial.Id), "Y", "", "0" }).Contains("Record deleted successfully."), "Delete plan failed.");
            Require(repository.GetById(trial.Id) is null, "Fixture not deleted.");
            Require(Session(new[] { "5", S(trial.Id), "", "0" }).Contains("PersonID was not found."), "Missing-ID plan failed.");
        }
        // Test the unchanged-row guard without touching disk or a database.
        var empty = new Snapshot();
        foreach (string table in Tables) empty.Rows[table] = [];
        var guard = new Program("not-executed.dll", ".") { baseline = empty };
        var unexpected = new Snapshot();
        foreach (string table in Tables) unexpected.Rows[table] = [];
        unexpected.Rows["People"].Add(new() { ["PersonID"] = "123", ["Name"] = "Unrelated" });
        ExpectRejected(() => guard.VerifyOriginalRows(unexpected), "Unknown rows were ignored.");
        ExpectRejected(() => VerifyTrial(empty, new Trial("Crew", "Test", "test@example.com") { Id = 123 }, false), "Missing test identity was accepted.");
        Require(Redact("password=secret", "secret") == "password=[REDACTED]", "Secret redaction failed.");
        Console.WriteLine("OFFLINE SCENARIOS PASS: all three role plans; duplicate email/Add cancellation; unknown-row/missing-identity guards; redaction.");
    }

    private static void ExpectRejected(Action action, string failure)
    {
        try { action(); }
        catch (InvalidOperationException) { return; }
        throw new InvalidOperationException(failure);
    }

    private sealed class FixtureRepository : IPersonRepository
    {
        public IReadOnlyList<Person> Search(string term) => throw new NotSupportedException();
        private readonly List<Person> people = [];
        private int next = 900;
        private readonly Genre[] genres = [new(1, "Rock"), new(2, "Pop"), new(3, "Electronic")];
        private readonly ProductCategory[] categories = [new(1, "Food"), new(2, "Drinks"), new(3, "Merchandise"), new(4, "Accessories")];
        public IReadOnlyList<Person> GetAll() => people.ToArray();
        public IReadOnlyList<Person> GetByRole(Role role) => people.Where(p => p.Role == role).ToArray();
        public IReadOnlyList<Genre> GetGenres() => genres;
        public IReadOnlyList<ProductCategory> GetCategories() => categories;
        public Person? GetById(int personId) => people.SingleOrDefault(p => p.PersonId == personId);
        public bool EmailExists(string email, int? excludeId = null) => people.Any(p => p.PersonId != excludeId && p.Email.Equals(email, StringComparison.OrdinalIgnoreCase));
        public int Insert(Person person)
        {
            int id = ++next;
            Person saved = person switch
            {
                Crew c => new Crew(c.Name, c.Telephone, c.Email, c.HourlyRate, c.EmploymentType, c.WeeklyHours, id),
                Performer p => new Performer(p.Name, p.Telephone, p.Email, p.Fee, p.Genres, id),
                Vendor v => new Vendor(v.Name, v.Telephone, v.Email, v.BusinessName, v.Categories, id),
                _ => throw new InvalidOperationException("Unsupported fixture role.")
            };
            people.Add(saved);
            return id;
        }
        public void Update(Person original, Person replacement) { people.Remove(original); people.Add(replacement); }
        public void Delete(Person original) => people.Remove(original);
    }
}
// END AI-GENERATED CODE QUOTATION "
