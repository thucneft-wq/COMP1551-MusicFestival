// AI attribution: OpenAI ChatGPT, 18 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
namespace MusicFestival.Models;

/// <summary>
/// An immutable catalogue item that can be shared by several performers.
/// A positive ID is expected from catalogue data, not generated here.
/// FestivalService checks catalogue membership through the repository before writes.
/// </summary>
public sealed class Genre
{
    public int GenreId { get; }
    public string Name { get; }

    // Construction describes an existing catalogue item; it does not INSERT one.
    // Immutable properties let multiple performers safely share this same instance.
    public Genre(int genreId, string name)
    {
        if (genreId <= 0)
            throw new ArgumentOutOfRangeException(nameof(genreId), "Use an existing positive genre ID.");
        GenreId = genreId;
        Name = DomainValidation.RequiredText(name, 80, nameof(name));
    }
}
// END AI-GENERATED CODE QUOTATION "
