// AI attribution: OpenAI ChatGPT, 19-20 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Models;
using MusicFestival.Repositories;

namespace MusicFestival.Services;

// This layer applies application rules independently of console prompts or SQL.
// Depending on the interface lets offline checks supply records without MySQL.
// A successful validation is not a saved record; only the repository can save it.
public sealed class FestivalService
{
    private readonly IPersonRepository repository;

    // A missing provider is a programming/configuration error, not an empty database.
    // Reject it at construction so later operations cannot fail ambiguously.
    public FestivalService(IPersonRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        this.repository = repository;
    }

    // Validate the whole result before returning it to the controller.
    // This prevents a corrupt stored identity from appearing as a normal record.
    public IReadOnlyList<Person> GetAll()
    {
        return ValidateAndOrder(repository.GetAll());
    }

    // Search is a read, not a filtered copy that changes the stored records.
    // Validate here too: callers other than the console must obey the same limit.
    public IReadOnlyList<Person> Search(string term)
    {
        string normalized = DomainValidation.RequiredText(term, 254, nameof(term));
        return ValidateAndOrder(repository.Search(normalized));
    }

    // Catalogues are shared reference data, not newly created records for each form.
    // Their concrete database representation stays behind the repository contract.
    public IReadOnlyList<Genre> GetGenres() => repository.GetGenres();
    public IReadOnlyList<ProductCategory> GetCategories() => repository.GetCategories();

    // The candidate is unsaved (ID zero); the return value is its committed ID.
    // Email pre-checks give useful feedback, but the unique database constraint
    // still handles a competing insert between this check and the write.
    public int Add(Person person)
    {
        ValidateForAdd(person);
        ValidateCatalogue(person);
        // Exclude no ID for Add: every stored email belongs to another record.
        if (repository.EmailExists(person.Email)) throw new DuplicateEmailException();
        return repository.Insert(person);
    }

    private void ValidateCatalogue(Person person)
    {
        // Check membership using IDs, not display names or list positions.
        // FK constraints remain the final defence if a catalogue changes meanwhile.
        if (person is Performer performer)
        {
            // A catalogue can change after the form was displayed.
            // Reload its identities at the service boundary before attempting a write.
            var available = repository.GetGenres().Select(g => g.GenreId).ToHashSet();
            if (performer.Genres.Any(g => !available.Contains(g.GenreId)))
                throw new ArgumentException("A selected genre is no longer available. Cancel and reopen the record form.");
        }
        if (person is Vendor vendor)
        {
            var available = repository.GetCategories().Select(c => c.CategoryId).ToHashSet();
            if (vendor.Categories.Any(c => !available.Contains(c.CategoryId)))
                throw new ArgumentException("A selected category is no longer available. Cancel and reopen the record form.");
        }
    }

    internal static void ValidateForAdd(Person person)
    {
        ArgumentNullException.ThrowIfNull(person);
        if (person.PersonId != 0)
            throw new ArgumentException("A new person must have ID zero; MySQL assigns the saved ID.");
        // Reject a saved identity rather than accidentally turning Add into Update.
        // Reuse the same field rules that Edit applies to its replacement object.
        ValidateDetails(person);
    }

    // These checks also protect non-console callers of Add and Edit.
    // They retain the agreed coursework interpretation of two genres and three
    // categories; catalogue membership is a separate database-dependent check.
    private static void ValidateDetails(Person person)
    {
        DomainValidation.RequiredText(person.Name, 150, nameof(person.Name));
        DomainValidation.RequiredText(person.Telephone, 30, nameof(person.Telephone));
        DomainValidation.Email(person.Email);
        // Enforce the approved business baseline here as well as in entity guards.
        switch (person)
        {
            case Performer p:
                DomainValidation.Money(p.Fee, nameof(p.Fee));
                if (p.Genres.Count != 2 || p.Genres.Select(g => g.GenreId).Distinct().Count() != 2)
                    throw new ArgumentException("A performer requires exactly two distinct genres.");
                break;
            case Vendor v:
                DomainValidation.RequiredText(v.BusinessName, 200, nameof(v.BusinessName));
                if (v.Categories.Count != 3 || v.Categories.Select(c => c.CategoryId).Distinct().Count() != 3)
                    throw new ArgumentException("A vendor requires exactly three distinct categories.");
                break;
            case Crew c:
                DomainValidation.Money(c.HourlyRate, nameof(c.HourlyRate));
                bool validHours = c.EmploymentType switch
                {
                    EmploymentType.FullTime => c.WeeklyHours is >= 25 and <= 40,
                    EmploymentType.PartTime => c.WeeklyHours is >= 1 and <= 24,
                    _ => false
                };
                if (!validHours) throw new ArgumentException("FullTime requires 25-40 hours; PartTime requires 1-24 hours.");
                break;
            default:
                throw new ArgumentException("Only Performer, Crew and Vendor are supported.");
        }
    }

    // Null means a valid lookup found nobody; a read failure is an exception.
    // Keeping those cases separate avoids calling a connection failure "not found".
    public Person? GetById(int personId)
    {
        if (personId <= 0) throw new ArgumentOutOfRangeException(nameof(personId));
        Person? person = repository.GetById(personId);
        if (person is not null && person.PersonId != personId)
            throw new RecordReadException("The retrieved record does not match the requested PersonID.");
        return person;
    }

    // original is the snapshot shown to the user; replacement contains the edits.
    // Preserve both so the repository can detect changes made since that preview.
    // Role changes would require a different subtype migration and are not supported.
    public void Edit(Person original, Person replacement)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(replacement);
        if (original.PersonId <= 0 || replacement.PersonId != original.PersonId || replacement.Role != original.Role)
            throw new ArgumentException("Edit must keep the existing PersonID and role.");
        ValidateDetails(replacement);
        ValidateCatalogue(replacement);
        // Keeping your own email is valid; a different person's email is not.
        if (repository.EmailExists(replacement.Email, original.PersonId)) throw new DuplicateEmailException();
        // Validation has not changed original or written any record at this point.
        // The repository now owns atomic SQL changes and stale-preview detection.
        repository.Update(original, replacement);
    }

    // Pass the full approved record, not just its ID, for write-time comparison.
    // Confirmation belongs to the controller; consistency belongs to the repository.
    public void Delete(Person original)
    {
        ArgumentNullException.ThrowIfNull(original);
        if (original.PersonId <= 0) throw new ArgumentException("Delete needs a saved PersonID.");
        repository.Delete(original);
    }

    // Check the enum even when a caller bypasses the console menu.
    public IReadOnlyList<Person> GetByRole(Role role)
    {
        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role), "Choose Performer, Crew or Vendor.");

        IReadOnlyList<Person> people = ValidateAndOrder(repository.GetByRole(role));
        // Do not hide a faulty repository result by silently filtering it again.
        if (people.Any(person => person.Role != role))
            throw new RecordReadException("Stored records do not match the selected role. No records were displayed.");
        return people;
    }

    private static IReadOnlyList<Person> ValidateAndOrder(IReadOnlyList<Person> people)
    {
        // HashSet.Add returns false for a repeated ID without rescanning the list.
        // Two different object instances must not represent the same stored person.
        HashSet<int> identities = new();

        // Constructors already protect each object's contact and role details.
        // This collection-level rule excludes unsaved or repeated identities.
        // Do not silently discard duplicate records or return a partial list.
        foreach (Person person in people)
        {
            if (person is null || person.PersonId <= 0 || !identities.Add(person.PersonId))
                throw new RecordReadException("Stored records contain an invalid or repeated PersonID. No records were displayed.");
        }

        // Sorting here makes the presentation order independent of the provider.
        // This read operation never calls UpdateContact or UpdateDetails.
        return people.OrderBy(person => person.PersonId).ToList().AsReadOnly();
    }
}
// END AI-GENERATED CODE QUOTATION "
