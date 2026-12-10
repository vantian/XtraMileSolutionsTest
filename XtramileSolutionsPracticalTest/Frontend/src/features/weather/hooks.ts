import { useAsyncResource, type AsyncResource } from '../../hooks/useAsyncResource.ts'
import type { SelectedLocation } from '../locations/types.ts'
import { fetchWeather } from './api.ts'
import type { WeatherSnapshot } from './types.ts'

/**
 * Current weather for the selected location; idle when nothing is selected. Picking another city aborts the previous
 * request and ignores its late response.
 */
export function useWeather(location: SelectedLocation | null): AsyncResource<WeatherSnapshot> {
  const key = location === null ? null : `weather/${location.countryCode}/${location.cityName}`
  return useAsyncResource(key, (signal) => {
    if (location === null) return Promise.reject(new Error('No location selected.'))
    return fetchWeather(location, signal)
  })
}
