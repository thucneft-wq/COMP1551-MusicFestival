// AI attribution: OpenAI ChatGPT, 18 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
namespace MusicFestival.Models;

// Shared local guards. This is not a database-aware FestivalService.
internal static class DomainValidation
{
    // Whitespace-only strings are not meaningful names or contact values.
    // Trim before checking capacity to match the chosen normalization policy.
    // string.Length is conservative for supplementary Unicode characters.
    // Return the normalized value so callers store exactly what was validated.
    // parameterName identifies the rejected field without including its contents.
    public static string RequiredText(string value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("A non-empty value is required.", parameterName);

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"Use at most {maxLength} characters.", parameterName);

        return trimmed;
    }

    // Preserve case for display; database collation handles uniqueness later.
    // Do not lowercase and assume that alone checks for duplicate records.
    public static string Email(string value)
    {
        // Leading/trailing spaces are normalized; spaces inside the address fail.
        // Do not infer delivery, ownership or RFC validity from this storage guard.
        string trimmed = RequiredText(value, 254, nameof(value));
        if (trimmed.Any(char.IsWhiteSpace))
            throw new ArgumentException("Email must not contain whitespace.", nameof(value));

        // Matches the current schema's storage check, not a full email validator.
        // Global case-insensitive uniqueness requires the service and database.
        return trimmed;
    }

    // DECIMAL(10,2) permits eight integer digits and two fraction digits.
    // Reject excess precision rather than silently rounding the user's input.
    // Trailing zeroes do not change a decimal's value and are permitted.
    // A non-zero third fractional digit would change value when rounded, so it fails.
    public static void Money(decimal value, string parameterName)
    {
        if (value < -99999999.99m || value > 99999999.99m)
            throw new ArgumentOutOfRangeException(parameterName, "Value exceeds DECIMAL(10,2).");
        if (decimal.Round(value, 2) != value)
            throw new ArgumentException("Use at most two decimal places.", parameterName);

        // The agreed SQL design does not impose a non-negative-money rule.
    }
}
// END AI-GENERATED CODE QUOTATION "
