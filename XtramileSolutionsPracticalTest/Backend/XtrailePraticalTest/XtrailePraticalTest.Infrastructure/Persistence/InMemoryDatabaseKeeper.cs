using Microsoft.Data.Sqlite;

namespace XtrailePraticalTest.Infrastructure.Persistence;

public sealed class InMemoryDatabaseKeeper : IDisposable {

    private readonly SqliteConnection _connection;

    public InMemoryDatabaseKeeper(string connectionString) {
        _connection = new SqliteConnection(connectionString);
        _connection.Open();
    }

    public void Dispose() => _connection.Dispose();
}
