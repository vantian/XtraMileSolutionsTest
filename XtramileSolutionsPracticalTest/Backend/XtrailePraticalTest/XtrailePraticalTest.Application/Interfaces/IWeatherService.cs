using XtrailePraticalTest.Application.Features.Weather.Models;

namespace XtrailePraticalTest.Application.Interfaces;

public interface IWeatherService {

    Task<WeatherObservation?> GetCurrentWeatherAsync(string cityName, CancellationToken cancellationToken);
}
