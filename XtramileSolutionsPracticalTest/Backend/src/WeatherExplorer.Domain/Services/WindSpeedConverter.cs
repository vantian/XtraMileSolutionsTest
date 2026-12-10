namespace WeatherExplorer.Api.Domain.Services;

/// <summary>
/// Converts provider wind speed (miles per hour under imperial units) to kilometres per hour for the API response.
/// </summary>
public static class WindSpeedConverter
{
    /// <summary>Exact international definition: 1 mile = 1.609344 km.</summary>
    public const double KilometresPerMile = 1.609344;

    /// <summary>Converts mph to km/h.</summary>
    /// <param name="milesPerHour">Wind speed in mph.</param>
    /// <returns>Wind speed in km/h.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown for NaN, infinity or negative speeds.</exception>
    public static double MilesPerHourToKilometresPerHour(double milesPerHour)
    {
        if (!double.IsFinite(milesPerHour) || milesPerHour < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(milesPerHour), milesPerHour, "Wind speed must be a finite, non-negative value.");
        }

        return milesPerHour * KilometresPerMile;
    }
}
