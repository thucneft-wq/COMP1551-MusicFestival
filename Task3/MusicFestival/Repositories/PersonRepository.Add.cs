// AI attribution: OpenAI ChatGPT, 20 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MusicFestival.Models;
using MySqlConnector;

namespace MusicFestival.Repositories;

// partial keeps one repository class while separating the teaching increments.
// All SQL stays in data access, including catalogue and duplicate-email reads.
public sealed partial class PersonRepository
{
    public IReadOnlyList<Genre> GetGenres() => ReadCatalogue(
        "SELECT GenreID, Name FROM Genres ORDER BY GenreID;",
        reader => new Genre(reader.GetInt32(0), reader.GetString(1)));

    public IReadOnlyList<ProductCategory> GetCategories() => ReadCatalogue(
        "SELECT CategoryID, Name FROM ProductCategories ORDER BY CategoryID;",
        reader => new ProductCategory(reader.GetInt32(0), reader.GetString(1)));

    // The supplied SQL is a fixed internal query, never text from the console.
    // The factory maps each row into the appropriate immutable catalogue type.
    // Read-only results prevent callers from editing the returned collection.
    private IReadOnlyList<T> ReadCatalogue<T>(string sql, Func<MySqlDataReader, T> create)
    {
        try
        {
            using var connection = new MySqlConnection(connectionString());
            connection.Open();
            using var command = new MySqlCommand(sql, connection);
            using var reader = command.ExecuteReader();
            List<T> items = new();
            // Constructors validate catalogue IDs and names as rows are mapped.
            // A bad row aborts the read rather than returning the items read so far.
            while (reader.Read()) items.Add(create(reader));
            return items.AsReadOnly();
        }
        catch (Exception error) when (error is MySqlException or ArgumentException or InvalidCastException)
        {
            throw new RecordReadException("Could not load the catalogue. Check MySQL settings, SELECT permission and stored catalogue data.");
        }
    }

    // Add checks all people; Edit excludes only the saved person's own identity.
    // This is an early usability check, not a lock or a substitute for UNIQUE.
    // Database collation determines equality after the shared whitespace trimming.
    public bool EmailExists(string email, int? excludeId = null)
    {
        // Normalization matches Person.UpdateContact; SQL retains Email collation.
        string normalised = DomainValidation.Email(email);
        try
        {
            using var connection = new MySqlConnection(connectionString());
            connection.Open();
            using var command = CreateEmailCommand(connection, normalised, excludeId);
            return Convert.ToInt32(command.ExecuteScalar()) != 0;
        }
        catch (MySqlException)
        {
            throw new RecordReadException("Could not check email uniqueness. Check MySQL settings and SELECT permission; saving was not attempted.");
        }
    }

    // EXISTS returns one scalar without retrieving other people's contact details.
    // Exclusion is by identity, so another record with the same email still conflicts.
    // Command construction is exposed internally for parameter checks without a server.
    internal static MySqlCommand CreateEmailCommand(MySqlConnection connection, string email, int? excludeId)
    {
        const string sql = "SELECT EXISTS(SELECT 1 FROM People WHERE Email = @Email AND (@ExcludeId IS NULL OR PersonID <> @ExcludeId));";
        var command = new MySqlCommand(sql, connection);
        command.Parameters.Add("@Email", MySqlDbType.VarChar, 254).Value = email;
        command.Parameters.Add("@ExcludeId", MySqlDbType.Int32).Value = excludeId.HasValue ? excludeId.Value : DBNull.Value;
        return command;
    }

    // A person spans the parent, one subtype and possibly several link rows.
    // Every row must succeed in one transaction before an ID is returned as saved.
    // The unsaved candidate itself keeps ID zero; callers use the returned ID.
    public int Insert(Person person)
    {
        ArgumentNullException.ThrowIfNull(person);
        if (person.PersonId != 0 || person is not (Performer or Crew or Vendor))
            throw new ArgumentException("Insert accepts only a new Performer, Crew or Vendor with ID zero.");

        // These flags identify which operation failed without exposing driver text.
        // A duplicate on a link is not incorrectly labelled as a duplicate email.
        bool insertingParent = false;
        bool commitStarted = false;
        try
        {
            using var connection = new MySqlConnection(connectionString());
            connection.Open();
            using var transaction = connection.BeginTransaction();
            // No DDL, INSERT IGNORE, REPLACE or independent autocommit statements.
            // If we leave before Commit, disposing the transaction rolls it back.
            using var parent = CreateParentCommand(connection, transaction, person);
            insertingParent = true;
            RequireOneRow(parent.ExecuteNonQuery());
            insertingParent = false;
            // LastInsertedId belongs to this INSERT, not MAX(PersonID) across users.
            // checked prevents an oversized database identity from wrapping to an int.
            // This failure is before Commit, so it cannot leave a half-saved person.
            int id = checked((int)parent.LastInsertedId);
            if (id <= 0) throw new RecordWriteException("MySQL did not return a valid PersonID. Saving was aborted.");

            // Reuse the generated parent key for subtype and link foreign keys.
            // Never create another parent identity for each selected catalogue item.
            using var details = CreateDetailsCommand(connection, transaction, person, id);
            RequireOneRow(details.ExecuteNonQuery());
            // Crew has no catalogue associations and skips both link branches.
            // Performer and Vendor link counts come from their validated collections.
            if (person is Performer performer)
                foreach (Genre genre in performer.Genres)
                {
                    using var link = CreateLinkCommand(connection, transaction, true, id, genre.GenreId);
                    RequireOneRow(link.ExecuteNonQuery());
                }
            if (person is Vendor vendor)
                foreach (ProductCategory category in vendor.Categories)
                {
                    using var link = CreateLinkCommand(connection, transaction, false, id, category.CategoryId);
                    RequireOneRow(link.ExecuteNonQuery());
                }

            // The UI may print success only after the server acknowledges Commit.
            // Do not retry automatically if the connection disappears at this point.
            commitStarted = true;
            transaction.Commit();
            return id;
        }
        catch (MySqlException error)
        {
            throw TranslateWriteError(error.Number, insertingParent, commitStarted);
        }
        catch (OverflowException)
        {
            throw new RecordWriteException("Generated PersonID exceeds the application's supported range. Saving was aborted.");
        }
    }

    internal static RecordWriteException TranslateWriteError(int number, bool insertingParent, bool commitStarted)
    {
        // Network loss during Commit cannot prove whether the server saved it.
        if (commitStarted)
            return new RecordWriteException("Save outcome is not confirmed. Use View all to check this email before trying again.");
        // Classify a known MySQL error number rather than matching localized text.
        // The parent insert omits its ID, leaving email as its user-controlled unique key.
        if (number == 1062 && insertingParent) return new DuplicateEmailException();
        if (number is 1142 or 1143)
            return new RecordWriteException("INSERT permission is missing. No save was committed. Ask for INSERT on the six record/link tables, not ALL PRIVILEGES.");
        if (number == 1452)
            return new RecordWriteException("A selected catalogue item no longer exists. No save was committed. Start Add again to reload the catalogue.");
        return new RecordWriteException("Could not save the record. No save was committed. Check MySQL connection and permissions before trying again.");
    }

    // A write that affects no row is not accepted as partial success.
    // Throwing before Commit causes the surrounding transaction to be disposed.
    private static void RequireOneRow(int count)
    {
        if (count != 1) throw new RecordWriteException("Unexpected number of inserted rows. Saving was aborted.");
    }

    // PersonID is intentionally absent: AUTO_INCREMENT owns identity allocation.
    // SQL parameters preserve quotes and other input characters as literal data.
    internal static MySqlCommand CreateParentCommand(MySqlConnection connection, MySqlTransaction? transaction, Person person)
    {
        const string sql = "INSERT INTO People (Name, Telephone, Email, Role) VALUES (@Name, @Telephone, @Email, @Role);";
        var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Name", MySqlDbType.VarChar, 150).Value = person.Name;
        command.Parameters.Add("@Telephone", MySqlDbType.VarChar, 30).Value = person.Telephone;
        command.Parameters.Add("@Email", MySqlDbType.VarChar, 254).Value = person.Email;
        command.Parameters.Add("@Role", MySqlDbType.VarChar, 9).Value = person.Role.ToString();
        return command;
    }

    internal static MySqlCommand CreateDetailsCommand(MySqlConnection connection, MySqlTransaction? transaction, Person person, int id)
    {
        var command = new MySqlCommand { Connection = connection, Transaction = transaction };
        command.Parameters.Add("@PersonID", MySqlDbType.Int32).Value = id;
        // Each concrete type has fixed SQL; names/values never become SQL syntax.
        switch (person)
        {
            case Performer p:
                command.CommandText = "INSERT INTO Performers (PersonID, Fee) VALUES (@PersonID, @Fee);";
                AddMoney(command, "@Fee", p.Fee);
                break;
            case Crew c:
                command.CommandText = "INSERT INTO Crew (PersonID, HourlyRate, EmploymentType, WeeklyHours) VALUES (@PersonID, @Rate, @Employment, @Hours);";
                AddMoney(command, "@Rate", c.HourlyRate);
                command.Parameters.Add("@Employment", MySqlDbType.VarChar, 8).Value = c.EmploymentType.ToString();
                command.Parameters.Add("@Hours", MySqlDbType.Int32).Value = c.WeeklyHours;
                break;
            case Vendor v:
                command.CommandText = "INSERT INTO Vendors (PersonID, BusinessName) VALUES (@PersonID, @Business);";
                command.Parameters.Add("@Business", MySqlDbType.VarChar, 200).Value = v.BusinessName;
                break;
            default:
                // This command has not been returned to a using scope yet.
                // Dispose it here when an unsupported concrete type aborts construction.
                command.Dispose();
                throw new ArgumentException("Unsupported person type.");
        }
        return command;
    }

    // Match the schema's DECIMAL(10,2) instead of converting money to float.
    // The domain guard has already rejected values needing silent rounding.
    private static void AddMoney(MySqlCommand command, string name, decimal amount)
    {
        var parameter = command.Parameters.Add(name, MySqlDbType.Decimal);
        parameter.Precision = 10;
        parameter.Scale = 2;
        parameter.Value = amount;
    }

    // Only association rows are inserted; existing catalogue entries are reused.
    // The boolean chooses between two fixed statements, not arbitrary table names.
    internal static MySqlCommand CreateLinkCommand(MySqlConnection connection, MySqlTransaction? transaction, bool genre, int personId, int itemId)
    {
        string sql = genre
            ? "INSERT INTO PerformerGenres (PersonID, GenreID) VALUES (@PersonID, @ItemID);"
            : "INSERT INTO VendorCategories (PersonID, CategoryID) VALUES (@PersonID, @ItemID);";
        var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.Add("@PersonID", MySqlDbType.Int32).Value = personId;
        command.Parameters.Add("@ItemID", MySqlDbType.Int32).Value = itemId;
        return command;
    }
}
// END AI-GENERATED CODE QUOTATION "
