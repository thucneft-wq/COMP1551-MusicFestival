// AI attribution: OpenAI ChatGPT, 18 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
namespace MusicFestival.Models;

/// <summary>
/// A Person with a performance fee and selected catalogue genres.
/// Inheritance reuses the shared contact fields and UpdateContact method.
/// Sealed keeps this concrete role from being subclassed further.
/// </summary>
public sealed class Performer : Person
{
    private decimal fee;
    private List<Genre> genres = new();

    public decimal Fee => fee;
    // A read-only wrapper prevents a caller from adding/removing stored links.
    // Genre objects also have no setters, so their identities cannot change.
    public IReadOnlyList<Genre> Genres => genres.AsReadOnly();
    public override Role Role => Role.Performer;

    // The base constructor handles contact information before the role details.
    // Omitting personId creates an unsaved candidate with ID zero.
    public Performer(string name, string telephone, string email,
        decimal fee, IEnumerable<Genre> genres, int personId = 0)
        : base(personId, name, telephone, email)
    {
        UpdateDetails(fee, genres);
    }

    /// <summary>
    /// Replaces the fee and genres as one validated local update.
    /// The 2-genre rule follows the approved, lecturer-pending baseline.
    /// Existence of catalogue IDs in MySQL is not checked here.
    /// </summary>
    public void UpdateDetails(decimal fee, IEnumerable<Genre> genres)
    {
        DomainValidation.Money(fee, nameof(fee));
        ArgumentNullException.ThrowIfNull(genres);
        // Copy before saving: the caller may later change its original list.
        // Materialize once so a lazy sequence is validated and stored consistently.
        // Later changes to the caller's collection cannot bypass these checks.
        List<Genre> copy = genres.ToList();

        if (copy.Any(genre => genre is null))
            throw new ArgumentException("Genres must not contain null items.", nameof(genres));
        // Two objects with the same GenreId still represent the same genre.
        if (copy.Count != 2 || copy.Select(genre => genre.GenreId).Distinct().Count() != 2)
            throw new ArgumentException("A performer requires exactly two distinct genres.", nameof(genres));

        // No field changes until all proposed values are valid.
        // Assign the private copy, not the externally owned IEnumerable.
        // Subsequent reads expose only a wrapper over this validated selection.
        this.fee = fee;
        this.genres = copy;
    }

    // Override supplies performer-specific behaviour for a Person reference.
    // F2 displays two decimal places without assuming a currency symbol.
    public override string GetRoleDetails()
    {
        // Names are for presentation; identity checks use GenreId instead.
        // Formatting does not reload, reorder or save the selected genres.
        string genreNames = string.Join(", ", genres.Select(genre => genre.Name));
        return FormattableString.Invariant($"Fee: {fee:F2}; Genres: {genreNames}");
    }
}
// END AI-GENERATED CODE QUOTATION "
