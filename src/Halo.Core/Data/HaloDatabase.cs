namespace Halo.Core.Data;

/// <summary>
/// The application's handle to its one SQLite database (PRD 6, 8). Construct it
/// with no argument for the real <c>halo.db</c> in the Halo data directory, call
/// <see cref="Initialize"/> once at startup to create or migrate the schema,
/// then hand <see cref="Factory"/> to the repositories.
/// </summary>
public sealed class HaloDatabase
{
    /// <summary>Default database file name inside the Halo data directory.</summary>
    public const string FileName = "halo.db";

    /// <summary>
    /// Creates a handle for the database at <paramref name="databasePath"/>, or
    /// the standard <c>halo.db</c> in the Halo data directory when null.
    /// </summary>
    public HaloDatabase(string? databasePath = null)
    {
        Factory = new SqliteConnectionFactory(databasePath ?? AppPaths.GetFilePath(FileName));
    }

    /// <summary>The connection factory for this database.</summary>
    public SqliteConnectionFactory Factory { get; }

    /// <summary>
    /// Creates the database (if new) and applies any pending migrations. Safe to
    /// call on every launch; it is a no-op once the schema is current. Returns
    /// the resulting schema version.
    /// </summary>
    public int Initialize() => new DatabaseMigrator(Factory).Migrate();
}
