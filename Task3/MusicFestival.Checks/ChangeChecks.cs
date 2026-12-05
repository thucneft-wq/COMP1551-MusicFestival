// AI attribution: OpenAI ChatGPT, 20 October 2026. See ../MusicFestival/LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Controllers;
using MusicFestival.Models;
using MusicFestival.Repositories;
using MusicFestival.Services;
using MusicFestival.Views;
using MySqlConnector;

// Synthetic repository state is not evidence of server rollback or persistence.
internal static class ChangeChecks
{
    private static readonly Genre[] Genres = { new(1, "Rock"), new(2, "Pop"), new(9, "Jazz") };
    private static readonly ProductCategory[] Categories = { new(1, "Food"), new(2, "Drink"), new(3, "Goods"), new(9, "Other") };
    private static Crew Crew(int id = 201, string email = "crew@example.com", int hours = 25) =>
        new("Crew A", "00123", email, 20m, EmploymentType.FullTime, hours, id);
    private static Performer Performer() => new("Performer A", "001", "p@example.com", 100m, Genres.Take(2), 101);
    private static Vendor Vendor() => new("Vendor A", "003", "v@example.com", "Shop", Categories.Take(3), 301);

    private sealed class Stub : IPersonRepository
    {
        public IReadOnlyList<Person> Search(string term) => throw new NotSupportedException();
        public Person? Stored { get; set; } = Crew();
        public Person? Replacement { get; private set; }
        public int Reads { get; private set; }
        public int Updates { get; private set; }
        public int Deletes { get; private set; }
        public int Emails { get; private set; }
        public int? ExcludedId { get; private set; }
        public Func<string, bool> Duplicate { get; init; } = _ => false;
        public Exception? ReadFailure { get; init; }
        public Exception? WriteFailure { get; init; }
        public bool EmptyCatalogue { get; init; }
        public IReadOnlyList<Person> GetAll() => Stored is null ? Array.Empty<Person>() : new[] { Stored };
        public IReadOnlyList<Person> GetByRole(Role role) => GetAll().Where(p => p.Role == role).ToList();
        public IReadOnlyList<Genre> GetGenres() => EmptyCatalogue ? Array.Empty<Genre>() : Genres;
        public IReadOnlyList<ProductCategory> GetCategories() => EmptyCatalogue ? Array.Empty<ProductCategory>() : Categories;
        public int Insert(Person person) => throw new NotSupportedException();
        public Person? GetById(int personId)
        {
            Reads++;
            if (ReadFailure is not null) throw ReadFailure;
            return Stored?.PersonId == personId ? Stored : null;
        }
        public bool EmailExists(string email, int? excludeId = null)
        {
            Emails++; ExcludedId = excludeId; return Duplicate(email);
        }
        public void Update(Person original, Person replacement)
        {
            Updates++;
            if (WriteFailure is not null) throw WriteFailure;
            Replacement = replacement; Stored = replacement;
        }
        public void Delete(Person original)
        {
            Deletes++;
            if (WriteFailure is not null) throw WriteFailure;
            Stored = null;
        }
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
        string Run(Stub stub, string script)
        {
            using var writer = new StringWriter();
            new FestivalController(new ConsoleView(new StringReader(script), writer), new FestivalService(stub)).Run();
            return writer.ToString();
        }
        Person? Edit(Person original, string script) =>
            new ConsoleView(new StringReader(script), new StringWriter()).ReadPerson(original.Role, Genres, Categories, original);

        foreach (Person original in new Person[] { Performer(), Crew(), Vendor() })
        {
            string keep = new('\n', original is Crew ? 6 : 5);
            Check("Edit Enter retains all fields for " + original.Role, () =>
            {
                Person edited = Edit(original, keep)!;
                Require(!ReferenceEquals(original, edited) && PersonRepository.SameRecord(original, edited));
            });
            Check("Service edits existing identity and excludes own email " + original.Role, () =>
            {
                var stub = new Stub { Stored = original };
                new FestivalService(stub).Edit(original, Edit(original, keep)!);
                Require(stub.Updates == 1 && stub.Deletes == 0 && stub.ExcludedId == original.PersonId);
            });
            Check("Confirmed Edit controller " + original.Role, () =>
            {
                var stub = new Stub { Stored = original };
                string result = Run(stub, $"4\n{original.PersonId}\n" + keep + "Y\n\n0\n");
                Require(stub.Updates == 1 && result.Contains("Changes saved successfully.") && result.Contains("Goodbye."));
                Require(PersonRepository.SameRecord(original, stub.Replacement!));
            });
            Check("Confirmed Delete controller " + original.Role, () =>
            {
                var stub = new Stub { Stored = original };
                string result = Run(stub, $"5\n{original.PersonId}\nY\n\n0\n");
                Require(stub.Deletes == 1 && stub.Updates == 0 && stub.Stored is null && result.Contains("Record deleted successfully."));
            });
            Check("SQL update plan bound ID, fixed identity and typed values " + original.Role, () =>
            {
                using var connection = new MySqlConnection();
                var steps = PersonRepository.CreateChangeSteps(connection, null, original, Edit(original, keep)!).ToList();
                try
                {
                    Require(steps.Count == (original is Crew ? 2 : original is Performer ? 5 : 6));
                    Require(steps[0].Command.CommandText.StartsWith("UPDATE People SET Name"));
                    Require(!steps[0].Command.CommandText.Contains("Role =") && !steps[0].Command.CommandText.Contains("SET PersonID"));
                    Require(steps[0].ContactUpdate && steps.All(s => Equals(s.Command.Parameters["@PersonID"].Value, original.PersonId)));
                    Require(steps.All(s => !s.Command.CommandText.Contains(original.Email)));
                    Require(steps.All(s => s.Command.CommandText.Contains("WHERE PersonID = @PersonID") || s.Command.CommandText.StartsWith("INSERT INTO")));
                    if (original is not MusicFestival.Models.Crew)
                    {
                        Require(steps[2].Command.CommandText.StartsWith("DELETE FROM"));
                        Require(steps[2].ExpectedRows == (original is Performer ? 2 : 3));
                        Require(steps.Skip(3).All(s => s.Command.CommandText.StartsWith("INSERT INTO") && s.ExpectedRows == 1));
                    }
                }
                finally { foreach (var step in steps) step.Command.Dispose(); }
            });
            Check("SQL Delete child-first and no shared catalogue changes " + original.Role, () =>
            {
                using var connection = new MySqlConnection();
                var steps = PersonRepository.CreateChangeSteps(connection, null, original, null).ToList();
                try
                {
                    Require(steps.Count == (original is Crew ? 2 : 3));
                    Require(steps[^1].Command.CommandText == "DELETE FROM People WHERE PersonID = @PersonID;");
                    Require(steps.All(s => s.Command.CommandText.EndsWith("WHERE PersonID = @PersonID;")));
                    Require(steps.All(s => Equals(s.Command.Parameters["@PersonID"].Value, original.PersonId)));
                    Require(steps.All(s => !s.Command.CommandText.StartsWith("DELETE FROM Genres ") && !s.Command.CommandText.StartsWith("DELETE FROM ProductCategories ")));
                    if (original is not MusicFestival.Models.Crew) Require(steps[0].ExpectedRows == (original is Performer ? 2 : 3));
                }
                finally { foreach (var step in steps) step.Command.Dispose(); }
            });
        }
        foreach (string bad in new[] { "abc", "-1", "1.5", "", "2147483648" })
            Check("ID retry from " + bad, () =>
                Require(new ConsoleView(new StringReader(bad + "\n201\n"), new StringWriter()).ReadPersonId("edit") == 201));
        foreach (string cancel in new[] { "0\n", "/cancel\n", "" })
            foreach (int choice in new[] { 4, 5 })
                Check($"Action {choice} cancels before any lookup [{cancel.Length}]", () =>
                {
                    var stub = new Stub();
                    Run(stub, $"{choice}\n{cancel}0\n");
                    Require(stub.Reads == 0 && stub.Updates == 0 && stub.Deletes == 0);
                });
        foreach (int choice in new[] { 4, 5 })
        {
            Check("Missing ID safe for action " + choice, () =>
            {
                var stub = new Stub();
                string result = Run(stub, $"{choice}\n999\n\n0\n");
                Require(result.Contains("PersonID was not found.") && stub.Updates == 0 && stub.Deletes == 0);
            });
            Check("Read failure safe for action " + choice, () =>
            {
                var stub = new Stub { ReadFailure = new RecordReadException("Test unavailable.") };
                string result = Run(stub, $"{choice}\n201\n\n0\n");
                Require(result.Contains("Unable to load record.") && result.Contains("Goodbye."));
            });
            foreach (string answer in new[] { "N", "", "/cancel" })
                Check($"Action {choice} confirmation [{answer}] does not write", () =>
                {
                    var stub = new Stub();
                    string keep = choice == 4 ? new string('\n', 6) : "";
                    string result = Run(stub, $"{choice}\n201\n{keep}{answer}\n0\n");
                    Require(stub.Updates == 0 && stub.Deletes == 0 && result.Contains("No data changed."));
                });
        }
        Check("Edit cancelled halfway does not mutate original", () =>
        {
            Crew original = Crew();
            var stub = new Stub { Stored = original };
            Run(stub, "4\n201\nDifferent name\n/cancel\n0\n");
            Require(original.Name == "Crew A" && stub.Updates == 0);
        });
        Check("Edit whitespace name rejected then Enter retains old value", () =>
            Require(Edit(Crew(), " \n\n\n\n\n\n\n")!.Name == "Crew A"));
        Check("Edit FullTime 24 rejected then 25 accepted", () =>
        {
            var edited = (Crew)Edit(Crew(), "\n\n\n\n\n24\n25\n")!;
            Require(edited.WeeklyHours == 25);
        });
        Check("Edit employment and hours change together without mutating original", () =>
        {
            Crew original = Crew();
            var edited = (Crew)Edit(original, "\n\n\n15.50\n2\n\n24\n")!;
            Require(edited.EmploymentType == EmploymentType.PartTime && edited.WeeklyHours == 24 && edited.HourlyRate == 15.5m);
            Require(original.EmploymentType == EmploymentType.FullTime && original.WeeklyHours == 25);
        });
        Check("Edit replacement genre set", () =>
            Require(((Performer)Edit(Performer(), "\n\n\n\n2,9\n")!).Genres.Select(g => g.GenreId).SequenceEqual(new[] { 2, 9 })));
        Check("Edit replacement category set", () =>
            Require(((Vendor)Edit(Vendor(), "\n\n\nNew Shop\n2,3,9\n")!).BusinessName == "New Shop"));
        Check("Duplicate edit email preserves fields and asks again", () =>
        {
            var stub = new Stub { Duplicate = email => email == "taken@example.com" };
            string result = Run(stub, "4\n201\nNew Name\n\ntaken@example.com\n\n\n\nY\nfree@example.com\nY\n\n0\n");
            Require(stub.Updates == 1 && stub.Emails == 2 && stub.ExcludedId == 201);
            Require(stub.Replacement!.Name == "New Name" && stub.Replacement.Email == "free@example.com");
            Require(result.Split("EDIT PREVIEW").Length - 1 == 2);
        });
        Check("Duplicate edit then cancel writes nothing", () =>
        {
            var stub = new Stub { Duplicate = _ => true };
            Run(stub, "4\n201\n" + new string('\n', 6) + "Y\n/cancel\n0\n");
            Require(stub.Updates == 0);
        });
        foreach (Exception error in new Exception[] { new RecordConflictException(), new RecordNotFoundException(),
            PersonRepository.TranslateChangeError(1142, false, false), PersonRepository.TranslateChangeError(2006, false, true) })
            foreach (int choice in new[] { 4, 5 })
                Check($"Safe {error.GetType().Name} for {choice}: {error.Message[..12]}", () =>
                {
                    var stub = new Stub { WriteFailure = error };
                    string keep = choice == 4 ? new string('\n', 6) : "";
                    string result = Run(stub, $"{choice}\n201\n{keep}Y\n\n0\n");
                    Require(result.Contains("Change not confirmed.") && !result.Contains("saved successfully.") && !result.Contains("deleted successfully."));
                    Require(stub.Updates + stub.Deletes == 1 && result.Contains("Goodbye."));
                });
        Check("Delete invalid confirmation re-prompts and N cancels", () =>
        {
            var stub = new Stub();
            string result = Run(stub, "5\n201\nmaybe\nN\n0\n");
            Require(stub.Deletes == 0 && result.Contains("Enter Y to confirm or N to cancel."));
        });
        Check("Service rejects changed identity and role", () =>
        {
            var stub = new Stub();
            var service = new FestivalService(stub);
            Reject<ArgumentException>(() => service.Edit(Crew(), Crew(202)));
            Reject<ArgumentException>(() => service.Edit(Crew(101), Performer()));
            Require(stub.Updates == 0 && stub.Emails == 0);
        });
        Check("Service rejects unavailable edit catalogue", () =>
        {
            var stub = new Stub { EmptyCatalogue = true };
            Reject<ArgumentException>(() => new FestivalService(stub).Edit(Performer(), Performer()));
            Require(stub.Updates == 0);
        });
        Check("Service rejects null and unsaved changes", () =>
        {
            var service = new FestivalService(new Stub());
            Reject<ArgumentNullException>(() => service.Edit(null!, Crew()));
            Reject<ArgumentNullException>(() => service.Edit(Crew(), null!));
            Reject<ArgumentException>(() => service.Edit(Crew(0), Crew(0)));
            Reject<ArgumentException>(() => service.Delete(Crew(0)));
            Reject<ArgumentNullException>(() => service.Delete(null!));
        });
        Check("Repository invalid targets fail before requesting settings", () =>
        {
            int calls = 0;
            var repository = new PersonRepository(() => { calls++; return ""; });
            Reject<ArgumentException>(() => repository.GetById(0));
            Reject<ArgumentException>(() => repository.Update(Crew(), Crew(202)));
            Reject<ArgumentException>(() => repository.Delete(Crew(0)));
            Reject<ArgumentNullException>(() => repository.Update(Crew(), null!));
            Require(calls == 0);
        });
        Check("Snapshot detects contact and role changes", () =>
        {
            Require(!PersonRepository.SameRecord(Crew(), Crew(email: "other@example.com")));
            Require(!PersonRepository.SameRecord(Crew(), Crew(hours: 26)));
            Require(!PersonRepository.SameRecord(Crew(), Crew(202)));
            var changed = Crew(); changed.UpdateContact("New Name", changed.Telephone, changed.Email);
            Require(!PersonRepository.SameRecord(Crew(), changed));
        });
        Check("Snapshot ignores link order but detects changed IDs", () =>
        {
            var original = Performer();
            var reordered = new Performer(original.Name, original.Telephone, original.Email, original.Fee, Genres.Take(2).Reverse(), 101);
            Require(PersonRepository.SameRecord(original, reordered));
            reordered.UpdateDetails(original.Fee, Genres.Skip(1));
            Require(!PersonRepository.SameRecord(original, reordered));
        });
        Check("ID lookup and lock are parameterized", () =>
        {
            using var connection = new MySqlConnection();
            using var command = PersonRepository.CreateReadCommand("SELECT @PersonID;", connection, null, null, 201);
            using var locked = PersonRepository.CreateLockCommand(connection, null, 201);
            Require(Equals(command.Parameters["@PersonID"].Value, 201) && command.Parameters["@Role"].Value == DBNull.Value);
            Require(locked.CommandText.Contains("FOR UPDATE") && Equals(locked.Parameters["@PersonID"].Value, 201));
        });
        Check("Commit uncertainty takes priority over duplicate classification", () =>
        {
            Require(PersonRepository.TranslateChangeError(1062, true, false) is DuplicateEmailException);
            Require(PersonRepository.TranslateChangeError(1062, false, false) is not DuplicateEmailException);
            var uncertain = PersonRepository.TranslateChangeError(1062, true, true);
            Require(uncertain is not DuplicateEmailException && uncertain.Message.Contains("not confirmed"));
        });
        Console.WriteLine($"CHANGE RESULT: {passed} passed; {failed} failed. Offline only; live SQL changes/rollback untested.");
        return (passed, failed);
    }
}
// END AI-GENERATED CODE QUOTATION "
