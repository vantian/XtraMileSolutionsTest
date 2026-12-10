namespace WeatherExplorer.Api.Application.Modules.Countries.Dtos;

/// <summary>Country as returned by <c>GET /api/countries</c>, e.g. <c>{"code":"ID","name":"Indonesia"}</c>.</summary>
/// <param name="Code">Uppercase ISO 3166-1 alpha-2 code.</param>
/// <param name="Name">Display name.</param>
public sealed record CountryDto(string Code, string Name);
