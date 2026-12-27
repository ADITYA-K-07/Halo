using Halo.Core.Data;
using Microsoft.Data.Sqlite;

namespace Halo.Tests;

public sealed class DatabaseTests : IDisposable
{
    private readonly string _dir;
    private readonly string _dbPath;

    public DatabaseTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "halo-db-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _dbPath = Path.Combine(_dir, "halo.db");
    }

    public void Dispose()
    {
        // Release pooled connections so the file handles are closed before cleanup.
        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_dir, recursive: true);
        }
        catch
        {
            // Ignore cleanup failures.
        }
    }

    [Fact]
    public void FreshStart_CreatesAllTables()
    {
        var db = new HaloDatabase(_dbPath);
        db.Initialize();

        Assert.True(File.Exists(_dbPath));

        var tables = GetTableNames(db.Factory);
        Assert.Contains("tasks", tables);
        Assert.Contains("focus_sessions", tables);
        Assert.Contains("usage_daily", tables);
        Assert.Contains("pinned_clips", tables);
        Assert.Contains("schema_version", tables);
    }

    [Fact]
    public void Initialize_SetsSchemaToLatestVersion()
    {
        var db = new HaloDatabase(_dbPath);
        int version = db.Initialize();

        Assert.Equal(DatabaseMigrator.LatestVersion, version);
    }

    [Fact]
    public void Initialize_RunningAgain_IsANoOp()
    {
        var db = new HaloDatabase(_dbPath);
        int first = db.Initialize();

        // A second run on an up-to-date database must not throw, must not apply
        // anything again, and must leave the version unchanged.
        int second = new HaloDatabase(_dbPath).Initialize();

        Assert.Equal(first, second);
        Assert.Equal(1, CountSchemaVersionRows(db.Factory));
    }

    [Fact]
    public void Tables_HaveExpectedColumns()
    {
        var db = new HaloDatabase(_dbPath);
        db.Initialize();

        Assert.Equal(
            new[] { "id", "text", "position", "created_at", "done_at" },
            GetColumns(db.Factory, "tasks"));

        Assert.Equal(
            new[] { "id", "task_id", "started_at", "seconds", "completed" },
            GetColumns(db.Factory, "focus_sessions"));

        Assert.Equal(
            new[] { "day", "app", "seconds" },
            GetColumns(db.Factory, "usage_daily"));

        Assert.Equal(
            new[] { "id", "kind", "content", "created_at" },
            GetColumns(db.Factory, "pinned_clips"));
    }

    [Fact]
    public void UsageDaily_PrimaryKeyIsDayAndApp()
    {
        var db = new HaloDatabase(_dbPath);
        db.Initialize();

        using SqliteConnection c = db.Factory.Open();

        using (var insert = c.CreateCommand())
        {
            insert.CommandText = "INSERT INTO usage_daily (day, app, seconds) VALUES ('2026-01-01', 'chrome', 10);";
            insert.ExecuteNonQuery();
        }

        // Same (day, app) again must violate the primary key.
        using var dup = c.CreateCommand();
        dup.CommandText = "INSERT INTO usage_daily (day, app, seconds) VALUES ('2026-01-01', 'chrome', 20);";
        Assert.Throws<SqliteException>(() => dup.ExecuteNonQuery());
    }

    [Fact]
    public void ForeignKeys_AreEnabledOnEveryConnection()
    {
        var db = new HaloDatabase(_dbPath);
        db.Initialize();

        using SqliteConnection c = db.Factory.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys;";
        Assert.Equal(1L, (long)cmd.ExecuteScalar()!);
    }

    [Fact]
    public void DeletingTask_NullsFocusSessionTaskId()
    {
        var db = new HaloDatabase(_dbPath);
        db.Initialize();

        using SqliteConnection c = db.Factory.Open();

        Exec(c, "INSERT INTO tasks (id, text, position, created_at) VALUES (1, 'x', 0, '2026-01-01T00:00:00Z');");
        Exec(c, "INSERT INTO focus_sessions (task_id, started_at, seconds, completed) VALUES (1, '2026-01-01T00:00:00Z', 60, 1);");
        Exec(c, "DELETE FROM tasks WHERE id = 1;");

        using var q = c.CreateCommand();
        q.CommandText = "SELECT task_id FROM focus_sessions;";
        Assert.Equal(DBNull.Value, q.ExecuteScalar());
    }

    private static void Exec(SqliteConnection c, string sql)
    {
        using var cmd = c.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private static List<string> GetTableNames(SqliteConnectionFactory factory)
    {
        using SqliteConnection c = factory.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' ORDER BY name;";
        var names = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    private static List<string> GetColumns(SqliteConnectionFactory factory, string table)
    {
        using SqliteConnection c = factory.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = $"PRAGMA table_info({table});";
        var columns = new List<string>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            columns.Add(reader.GetString(reader.GetOrdinal("name")));
        }

        return columns;
    }

    private static int CountSchemaVersionRows(SqliteConnectionFactory factory)
    {
        using SqliteConnection c = factory.Open();
        using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM schema_version;";
        return (int)(long)cmd.ExecuteScalar()!;
    }
}
