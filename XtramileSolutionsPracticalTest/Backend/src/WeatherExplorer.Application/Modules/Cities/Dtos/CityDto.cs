namespace WeatherExplorer.Api.Application.Modules.Cities.Dtos;

/// <summary>City as returned by <c>GET /api/countries/{countryCode}/cities</c>, e.g. <c>{"name":"Bogor","countryCode":"ID"}</c>.</summary>
/// <param name="Name">City display name.</param>
/// <param name="CountryCode">Uppercase ISO alpha-2 code of the owning country.</param>
public sealed record CityDto(string Name, string CountryCode);
