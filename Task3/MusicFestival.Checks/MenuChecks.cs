// AI attribution: OpenAI ChatGPT, 19 October 2026. See ../MusicFestival/LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Controllers;
using MusicFestival.Views;
using MusicFestival.Services;
using MusicFestival.Repositories;
using MusicFestival.Models;

internal static class MenuChecks
{
    private sealed class EmptyRepository : IPersonRepository
    {
        public IReadOnlyList<Person> Search(string term) => throw new NotSupportedException();
        public IReadOnlyList<Person> GetAll() => Array.Empty<Person>();
        public IReadOnlyList<Person> GetByRole(Role role) => Array.Empty<Person>();
        public IReadOnlyList<Genre> GetGenres() => throw new NotSupportedException();
        public IReadOnlyList<ProductCategory> GetCategories() => throw new NotSupportedException();
        public bool EmailExists(string email, int? excludeId = null) => throw new NotSupportedException();
        public int Insert(Person person) => throw new NotSupportedException();
        public Person? GetById(int personId) => throw new NotSupportedException();
        public void Update(Person original, Person replacement) => throw new NotSupportedException();
        public void Delete(Person original) => throw new NotSupportedException();
    }

    private static FestivalController Controller(ConsoleView view) => new(view, new FestivalService(new EmptyRepository()));

    public static (int Passed, int Failed) Run()
    {
        int passed = 0, failed = 0;
        void Require(bool condition)
        {
            if (!condition) throw new Exception("Assertion failed.");
        }
        void Check(string name, Action test)
        {
            try { test(); passed++; Console.WriteLine($"PASS {name}"); }
            catch (Exception error) { failed++; Console.WriteLine($"FAIL {name}: {error.Message}"); }
        }

        // Feed known input and capture text without changing the real Console streams.
        for (int i = 0; i <= 5; i++)
        {
            int expected = i;
            Check($"Menu accepts {expected}", () =>
            {
                using var reader = new StringReader($"{expected}\n");
                using var writer = new StringWriter();
                Require(new ConsoleView(reader, writer).ReadMenuChoice() == expected);
                Require(!writer.ToString().Contains("Invalid choice"));
            });
        }

        foreach (string invalid in new[] { "abc", "", " ", "-1", "7", "24", "2.5", "1e0", "2147483648", "999999999999999999999999" })
        {
            Check($"Menu rejects [{invalid}] then recovers", () =>
            {
                using var reader = new StringReader(invalid + "\n2\n");
                using var writer = new StringWriter();
                Require(new ConsoleView(reader, writer).ReadMenuChoice() == 2);
                Require(writer.ToString().Contains("Invalid choice. Enter a whole number from 0 to 6."));
            });
        }
        Check("Menu trims numeric whitespace", () =>
        {
            Require(new ConsoleView(new StringReader(" 3 \n"), new StringWriter()).ReadMenuChoice() == 3);
        });
        foreach (string input in new[] { "", "abc\n", "\n" })
        {
            Check($"EOF exits after input length {input.Length}", () =>
            {
                using var writer = new StringWriter();
                Require(new ConsoleView(new StringReader(input), writer).ReadMenuChoice() == 0);
                Require(writer.ToString().Contains("Input ended."));
            });
        }

        string[] actions = { "Add record", "View all records", "View records by role", "Edit record", "Delete record" };
        for (int i = 0; i < actions.Length; i++)
        {
            int choice = i + 1;
            string action = actions[i];
            Check($"Controller routes {choice} to {action} and returns to menu", () =>
            {
                using var writer = new StringWriter();
                string script = choice switch { 1 => "1\n0\n0\n", 2 => "2\n\n0\n", 3 => "3\n1\n\n0\n", _ => $"{choice}\n0\n0\n" };
                Controller(new ConsoleView(new StringReader(script), writer)).Run();
                string text = writer.ToString();
                Require(text.Contains(choice switch { 1 => "ADD RECORD", 2 => "No records found.", 3 => "No records found for role: Performer.", _ => action.ToUpperInvariant() }));
                Require(text.Split("MUSIC FESTIVAL MANAGEMENT SYSTEM").Length - 1 == 2);
                Require(text.Contains("Goodbye."));
                Require(!text.Contains("saved successfully"));
                foreach (string other in actions.Where(x => x != action))
                    Require(!text.Contains(other + ": not implemented yet"));
            });
        }
        Check("Controller recovers from invalid text and exits immediately on zero", () =>
        {
            using var writer = new StringWriter();
            Controller(new ConsoleView(new StringReader("abc\n7\n0\n1\n"), writer)).Run();
            string text = writer.ToString();
            Require(text.Split("Invalid choice.").Length - 1 == 2);
            Require(text.Split("MUSIC FESTIVAL MANAGEMENT SYSTEM").Length - 1 == 1);
            Require(!text.Contains("Add record: not implemented yet"));
        });
        Check("Controller handles many actions without recursion", () =>
        {
            using var writer = new StringWriter();
            string script = string.Concat(Enumerable.Repeat("2\n\n", 1000)) + "0\n";
            Controller(new ConsoleView(new StringReader(script), writer)).Run();
            Require(writer.ToString().Split("No records found.").Length - 1 == 1000);
        });
        Check("Controller exits when stream ends", () =>
        {
            using var writer = new StringWriter();
            Controller(new ConsoleView(new StringReader(""), writer)).Run();
            Require(writer.ToString().Contains("Goodbye."));
        });

        Console.WriteLine($"MENU RESULT: {passed} passed; {failed} failed. Fake repository, no database.");
        return (passed, failed);
    }
}
// END AI-GENERATED CODE QUOTATION "
