using Microsoft.Data.Sqlite;

namespace Halo.Core.Data;

/// <summary>
/// Shared base for the SQLite-backed repositories. It holds the connection
/// factory and clock and offers a couple of small command helpers so each
/// repository stays focused on its own SQL. Repositories open a connection per
/// unit of work and dispose it.
/// </summary>
public abstract class RepositoryBase
{
    protected RepositoryBase(SqliteConnectionFactory factory, Halo.Core.Time.IClock clock)
    {
        ArgumentNullException.ThrowIfNull(factory);
        ArgumentNullException.ThrowIfNull(clock);
        Factory = factory;
        Clock = clock;
    }

    protected SqliteConnectionFactory Factory { get; }

    protected Halo.Core.Time.IClock Clock { get; }

    /// <summary>Opens a connection with Halo's standard pragmas; caller disposes it.</summary>
    protected SqliteConnection Open() => Factory.Open();

    /// <summary>Runs an action with a freshly opened connection, disposing it afterwards.</summary>
    protected T WithConnection<T>(Func<SqliteConnection, T> work)
    {
        using SqliteConnection connection = Factory.Open();
        return work(connection);
    }

    /// <summary>Runs an action with a freshly opened connection, disposing it afterwards.</summary>
    protected void WithConnection(Action<SqliteConnection> work)
    {
        using SqliteConnection connection = Factory.Open();
        work(connection);
    }
}
