// AI attribution: OpenAI ChatGPT, 19 October 2026. See ../MusicFestival/LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Controllers;
using MusicFestival.Models;
using MusicFestival.Repositories;
using MusicFestival.Services;
using MusicFestival.Views;
using MySqlConnector;

internal static class ReadRecordsChecks
{
    private sealed class StubRepository : IPersonRepository
    {
        public IReadOnlyList<Person> Search(string term) => throw new NotSupportedException();
        public int Calls { get; private set; }
        public Func<IReadOnlyList<Person>> Read { get; init; } = () => Array.Empty<Person>();
        public IReadOnlyList<Person> GetAll() { Calls++; return Read(); }
        public IReadOnlyList<Person> GetByRole(Role role) { Calls++; return Read().Where(p => p.Role == role).ToList(); }
        public IReadOnlyList<Genre> GetGenres() => throw new NotSupportedException();
        public IReadOnlyList<ProductCategory> GetCategories() => throw new NotSupportedException();
        public bool EmailExists(string email, int? excludeId = null) => throw new NotSupportedException();
        public int Insert(Person person) => throw new NotSupportedException();
        public Person? GetById(int personId) => throw new NotSupportedException();
        public void Update(Person original, Person replacement) => throw new NotSupportedException();
        public void Delete(Person original) => throw new NotSupportedException();
    }

    public static (int Passed, int Failed) Run()
    {
        int passed = 0, failed = 0;
        void Require(bool condition) { if (!condition) throw new Exception("Assertion failed."); }
        void Check(string name, Action test)
        {
            try { test(); passed++; Console.WriteLine($"PASS {name}"); }
            catch (Exception error) { failed++; Console.WriteLine($"FAIL {name}: {error.Message}"); }
        }
        void Reject(Action action)
        {
            try { action(); }
            catch (RecordReadException) { return; }
            throw new Exception("Expected RecordReadException.");
        }

        Genre[] genres = { new(1, "Rock"), new(2, "Pop") };
        ProductCategory[] categories = { new(1, "Food"), new(2, "Drinks"), new(3, "Merchandise") };
        StoredPersonRow performer = new(101, "Alex Morgan", "0000000101", "alex.performer@example.com",
            "Performer", 101, 1500m, null, null, null, null, null, null);
        StoredPersonRow crew = new(201, "Taylor Green", "0000000201", "taylor.crew@example.com",
            "Crew", null, null, 201, 20m, "FullTime", 25, null, null);
        StoredPersonRow vendor = new(301, "Jordan White", "0000000301", "jordan.vendor@example.com",
            "Vendor", null, null, null, null, null, null, 301, "Festival Kitchen");
        Person P() => PersonMaterializer.Create(performer, genres, Array.Empty<ProductCategory>());
        Person C() => PersonMaterializer.Create(crew, Array.Empty<Genre>(), Array.Empty<ProductCategory>());
        Person V() => PersonMaterializer.Create(vendor, Array.Empty<Genre>(), categories);

        Check("Materializer makes one performer with two genres", () =>
        {
            var p = (Performer)P();
            Require(p.PersonId == 101 && p.Genres.Count == 2 && p.Fee == 1500m);
            Require(p.Telephone == "0000000101" && p.Genres[1].Name == "Pop");
        });
        Check("Materializer reads Crew fields", () => Require(C() is Crew c && c.WeeklyHours == 25 && c.HourlyRate == 20m));
        Check("Materializer reads Vendor fields and three categories", () => Require(V() is Vendor v && v.Categories.Count == 3 && v.BusinessName == "Festival Kitchen"));

        foreach (var row in new[] {
            performer with { PerformerId = null }, performer with { CrewId = 101 },
            performer with { Role = "Vendor" }, performer with { Role = "performer" },
            performer with { Id = 0 }, performer with { PerformerId = 102 },
            performer with { Fee = null }, performer with { Name = " " },
            performer with { Fee = 1.001m } })
        {
            Check("Materializer rejects invalid performer row " + (passed + failed), () =>
                Reject(() => PersonMaterializer.Create(row, genres, Array.Empty<ProductCategory>())));
        }
        foreach (var selected in new[] { Array.Empty<Genre>(), new[] { genres[0] }, new[] { genres[0], genres[0] }, new[] { genres[0], genres[1], new Genre(3, "Jazz") } })
            Check("Materializer rejects invalid genre selection " + (passed + failed), () =>
                Reject(() => PersonMaterializer.Create(performer, selected, Array.Empty<ProductCategory>())));
        Check("Materializer rejects performer with vendor links", () => Reject(() => PersonMaterializer.Create(performer, genres, categories)));
        Check("Materializer rejects vendor with only two categories", () => Reject(() => PersonMaterializer.Create(vendor, Array.Empty<Genre>(), categories.Take(2).ToArray())));
        Check("Materializer rejects crew with genre links", () => Reject(() => PersonMaterializer.Create(crew, genres, Array.Empty<ProductCategory>())));
        foreach (var row in new[] { crew with { WeeklyHours = 24 }, crew with { Employment = "0" }, crew with { Employment = "fulltime" }, crew with { Employment = null } })
            Check("Materializer rejects invalid crew row " + (passed + failed), () => Reject(() => PersonMaterializer.Create(row, Array.Empty<Genre>(), Array.Empty<ProductCategory>())));
        Check("Materializer accepts PartTime 24", () => Require(PersonMaterializer.Create(crew with { Employment = "PartTime", WeeklyHours = 24 }, Array.Empty<Genre>(), Array.Empty<ProductCategory>()) is Crew c && c.WeeklyHours == 24));

        Check("Service sorts identities and calls repository once", () =>
        {
            var repository = new StubRepository { Read = () => new[] { V(), P(), C() } };
            var result = new FestivalService(repository).GetAll();
            Require(repository.Calls == 1 && result.Select(p => p.PersonId).SequenceEqual(new[] { 101, 201, 301 }));
        });
        Check("Service keeps empty list distinct from failure", () => Require(new FestivalService(new StubRepository()).GetAll().Count == 0));
        Check("Service rejects duplicate person identities", () => Reject(() => new FestivalService(new StubRepository { Read = () => new[] { P(), P() } }).GetAll()));
        Check("Service rejects unsaved person", () => Reject(() => new FestivalService(new StubRepository { Read = () => new[] { new Crew("New", "001", "n@example.com", 1m, EmploymentType.PartTime, 1) } }).GetAll()));

        string Run(StubRepository repository, string script)
        {
            using var output = new StringWriter();
            new FestivalController(new ConsoleView(new StringReader(script), output), new FestivalService(repository)).Run();
            return output.ToString();
        }
        Check("Controller and view display all roles once with contact and details", () =>
        {
            var repository = new StubRepository { Read = () => new[] { P(), C(), V() } };
            string text = Run(repository, "2\n\n0\n");
            Require(repository.Calls == 1 && text.Contains("Total records: 3"));
            Require(text.Split("101 | Alex Morgan | Performer").Length - 1 == 1);
            foreach (string field in new[] { "Telephone: 0000000101", "Email: alex.performer@example.com", "Genres: Rock, Pop", "Weekly hours: 25", "Categories: Food, Drinks, Merchandise", "Press Enter", "Goodbye." }) Require(text.Contains(field));
        });
        Check("Database failure is not an empty-list message", () =>
        {
            string text = Run(new StubRepository { Read = () => throw new RecordReadException("Test connection failure.") }, "2\n\n0\n");
            Require(text.Contains("Unable to display records.") && text.Contains("Goodbye."));
            Require(!text.Contains("No records found.") && !text.Contains("Total records:"));
        });
        Check("Invalid stored collection displays no partial records", () =>
        {
            string text = Run(new StubRepository { Read = () => new[] { P(), P() } }, "2\n\n0\n");
            Require(text.Contains("Unable to display") && !text.Contains("Alex Morgan"));
        });
        Check("Every View all refreshes repository", () =>
        {
            var repository = new StubRepository();
            Run(repository, "2\n\n2\n\n0\n");
            Require(repository.Calls == 2);
        });
        Check("Exit and cancelled actions never read database", () =>
        {
            var repository = new StubRepository();
            Run(repository, "1\n0\n3\n0\n4\n0\n5\n0\n0\n");
            Require(repository.Calls == 0);
        });

        Dictionary<string, string?> settings = new()
        {
            ["MUSICFESTIVAL_DB_USER"] = "fixture_user",
            ["MUSICFESTIVAL_DB_PASSWORD"] = "fixture;Password='quoted'"
        };
        string? Read(string key) => settings.GetValueOrDefault(key);
        Check("Settings use local 3307 database and require TLS", () =>
        {
            var builder = new MySqlConnectionStringBuilder(DatabaseSettings.Build(Read));
            Require(builder.Server == "127.0.0.1" && builder.Port == 3307 && builder.Database == "comp1551_festival");
            Require(builder.SslMode == MySqlSslMode.Required && !builder.AllowPublicKeyRetrieval && !builder.PersistSecurityInfo);
        });
        Check("Settings builder preserves punctuation in password", () => Require(new MySqlConnectionStringBuilder(DatabaseSettings.Build(Read)).Password == settings["MUSICFESTIVAL_DB_PASSWORD"]));
        Check("Missing credentials fail without exposing values", () => Reject(() => DatabaseSettings.Build(_ => null)));
        foreach (string port in new[] { "0", "65536", "abc", "-1" })
            Check("Invalid port rejected " + port, () => { settings["MUSICFESTIVAL_DB_PORT"] = port; Reject(() => DatabaseSettings.Build(Read)); });

        Console.WriteLine($"READ RECORDS RESULT: {passed} passed; {failed} failed. Offline fixtures, not live MySQL.");
        return (passed, failed);
    }
}
// END AI-GENERATED CODE QUOTATION "
