using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using WeatherExplorer.Api.Application.Common.Exceptions;
using WeatherExplorer.Api.Infrastructure.Options;
using WeatherExplorer.Api.Infrastructure.Services;

namespace WeatherExplorer.UnitTests.Infrastructure;

/// <summary>
/// CountriesNow adapter against a fake HTTP handler: wire-format mapping, success-only caching and failure classification.
/// The JSON samples mirror the live contract verified manually on 2026-12-10.
/// </summary>
public sealed class CountriesNowCountryServiceTests : IDisposable
{
    private const string ValidPayload = """
        {"error":false,"msg":"countries and cities retrieved","data":[
          {"iso2":"ID","iso3":"IDN","country":"Indonesia","cities":["Bogor","Jakarta"]},
          {"iso2":"us","iso3":"USA","country":"United States","cities":["Boston"]},
          {"iso2":"MC","iso3":"MCO","country":"Monaco","cities":[]},
          {"iso2":"","iso3":"XXX","country":"No code","cities":["X"]}
        ]}
        """;

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    private CountriesNowCountryService CreateService(FakeHttpMessageHandler handler) => new(
        handler.CreateClient("https://countries.test/"),
        _cache,
        Microsoft.Extensions.Options.Options.Create(new CountriesOptions { BaseUrl = new Uri("https://countries.test/"), CacheDurationMinutes = 5 }),
        NullLogger<CountriesNowCountryService>.Instance);

    /// <summary>Countries are mapped from iso2/country; entries without a code are skipped; codes are upper-cased.</summary>
    [Fact]
    public async Task GetCountries_MapsPayload()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(ValidPayload);
        var service = CreateService(handler);

        // Act
        var countries = await service.GetCountriesAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(["ID:Indonesia", "US:United States", "MC:Monaco"], countries.Select(c => $"{c.Code}:{c.Name}"));
        Assert.Equal("https://countries.test/api/v0.1/countries", handler.Requests.Single().RequestUri!.ToString());
    }

    /// <summary>Cities come from the same snapshot; unknown countries yield null and empty city lists stay empty.</summary>
    [Fact]
    public async Task GetCities_KnownUnknownAndEmpty()
    {
        // Arrange
        var service = CreateService(FakeHttpMessageHandler.Json(ValidPayload));
        var ct = TestContext.Current.CancellationToken;

        // Act + Assert
        Assert.Equal(["Bogor", "Jakarta"], await service.GetCitiesAsync("ID", ct));
        Assert.Equal(["Boston"], await service.GetCitiesAsync("US", ct));
        Assert.Empty((await service.GetCitiesAsync("MC", ct))!);
        Assert.Null(await service.GetCitiesAsync("ZZ", ct));
    }

    /// <summary>One provider request serves every subsequent country and city lookup until the cache expires.</summary>
    [Fact]
    public async Task SuccessfulSnapshot_IsCached()
    {
        // Arrange
        var handler = FakeHttpMessageHandler.Json(ValidPayload);
        var service = CreateService(handler);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await service.GetCountriesAsync(ct);
        await service.GetCitiesAsync("ID", ct);
        await service.GetCountriesAsync(ct);

        // Assert
        Assert.Single(handler.Requests);
    }

    /// <summary>A failure is not cached: the next call goes back to the provider and can succeed.</summary>
    [Fact]
    public async Task Failure_IsNotCached()
    {
        // Arrange
        var calls = 0;
        var handler = new FakeHttpMessageHandler((_, _) => Task.FromResult(++calls == 1
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(ValidPayload, System.Text.Encoding.UTF8, "application/json") }));
        var service = CreateService(handler);
        var ct = TestContext.Current.CancellationToken;

        // Act
        await Assert.ThrowsAsync<UpstreamServiceException>(() => service.GetCountriesAsync(ct));
        var countries = await service.GetCountriesAsync(ct);

        // Assert
        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal(3, countries.Count);
    }

    /// <summary>Each failure mode maps to the expected classification (→ 502/503/504).</summary>
    [Theory]
    [MemberData(nameof(FailureCases))]
    public async Task Failures_AreClassified(Func<FakeHttpMessageHandler> handlerFactory, UpstreamFailureKind expectedKind)
    {
        // Arrange
        var service = CreateService(handlerFactory());

        // Act
        var exception = await Assert.ThrowsAsync<UpstreamServiceException>(() => service.GetCountriesAsync(TestContext.Current.CancellationToken));

        // Assert
        Assert.Equal(expectedKind, exception.Kind);
        Assert.DoesNotContain("countries.test", exception.Message, StringComparison.Ordinal); // no internal URLs leak
    }

    /// <summary>Failure scenarios: HTTP errors, provider error flag, malformed JSON, transport failure and timeouts.</summary>
    public static TheoryData<Func<FakeHttpMessageHandler>, UpstreamFailureKind> FailureCases => new()
    {
        { () => FakeHttpMessageHandler.Json("{}", HttpStatusCode.InternalServerError), UpstreamFailureKind.Unavailable },
        { () => FakeHttpMessageHandler.Json("{}", HttpStatusCode.TooManyRequests), UpstreamFailureKind.Unavailable },
        { () => FakeHttpMessageHandler.Json("""{"error":true,"msg":"you seem to be lost"}"""), UpstreamFailureKind.InvalidResponse },
        { () => FakeHttpMessageHandler.Json("""{"error":false,"data":[]}"""), UpstreamFailureKind.InvalidResponse },
        { () => FakeHttpMessageHandler.Json("<html>not json</html>"), UpstreamFailureKind.InvalidResponse },
        { () => FakeHttpMessageHandler.Throws(new HttpRequestException("connection refused")), UpstreamFailureKind.Unavailable },
        { () => FakeHttpMessageHandler.Throws(new TaskCanceledException("timeout", new TimeoutException())), UpstreamFailureKind.Timeout },
        { () => FakeHttpMessageHandler.Throws(new Polly.Timeout.TimeoutRejectedException()), UpstreamFailureKind.Timeout },
    };

    /// <summary>Caller cancellation is propagated as cancellation, not misreported as a provider timeout.</summary>
    [Fact]
    public async Task CallerCancellation_PropagatesAsCancellation()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var service = CreateService(new FakeHttpMessageHandler((_, token) => Task.FromCanceled<HttpResponseMessage>(token)));

        // Act + Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetCountriesAsync(cts.Token));
    }

    /// <inheritdoc />
    public void Dispose() => _cache.Dispose();
}
