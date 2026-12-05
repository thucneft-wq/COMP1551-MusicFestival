// AI attribution: OpenAI ChatGPT, 19-20 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Models;

namespace MusicFestival.Views;

/// <summary>
/// Presentation only: print the menu and convert keyboard text into a choice.
/// This class contains no SQL, database calls or record-management rules.
/// Listings and role selection retain the original console style.
/// The Add/Change partial files provide data-entry and confirmation prompts.
/// </summary>
public sealed partial class ConsoleView
{
    private readonly TextReader input;
    private readonly TextWriter output;

    // Real execution supplies Console.In/Out; checks supply strings instead.
    // The view borrows these streams and must not close the caller's console.
    public ConsoleView(TextReader input, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        this.input = input;
        this.output = output;
    }

    public void ShowMessage(string message)
    {
        output.WriteLine(message);
    }

    // The service supplies a complete validated, ordered list.
    // The optional role changes the heading, not the contents of the list.
    // Do not filter here: doing so would conceal an incorrect repository result.
    public void ShowRecords(IReadOnlyList<Person> people, Role? role = null)
    {
        output.WriteLine(role.HasValue ? $"\nVIEW RECORDS BY ROLE: {role.Value}" : "\nVIEW ALL RECORDS");
        // An empty result is a normal outcome, distinct from a read exception.
        // There are no fabricated placeholder people for an empty database.
        if (people.Count == 0)
        {
            output.WriteLine(role.HasValue ? $"No records found for role: {role.Value}." : "No records found.");
            return;
        }

        WritePeople(people);
    }

    // Shared rendering preserves all subtype details for both listings and search.
    private void WritePeople(IReadOnlyList<Person> people)
    {
        // Polymorphism selects Performer/Crew/Vendor details for each Person.
        // No database knowledge is needed to print the completed objects.
        foreach (Person person in people)
        {
            output.WriteLine($"\n{person.PersonId} | {person.Name} | {person.Role}");
            output.WriteLine($"Telephone: {person.Telephone}");
            output.WriteLine($"Email: {person.Email}");
            output.WriteLine(person.GetRoleDetails());
        }
        // Count people, not the number of genre/category association rows.
        // One performer with two genres still contributes one record to this total.
        output.WriteLine($"\nTotal records: {people.Count}");
    }

    // This screen maps human menu numbers to enum values explicitly.
    // Role.Performer is enum value 0; menu option 0 means Back, not Performer.
    public Role? ReadRole()
    {
        output.WriteLine("\nSELECT ROLE");
        output.WriteLine("1  Performer");
        output.WriteLine("2  Crew");
        output.WriteLine("3  Vendor");
        output.WriteLine("0  Back to main menu");
        while (true)
        {
            output.Write("Choose a role (0-3): ");
            string? text = input.ReadLine();
            if (text is null)
            {
                output.WriteLine("Input ended. Returning to the main menu.");
                return null;
            }
            if (int.TryParse(text, out int choice) && choice >= 0 && choice <= 3)
                return choice switch
                {
                    1 => Role.Performer,
                    2 => Role.Crew,
                    3 => Role.Vendor,
                    _ => null
                };
            output.WriteLine("Invalid role choice. Enter a whole number from 0 to 3.");
        }
    }

    // This pause allows the user to inspect the result before the next menu.
    // The controller chooses whether a workflow needs this extra input read.
    public void WaitForReturn()
    {
        output.WriteLine("Press Enter to return to the main menu.");
        // EOF is harmless here: the next menu read will exit gracefully.
        input.ReadLine();
    }

    public int ReadMenuChoice()
    {
        output.WriteLine();
        output.WriteLine("MUSIC FESTIVAL MANAGEMENT SYSTEM");
        output.WriteLine("1  Add record");
        output.WriteLine("2  View all records");
        output.WriteLine("3  View records by role");
        output.WriteLine("4  Edit record");
        output.WriteLine("5  Delete record");
        output.WriteLine("6  Search by name or email");
        output.WriteLine("0  Exit");

        // Keep asking until a whole number within the menu range is entered.
        // This is input parsing, not a business rule such as valid crew hours.
        while (true)
        {
            output.Write("Choose an option (0-6): ");
            string? text = input.ReadLine();

            // null means input ended, not that the user entered a blank line.
            // Exit on EOF so redirected input cannot cause an infinite loop.
            if (text is null)
            {
                output.WriteLine("Input ended. Closing the menu.");
                return 0;
            }

            // TryParse returns false for abc, 2.5, blank input and overflow.
            // Only evaluate the range after conversion has succeeded (&&).
            if (int.TryParse(text, out int choice) && choice >= 0 && choice <= 6)
                return choice;

            output.WriteLine("Invalid choice. Enter a whole number from 0 to 6.");
        }
    }
}
// END AI-GENERATED CODE QUOTATION "
