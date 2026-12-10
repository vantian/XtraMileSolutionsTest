using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using WeatherExplorer.Api.Infrastructure.Options;

namespace WeatherExplorer.Api.Infrastructure.Persistence;

/// <summary>
/// Keeps the in-memory SQLite database alive for the application's lifetime.
/// A shared-cache in-memory database is destroyed as soon as its <b>last</b> connection closes; scoped DbContexts open and
/// close connections per request, so without this keeper every request could start with an empty database.
/// Registered as a singleton: opened on first resolution (at startup by <see cref="DatabaseInitializer"/>) and disposed by
/// the DI container on shutdown, at which point all data is discarded. Data therefore does not survive a restart and is not
/// shared between replicas — run a single backend instance (PRD §5).
/// </summary>
public sealed class SqliteKeeperConnection : IDisposable
{
    private readonly SqliteConnection _connection;

    /// <summary>Opens the keeper connection immediately.</summary>
    /// <param name="options">Database options providing the shared connection string.</param>
    public SqliteKeeperConnection(IOptions<DatabaseOptions> options)
    {
        _connection = new SqliteConnection(options.Value.ConnectionString);
        _connection.Open();
    }

    /// <summary>Closes the keeper, which destroys the in-memory database once no other connection is open.</summary>
    public void Dispose() => _connection.Dispose();
}
