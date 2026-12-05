// AI attribution: OpenAI ChatGPT, 20 October 2026. See ../MusicFestival/LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Controllers;
using MusicFestival.Models;
using MusicFestival.Repositories;
using MusicFestival.Services;
using MusicFestival.Views;
using MySqlConnector;

// No connection is opened here. Stub checks and SQL construction are not a
// substitute for testing grants, constraints, rollback and restart in MySQL.
internal static class AddChecks
{
    private static readonly Genre[] Genres = { new(10, "Rock"), new(30, "Pop") };
    private static readonly ProductCategory[] Categories = { new(10, "Food"), new(20, "Drinks"), new(40, "Goods") };
    private const string Contact = " Test User \n00123\n new@example.com \n";
    private const string CrewInput = Contact + "15.50\n2\n24\n";

    private sealed class Stub : IPersonRepository
    {
        public IReadOnlyList<Person> Search(string term) => throw new NotSupportedException();
        public IReadOnlyList<Genre> AvailableGenres { get; init; } = Genres;
        public IReadOnlyList<ProductCategory> AvailableCategories { get; init; } = Categories;
        public Func<string, bool> Duplicate { get; init; } = _ => false;
        public Func<int, int>? Write { get; init; }
        public bool FailCatalogue { get; init; }
        public bool FailEmail { get; init; }
        public int Inserts { get; private set; }
        public int Emails { get; private set; }
        public int CatalogueReads { get; private set; }
        public Person? LastPerson { get; private set; }
        public string? LastEmail { get; private set; }
        public IReadOnlyList<Person> GetAll() => Array.Empty<Person>();
        public IReadOnlyList<Person> GetByRole(Role role) => Array.Empty<Person>();
        public IReadOnlyList<Genre> GetGenres()
        {
            CatalogueReads++;
            if (FailCatalogue) throw new RecordReadException("Catalogue unavailable.");
            return AvailableGenres;
        }
        public IReadOnlyList<ProductCategory> GetCategories()
        {
            CatalogueReads++;
            if (FailCatalogue) throw new RecordReadException("Catalogue unavailable.");
            return AvailableCategories;
        }
        public bool EmailExists(string email, int? excludeId = null)
        {
            Emails++; LastEmail = email;
            if (FailEmail) throw new RecordReadException("Email lookup unavailable.");
            return Duplicate(email);
        }
        public int Insert(Person person)
        {
            Inserts++; LastPerson = person;
            return Write is null ? 501 : Write(Inserts);
        }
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
            try { test(); passed++; Console.WriteLine("PASS " + name); }
            catch (Exception error) { failed++; Console.WriteLine($"FAIL {name}: {error.Message}"); }
        }
        void Reject<T>(Action action) where T : Exception
        {
            try { action(); } catch (T) { return; }
            throw new Exception("Expected " + typeof(T).Name);
        }
        Person? Read(Role role, string script) => new ConsoleView(new StringReader(script), new StringWriter())
            .ReadPerson(role, Genres, Categories);
        string Run(Stub stub, string script)
        {
            using var writer = new StringWriter();
            new FestivalController(new ConsoleView(new StringReader(script), writer), new FestivalService(stub)).Run();
            return writer.ToString();
        }
        Person[] candidates = {
            new Performer("O'Neil", "001", "p@example.com", 20m, Genres),
            new Crew("Crew", "002", "c@example.com", 15.5m, EmploymentType.PartTime, 24),
            new Vendor("Vendor", "003", "v@example.com", "Shop", Categories)
        };
        foreach (Person candidate in candidates)
        {
            Check("Add service inserts validated " + candidate.Role, () =>
            {
                var stub = new Stub();
                Require(new FestivalService(stub).Add(candidate) == 501);
                Require(stub.Inserts == 1 && stub.Emails == 1 && ReferenceEquals(stub.LastPerson, candidate));
                Require(candidate.PersonId == 0); // Returned ID, not mutation of immutable identity.
            });
            Check("Duplicate email blocks " + candidate.Role, () =>
            {
                var stub = new Stub { Duplicate = _ => true };
                Reject<DuplicateEmailException>(() => new FestivalService(stub).Add(candidate));
                Require(stub.Inserts == 0);
            });
            Check("Parent and detail SQL parameters for " + candidate.Role, () =>
            {
                using var connection = new MySqlConnection();
                using var parent = PersonRepository.CreateParentCommand(connection, null, candidate);
                using var detail = PersonRepository.CreateDetailsCommand(connection, null, candidate, 501);
                Require(!parent.CommandText.Contains("PersonID") && !parent.CommandText.Contains(candidate.Email));
                Require(Equals(parent.Parameters["@Name"].Value, candidate.Name));
                Require(Equals(parent.Parameters["@Role"].Value, candidate.Role.ToString()));
                Require(Equals(parent.Parameters["@Telephone"].Value, candidate.Telephone));
                Require(Equals(detail.Parameters["@PersonID"].Value, 501));
                if (candidate is not Vendor)
                {
                    var amount = detail.Parameters[candidate is Crew ? "@Rate" : "@Fee"];
                    Require(amount.MySqlDbType == MySqlDbType.Decimal && amount.Precision == 10 && amount.Scale == 2);
                }
                else Require(Equals(detail.Parameters["@Business"].Value, "Shop"));
            });
        }
        Check("Unknown genre blocks insert", () =>
        {
            var stub = new Stub { AvailableGenres = new[] { Genres[0] } };
            Reject<ArgumentException>(() => new FestivalService(stub).Add(candidates[0]));
            Require(stub.Inserts == 0 && stub.Emails == 0);
        });
        Check("Unknown category blocks insert", () =>
        {
            var stub = new Stub { AvailableCategories = Array.Empty<ProductCategory>() };
            Reject<ArgumentException>(() => new FestivalService(stub).Add(candidates[2]));
            Require(stub.Inserts == 0);
        });
        Check("Persisted object rejected before repository", () =>
        {
            var stub = new Stub();
            Reject<ArgumentException>(() => new FestivalService(stub).Add(new Crew("A", "01", "a@b.c", 1m, EmploymentType.FullTime, 25, 7)));
            Require(stub.Inserts == 0 && stub.Emails == 0);
        });
        Check("Null candidate rejected", () => Reject<ArgumentNullException>(() => new FestivalService(new Stub()).Add(null!)));
        Check("Crew input trims text and retains telephone zeros", () =>
        {
            var person = (Crew)Read(Role.Crew, CrewInput)!;
            Require(person.Name == "Test User" && person.Telephone == "00123" && person.Email == "new@example.com");
            Require(person.PersonId == 0 && person.HourlyRate == 15.5m && person.WeeklyHours == 24 && person.EmploymentType == EmploymentType.PartTime);
        });
        foreach (string bad in new[] { "abc", "15,50", "1.234", "100000000", "99999999999999999999999999999999999", "" })
            Check("Money recovers from " + bad, () =>
                Require(((Crew)Read(Role.Crew, Contact + bad + "\n15.50\n2\n24\n")!).HourlyRate == 15.5m));
        foreach (string bad in new[] { "abc", "24", "41", "1.5", "2147483648", "" })
            Check("FullTime hours recover from " + bad, () =>
                Require(((Crew)Read(Role.Crew, Contact + "20\n1\n" + bad + "\n25\n")!).WeeklyHours == 25));
        Check("Employment choice recovers", () => Require(((Crew)Read(Role.Crew, Contact + "20\nabc\n3\n2\n24\n")!).EmploymentType == EmploymentType.PartTime));
        Check("Empty name recovers", () => Require(Read(Role.Crew, " \n" + CrewInput)!.Name == "Test User"));
        Check("Email whitespace recovers", () => Require(Read(Role.Crew, "A\n01\na b\na@b.c\n1\n2\n1\n")!.Email == "a@b.c"));
        Check("Performer uses sparse IDs, not list positions", () =>
        {
            var person = (Performer)Read(Role.Performer, Contact + "-10\n30,10\n")!;
            Require(person.Fee == -10m && person.Genres.Select(g => g.GenreId).SequenceEqual(new[] { 30, 10 }));
        });
        foreach (string bad in new[] { "10", "10,10", "10,30,40", "1,2", "10,abc", "10,30," })
            Check("Genre selection recovers from " + bad, () =>
                Require(((Performer)Read(Role.Performer, Contact + "10\n" + bad + "\n10,30\n")!).Genres.Count == 2));
        foreach (string bad in new[] { "10,20", "10,20,20", "10,20,99", "a,b,c" })
            Check("Category selection recovers from " + bad, () =>
                Require(((Vendor)Read(Role.Vendor, Contact + "Shop\n" + bad + "\n10,20,40\n")!).Categories.Count == 3));
        foreach (string script in new[] { "", "/cancel\n", "A\n/cancel\n", Contact, Contact + "1\n2\n/cancel\n" })
            Check("Cancel/EOF terminates input safely " + script.Length, () => Require(Read(Role.Crew, script) is null));
        Check("Insufficient catalogue rejected", () => Reject<RecordReadException>(() =>
            new ConsoleView(new StringReader(""), new StringWriter()).ReadPerson(Role.Performer, Array.Empty<Genre>(), Categories)));
        foreach (string confirmation in new[] { "N", "", "/cancel" })
            Check("Preview does not save on " + confirmation, () =>
            {
                var stub = new Stub();
                string result = Run(stub, "1\n2\n" + CrewInput + confirmation + "\n0\n");
                Require(stub.Inserts == 0 && stub.Emails == 0 && result.Contains("Add cancelled."));
            });
        foreach (var (choice, data) in new[] { (1, Contact + "20\n10,30\n"), (2, CrewInput), (3, Contact + "Shop\n10,20,40\n") })
            Check("Confirmed controller Add role " + choice, () =>
            {
                var stub = new Stub();
                string result = Run(stub, $"1\n{choice}\n" + data + "Y\n\n0\n");
                Require(stub.Inserts == 1 && result.Contains("Record saved successfully. PersonID: 501") && result.Contains("Goodbye."));
            });
        Check("Bad confirmation re-prompts without early save", () =>
        {
            var stub = new Stub();
            string result = Run(stub, "1\n2\n" + CrewInput + "abc\ny\n\n0\n");
            Require(stub.Inserts == 1 && result.Contains("Enter Y to save or N to cancel."));
        });
        Check("Role cancel avoids catalogue and save", () =>
        {
            var stub = new Stub(); Run(stub, "1\n0\n0\n");
            Require(stub.Inserts == 0 && stub.CatalogueReads == 0);
        });
        Check("Duplicate recovery retains fields and re-confirms", () =>
        {
            var stub = new Stub { Duplicate = email => email == "new@example.com" };
            string result = Run(stub, "1\n2\n" + CrewInput + "Y\nother@example.com\nY\n\n0\n");
            Require(stub.Inserts == 1 && stub.LastEmail == "other@example.com");
            Require(stub.LastPerson is Crew c && c.Name == "Test User" && c.WeeklyHours == 24 && c.HourlyRate == 15.5m);
            Require(result.Split("NEW RECORD PREVIEW").Length - 1 == 2);
        });
        Check("Duplicate from insert race allows correction", () =>
        {
            var stub = new Stub { Write = count => count == 1 ? throw new DuplicateEmailException() : 502 };
            string result = Run(stub, "1\n2\n" + CrewInput + "Y\nother@example.com\nY\n\n0\n");
            Require(stub.Inserts == 2 && result.Contains("PersonID: 502"));
        });
        Check("Cancel after duplicate never inserts", () =>
        {
            var stub = new Stub { Duplicate = _ => true };
            Run(stub, "1\n2\n" + CrewInput + "Y\n/cancel\n0\n"); Require(stub.Inserts == 0);
        });
        Check("Catalogue failure returns to menu", () =>
        {
            var stub = new Stub { FailCatalogue = true };
            string result = Run(stub, "1\n1\n\n0\n");
            Require(stub.Inserts == 0 && result.Contains("Unable to prepare Add.") && result.Contains("Goodbye."));
        });
        Check("Email lookup failure prevents insert", () =>
        {
            var stub = new Stub { FailEmail = true };
            string result = Run(stub, "1\n2\n" + CrewInput + "Y\n\n0\n");
            Require(stub.Inserts == 0 && !result.Contains("saved successfully"));
        });
        foreach (int error in new[] { 1142, 1452, 2006 })
            Check("Write error safe and not retried " + error, () =>
            {
                var stub = new Stub { Write = _ => throw PersonRepository.TranslateWriteError(error, false, error == 2006) };
                string result = Run(stub, "1\n2\n" + CrewInput + "Y\n\n0\n");
                Require(stub.Inserts == 1 && result.Contains("Add not confirmed.") && !result.Contains("saved successfully"));
                if (error == 2006) Require(result.Contains("Save outcome is not confirmed.") && !result.Contains("No save was committed."));
            });
        Check("1062 interpreted as email only during parent insert", () =>
        {
            Require(PersonRepository.TranslateWriteError(1062, true, false) is DuplicateEmailException);
            Require(PersonRepository.TranslateWriteError(1062, false, false) is not DuplicateEmailException);
            Require(PersonRepository.TranslateWriteError(1062, true, true) is not DuplicateEmailException);
        });
        Check("Email query uses parameters and stored collation", () =>
        {
            using var connection = new MySqlConnection();
            using var command = PersonRepository.CreateEmailCommand(connection, "O'Neil@Example.com", null);
            Require(!command.CommandText.Contains("O'Neil") && !command.CommandText.Contains("LOWER("));
            Require(Equals(command.Parameters["@Email"].Value, "O'Neil@Example.com") && command.Parameters["@ExcludeId"].Value == DBNull.Value);
        });
        foreach (bool genre in new[] { true, false })
            Check("Link insert parameters " + genre, () =>
            {
                using var connection = new MySqlConnection();
                using var command = PersonRepository.CreateLinkCommand(connection, null, genre, 501, 30);
                Require(command.CommandText.Contains(genre ? "PerformerGenres" : "VendorCategories"));
                Require(Equals(command.Parameters["@PersonID"].Value, 501) && Equals(command.Parameters["@ItemID"].Value, 30));
            });
        Console.WriteLine($"ADD RESULT: {passed} passed; {failed} failed. Offline only; no live insert or rollback test.");
        return (passed, failed);
    }
}
// END AI-GENERATED CODE QUOTATION "
