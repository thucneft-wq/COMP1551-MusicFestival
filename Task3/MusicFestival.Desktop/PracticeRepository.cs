// AI-assisted implementation: OpenAI ChatGPT, 22 October 2026. See README.md.
// BEGIN AI-GENERATED CODE QUOTATION "
// Explanatory comments added with OpenAI ChatGPT assistance, 26 October 2026.
using MusicFestival.Models;
using MusicFestival.Repositories;

namespace MusicFestival.Desktop;

// Explicit offline practice only. Never silently substituted after a DB failure.
// Detached copies simulate snapshots so cancelling an edit cannot mutate storage.
internal sealed class PracticeRepository : IPersonRepository
{
    // Fictional catalogues are local to this practice session.
    // Their identities support the same domain objects as the MySQL repository.
    private readonly List<Genre> genres = [new(1, "Rock"), new(2, "Pop"), new(3, "Electronic")];
    private readonly List<ProductCategory> categories = [new(1, "Food"), new(2, "Drinks"), new(3, "Merchandise"), new(4, "Accessories")];
    private readonly List<Person> people = [];
    private int nextId = 303;
    // Failure switches support offline checks, not production connection settings.
    // FailWrites is consulted by Insert and Update; Delete has its own snapshot path.
    // Writes counts completed fixture mutations, allowing cancellation checks.
    public bool FailReads { get; set; }
    public bool FailWrites { get; set; }
    public int Writes { get; private set; }
    // Each practice application instance receives its repository through dependency injection.
    // Fixture state is intentionally not static and is never saved to disk here.
    public PracticeRepository()
    {
        // Each new repository starts with six records and discards prior practice edits.
        // These seeds do not read from, reset or otherwise modify a MySQL schema.
        people.AddRange([
            new Performer("Alex Morgan", "0000000101", "alex.performer@example.com", 1500, genres.Take(2), 101),
            new Performer("Jamie Lee", "0000000102", "jamie.performer@example.com", 2200, genres.Skip(1), 102),
            new Crew("Taylor Green", "0000000201", "taylor.crew@example.com", 20, EmploymentType.FullTime, 25, 201),
            new Crew("Casey Brown", "0000000202", "casey.crew@example.com", 15.50m, EmploymentType.PartTime, 24, 202),
            new Vendor("Jordan White", "0000000301", "jordan.vendor@example.com", "Festival Kitchen", categories.Take(3), 301),
            new Vendor("Riley Jones", "0000000302", "riley.vendor@example.com", "Festival Goods", categories.Skip(1), 302)
        ]);
    }
    // Centralize the simulated read failure for list and catalogue operations.
    private void CheckRead() { if (FailReads) throw new RecordReadException("Practice read failure. Refresh to retry."); }
    // Return detached persons so editing a displayed object cannot alter storage.
    // Each call constructs a new list as well as new role-specific objects.
    public IReadOnlyList<Person> GetAll() { CheckRead(); return people.Select(p => Clone(p)).ToList(); }
    // Search is a literal, case-insensitive substring match over name and email.
    // It neither searches PersonID nor interprets percent/underscore as wildcards.
    // Ordinal comparison is a fixture approximation, not MySQL collation emulation.
    public IReadOnlyList<Person> Search(string term) => GetAll().Where(p =>
        p.Name.Contains(term, StringComparison.OrdinalIgnoreCase) || p.Email.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
    public IReadOnlyList<Person> GetByRole(Role role) => GetAll().Where(p => p.Role == role).ToList();
    // Lookup follows the same detached-read and injected-failure behaviour as the list.
    public Person? GetById(int id) => GetAll().SingleOrDefault(p => p.PersonId == id);
    // Read-only wrappers prevent callers adding or removing catalogue entries.
    public IReadOnlyList<Genre> GetGenres() { CheckRead(); return genres.AsReadOnly(); }
    public IReadOnlyList<ProductCategory> GetCategories() { CheckRead(); return categories.AsReadOnly(); }
    // Exclude the current identity during Edit so retaining its email is allowed.
    // New records have no excluded identity and must not reuse another email.
    public bool EmailExists(string email, int? excludeId = null) => people.Any(p =>
        p.PersonId != excludeId && string.Equals(email, p.Email, StringComparison.OrdinalIgnoreCase));
    public int Insert(Person person)
    {
        // Check failure and uniqueness before allocating an ID or changing the list.
        // Store a copy with the generated ID; the caller's candidate stays detached.
        if (FailWrites) throw new RecordWriteException("Practice write outcome is not confirmed.");
        if (EmailExists(person.Email)) throw new DuplicateEmailException();
        int id = nextId++;
        // Identities advance during the session and are not recycled after deletion.
        people.Add(Clone(person, id)); Writes++; return id;
    }
    public void Update(Person original, Person replacement)
    {
        // FindOriginal checks that the displayed snapshot is still current.
        // Duplicate-email rejection precedes replacement, preserving old fixture data.
        if (FailWrites) throw new RecordWriteException("Practice write outcome is not confirmed.");
        int index = FindOriginal(original);
        if (EmailExists(replacement.Email, original.PersonId)) throw new DuplicateEmailException();
        people[index] = Clone(replacement); Writes++;
        // The list replacement completes before the write counter reports the mutation.
    }
    // Missing or changed records are rejected before RemoveAt can mutate the list.
    public void Delete(Person original) { people.RemoveAt(FindOriginal(original)); Writes++; }
    private int FindOriginal(Person original)
    {
        // Locate by identity first, then compare the values the user originally saw.
        // A missing ID and a stale snapshot are distinct domain outcomes.
        // Role details extend the comparison beyond common contact fields.
        // This is an offline conflict simulation, not a database transaction test.
        int index = people.FindIndex(p => p.PersonId == original.PersonId);
        if (index < 0) throw new RecordNotFoundException();
        Person current = people[index];
        if (current.Name != original.Name || current.Email != original.Email || current.Telephone != original.Telephone ||
            current.Role != original.Role || current.GetRoleDetails() != original.GetRoleDetails()) throw new RecordConflictException();
        return index;
    }
    internal static Person Clone(Person p) => Clone(p, p.PersonId);
    // Preserve the concrete subtype and its values while choosing the target ID.
    // Reusing constructors also applies the existing domain validation to copies.
    // Unsupported types fail explicitly instead of silently losing subtype fields.
    private static Person Clone(Person p, int id) => p switch
    {
        Performer x => new Performer(x.Name, x.Telephone, x.Email, x.Fee, x.Genres, id),
        Crew x => new Crew(x.Name, x.Telephone, x.Email, x.HourlyRate, x.EmploymentType, x.WeeklyHours, id),
        Vendor x => new Vendor(x.Name, x.Telephone, x.Email, x.BusinessName, x.Categories, id),
        _ => throw new ArgumentException("Unsupported role.")
    };
}
// END AI-GENERATED CODE QUOTATION "
