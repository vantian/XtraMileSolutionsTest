import { apiGet } from '../../api/httpClient.ts'
import type { City, Country } from './types.ts'

/** Lists every country, sorted by name by the backend. */
export function fetchCountries(signal: AbortSignal): Promise<Country[]> {
  return apiGet<Country[]>('/api/countries', { signal })
}

/** Lists the cities of a country. The code is URL-encoded even though it is validated, to keep paths safe. */
export function fetchCities(countryCode: string, signal: AbortSignal): Promise<City[]> {
  return apiGet<City[]>(`/api/countries/${encodeURIComponent(countryCode)}/cities`, { signal })
}
