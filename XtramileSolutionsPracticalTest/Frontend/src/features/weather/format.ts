/**
 * Presentation formatting for weather values. The backend keeps full precision; rounding happens only here, at display
 * time, using the browser's locale.
 */

const oneDecimal = new Intl.NumberFormat(undefined, { maximumFractionDigits: 1 })
const wholeNumber = new Intl.NumberFormat(undefined, { maximumFractionDigits: 0 })

/** e.g. `21.4 °C`; `—` when unknown. */
export function formatCelsius(value: number | null): string {
  return value === null ? '—' : `${oneDecimal.format(value)} °C`
}

/** e.g. `70.5 °F`. */
export function formatFahrenheit(value: number): string {
  return `${oneDecimal.format(value)} °F`
}

/** Wind speed with the compass direction when known, e.g. `12.9 km/h NNE`. */
export function formatWind(speedKmh: number, direction: string | null): string {
  const speed = `${oneDecimal.format(speedKmh)} km/h`
  return direction === null ? speed : `${speed} ${direction}`
}

/** Visibility in km from 1 km upward (OpenWeatherMap caps it at 10 km), metres below. */
export function formatVisibility(meters: number | null): string {
  if (meters === null) return '—'
  return meters >= 1000 ? `${oneDecimal.format(meters / 1000)} km` : `${wholeNumber.format(meters)} m`
}

/** e.g. `1,013 hPa`. */
export function formatPressure(hpa: number): string {
  return `${wholeNumber.format(hpa)} hPa`
}

/** e.g. `82%`. */
export function formatPercent(value: number | null): string {
  return value === null ? '—' : `${wholeNumber.format(value)}%`
}

/** Local date/time of an ISO-8601 UTC timestamp, e.g. `Dec 10, 2026, 2:05 PM`. */
export function formatDateTime(isoUtc: string): string {
  const date = new Date(isoUtc)
  return Number.isNaN(date.getTime()) ? isoUtc : new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(date)
}
