// AI attribution: OpenAI ChatGPT, 19 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Models;

namespace MusicFestival.Repositories;

// A temporary database row, not another domain entity or public UI model.
// Nullable subtype fields let us detect a missing or conflicting subtype row.
internal sealed record StoredPersonRow(int Id, string Name, string Telephone, string Email,
    string Role, int? PerformerId, decimal? Fee, int? CrewId, decimal? HourlyRate,
    string? Employment, int? WeeklyHours, int? VendorId, string? BusinessName);

// Materialization translates stored columns into validated domain objects.
// It has no connection or console dependency, so malformed rows can be tested offline.
// Failures reject the read rather than inventing defaults for missing stored values.
internal static class PersonMaterializer
{
    internal const string InvalidData = "Stored records do not match the approved person/role rules. Check the database; no records were displayed.";

    // A role needs exactly its matching subtype and its own relationship kind.
    // A Crew with genre links or a Vendor with performer fields is inconsistent.
    // The returned Person retains its concrete type for polymorphic display.
    internal static Person Create(StoredPersonRow row, IReadOnlyList<Genre> genres,
        IReadOnlyList<ProductCategory> categories)
    {
        // Exactly one subtype must match People.Role. LEFT JOIN preserves bad
        // parent rows so we can report them instead of silently omitting them.
        int subtypeCount = (row.PerformerId.HasValue ? 1 : 0)
            + (row.CrewId.HasValue ? 1 : 0) + (row.VendorId.HasValue ? 1 : 0);
        if (row.Id <= 0 || subtypeCount != 1)
            throw new RecordReadException(InvalidData);

        try
        {
            // Use existing constructors: the read path must not bypass guards.
            // Each call creates ONE person with a list of related catalogue items.
            return row.Role switch
            {
                "Performer" when row.PerformerId == row.Id && row.Fee.HasValue && categories.Count == 0
                    => new Performer(row.Name, row.Telephone, row.Email, row.Fee.Value, genres, row.Id),
                "Crew" when row.CrewId == row.Id && row.HourlyRate.HasValue && row.WeeklyHours.HasValue
                    && genres.Count == 0 && categories.Count == 0
                    => new Crew(row.Name, row.Telephone, row.Email, row.HourlyRate.Value,
                        ParseEmployment(row.Employment), row.WeeklyHours.Value, row.Id),
                "Vendor" when row.VendorId == row.Id && row.BusinessName is not null && genres.Count == 0
                    => new Vendor(row.Name, row.Telephone, row.Email, row.BusinessName, categories, row.Id),
                _ => throw new RecordReadException(InvalidData)
            };
        }
        // A constructor rejection means stored data breaks the same rules as input.
        // Translate it at this boundary so the view does not display raw field errors.
        catch (ArgumentException)
        {
            // Do not leak stored personal values or return incomplete results.
            throw new RecordReadException(InvalidData);
        }
    }

    // Persisted enum names are a storage contract, not user menu numbers.
    // Unknown or missing values must not silently become the enum's default.
    private static EmploymentType ParseEmployment(string? value) => value switch
    {
        "FullTime" => EmploymentType.FullTime,
        "PartTime" => EmploymentType.PartTime,
        // Enum.TryParse also accepts numeric strings; stored SQL names must not.
        _ => throw new RecordReadException(InvalidData)
    };
}
// END AI-GENERATED CODE QUOTATION "
