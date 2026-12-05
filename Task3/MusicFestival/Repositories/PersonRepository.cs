// AI attribution: OpenAI ChatGPT, 19-20 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using System.Data;
using MusicFestival.Models;
using MySqlConnector;

namespace MusicFestival.Repositories;

// This partial file contains reads; Add and Change share the same class instance.
// Connections are short-lived per operation, not held while a menu waits for input.
// Entity construction remains separate from driver-specific row extraction.
public sealed partial class PersonRepository : IPersonRepository
{
    private readonly Func<string> connectionString;

    // Store the settings supplier, not an already-open connection.
    // Constructing the application's menu therefore does not require database access.
    public PersonRepository(Func<string> connectionString)
    {
        ArgumentNullException.ThrowIfNull(connectionString);
        this.connectionString = connectionString;
    }

    // No role filter means all supported roles, not a missing menu selection.
    // Both list entry points use the same snapshot and materialization rules.
    public IReadOnlyList<Person> GetAll() => ReadRecords(null);

    // Validate before requesting credentials. An empty search is not View all.
    // LOCATE treats %, _ and quotes as literal text; parameters keep SQL fixed.
    public IReadOnlyList<Person> Search(string term) =>
        ReadRecords(null, search: DomainValidation.RequiredText(term, 254, nameof(term)));

    public IReadOnlyList<Person> GetByRole(Role role)
    {
        // Invalid enum values must fail before credentials or a connection are used.
        if (!Enum.IsDefined(role))
            throw new ArgumentOutOfRangeException(nameof(role), "Choose Performer, Crew or Vendor.");
        return ReadRecords(role);
    }

    // A positive ID can still be absent; the caller receives null in that case.
    // SingleOrDefault also refuses an unexpected duplicate identity result.
    public Person? GetById(int personId)
    {
        if (personId <= 0) throw new ArgumentOutOfRangeException(nameof(personId));
        return ReadRecords(null, personId).SingleOrDefault();
    }

    private IReadOnlyList<Person> ReadRecords(Role? role, int? personId = null, string? search = null)
    {
        try
        {
            // Credentials are requested only for a data action, not on menu exit.
            // using closes readers, transaction and connection even after errors.
            using var connection = new MySqlConnection(connectionString());
            connection.Open();
            // Snapshot isolation keeps contact, subtype and link reads consistent
            // if another transaction commits while these SELECTs are running.
            using var transaction = connection.BeginTransaction(IsolationLevel.RepeatableRead, isReadOnly: true);

            // Three SELECTs share one InnoDB snapshot. We avoid both one query per
            // person and the row multiplication caused by joining both link tables.
            IReadOnlyList<Person> people = ReadSnapshot(connection, transaction, role, personId, search);
            transaction.Commit(); // Ends the read-only snapshot; no records are written.
            return people;
        }
        catch (MySqlException)
        {
            // Driver exceptions can contain usernames/server details: do not print them.
            throw new RecordReadException("Could not read MySQL. Check the server, host/port, application account, TLS and SELECT permissions for comp1551_festival.");
        }
        catch (Exception error) when (error is ArgumentException or InvalidCastException or OverflowException)
        {
            throw new RecordReadException("Database settings or stored field types are invalid. Check configuration and schema; no records were displayed.");
        }
    }

    // Shared mapping for lists, ID lookup and a locked write-time snapshot.
    // The caller owns the transaction, so this method never commits independently.
    private static IReadOnlyList<Person> ReadSnapshot(MySqlConnection connection,
        MySqlTransaction transaction, Role? role, int? personId, string? search = null)
    {
        // Apply the identical person filter to all three reads in this snapshot.
        // This retains complete genres/categories without importing unrelated links.
        List<StoredPersonRow> rows = ReadPeople(connection, transaction, role, personId, search);
        Dictionary<int, List<Genre>> genres = ReadGenres(connection, transaction, role, personId, search);
        Dictionary<int, List<ProductCategory>> categories = ReadCategories(connection, transaction, role, personId, search);
        List<Person> people = new();
        foreach (StoredPersonRow row in rows)
        {
            // Lookup by PersonID attaches each set of links to the correct person.
            // Missing links stay empty so role validation can reject incomplete data.
            IReadOnlyList<Genre> selectedGenres = genres.TryGetValue(row.Id, out var g) ? g : Array.Empty<Genre>();
            IReadOnlyList<ProductCategory> selectedCategories = categories.TryGetValue(row.Id, out var c) ? c : Array.Empty<ProductCategory>();
            // Mapping may throw if the row or links violate the domain contract.
            // No partially assembled collection escapes to the controller on failure.
            people.Add(PersonMaterializer.Create(row, selectedGenres, selectedCategories));
        }

        // A dangling link must not silently disappear from the listing.
        HashSet<int> ids = rows.Select(row => row.Id).ToHashSet();
        if (genres.Keys.Any(id => !ids.Contains(id)) || categories.Keys.Any(id => !ids.Contains(id)))
            throw new RecordReadException(PersonMaterializer.InvalidData);

        // This wrapper protects collection membership; it is not a live database view.
        // A later listing performs new reads instead of reusing this snapshot.
        return people.AsReadOnly();
    }

    private static List<StoredPersonRow> ReadPeople(MySqlConnection connection, MySqlTransaction transaction, Role? role, int? personId, string? search)
    {
        // LEFT JOIN preserves a parent even when its required subtype is missing.
        // An INNER JOIN would hide that corruption instead of letting mapping fail.
        // Bind the role as a parameter: it is data, never executable SQL text.
        // Column order below matches the reader ordinals in StoredPersonRow construction.
        const string sql = """
            SELECT p.PersonID, p.Name, p.Telephone, p.Email, p.Role,
                   f.PersonID, f.Fee, c.PersonID, c.HourlyRate,
                   c.EmploymentType, c.WeeklyHours, v.PersonID, v.BusinessName
            FROM People p
            LEFT JOIN Performers f ON f.PersonID = p.PersonID
            LEFT JOIN Crew c ON c.PersonID = p.PersonID
            LEFT JOIN Vendors v ON v.PersonID = p.PersonID
            WHERE (@Role IS NULL OR p.Role = @Role)
              AND (@PersonID IS NULL OR p.PersonID = @PersonID)
              AND (@Search IS NULL OR LOCATE(@Search, p.Name COLLATE utf8mb4_0900_as_ci) > 0 OR LOCATE(@Search, p.Email) > 0)
            ORDER BY p.PersonID;
            """;
        using var command = CreateReadCommand(sql, connection, transaction, role, personId, search);
        // Consume and dispose this reader before issuing the next query on the
        // same connection; callers receive detached row values, not a live reader.
        using var reader = command.ExecuteReader();
        List<StoredPersonRow> rows = new();
        while (reader.Read())
        {
            rows.Add(new StoredPersonRow(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4), NullableInt(reader, 5), NullableDecimal(reader, 6),
                NullableInt(reader, 7), NullableDecimal(reader, 8), NullableText(reader, 9),
                NullableInt(reader, 10), NullableInt(reader, 11), NullableText(reader, 12)));
        }
        return rows;
    }

    // One row represents one person-to-genre association, not another performer.
    // Grouping these rows avoids duplicating a person in the final listing.
    private static Dictionary<int, List<Genre>> ReadGenres(MySqlConnection connection, MySqlTransaction transaction, Role? role, int? personId, string? search)
    {
        const string sql = """
            SELECT pg.PersonID, g.GenreID, g.Name
            FROM PerformerGenres pg LEFT JOIN Genres g ON g.GenreID = pg.GenreID
            LEFT JOIN People p ON p.PersonID = pg.PersonID
            WHERE (@Role IS NULL OR p.Role = @Role)
              AND (@PersonID IS NULL OR pg.PersonID = @PersonID)
              AND (@Search IS NULL OR LOCATE(@Search, p.Name COLLATE utf8mb4_0900_as_ci) > 0 OR LOCATE(@Search, p.Email) > 0)
            ORDER BY pg.PersonID, pg.GenreID;
            """;
        using var command = CreateReadCommand(sql, connection, transaction, role, personId, search);
        using var reader = command.ExecuteReader();
        // Keys identify people; list entries identify their selected genres.
        // Keeping repeated link IDs here allows domain guards to detect them.
        Dictionary<int, List<Genre>> result = new();
        while (reader.Read())
        {
            if (reader.IsDBNull(1) || reader.IsDBNull(2)) throw new RecordReadException(PersonMaterializer.InvalidData);
            int id = reader.GetInt32(0);
            if (!result.ContainsKey(id)) result[id] = new List<Genre>();
            result[id].Add(new Genre(reader.GetInt32(1), reader.GetString(2)));
        }
        return result;
    }

    // The category catalogue is shared; these rows describe each vendor's choices.
    // LEFT JOIN leaves a missing catalogue item visible as NULL for rejection.
    private static Dictionary<int, List<ProductCategory>> ReadCategories(MySqlConnection connection, MySqlTransaction transaction, Role? role, int? personId, string? search)
    {
        const string sql = """
            SELECT vc.PersonID, c.CategoryID, c.Name
            FROM VendorCategories vc LEFT JOIN ProductCategories c ON c.CategoryID = vc.CategoryID
            LEFT JOIN People p ON p.PersonID = vc.PersonID
            WHERE (@Role IS NULL OR p.Role = @Role)
              AND (@PersonID IS NULL OR vc.PersonID = @PersonID)
              AND (@Search IS NULL OR LOCATE(@Search, p.Name COLLATE utf8mb4_0900_as_ci) > 0 OR LOCATE(@Search, p.Email) > 0)
            ORDER BY vc.PersonID, vc.CategoryID;
            """;
        using var command = CreateReadCommand(sql, connection, transaction, role, personId, search);
        using var reader = command.ExecuteReader();
        // Do not collapse duplicate associations into a set during materialization.
        // Deduplication would hide invalid stored data from the model's count check.
        Dictionary<int, List<ProductCategory>> result = new();
        while (reader.Read())
        {
            if (reader.IsDBNull(1) || reader.IsDBNull(2)) throw new RecordReadException(PersonMaterializer.InvalidData);
            int id = reader.GetInt32(0);
            if (!result.ContainsKey(id)) result[id] = new List<ProductCategory>();
            result[id].Add(new ProductCategory(reader.GetInt32(1), reader.GetString(2)));
        }
        return result;
    }

    // Share parameter binding across all three SELECTs. null means View all;
    // a defined enum becomes its stored SQL name (not the menu number).
    internal static MySqlCommand CreateReadCommand(string sql, MySqlConnection connection,
        MySqlTransaction? transaction, Role? role, int? personId = null, string? search = null)
    {
        // All filters are bound even when absent, keeping SQL structure fixed.
        // Explicit types distinguish a SQL NULL from an omitted parameter.
        var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Role", MySqlDbType.VarChar, 9).Value =
            role.HasValue ? role.Value.ToString() : DBNull.Value;
        command.Parameters.Add("@PersonID", MySqlDbType.Int32).Value = personId.HasValue ? personId.Value : DBNull.Value;
        // NULL leaves legacy reads unchanged. Search ignores case but preserves accents.
        // Name's query-only collation matches Email; the stored schema is untouched.
        command.Parameters.Add("@Search", MySqlDbType.VarChar, 254).Value = (object?)search ?? DBNull.Value;
        return command;
    }

    // DBNull from an outer join means the subtype is absent, not numeric zero.
    private static int? NullableInt(MySqlDataReader reader, int index) => reader.IsDBNull(index) ? null : reader.GetInt32(index);
    private static decimal? NullableDecimal(MySqlDataReader reader, int index) => reader.IsDBNull(index) ? null : reader.GetDecimal(index);
    private static string? NullableText(MySqlDataReader reader, int index) => reader.IsDBNull(index) ? null : reader.GetString(index);
}
// END AI-GENERATED CODE QUOTATION "
