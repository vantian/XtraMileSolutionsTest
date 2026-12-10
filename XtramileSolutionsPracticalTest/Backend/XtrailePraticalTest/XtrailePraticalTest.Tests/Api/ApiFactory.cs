using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using XtrailePraticalTest.Application.Interfaces;
using XtrailePraticalTest.Infrastructure.Persistence.Seeders;
using XtrailePraticalTest.Infrastructure.Services;

namespace XtrailePraticalTest.Tests.Api;

public sealed class ApiFactory : WebApplicationFactory<Program> {

    private const string CountriesJson = """
        {
          "error": false,
          "msg": "ok",
          "data": [
            { "iso3": "IDN", "country": "Indonesia", "cities": ["Jakarta", "Bandung"] },
            { "iso3": "AUS", "country": "Australia", "cities": ["Sydney"] },
            { "iso3": "FRA", "country": "France", "cities": ["Paris"] }
          ]
        }
        """;

    private const string JakartaWeatherJson = """
        {
          "weather": [{ "main": "Clouds", "description": "broken clouds" }],
          "main": { "temp": 86.0, "pressure": 1009, "humidity": 70 },
          "visibility": 10000,
          "wind": { "speed": 6.9, "deg": 225 },
          "dt": 1765360800,
          "sys": { "country": "ID" },
          "name": "Jakarta"
        }
        """;

    private readonly string _databaseName = $"xtraile-tests-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder) {
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_databaseName};Mode=Memory;Cache=Shared");
        builder.UseSetting("OpenWeatherMap:ApiKey", "test-key");

        builder.ConfigureTestServices(services => {
            services.AddHttpClient<CountrySeeder>()
                .ConfigurePrimaryHttpMessageHandler(() => new StubHttpHandler(_ => Json(HttpStatusCode.OK, CountriesJson)));

            services.AddHttpClient<IWeatherService, OpenWeatherMapService>()
                .ConfigurePrimaryHttpMessageHandler(() => new StubHttpHandler(request =>
                    request.RequestUri!.Query.Contains("q=Jakarta")
                        ? Json(HttpStatusCode.OK, JakartaWeatherJson)
                        : Json(HttpStatusCode.NotFound, """{ "cod": "404" }""")));
        });
    }

    private static HttpResponseMessage Json(HttpStatusCode statusCode, string json) =>
        new(statusCode) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler {

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}
