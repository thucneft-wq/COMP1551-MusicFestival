// AI attribution: OpenAI ChatGPT, 20 October 2026. See ../MusicFestival/LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Controllers;
using MusicFestival.Models;
using MusicFestival.Repositories;
using MusicFestival.Services;
using MusicFestival.Views;
using MySqlConnector;

internal static class RoleChecks
{
    private sealed class StubRepository : IPersonRepository
    {
        public IReadOnlyList<Person> Search(string term) => throw new NotSupportedException();
        public int AllCalls { get; private set; }
        public int RoleCalls { get; private set; }
        public Role? LastRole { get; private set; }
        public IReadOnlyList<Person> People { get; init; } = Array.Empty<Person>();
        public Func<Role, IReadOnlyList<Person>>? ReadRole { get; init; }
        public IReadOnlyList<Person> GetAll() { AllCalls++; return People; }
        public IReadOnlyList<Genre> GetGenres() => throw new NotSupportedException();
        public IReadOnlyList<ProductCategory> GetCategories() => throw new NotSupportedException();
        public bool EmailExists(string email, int? excludeId = null) => throw new NotSupportedException();
        public int Insert(Person person) => throw new NotSupportedException();
        public Person? GetById(int personId) => throw new NotSupportedException();
        public void Update(Person original, Person replacement) => throw new NotSupportedException();
        public void Delete(Person original) => throw new NotSupportedException();
        public IReadOnlyList<Person> GetByRole(Role role)
        {
            RoleCalls++;
            LastRole = role;
            return ReadRole is null ? People.Where(p => p.Role == role).ToList() : ReadRole(role);
        }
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
        void Reject<T>(Action action) where T : Exception
        {
            try { action(); } catch (T) { return; }
            throw new Exception("Expected " + typeof(T).Name);
        }
        Genre[] genres = { new(1, "Rock"), new(2, "Pop") };
        ProductCategory[] categories = { new(1, "Food"), new(2, "Drinks"), new(3, "Merchandise") };
        Person[] people = {
            new Vendor("Vendor B", "00302", "v2@example.com", "Shop B", categories, 302),
            new Performer("Performer B", "00102", "p2@example.com", 20m, genres, 102),
            new Crew("Crew B", "00202", "c2@example.com", 15.5m, EmploymentType.PartTime, 24, 202),
            new Performer("Performer A", "00101", "p1@example.com", 10m, genres, 101),
            new Crew("Crew A", "00201", "c1@example.com", 20m, EmploymentType.FullTime, 25, 201),
            new Vendor("Vendor A", "00301", "v1@example.com", "Shop A", categories, 301)
        };
        string Run(StubRepository repository, string script)
        {
            using var writer = new StringWriter();
            new FestivalController(new ConsoleView(new StringReader(script), writer), new FestivalService(repository)).Run();
            return writer.ToString();
        }
        foreach (var (choice, role) in new[] { (1, Role.Performer), (2, Role.Crew), (3, Role.Vendor) })
        {
            Check($"Role menu explicitly maps {choice} to {role}", () =>
                Require(new ConsoleView(new StringReader($"{choice}\n"), new StringWriter()).ReadRole() == role));
            Check($"Service requests only {role}, sorted with full details", () =>
            {
                var repository = new StubRepository { People = people };
                var selected = new FestivalService(repository).GetByRole(role);
                Require(repository.RoleCalls == 1 && repository.AllCalls == 0 && repository.LastRole == role);
                Require(selected.Count == 2 && selected.All(p => p.Role == role));
                Require(selected[0].PersonId < selected[1].PersonId);
            });
            Check($"Full console flow shows only {role}", () =>
            {
                var repository = new StubRepository { People = people };
                string text = Run(repository, $"3\n{choice}\n\n0\n");
                Require(text.Contains($"VIEW RECORDS BY ROLE: {role}") && text.Contains("Total records: 2"));
                foreach (Person person in people)
                {
                    string heading = $"{person.PersonId} | {person.Name} | {person.Role}";
                    Require(text.Contains(heading) == (person.Role == role));
                    if (person.Role == role) Require(text.Contains(person.GetRoleDetails()) && text.Contains(person.Email));
                }
                Require(text.Contains("Goodbye.") && repository.AllCalls == 0 && repository.RoleCalls == 1);
            });
            Check($"SQL parameter uses stored name {role}, not menu number", () =>
            {
                using var connection = new MySqlConnection();
                using var command = PersonRepository.CreateReadCommand("SELECT @Role;", connection, null, role);
                Require(command.CommandText == "SELECT @Role;" && command.Parameters.Count == 3);
                Require(command.Parameters["@Role"].MySqlDbType == MySqlDbType.VarChar);
                Require(command.Parameters["@Role"].Value is string value && value == role.ToString());
            });
        }
        foreach (string invalid in new[] { "abc", "", " ", "-1", "4", "24", "1.5", "2147483648", "1 OR 1=1" })
            Check($"Role menu rejects [{invalid}] then accepts Crew", () =>
            {
                using var writer = new StringWriter();
                Require(new ConsoleView(new StringReader(invalid + "\n2\n"), writer).ReadRole() == Role.Crew);
                Require(writer.ToString().Contains("Invalid role choice. Enter a whole number from 0 to 3."));
            });
        Check("Role input tolerates numeric whitespace", () =>
            Require(new ConsoleView(new StringReader(" 1 \n"), new StringWriter()).ReadRole() == Role.Performer));
        foreach (string script in new[] { "3\n0\n0\n", "3\n", "3\nabc\n" })
            Check("Cancel or EOF does not query or pause: " + script.Length, () =>
            {
                var repository = new StubRepository();
                string text = Run(repository, script);
                Require(repository.AllCalls == 0 && repository.RoleCalls == 0);
                Require(!text.Contains("Press Enter") && text.Contains("Goodbye."));
            });
        Check("No matching role has a specific empty message", () =>
        {
            string text = Run(new StubRepository { People = people.Where(p => p.Role != Role.Crew).ToList() }, "3\n2\n\n0\n");
            Require(text.Contains("No records found for role: Crew.") && !text.Contains("Unable to display"));
        });
        Check("Empty database and selected role returns empty list", () =>
            Require(new FestivalService(new StubRepository()).GetByRole(Role.Vendor).Count == 0));
        Check("Filter database error returns safely without empty-success message", () =>
        {
            string text = Run(new StubRepository { ReadRole = _ => throw new RecordReadException("Test failure.") }, "3\n1\n\n0\n");
            Require(text.Contains("Unable to display records.") && text.Contains("Goodbye."));
            Require(!text.Contains("No records found") && !text.Contains("Total records:"));
        });
        Check("Service rejects wrong role returned by repository", () =>
            Reject<RecordReadException>(() => new FestivalService(new StubRepository { ReadRole = _ => people }).GetByRole(Role.Crew)));
        Check("Service retains duplicate identity checks on filtered results", () =>
            Reject<RecordReadException>(() => new FestivalService(new StubRepository { ReadRole = _ => new[] { people[2], people[2] } }).GetByRole(Role.Crew)));
        Check("Invalid service role fails before calling repository", () =>
        {
            var repository = new StubRepository();
            Reject<ArgumentOutOfRangeException>(() => new FestivalService(repository).GetByRole((Role)99));
            Require(repository.RoleCalls == 0 && repository.AllCalls == 0);
        });
        Check("Invalid repository role fails before requesting connection settings", () =>
        {
            bool invoked = false;
            var repository = new PersonRepository(() => { invoked = true; return ""; });
            Reject<ArgumentOutOfRangeException>(() => repository.GetByRole((Role)(-1)));
            Require(!invoked);
        });
        Check("View all SQL parameter is DBNull", () =>
        {
            using var connection = new MySqlConnection();
            using var command = PersonRepository.CreateReadCommand("SELECT @Role;", connection, null, null);
            Require(command.Parameters["@Role"].Value == DBNull.Value);
        });
        Check("Filtering does not change the full list or other role results", () =>
        {
            var repository = new StubRepository { People = people };
            string text = Run(repository, "3\n1\n\n3\n2\n\n3\n3\n\n2\n\n0\n");
            Require(text.Split("Total records: 2").Length - 1 == 3 && text.Contains("Total records: 6"));
            Require(repository.RoleCalls == 3 && repository.AllCalls == 1 && people.Length == 6);
        });
        Check("Repeated filter actions remain iterative", () =>
        {
            var repository = new StubRepository();
            Run(repository, string.Concat(Enumerable.Repeat("3\n1\n\n", 1000)) + "0\n");
            Require(repository.RoleCalls == 1000);
        });
        Console.WriteLine($"ROLE RESULT: {passed} passed; {failed} failed. Offline checks, not live SQL execution.");
        return (passed, failed);
    }
}
// END AI-GENERATED CODE QUOTATION "
