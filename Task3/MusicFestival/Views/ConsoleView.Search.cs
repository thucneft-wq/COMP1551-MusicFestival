// AI attribution: OpenAI ChatGPT, 20 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Models;

namespace MusicFestival.Views;

public sealed partial class ConsoleView
{
    // Reuse form parsing so invalid input retries locally without touching MySQL.
    // /cancel and EOF return to the controller without creating a search request.
    public string? ReadSearchTerm()
    {
        output.WriteLine("\nSEARCH BY NAME OR EMAIL");
        output.WriteLine("Enter part of a name or email (1-254 characters), or /cancel to return.");
        try
        {
            return ReadValue("Search: ", text => DomainValidation.RequiredText(text, 254, "term"));
        }
        catch (InputCancelledException)
        {
            output.WriteLine("Search cancelled. No data changed.");
            return null;
        }
    }

    // A successful empty result is different from a connection/read failure.
    // Suggest a recovery action without inventing records or changing the query.
    public void ShowSearchResults(IReadOnlyList<Person> people, string term)
    {
        output.WriteLine($"\nSEARCH RESULTS FOR: {term}");
        if (people.Count == 0)
            output.WriteLine("No matching records. Try a shorter part of the name or email.");
        // The common renderer counts people, not their genre/category links.
        WritePeople(people);
    }
}
// END AI-GENERATED CODE QUOTATION "
