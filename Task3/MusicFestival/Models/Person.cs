// AI attribution: OpenAI ChatGPT, 18 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
namespace MusicFestival.Models;

/// <summary>
/// Shared contact information for a festival record.
/// Abstract means a plain Person cannot be instantiated.
/// Each concrete record must provide its fixed role and role-specific summary.
/// There is no console input, console output or SQL in this class.
/// </summary>
public abstract class Person
{
    private readonly int personId;
    private string name = string.Empty;
    private string telephone = string.Empty;
    private string email = string.Empty;

    // Getters expose values without permitting direct field assignment.
    // Updating contact values must go through UpdateContact below.
    public int PersonId => personId;
    public string Name => name;
    public string Telephone => telephone;
    public string Email => email;
    // Concrete subclasses determine role; callers cannot relabel a Crew as a Vendor.
    // Keeping role tied to type aligns polymorphic behaviour with subtype persistence.
    public abstract Role Role { get; }

    // Protected permits derived constructors to call this with base(...).
    // The database, not this class, allocates saved IDs.
    protected Person(int personId, string name, string telephone, string email)
    {
        if (personId < 0)
            throw new ArgumentOutOfRangeException(nameof(personId), "Person ID cannot be negative.");

        // Zero means a new candidate not yet saved; MySQL will generate its ID.
        // Repository reads reconstruct saved objects with their positive database IDs.
        this.personId = personId;
        UpdateContact(name, telephone, email);
    }

    /// <summary>
    /// Replaces contact information after all local checks succeed.
    /// Invalid input raises an exception; the caller decides how to display it.
    /// Email uniqueness is checked by FestivalService and the database constraint.
    /// </summary>
    public void UpdateContact(string name, string telephone, string email)
    {
        // Validate everything before changing any field.
        // Otherwise a valid name followed by an invalid email could partly update
        // the object even though the caller receives an exception.
        // This local all-or-nothing update is not a database transaction.
        string validName = DomainValidation.RequiredText(name, 150, nameof(name));
        string validTelephone = DomainValidation.RequiredText(telephone, 30, nameof(telephone));
        string validEmail = DomainValidation.Email(email);

        this.name = validName;
        this.telephone = validTelephone;
        this.email = validEmail;
    }

    // Each subclass must return its own details through the same method name.
    // Returning a string lets ConsoleView decide where to display it.
    public abstract string GetRoleDetails();
}
// END AI-GENERATED CODE QUOTATION "
