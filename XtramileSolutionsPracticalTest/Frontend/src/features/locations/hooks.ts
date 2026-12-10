import { useAsyncResource, type AsyncResource } from '../../hooks/useAsyncResource.ts'
import { fetchCities, fetchCountries } from './api.ts'
import type { City, Country } from './types.ts'

/** Loads the country list once on mount (retryable). */
export function useCountries(): AsyncResource<Country[]> {
  return useAsyncResource('countries', fetchCountries)
}

/** Loads cities for the selected country; idle while no country is chosen. Switching country cancels the old request. */
export function useCities(countryCode: string): AsyncResource<City[]> {
  return useAsyncResource(countryCode === '' ? null : `cities/${countryCode}`, (signal) => fetchCities(countryCode, signal))
}
