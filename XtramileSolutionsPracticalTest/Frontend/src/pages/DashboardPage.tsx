import { useMemo, useState } from 'react'
import { LocationPicker } from '../features/locations/components/LocationPicker.tsx'
import type { SelectedLocation } from '../features/locations/types.ts'
import { WeatherBackdrop } from '../features/weather/components/WeatherBackdrop.tsx'
import { WeatherPanel } from '../features/weather/components/WeatherPanel.tsx'
import { useWeather, useWeatherTheme } from '../features/weather/hooks.ts'
import { WeatherNotesPanel } from '../features/weather-notes/components/WeatherNotesPanel.tsx'

/**
 * The single page of the app and the owner of the selection state.
 *
 * Flow: country → city → weather + notes. Changing the country clears the city, which sets the location to `null`:
 * the weather request is aborted and the notes panel unmounts, so no data from the previous country can remain.
 * Choosing a city loads weather and notes in parallel; the loaded weather also selects the page theme.
 *
 * Layout is mobile-first: one column; from `lg` the weather and notes sit side by side (3 : 2).
 */
export function DashboardPage() {
  const [countryCode, setCountryCode] = useState('')
  const [cityName, setCityName] = useState('')

  const location = useMemo<SelectedLocation | null>(
    () => (countryCode !== '' && cityName !== '' ? { countryCode, cityName } : null),
    [countryCode, cityName],
  )
  const weather = useWeather(location)
  const theme = useWeatherTheme(weather)

  const handleCountryChange = (code: string) => {
    setCountryCode(code)
    setCityName('')
  }

  return (
    <>
      <WeatherBackdrop theme={theme} />
      <LocationPicker countryCode={countryCode} cityName={cityName} onCountryChange={handleCountryChange} onCityChange={setCityName} />
      <div className="grid items-start gap-4 sm:gap-6 lg:grid-cols-5">
        <div className={location === null ? 'lg:col-span-5' : 'lg:col-span-3'}>
          <WeatherPanel weather={weather} theme={theme} />
        </div>
        {location !== null && (
          <div className="lg:col-span-2">
            <WeatherNotesPanel key={`${location.countryCode}/${location.cityName}`} location={location} />
          </div>
        )}
      </div>
    </>
  )
}
