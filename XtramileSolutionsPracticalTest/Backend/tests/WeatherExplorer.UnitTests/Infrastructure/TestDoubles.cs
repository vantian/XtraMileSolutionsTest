using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WeatherExplorer.Api.Infrastructure.Options;
using WeatherExplorer.Api.Infrastructure.Persistence;

namespace WeatherExplorer.UnitTests.Infrastructure;

/// <summary>
/// Programmable <see cref="HttpMessageHandler"/>: answers every request from a delegate and records what was sent.
/// Lets provider adapters run their real HTTP/JSON code with zero network access.
/// </summary>
/// <param name="responder">Produces the response (or throws) for each request.</param>
public sealed class FakeHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
    : HttpMessageHandler
{
    /// <summary>Requests received, in order.</summary>
    public List<HttpRequestMessage> Requests { get; } = [];

    /// <summary>Handler that always returns <paramref name="status"/> with a JSON body.</summary>
    public static FakeHttpMessageHandler Json(string json, HttpStatusCode status = HttpStatusCode.OK) =>
        new((_, _) => Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        }));

    /// <summary>Handler that always throws <paramref name="exception"/>, simulating transport failures and timeouts.</summary>
    public static FakeHttpMessageHandler Throws(Exception exception) => new((_, _) => Task.FromException<HttpResponseMessage>(exception));

    /// <summary>Creates an <see cref="HttpClient"/> over this handler with the given base address.</summary>
    public HttpClient CreateClient(string baseAddress) => new(this, disposeHandler: false) { BaseAddress = new Uri(baseAddress) };

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return responder(request, cancellationToken);
    }
}

/// <summary>
/// Isolated SQLite in-memory database for one test, built exactly like production: a uniquely named shared-cache
/// database kept alive by the real <see cref="SqliteKeeperConnection"/>, schema from the real model via EnsureCreated.
/// <see cref="NewContext"/> returns a <b>fresh</b> context each time so assertions read what was actually persisted,
/// not what a change tracker remembers.
/// </summary>
internal sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly SqliteKeeperConnection _keeper;
    private readonly DbContextOptions<WeatherExplorerDbContext> _options;

    private SqliteTestDatabase(string connectionString)
    {
        ConnectionString = connectionString;
        _keeper = new SqliteKeeperConnection(Microsoft.Extensions.Options.Options.Create(new DatabaseOptions { ConnectionString = connectionString }));
        _options = new DbContextOptionsBuilder<WeatherExplorerDbContext>().UseSqlite(connectionString).Options;
    }

    /// <summary>The unique shared-cache connection string of this database.</summary>
    public string ConnectionString { get; }

    /// <summary>Creates the database and schema.</summary>
    public static async Task<SqliteTestDatabase> CreateAsync(CancellationToken cancellationToken)
    {
        var database = new SqliteTestDatabase($"Data Source=test-{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
        await using var context = database.NewContext();
        await context.Database.EnsureCreatedAsync(cancellationToken);
        return database;
    }

    /// <summary>A new, independent context (its own connection and change tracker).</summary>
    public WeatherExplorerDbContext NewContext() => new(_options);

    /// <summary>Closes the keeper, which destroys the database.</summary>
    public ValueTask DisposeAsync()
    {
        _keeper.Dispose();
        return ValueTask.CompletedTask;
    }
}
