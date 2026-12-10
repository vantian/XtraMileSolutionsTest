import { apiGet } from '../../api/httpClient.ts'
import type { SelectedLocation } from '../locations/types.ts'
import type { WeatherSnapshot } from './types.ts'

/** Current weather for a city. The city name is path-encoded (spaces, accents, slashes are all legal in city names). */
export function fetchWeather(location: SelectedLocation, signal: AbortSignal): Promise<WeatherSnapshot> {
  return apiGet<WeatherSnapshot>(`/api/weather/${encodeURIComponent(location.cityName)}`, {
    signal,
    params: { countryCode: location.countryCode },
  })
}
