/**
 * Current weather as returned by `GET /api/weather/{cityName}?countryCode=XX`.
 * Conversions (°F→°C, mph→km/h, estimated dew point) are done by the backend domain; the UI only formats.
 */
export interface WeatherSnapshot {
  readonly cityName: string
  readonly countryCode: string
  readonly countryName: string
  /** ISO-8601 UTC timestamp of the observation. */
  readonly observedAtUtc: string
  readonly temperatureFahrenheit: number
  readonly temperatureCelsius: number
  readonly feelsLikeCelsius: number | null
  readonly windSpeedKmh: number
  readonly windDirectionDegrees: number | null
  /** 16-point compass label, e.g. "NNE". */
  readonly windDirection: string | null
  readonly visibilityMeters: number | null
  readonly pressureHpa: number
  /** Provider's main condition group, e.g. "Clear", "Clouds", "Rain" (drives the theme in Phase 9). */
  readonly skyCondition: string
  readonly description: string
  readonly dewPointCelsius: number | null
  /** True when the dew point was calculated (Magnus formula) rather than measured. */
  readonly dewPointIsEstimated: boolean
  readonly relativeHumidity: number | null
  readonly isDaytime: boolean | null
}
