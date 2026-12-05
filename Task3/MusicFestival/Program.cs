// AI attribution: OpenAI ChatGPT, 18-19 October 2026. See LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Models;
using MusicFestival.Views;
using MusicFestival.Controllers;
using MusicFestival.Repositories;
using MusicFestival.Services;

namespace MusicFestival;

internal static class Program
{
    private static void Main(string[] args)
    {
        // Preserve the original model-only teaching demo as an explicit mode.
        // Default execution opens the current add/view/edit/delete menu.
        if (args.Length == 1 && args[0] == "--oop-demo")
        {
            RunOopDemo();
            return;
        }

        // Program assembles the objects; the view owns interactive console I/O.
        // TextReader/TextWriter also allow tests without typing at the keyboard.
        // This composition root chooses the real storage implementation once.
        // The controller and service do not construct their own database providers.
        ConsoleView view = new ConsoleView(Console.In, Console.Out);
        // Method group: defer reading credentials until a database action runs.
        IPersonRepository repository = new PersonRepository(DatabaseSettings.FromEnvironment);
        FestivalService service = new FestivalService(repository);
        FestivalController controller = new FestivalController(view, service);
        controller.Run();
    }

    // This separate teaching mode uses fixtures and cannot prove MySQL persistence.
    // Its direct console output does not participate in the normal MVC workflow.
    private static void RunOopDemo()
    {
        Console.WriteLine("TASK 3 STEP 1 - OOP DEMO ONLY (in memory, no database connection)");

        Genre rock = new Genre(1, "Rock");
        Genre pop = new Genre(2, "Pop");
        ProductCategory food = new ProductCategory(1, "Food");
        ProductCategory drinks = new ProductCategory(2, "Drinks");
        ProductCategory merchandise = new ProductCategory(3, "Merchandise");

        // IDs mirror sampledata.sql for explanation only; these objects are not read from SQL.
        Performer performer = new Performer("Alex Morgan", "0000000101",
            "alex.performer@example.com", 1500.00m, new List<Genre> { rock, pop }, 101);
        Crew crew = new Crew("Taylor Green", "0000000201", "taylor.crew@example.com",
            20.00m, EmploymentType.FullTime, 25, 201);
        Vendor vendor = new Vendor("Jordan White", "0000000301", "jordan.vendor@example.com",
            "Festival Kitchen", new List<ProductCategory> { food, drinks, merchandise }, 301);

        // Polymorphism: the same call chooses a different implementation for each subclass.
        List<Person> people = new List<Person> { performer, crew, vendor };
        foreach (Person person in people)
        {
            Console.WriteLine($"\n{person.PersonId} | {person.Name} | {person.Role}");
            Console.WriteLine($"Telephone: {person.Telephone}; Email: {person.Email}");
            Console.WriteLine(person.GetRoleDetails());
        }

        // Deliberately fail one related-field update to demonstrate encapsulation.
        // The local object keeps all its old values because assignment follows validation.
        Console.WriteLine("\nAttempt invalid update: FullTime with 24 hours.");
        try
        {
            crew.UpdateDetails(30.00m, EmploymentType.FullTime, 24);
        }
        catch (ArgumentException error)
        {
            Console.WriteLine($"Rejected: {error.Message}");
        }
        Console.WriteLine($"Original details retained: {crew.GetRoleDetails()}");
        Console.WriteLine("\nNo data was saved or changed in MySQL.");
    }
}
// END AI-GENERATED CODE QUOTATION "
