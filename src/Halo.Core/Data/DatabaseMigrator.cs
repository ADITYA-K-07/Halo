using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Halo.Core.Data;

/// <summary>
/// Brings the database schema up to date by applying ordered migrations whose
/// version is newer than what has already run. Applied versions are recorded in
/// a <c>schema_version</c> table, so running the migrator again on an
/// up-to-date database is a no-op (PRD 6, 8).
///
/// Migrations are append-only: never edit a shipped script; add the next one
/// with a higher version number.
/// </summary>
public sealed class DatabaseMigrator
{
    private sealed record Migration(int Version, string Sql);

    private static readonly IReadOnlyList<Migration> Migrations = new[]
    {
        new Migration(1, InitialSchemaSql),
    };

    private readonly SqliteConnectionFactory _factory;

    public DatabaseMigrator(SqliteConnectionFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _factory = factory;
    }

    /// <summary>The highest migration version this build knows about.</summary>
    public static int LatestVersion => Migrations.Max(m => m.Version);

    /// <summary>
    /// Applies any pending migrations and returns the resulting schema version.
    /// Each migration runs in its own transaction, so a failure leaves the
    /// database at the last fully applied version.
    /// </summary>
    public int Migrate()
    {
        using var connection = _factory.Open();

        EnsureSchemaVersionTable(connection);
        int current = GetSchemaVersion(connection);

        foreach (Migration migration in Migrations.Where(m => m.Version > current).OrderBy(m => m.Version))
        {
            using SqliteTransaction tx = connection.BeginTransaction();

            using (SqliteCommand cmd = connection.CreateCommand())
            {
                cmd.Transaction = tx;
                cmd.CommandText = migration.Sql;
                cmd.ExecuteNonQuery();
            }

            using (SqliteCommand stamp = connection.CreateCommand())
            {
                stamp.Transaction = tx;
                stamp.CommandText = "INSERT INTO schema_version (version, applied_at) VALUES ($v, $t);";
                stamp.Parameters.AddWithValue("$v", migration.Version);
                stamp.Parameters.AddWithValue("$t", DbTime.ToText(DateTime.UtcNow));
                stamp.ExecuteNonQuery();
            }

            tx.Commit();
        }

        return GetSchemaVersion(connection);
    }

    private static void EnsureSchemaVersionTable(SqliteConnection connection)
    {
        using SqliteCommand cmd = connection.CreateCommand();
        cmd.CommandText =
            "CREATE TABLE IF NOT EXISTS schema_version (" +
            "  version INTEGER PRIMARY KEY," +
            "  applied_at TEXT NOT NULL" +
            ");";
        cmd.ExecuteNonQuery();
    }

    private static int GetSchemaVersion(SqliteConnection connection)
    {
        using SqliteCommand cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT COALESCE(MAX(version), 0) FROM schema_version;";
        object? result = cmd.ExecuteScalar();
        return Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }

    // Migration 1: the full PRD section 8 schema.
    private const string InitialSchemaSql = """
        CREATE TABLE tasks (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            text        TEXT    NOT NULL,
            position    INTEGER NOT NULL,
            created_at  TEXT    NOT NULL,
            done_at     TEXT
        );
        CREATE INDEX ix_tasks_position ON tasks (position);
        CREATE INDEX ix_tasks_done_at  ON tasks (done_at);

        CREATE TABLE focus_sessions (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            task_id     INTEGER,
            started_at  TEXT    NOT NULL,
            seconds     INTEGER NOT NULL,
            completed   INTEGER NOT NULL,
            FOREIGN KEY (task_id) REFERENCES tasks (id) ON DELETE SET NULL
        );
        CREATE INDEX ix_focus_sessions_started_at ON focus_sessions (started_at);
        CREATE INDEX ix_focus_sessions_task_id    ON focus_sessions (task_id);

        CREATE TABLE usage_daily (
            day      TEXT    NOT NULL,
            app      TEXT    NOT NULL,
            seconds  INTEGER NOT NULL,
            PRIMARY KEY (day, app)
        );
        CREATE INDEX ix_usage_daily_day ON usage_daily (day);

        CREATE TABLE pinned_clips (
            id          INTEGER PRIMARY KEY AUTOINCREMENT,
            kind        TEXT    NOT NULL,
            content     TEXT    NOT NULL,
            created_at  TEXT    NOT NULL
        );
        """;
}
