// AI attribution: OpenAI ChatGPT, 20 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using System.Globalization;
using MusicFestival.Models;
using MusicFestival.Repositories;

namespace MusicFestival.Views;

public sealed partial class ConsoleView
{
    // Local control signal: EOF and /cancel abort input, not the application.
    private sealed class InputCancelledException : Exception { }

    // original selects Edit mode; null selects Add mode with an unsaved ID.
    // Catalogue values are supplied by the controller, keeping this form SQL-free.
    // Return a complete new object or null on cancellation, never a partial record.
    public Person? ReadPerson(Role role, IReadOnlyList<Genre> genres, IReadOnlyList<ProductCategory> categories, Person? original = null)
    {
        if (original is not null && (original.PersonId <= 0 || original.Role != role))
            throw new ArgumentException("Edit must use the saved person's existing role and ID.");
        // Reject an unusable catalogue before asking the user to fill other fields.
        // Distinct IDs matter even if duplicate catalogue objects were supplied.
        if (role == Role.Performer && genres.Select(g => g.GenreId).Distinct().Count() < 2)
            throw new RecordReadException("At least two catalogue genres are needed before adding a Performer.");
        if (role == Role.Vendor && categories.Select(c => c.CategoryId).Distinct().Count() < 3)
            throw new RecordReadException("At least three catalogue categories are needed before adding a Vendor.");

        output.WriteLine(original is null ? $"\nADD RECORD > {role}" : $"\nEDIT RECORD > {role}");
        output.WriteLine("Type /cancel at any input prompt to return without saving.");
        output.WriteLine(original is null ? "PersonID is assigned by MySQL after saving." :
            $"PersonID: {original.PersonId} | Role: {original.Role} [not editable]. Enter keeps the current value.");
        try
        {
            // Helpers parse and report errors locally; no SQL or DB call is made.
            // Existing domain guards are reused, not replaced with weaker rules.
            string name = ReadField("Name", original?.Name, text => DomainValidation.RequiredText(text, 150, "Name"));
            string telephone = ReadField("Telephone", original?.Telephone, text => DomainValidation.RequiredText(text, 30, "Telephone"));
            string email = ReadField("Email", original?.Email, DomainValidation.Email);
            // Edit carries forward identity without letting the user enter a new ID.
            // The constructor validates the replacement independently of the original.
            int id = original?.PersonId ?? 0;
            switch (role)
            {
                case Role.Performer:
                    decimal fee = ReadMoney("Fee (decimal point '.', e.g. 1500.00)", (original as Performer)?.Fee);
                    foreach (Genre genre in genres) output.WriteLine($"{genre.GenreId}  {genre.Name}");
                    int[] genreIds = ReadIds("Choose 2 different genre IDs, separated by commas", 2, genres.Select(g => g.GenreId),
                        original is Performer oldPerformer ? string.Join(",", oldPerformer.Genres.Select(g => g.GenreId)) : null);
                    // Resolve displayed IDs to catalogue objects, preserving their names.
                    // ReadIds has already rejected duplicates and unknown selections.
                    return new Performer(name, telephone, email, fee,
                        genreIds.Select(selected => genres.First(g => g.GenreId == selected)), id);
                case Role.Crew:
                    decimal rate = ReadMoney("Hourly rate (decimal point '.', e.g. 15.50)", (original as Crew)?.HourlyRate);
                    // The prompt uses explicit choices rather than accepting arbitrary
                    // enum numbers, which could represent undefined employment types.
                    EmploymentType employment = ReadField("Employment: 1 FullTime, 2 PartTime",
                        original is Crew oldCrew ? (oldCrew.EmploymentType == EmploymentType.FullTime ? "1" : "2") : null, text => text.Trim() switch
                    {
                        "1" => EmploymentType.FullTime,
                        "2" => EmploymentType.PartTime,
                        _ => throw new ArgumentException("Enter 1 for FullTime or 2 for PartTime.")
                    });
                    // Constructor checks the hours rule. Re-prompt only this field;
                    // the already-valid contact/rate/employment values are retained.
                    return ReadField("Weekly hours (FullTime 25-40 / PartTime 1-24)", (original as Crew)?.WeeklyHours.ToString(CultureInfo.InvariantCulture), text =>
                    {
                        if (!int.TryParse(text, out int hours)) throw new ArgumentException("Enter a whole number of hours.");
                        return new Crew(name, telephone, email, rate, employment, hours, id);
                    });
                case Role.Vendor:
                    string business = ReadField("Business name", (original as Vendor)?.BusinessName, text => DomainValidation.RequiredText(text, 200, "BusinessName"));
                    foreach (ProductCategory category in categories) output.WriteLine($"{category.CategoryId}  {category.Name}");
                    int[] categoryIds = ReadIds("Choose 3 different category IDs, separated by commas", 3, categories.Select(c => c.CategoryId),
                        original is Vendor oldVendor ? string.Join(",", oldVendor.Categories.Select(c => c.CategoryId)) : null);
                    return new Vendor(name, telephone, email, business,
                        categoryIds.Select(selected => categories.First(c => c.CategoryId == selected)), id);
                default:
                    throw new ArgumentOutOfRangeException(nameof(role));
            }
        }
        // This catch is the boundary between a private input signal and the public
        // nullable result understood by the controller; it is not a storage failure.
        catch (InputCancelledException) { return null; }
    }

    // Duplicate-email recovery needs only a replacement email, not another full form.
    // Returning null tells the controller to abandon the pending write.
    public string? ReadReplacementEmail()
    {
        try { return ReadValue("New email (or /cancel): ", DomainValidation.Email); }
        catch (InputCancelledException) { return null; }
    }

    // Preview describes a candidate only; this method never inserts into MySQL.
    // Only an explicit Y grants the controller permission to attempt this save.
    public bool ConfirmAdd(Person person)
    {
        output.WriteLine("\nNEW RECORD PREVIEW (not saved)");
        output.WriteLine($"{person.Name} | {person.Role}");
        output.WriteLine($"Telephone: {person.Telephone}; Email: {person.Email}");
        output.WriteLine(person.GetRoleDetails());
        try
        {
            return ReadValue("Save this new record to MySQL? Y/N (Enter = N): ", text => text.Trim().ToUpperInvariant() switch
            {
                "Y" => true,
                "N" or "" => false,
                _ => throw new ArgumentException("Enter Y to save or N to cancel.")
            });
        }
        catch (InputCancelledException) { return false; }
    }

    // One retry loop serves text, numeric and catalogue input.
    // The parser returns a typed value or raises an expected validation error.
    // Cancellation is checked outside that catch so it exits all nested prompts.
    private T ReadValue<T>(string prompt, Func<string, T> parse)
    {
        while (true)
        {
            output.Write(prompt);
            string? text = input.ReadLine();
            if (text is null || text.Trim().Equals("/cancel", StringComparison.OrdinalIgnoreCase))
                throw new InputCancelledException();
            // A bad field is retried here without restarting the whole form.
            // Unexpected exceptions are not swallowed as ordinary typing mistakes.
            try { return parse(text); }
            catch (ArgumentException error) { output.WriteLine("Invalid input: " + error.Message); }
        }
    }

    // Empty input keeps a value only in Edit; Add still rejects empty fields.
    // Never mutate the displayed original while preparing a replacement.
    private T ReadField<T>(string label, string? current, Func<string, T> parse) =>
        ReadValue(current is null ? label + ": " : label + " [" + current + "]: ",
            text => parse(text.Length == 0 && current is not null ? current : text));

    // Format an Edit default with the same culture used to parse it back.
    // decimal keeps base-ten amounts exact for the schema's two-decimal values.
    private decimal ReadMoney(string prompt, decimal? current = null) => ReadField(prompt, current?.ToString(CultureInfo.InvariantCulture), text =>
    {
        // Explicit '.' decimal notation avoids 15,50 silently becoming 1550.
        // No thousands separators, currency signs or exponent notation are accepted.
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        if (!decimal.TryParse(text.Trim(), style, CultureInfo.InvariantCulture, out decimal amount))
            throw new ArgumentException("Enter a decimal using '.', for example 15.50 (no thousands separators).");
        DomainValidation.Money(amount, "Amount");
        return amount;
    });

    // Separate syntax, number of distinct choices and catalogue membership.
    // For example, 1,1 is invalid even if both numbers are present in the catalogue.
    // This validates the displayed choices; the service rechecks them before saving.
    private int[] ReadIds(string prompt, int requiredCount, IEnumerable<int> availableIds, string? current = null)
    {
        // Snapshot the supplied IDs once so every retry checks the same shown list.
        // Fresh database membership is deliberately checked later in the service.
        HashSet<int> available = availableIds.ToHashSet();
        return ReadField(prompt, current, text =>
        {
            // Empty tokens, such as a trailing comma, fail numeric parsing.
            // Rejecting them avoids silently accepting a different selection.
            string[] parts = text.Split(',');
            int[] ids = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                if (!int.TryParse(parts[i].Trim(), out ids[i]))
                    throw new ArgumentException("Use catalogue numbers separated by commas, for example 1,2.");
            if (ids.Length != requiredCount || ids.Distinct().Count() != requiredCount)
                throw new ArgumentException($"Choose exactly {requiredCount} different catalogue IDs.");
            if (ids.Any(id => !available.Contains(id)))
                throw new ArgumentException("Choose only IDs shown in the catalogue above.");
            return ids;
        });
    }
}
// END AI-GENERATED CODE QUOTATION "
