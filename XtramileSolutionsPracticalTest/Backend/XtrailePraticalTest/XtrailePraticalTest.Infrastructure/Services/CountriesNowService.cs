using System.Net.Http.Json;
using System.Text.Json;

namespace XtrailePraticalTest.Infrastructure.Services;

public sealed record CountriesNowCountry(string Iso3, string Name, IReadOnlyList<string> Cities);

public sealed class CountriesNowService(HttpClient httpClient) {

    private const string CountriesPath = "api/v0.1/countries";

    public async Task<IReadOnlyList<CountriesNowCountry>> GetCountriesAsync(CancellationToken cancellationToken) {
        CountriesNowResponse? payload;
        try {
            payload = await httpClient.GetFromJsonAsync<CountriesNowResponse>(CountriesPath, JsonSerializerOptions.Web, cancellationToken);
        }
        catch (JsonException ex) {
            throw new HttpRequestException(HttpRequestError.InvalidResponse, "Country provider returned malformed JSON.", ex);
        }

        if (payload is not { Error: false, Data: { Count: > 0 } data }) {
            throw new HttpRequestException(HttpRequestError.InvalidResponse, "Country provider returned an error flag or an empty payload.");
        }

        var countries = new List<CountriesNowCountry>();
        foreach (var item in data) {
            if (string.IsNullOrWhiteSpace(item.Iso3) || string.IsNullOrWhiteSpace(item.Country)) {
                continue;
            }

            var cities = (item.Cities ?? [])
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!.Trim())
                .ToList();

            countries.Add(new CountriesNowCountry(item.Iso3.Trim().ToUpperInvariant(), item.Country.Trim(), cities));
        }

        return countries;
    }

    private sealed record CountriesNowResponse(bool Error, string? Msg, IReadOnlyList<CountriesNowItem>? Data);

    private sealed record CountriesNowItem(string? Iso3, string? Country, IReadOnlyList<string?>? Cities);
}
