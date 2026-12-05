// AI-assisted implementation: OpenAI ChatGPT, 22 October 2026. See README.md.
// BEGIN AI-GENERATED CODE QUOTATION "
// Explanatory comments added with OpenAI ChatGPT assistance, 26 October 2026.
using MusicFestival.Models;
using MusicFestival.Repositories;
using MusicFestival.Services;

namespace MusicFestival.Desktop;

// The form never contains SQL. This adapter delegates rules and persistence
// to the unchanged business layer. Task.Run keeps synchronous DB I/O off the UI.
internal sealed class DesktopController(FestivalService service)
{
    // A null search means an unsearched list; a supplied term goes to Search.
    // The form passes captured values, never a TextBox or another live control.
    // Synchronous service/repository work executes on a worker thread.
    // Awaiting callers retain responsibility for UI feedback and error handling.
    public Task<IReadOnlyList<Person>> ReadAsync(string? search, Role? role) => Task.Run(() =>
    {
        IReadOnlyList<Person> records = search is null
            ? (role.HasValue ? service.GetByRole(role.Value) : service.GetAll())
            : service.Search(search);
        // Search + role is an intersection of the service's validated results.
        // Applying the role after Search keeps name/email matching in the shared service.
        // The adapter returns data only; it does not decide how an empty list is rendered.
        return role.HasValue ? (IReadOnlyList<Person>)records.Where(p => p.Role == role.Value).ToList() : records;
    });
    // Load catalogue objects from the same service used to validate saved records.
    // IDs travel with these objects, so display labels do not become database keys.
    // The tuple keeps genres and categories together for editor construction.
    public Task<(IReadOnlyList<Genre> Genres, IReadOnlyList<ProductCategory> Categories)> CataloguesAsync() =>
        // Both catalogue reads run in one worker delegate, not as concurrent UI accesses.
        Task.Run(() => (service.GetGenres(), service.GetCategories()));
    // Null original selects Add; an existing snapshot selects Edit.
    // The replacement candidate does not mutate the snapshot used for conflicts.
    // Return the generated identity for Add and the retained identity for Edit.
    // Exceptions propagate to the editor instead of becoming false success values.
    public Task<int> SaveAsync(Person? original, Person candidate) => Task.Run(() =>
    {
        if (original is null) return service.Add(candidate);
        service.Edit(original, candidate);
        return original.PersonId;
    });
    // Delete receives the selected snapshot, not merely its identity.
    // The existing service/repository can therefore detect concurrent changes.
    // User confirmation belongs to the form and occurs before this call.
    public Task DeleteAsync(Person original) => Task.Run(() => service.Delete(original));
}

internal static class SafeErrors
{
    // Known repository exceptions already contain user-facing messages.
    // Adjust the launcher's name without exposing the underlying exception chain.
    // Strip the argument-parameter suffix from validation feedback for readability.
    // Unknown exceptions receive a generic message, not credentials or raw SQL.
    // This mapping reports uncertainty; it does not prove whether a write committed.
    public static string Describe(Exception error) => error switch
    {
        RecordReadException e => e.Message.Replace("Run-Local.ps1", "Run-Desktop.ps1"),
        RecordWriteException e => e.Message,
        ArgumentException e => e.Message.Split(" (Parameter", StringSplitOptions.None)[0],
        _ => "The operation could not be confirmed. Refresh the list before trying again."
    };
}
// END AI-GENERATED CODE QUOTATION "
