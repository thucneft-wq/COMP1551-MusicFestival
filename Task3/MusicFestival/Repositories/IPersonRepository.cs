// AI attribution: OpenAI ChatGPT, 19-20 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Models;

namespace MusicFestival.Repositories;

// The service depends on this contract, not on MySQL-specific classes.
// Checks can supply a small in-memory replacement without contacting MySQL.
public interface IPersonRepository
{
    // Listings contain saved identities and complete role-specific details.
    // Read failure raises RecordReadException rather than returning a partial list.
    IReadOnlyList<Person> GetAll();
    // Literal substring of name OR email; return each matching person once.
    IReadOnlyList<Person> Search(string term);
    IReadOnlyList<Person> GetByRole(Role role);
    IReadOnlyList<Genre> GetGenres();
    IReadOnlyList<ProductCategory> GetCategories();
    // excludeId permits an edited person to keep their own email.
    // A pre-check does not replace the database's unique constraint.
    bool EmailExists(string email, int? excludeId = null);
    // Insert returns the generated ID only after the write has committed.
    int Insert(Person person);
    // Null means no record matches the requested positive identity.
    Person? GetById(int personId);
    // Both changes receive the original preview for stale-record detection.
    // Update keeps its identity and role while replacing editable values.
    void Update(Person original, Person replacement);
    void Delete(Person original);
}

// Only deliberately safe messages cross the data-access boundary to the UI.
// Never pass a driver message or connection string to this constructor.
public sealed class RecordReadException : Exception
{
    public RecordReadException(string safeMessage) : base(safeMessage) { }
}

// Expected write failures are separate from read failures and validation errors.
public class RecordWriteException : Exception
{
    public RecordWriteException(string safeMessage) : base(safeMessage) { }
}

// This specialised failure permits a local email correction and reconfirmation.
// Other write failures return to the menu instead of blindly retrying a save.
public sealed class DuplicateEmailException : RecordWriteException
{
    public DuplicateEmailException() : base("This email already exists. Enter a different email or cancel.") { }
}

public sealed class RecordNotFoundException : RecordWriteException
{
    public RecordNotFoundException() : base("PersonID was not found. No data was changed.") { }
}

// Distinguish an existing but changed record from one that no longer exists.
// The user must reload and approve its current values before another attempt.
public sealed class RecordConflictException : RecordWriteException
{
    public RecordConflictException() : base("This record changed since it was displayed. No data was changed; reload it and confirm again.") { }
}
// END AI-GENERATED CODE QUOTATION "
