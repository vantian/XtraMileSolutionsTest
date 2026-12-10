import type { WeatherSnapshot } from './types.ts'

/** Visual themes for the page background and weather icon. `default` is the neutral fallback. */
export type WeatherTheme = 'sunny' | 'cloudy' | 'rainy' | 'night' | 'default'

/** OpenWeatherMap "main" groups that mean precipitation falling. */
const RAIN_CONDITIONS = new Set(['rain', 'drizzle', 'thunderstorm'])

/** Groups that mean an overcast or murky sky (snow included: no dedicated snow theme, grey sky fits best). */
const CLOUD_CONDITIONS = new Set(['clouds', 'snow', 'mist', 'fog', 'haze', 'smoke', 'dust', 'sand', 'ash', 'squall', 'tornado'])

/**
 * Picks the theme for a weather snapshot.
 *
 * Rules, in order:
 * 1. No data → `default`.
 * 2. Night (`isDaytime === false`) → `night`, whatever the sky: the dark palette keeps text readable and matches what
 *    the user sees outside. Unknown day/night (`null`) falls through to the sky rules.
 * 3. Sky group: Clear → `sunny`; Rain/Drizzle/Thunderstorm → `rainy`; Clouds/Snow/atmospheric → `cloudy`.
 * 4. Anything else (new or unexpected provider values) → `default`.
 */
export function resolveWeatherTheme(weather: Pick<WeatherSnapshot, 'skyCondition' | 'isDaytime'> | undefined): WeatherTheme {
  if (weather === undefined) return 'default'
  if (weather.isDaytime === false) return 'night'

  const sky = weather.skyCondition.trim().toLowerCase()
  if (sky === 'clear') return 'sunny'
  if (RAIN_CONDITIONS.has(sky)) return 'rainy'
  if (CLOUD_CONDITIONS.has(sky)) return 'cloudy'
  return 'default'
}
