using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace WeatherExplorer.IntegrationTests.Infrastructure;

/// <summary>Shared assertions for RFC 9457 ProblemDetails responses.</summary>
internal static class ProblemAssert
{
    /// <summary>
    /// Asserts status, <c>application/problem+json</c>, matching <c>status</c> field and a <c>traceId</c>,
    /// and that no stack trace or exception type leaked. Returns the parsed body for further checks.
    /// </summary>
    public static async Task<JsonElement> IsProblemAsync(HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var raw = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain("   at ", raw, StringComparison.Ordinal);       // stack frame
        Assert.DoesNotContain("Exception", raw, StringComparison.Ordinal);    // exception type names

        var body = JsonElement.Parse(raw);
        Assert.Equal((int)expectedStatus, body.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("traceId").GetString()));
        return body;
    }

    /// <summary>Asserts a 400 validation problem whose <c>errors</c> dictionary contains exactly the given field keys.</summary>
    public static async Task<JsonElement> IsValidationProblemAsync(HttpResponseMessage response, params string[] expectedFields)
    {
        var body = await IsProblemAsync(response, HttpStatusCode.BadRequest);
        var fields = body.GetProperty("errors").EnumerateObject().Select(p => p.Name).Order().ToArray();
        Assert.Equal(expectedFields.Order().ToArray(), fields);
        return body;
    }

    /// <summary>Reads a JSON success body.</summary>
    public static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
}
