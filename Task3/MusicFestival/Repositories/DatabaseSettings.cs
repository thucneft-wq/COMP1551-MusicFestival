// AI attribution: OpenAI ChatGPT, 19 October 2026. See ../LEARNING.txt.
// BEGIN AI-GENERATED CODE QUOTATION "
using MySqlConnector;

namespace MusicFestival.Repositories;

public static class DatabaseSettings
{
    // The launcher supplies credentials privately for this application's process.
    // This method reads them when needed and does not store a configuration file.
    public static string FromEnvironment()
    {
        return Build(Environment.GetEnvironmentVariable);
    }

    // Inject a settings reader for offline checks; never save credentials here.
    internal static string Build(Func<string, string?> read)
    {
        string? user = read("MUSICFESTIVAL_DB_USER");
        string? password = read("MUSICFESTIVAL_DB_PASSWORD");
        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrEmpty(password))
            throw new RecordReadException("Database credentials are missing. Start with Run-Local.ps1 and enter your application account locally.");

        // Defaults target the coursework instance, not MySQL's common default port.
        // An explicitly supplied invalid port is rejected rather than ignored.
        string portText = read("MUSICFESTIVAL_DB_PORT") ?? "3307";
        if (!uint.TryParse(portText, out uint port) || port is < 1 or > 65535)
            throw new RecordReadException("Database port must be a number from 1 to 65535.");

        // The builder safely escapes special characters in user/password values.
        // TLS is required; do not bypass authentication with public-key retrieval.
        var settings = new MySqlConnectionStringBuilder
        {
            Server = read("MUSICFESTIVAL_DB_HOST") ?? "127.0.0.1",
            Port = port,
            Database = read("MUSICFESTIVAL_DB_NAME") ?? "comp1551_festival",
            UserID = user,
            Password = password,
            SslMode = MySqlSslMode.Required,
            ConnectionTimeout = 5,
            DefaultCommandTimeout = 10,
            PersistSecurityInfo = false,
            AllowPublicKeyRetrieval = false
        };
        // Required TLS encrypts transport but is not the same as VerifyFull.
        // Never print this returned string: it still includes the supplied password.
        // Timeouts bound a connection/query wait, not the full interactive workflow.
        return settings.ConnectionString;
    }
}
// END AI-GENERATED CODE QUOTATION "
