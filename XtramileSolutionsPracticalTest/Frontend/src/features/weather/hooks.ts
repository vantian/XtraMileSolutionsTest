import { useState } from 'react'
import { useAsyncResource, type AsyncResource } from '../../hooks/useAsyncResource.ts'
import type { SelectedLocation } from '../locations/types.ts'
import { fetchWeather } from './api.ts'
import { resolveWeatherTheme, type WeatherTheme } from './theme.ts'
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

/**
 * The background theme for the current weather state.
 *
 * Loaded weather decides the theme; with no selection it returns to `default`. While a new city loads (or fails), the
 * previous theme is kept, so the background does not flash to the fallback and back. Implemented with React's
 * "adjust state during render" pattern rather than an effect, so there is no extra render with a stale theme.
 */
export function useWeatherTheme(weather: AsyncResource<WeatherSnapshot>): WeatherTheme {
  const [theme, setTheme] = useState<WeatherTheme>('default')
  let next = theme
  if (weather.status === 'success') next = resolveWeatherTheme(weather.data)
  else if (weather.status === 'idle') next = 'default'
  if (next !== theme) setTheme(next)
  return next
}
