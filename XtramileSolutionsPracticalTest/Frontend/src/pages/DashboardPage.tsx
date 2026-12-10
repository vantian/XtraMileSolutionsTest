import { useMemo, useState } from 'react'
import { LocationPicker } from '../features/locations/components/LocationPicker.tsx'
import type { SelectedLocation } from '../features/locations/types.ts'
import { WeatherPanel } from '../features/weather/components/WeatherPanel.tsx'
import { useWeather } from '../features/weather/hooks.ts'
import { WeatherNotesPanel } from '../features/weather-notes/components/WeatherNotesPanel.tsx'

/**
 * The single page of the app and the owner of the selection state.
 *
 * Flow: country → city → weather + notes. Changing the country clears the city, which sets the location to `null`:
 * the weather request is aborted and the notes panel unmounts, so no data from the previous country can remain.
 * Choosing a city loads weather and notes in parallel.
 */
export function DashboardPage() {
  const [countryCode, setCountryCode] = useState('')
  const [cityName, setCityName] = useState('')

  const location = useMemo<SelectedLocation | null>(
    () => (countryCode !== '' && cityName !== '' ? { countryCode, cityName } : null),
    [countryCode, cityName],
  )
  const weather = useWeather(location)

  const handleCountryChange = (code: string) => {
    setCountryCode(code)
    setCityName('')
  }

  return (
    <>
      <LocationPicker countryCode={countryCode} cityName={cityName} onCountryChange={handleCountryChange} onCityChange={setCityName} />
      <WeatherPanel weather={weather} />
      {location !== null && <WeatherNotesPanel key={`${location.countryCode}/${location.cityName}`} location={location} />}
    </>
  )
}
