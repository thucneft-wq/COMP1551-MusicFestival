// AI attribution: OpenAI ChatGPT, 20 October 2026. See ../MusicFestival/LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Controllers;
using MusicFestival.Models;
using MusicFestival.Repositories;
using MusicFestival.Services;
using MusicFestival.Views;
using MySqlConnector;

internal static class SearchChecks
{
    // This fixture verifies application orchestration, NOT MySQL collation behavior.
    // Unexpected writes or catalogue reads fail rather than silently succeeding.
    private sealed class Stub : IPersonRepository
    {
        public IReadOnlyList<Person> People { get; init; } = Array.Empty<Person>();
        public Func<string, IReadOnlyList<Person>>? Read { get; init; }
        public string? LastTerm { get; private set; }
        public int SearchCalls { get; private set; }
        public int AllCalls { get; private set; }
        public IReadOnlyList<Person> Search(string term)
        {
            LastTerm = term;
            SearchCalls++;
            return Read is not null ? Read(term) : People.Where(p =>
                p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                p.Email.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        public IReadOnlyList<Person> GetAll() { AllCalls++; return People; }
        public IReadOnlyList<Person> GetByRole(Role role) => throw new NotSupportedException();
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
            try { test(); passed++; Console.WriteLine($"PASS Search: {name}"); }
            catch (Exception error) { failed++; Console.WriteLine($"FAIL Search: {name}: {error.Message}"); }
        }
        void Reject<T>(Action action) where T : Exception
        {
            try { action(); } catch (T) { return; }
            throw new Exception("Expected " + typeof(T).Name);
        }
        Person[] people = {
            new Vendor("Jordan White", "00301", "jordan.vendor@example.com", "Shop",
                new[] { new ProductCategory(1, "Food"), new(2, "Drinks"), new(3, "Merchandise") }, 301),
            new Crew("Taylor Green", "00201", "taylor.crew@example.com", 20m, EmploymentType.FullTime, 25, 201),
            new Performer("Alex Morgan", "00101", "alex.performer@example.com", 1500m,
                new[] { new Genre(1, "Rock"), new(2, "Pop") }, 101)
        };
        string Run(Stub repository, string script)
        {
            using var writer = new StringWriter();
            new FestivalController(new ConsoleView(new StringReader(script), writer), new FestivalService(repository)).Run();
            return writer.ToString();
        }
        Check("menu accepts new option 6", () =>
            Require(new ConsoleView(new StringReader("6\n"), new StringWriter()).ReadMenuChoice() == 6));
        Check("service trims and delegates without GetAll", () =>
        {
            var stub = new Stub { People = people };
            Require(new FestivalService(stub).Search("  lex  ").Single().PersonId == 101);
            Require(stub.LastTerm == "lex" && stub.SearchCalls == 1 && stub.AllCalls == 0);
        });
        foreach (string term in new[] { "", "   ", new string('x', 255), null! })
        {
            Check("invalid service term rejected before provider: " + (term?.Length.ToString() ?? "null"), () =>
            {
                var stub = new Stub();
                Reject<ArgumentException>(() => new FestivalService(stub).Search(term!));
                Require(stub.SearchCalls == 0);
            });
            Check("invalid repository term rejected before credentials: " + (term?.Length.ToString() ?? "null"), () =>
            {
                bool accessed = false;
                var repository = new PersonRepository(() => { accessed = true; return ""; });
                Reject<ArgumentException>(() => repository.Search(term!));
                Require(!accessed);
            });
        }
        Check("254-character boundary is accepted", () =>
        {
            var stub = new Stub();
            new FestivalService(stub).Search(new string('x', 254));
            Require(stub.LastTerm?.Length == 254);
        });
        foreach (var (term, id) in new[] { ("Morgan", 101), ("LEX", 101), ("crew@", 201), ("vendor@", 301) })
            Check("fixture partial name/email: " + term, () =>
                Require(new FestivalService(new Stub { People = people }).Search(term).Single().PersonId == id));
        Check("both fields match once, not twice", () =>
            Require(new FestivalService(new Stub { People = people }).Search("alex").Count == 1));
        Check("mixed roles sorted with complete details", () =>
        {
            var result = new FestivalService(new Stub { People = people }).Search("@example.com");
            Require(result.Select(p => p.PersonId).SequenceEqual(new[] { 101, 201, 301 }));
            Require(((Performer)result[0]).Genres.Count == 2 && ((Vendor)result[2]).Categories.Count == 3);
        });
        Check("duplicate identity rejected", () =>
            Reject<RecordReadException>(() => new FestivalService(new Stub { Read = _ => new[] { people[0], people[0] } }).Search("x")));
        Check("null person rejected", () =>
            Reject<RecordReadException>(() => new FestivalService(new Stub { Read = _ => new Person[] { null! } }).Search("x")));
        Check("unsaved identity rejected", () =>
            Reject<RecordReadException>(() => new FestivalService(new Stub { Read = _ => new Person[] {
                new Crew("Unsaved", "01", "u@example.com", 1m, EmploymentType.PartTime, 1) } }).Search("x")));

        // No command is executed here. Assertions cover binding, not server semantics.
        foreach (string term in new[] { "%", "_", "'", "\\", "' OR 1=1 --", "Nguyễn" })
            Check("literal term stays parameter data: " + term, () =>
            {
                using var connection = new MySqlConnection();
                const string sql = "SELECT LOCATE(@Search, p.Name) FROM People p;";
                using var command = PersonRepository.CreateReadCommand(sql, connection, null, null, search: term);
                Require(command.CommandText == sql && command.Parameters["@Search"].Value is string value && value == term);
                Require(command.Parameters["@Search"].MySqlDbType == MySqlDbType.VarChar && command.Parameters["@Search"].Size == 254);
            });
        Check("legacy reads bind absent search as NULL and retain role/ID", () =>
        {
            using var connection = new MySqlConnection();
            using var command = PersonRepository.CreateReadCommand("SELECT 1;", connection, null, Role.Crew, 201);
            Require(command.Parameters["@Search"].Value == DBNull.Value);
            Require(command.Parameters["@Role"].Value is string role && role == "Crew");
            Require(command.Parameters["@PersonID"].Value is int id && id == 201);
        });
        foreach (string script in new[] { "6\n/cancel\n0\n", "6\n", "6\n  /CANCEL  \n0\n" })
            Check("cancel/EOF never queries or pauses: " + script.Length, () =>
            {
                var stub = new Stub();
                string text = Run(stub, script);
                Require(stub.SearchCalls == 0 && !text.Contains("Press Enter") && text.Contains("Goodbye."));
            });
        foreach (string invalid in new[] { "", "  ", new string('x', 255) })
            Check("view retries invalid input: " + invalid.Length, () =>
            {
                var stub = new Stub { People = people };
                string text = Run(stub, "6\n" + invalid + "\n alex \n\n0\n");
                Require(stub.SearchCalls == 1 && stub.LastTerm == "alex" && text.Contains("Invalid input:"));
                Require(text.Contains("101 | Alex Morgan | Performer") && text.Contains("Total records: 1"));
            });
        Check("zero is searchable text, not cancellation", () =>
        {
            var stub = new Stub();
            Run(stub, "6\n0\n\n0\n");
            Require(stub.LastTerm == "0" && stub.SearchCalls == 1);
        });
        Check("empty result provides recovery advice", () =>
        {
            string text = Run(new Stub { People = people }, "6\nzzzznotfound\n\n0\n");
            Require(text.Contains("No matching records. Try a shorter") && text.Contains("Total records: 0"));
            Require(!text.Contains("Unable to search"));
        });
        Check("read failure is not a successful empty result", () =>
        {
            string text = Run(new Stub { Read = _ => throw new RecordReadException("Test failure.") }, "6\nalex\n\n0\n");
            Require(text.Contains("Unable to search records. Test failure.") && text.Contains("Goodbye."));
            Require(!text.Contains("No matching records") && !text.Contains("Total records:"));
        });
        Check("search then View all keeps every record and field", () =>
        {
            var stub = new Stub { People = people };
            string[] before = people.Select(p => p.GetRoleDetails()).ToArray();
            string text = Run(stub, "6\nalex\n\n2\n\n0\n");
            Require(stub.SearchCalls == 1 && stub.AllCalls == 1);
            Require(text.Contains("Total records: 1") && text.Contains("Total records: 3"));
            Require(before.SequenceEqual(people.Select(p => p.GetRoleDetails())));
            foreach (Person person in people)
                Require(text.Contains(person.Email) && text.Contains(person.GetRoleDetails()));
        });
        Check("1000 searches return iteratively to the menu", () =>
        {
            var stub = new Stub();
            Run(stub, string.Concat(Enumerable.Repeat("6\nx\n\n", 1000)) + "0\n");
            Require(stub.SearchCalls == 1000 && stub.AllCalls == 0);
        });
        Console.WriteLine($"SEARCH RESULT: {passed} passed; {failed} failed. Offline fixtures and parameter checks; not live MySQL.");
        return (passed, failed);
    }
}
// END AI-GENERATED CODE QUOTATION "
