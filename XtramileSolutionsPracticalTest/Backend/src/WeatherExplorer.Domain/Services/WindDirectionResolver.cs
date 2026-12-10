namespace WeatherExplorer.Api.Domain.Services;

/// <summary>
/// Maps a meteorological wind bearing (degrees the wind blows <em>from</em>, clockwise from north)
/// to a 16-point compass label such as <c>NNE</c>, giving users a readable direction next to the raw degrees.
/// </summary>
public static class WindDirectionResolver
{
    /// <summary>Compass points in clockwise order starting at north; each covers a 22.5° sector.</summary>
    private static readonly string[] CompassPoints =
    [
        "N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE",
        "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW",
    ];

    private const double SectorDegrees = 360d / 16;

    /// <summary>
    /// Resolves the compass label. Bearings are first normalized into [0, 360) so values like -10° or 370° are accepted;
    /// each sector is centred on its point, so 11.25° is the first bearing labelled <c>NNE</c>.
    /// </summary>
    /// <param name="degrees">Wind bearing in degrees.</param>
    /// <returns>A 16-point compass label.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown for NaN or infinity.</exception>
    public static string ToCompassPoint(double degrees)
    {
        if (!double.IsFinite(degrees))
        {
            throw new ArgumentOutOfRangeException(nameof(degrees), degrees, "Wind direction must be a finite value.");
        }

        var normalized = ((degrees % 360d) + 360d) % 360d;
        var index = (int)Math.Floor((normalized + (SectorDegrees / 2)) / SectorDegrees) % CompassPoints.Length;
        return CompassPoints[index];
    }
}
