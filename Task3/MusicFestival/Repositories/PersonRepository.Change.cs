// AI attribution: OpenAI ChatGPT, 20 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using System.Data;
using MusicFestival.Models;
using MySqlConnector;

namespace MusicFestival.Repositories;

public sealed partial class PersonRepository
{
    // original is the user's approved snapshot, not a fresh read at save time.
    // Keeping it allows Change to reject overwriting a record that has since changed.
    public void Update(Person original, Person replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        ValidateChange(original, replacement);
        Change(original, replacement);
    }

    // Deletion uses the same stale-record guard as editing.
    // Passing null as the replacement means removal, never an empty update.
    public void Delete(Person original)
    {
        ValidateChange(original, null);
        Change(original, null);
    }

    // Validate identity and subtype before credentials or SQL are used.
    // Changing subtype would require moving rows between role tables, which this
    // workflow deliberately does not implement.
    private static void ValidateChange(Person original, Person? replacement)
    {
        ArgumentNullException.ThrowIfNull(original);
        if (original.PersonId <= 0 || original is not (Performer or Crew or Vendor))
            throw new ArgumentException("A saved Performer, Crew or Vendor is required.");
        if (replacement is not null &&
            (replacement.PersonId != original.PersonId || replacement.GetType() != original.GetType()))
            throw new ArgumentException("PersonID and role cannot change.");
    }

    // replacement=null means delete. The same transaction boundary protects both.
    // Never hold this transaction while waiting for the human to type or confirm.
    private void Change(Person original, Person? replacement)
    {
        bool committing = false;
        bool updatingContact = false;
        try
        {
            // Matched-row counts make an UPDATE with identical values valid.
            var settings = new MySqlConnectionStringBuilder(connectionString()) { UseAffectedRows = false };
            using var connection = new MySqlConnection(settings.ConnectionString);
            connection.Open();
            // Compare against current committed values after taking the parent lock.
            // All cooperating application writers acquire this same lock first.
            // This does not claim protection against every external SQL writer.
            using var transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted);

            // All application changes lock the parent first, in the same order.
            // Then re-read and compare with the preview the user actually approved.
            using (var locked = CreateLockCommand(connection, transaction, original.PersonId))
                if (locked.ExecuteScalar() is null) throw new RecordNotFoundException();
            Person? current = ReadSnapshot(connection, transaction, null, original.PersonId).SingleOrDefault();
            if (current is null) throw new RecordNotFoundException();
            // Compare before generating any mutation commands.
            // If the preview is stale, the user must see the newer values first.
            if (!SameRecord(original, current)) throw new RecordConflictException();

            // Each command targets one PersonID. No shared catalogue is changed.
            // Expected row counts detect missing subtype/link rows instead of
            // reporting success after a partial or inconsistent operation.
            foreach (ChangeStep step in CreateChangeSteps(connection, transaction, original, replacement))
            {
                using var command = step.Command;
                updatingContact = replacement is not null && step.ContactUpdate;
                if (command.ExecuteNonQuery() != step.ExpectedRows)
                    throw new RecordWriteException("Stored rows changed unexpectedly. The operation was aborted.");
                updatingContact = false;
            }
            // Mark the commit boundary before sending it, not after the response.
            // A lost acknowledgement can leave the final server outcome unknown.
            committing = true;
            transaction.Commit();
        }
        catch (MySqlException error)
        {
            throw TranslateChangeError(error.Number, updatingContact, committing);
        }
        catch (Exception error) when (error is ArgumentException or InvalidCastException or OverflowException)
        {
            throw new RecordWriteException("Database settings or stored field types are invalid. The change was aborted.");
        }
        // An early exit disposes the uncommitted transaction: all changes roll back.
        // A lost Commit acknowledgement is deliberately not called a safe rollback.
    }

    // Only a duplicate from the contact UPDATE is treated as an email conflict.
    // Other constraint failures need a reload rather than a misleading email retry.
    // These messages reveal recovery steps without leaking SQL or credentials.
    internal static RecordWriteException TranslateChangeError(int number, bool contactUpdate, bool committing)
    {
        if (committing) return new RecordWriteException("Change outcome is not confirmed. Check View all before retrying.");
        if (number == 1062 && contactUpdate) return new DuplicateEmailException();
        if (number is 1142 or 1143)
            return new RecordWriteException("Required UPDATE/DELETE/INSERT permission is missing. No change was committed.");
        if (number is 1451 or 1452)
            return new RecordWriteException("Related data prevents this change. No change was committed; reload the record.");
        return new RecordWriteException("Could not change the record. No change was committed. Check MySQL and try again after reloading.");
    }

    // Compare persisted values, not display formatting or object references.
    // Relationship order and catalogue display-name changes do not change a person.
    internal static bool SameRecord(Person left, Person right)
    {
        if (left.PersonId != right.PersonId || left.GetType() != right.GetType() ||
            left.Name != right.Name || left.Telephone != right.Telephone || left.Email != right.Email) return false;
        // Compare each subtype's persisted fields after common identity/contact checks.
        // Sorted link IDs make the comparison independent of SELECT row order.
        return (left, right) switch
        {
            (Crew a, Crew b) => a.HourlyRate == b.HourlyRate && a.EmploymentType == b.EmploymentType && a.WeeklyHours == b.WeeklyHours,
            (Performer a, Performer b) => a.Fee == b.Fee &&
                a.Genres.Select(g => g.GenreId).Order().SequenceEqual(b.Genres.Select(g => g.GenreId).Order()),
            (Vendor a, Vendor b) => a.BusinessName == b.BusinessName &&
                a.Categories.Select(c => c.CategoryId).Order().SequenceEqual(b.Categories.Select(c => c.CategoryId).Order()),
            _ => false
        };
    }

    // FOR UPDATE is held only inside the short write transaction.
    // No database lock remains while the user fills in the console form.
    internal static MySqlCommand CreateLockCommand(MySqlConnection connection, MySqlTransaction? transaction, int id) =>
        IdCommand("SELECT PersonID FROM People WHERE PersonID = @PersonID FOR UPDATE;", connection, transaction, id);

    // ExpectedRows describes the invariant for each statement, including link counts.
    // ContactUpdate identifies the only UPDATE where duplicate email recovery applies.
    internal sealed record ChangeStep(MySqlCommand Command, int ExpectedRows, bool ContactUpdate = false);

    // This lazy sequence exposes the exact SQL plan for offline inspection.
    // Each command is created only when needed and disposed by the caller.
    internal static IEnumerable<ChangeStep> CreateChangeSteps(MySqlConnection connection,
        MySqlTransaction? transaction, Person original, Person? replacement)
    {
        int id = original.PersonId;
        // Updating common fields does not alter Role or PersonID.
        // For deletion, these UPDATE statements are skipped entirely.
        if (replacement is not null)
        {
            var contact = IdCommand("UPDATE People SET Name = @Name, Telephone = @Telephone, Email = @Email WHERE PersonID = @PersonID;", connection, transaction, id);
            contact.Parameters.Add("@Name", MySqlDbType.VarChar, 150).Value = replacement.Name;
            contact.Parameters.Add("@Telephone", MySqlDbType.VarChar, 30).Value = replacement.Telephone;
            contact.Parameters.Add("@Email", MySqlDbType.VarChar, 254).Value = replacement.Email;
            yield return new ChangeStep(contact, 1, true);
            yield return new ChangeStep(CreateUpdateDetails(connection, transaction, replacement), 1);
        }

        // Replace the selected person's links, never the shared genres/categories.
        // The transaction makes deletion + reinsertion an indivisible change.
        if (original is Performer performer)
        {
            yield return new ChangeStep(IdCommand("DELETE FROM PerformerGenres WHERE PersonID = @PersonID;", connection, transaction, id), performer.Genres.Count);
            // In Edit this replaces the selected set; in Delete no links return.
            // A later failure aborts the transaction, including these link changes.
            if (replacement is Performer edited)
                foreach (Genre genre in edited.Genres)
                    yield return new ChangeStep(CreateLinkCommand(connection, transaction, true, id, genre.GenreId), 1);
        }
        if (original is Vendor vendor)
        {
            yield return new ChangeStep(IdCommand("DELETE FROM VendorCategories WHERE PersonID = @PersonID;", connection, transaction, id), vendor.Categories.Count);
            if (replacement is Vendor edited)
                foreach (ProductCategory category in edited.Categories)
                    yield return new ChangeStep(CreateLinkCommand(connection, transaction, false, id, category.CategoryId), 1);
        }
        if (replacement is null)
        {
            // FK order is important: links first, subtype second, parent last.
            string sql = original.Role switch
            {
                Role.Performer => "DELETE FROM Performers WHERE PersonID = @PersonID;",
                Role.Crew => "DELETE FROM Crew WHERE PersonID = @PersonID;",
                Role.Vendor => "DELETE FROM Vendors WHERE PersonID = @PersonID;",
                _ => throw new ArgumentException("Unsupported role.")
            };
            // One subtype and one parent must be removed for a valid saved person.
            // Unexpected counts abort the transaction rather than claiming deletion.
            yield return new ChangeStep(IdCommand(sql, connection, transaction, id), 1);
            yield return new ChangeStep(IdCommand("DELETE FROM People WHERE PersonID = @PersonID;", connection, transaction, id), 1);
        }
    }

    private static MySqlCommand CreateUpdateDetails(MySqlConnection connection, MySqlTransaction? transaction, Person person)
    {
        // Reuse the typed subtype parameters already used by Add.
        var command = CreateDetailsCommand(connection, transaction, person, person.PersonId);
        // Changing CommandText does not execute the INSERT used to build parameters.
        // Execution happens later, after this UPDATE statement has been selected.
        command.CommandText = person.Role switch
        {
            Role.Performer => "UPDATE Performers SET Fee = @Fee WHERE PersonID = @PersonID;",
            Role.Crew => "UPDATE Crew SET HourlyRate = @Rate, EmploymentType = @Employment, WeeklyHours = @Hours WHERE PersonID = @PersonID;",
            Role.Vendor => "UPDATE Vendors SET BusinessName = @Business WHERE PersonID = @PersonID;",
            _ => throw new ArgumentException("Unsupported role.")
        };
        return command;
    }

    // Reusing this binding keeps every change scoped to the approved identity.
    // The SQL is supplied by fixed internal plans, not accepted from user input.
    private static MySqlCommand IdCommand(string sql, MySqlConnection connection, MySqlTransaction? transaction, int id)
    {
        var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.Add("@PersonID", MySqlDbType.Int32).Value = id;
        return command;
    }
}
// END AI-GENERATED CODE QUOTATION "
