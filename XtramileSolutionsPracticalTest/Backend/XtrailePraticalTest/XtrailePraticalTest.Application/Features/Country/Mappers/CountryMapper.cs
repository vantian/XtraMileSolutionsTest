using XtrailePraticalTest.Application.Features.Country.DTOs;
using XtrailePraticalTest.Domain.Entities;
using CountryEntity = XtrailePraticalTest.Domain.Entities.Country;

namespace XtrailePraticalTest.Application.Features.Country.Mappers;

public static class CountryMapper {

    public static CountryDto ToDto(this CountryEntity country) => new(country.ThreeCode, country.Name);

    public static CityDto ToDto(this City city) => new(city.Id, city.Name);
}
