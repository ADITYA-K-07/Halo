using Microsoft.Data.Sqlite;

namespace Halo.Core.Data;

/// <summary>
/// Opens connections to Halo's one SQLite database (PRD 6, 8). Every open
/// connection has foreign keys enforced and WAL journalling enabled, and a busy
/// timeout so brief writer contention retries instead of failing.
/// </summary>
public sealed class SqliteConnectionFactory
{
    private readonly string _connectionString;

    /// <summary>Full path of the database file this factory opens.</summary>
    public string DatabasePath { get; }

    /// <summary>
    /// Creates a factory for the database at <paramref name="databasePath"/>. The
    /// file is created on first open if it does not exist.
    /// </summary>
    public SqliteConnectionFactory(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        DatabasePath = databasePath;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
        }.ToString();
    }

    /// <summary>
    /// Opens a new connection with Halo's standard pragmas applied. The caller
    /// owns the connection and must dispose it.
    /// </summary>
    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var pragma = connection.CreateCommand();
        pragma.CommandText =
            "PRAGMA foreign_keys = ON;" +
            "PRAGMA journal_mode = WAL;" +
            "PRAGMA busy_timeout = 5000;";
        pragma.ExecuteNonQuery();

        return connection;
    }
}
