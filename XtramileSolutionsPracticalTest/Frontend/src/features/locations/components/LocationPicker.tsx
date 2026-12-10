import { useMemo } from 'react'
import { Card } from '../../../components/Card.tsx'
import { SelectField } from '../../../components/SelectField.tsx'
import { ErrorState } from '../../../components/StatusMessage.tsx'
import { useCities, useCountries } from '../hooks.ts'

/** Props for {@link LocationPicker}. */
export interface LocationPickerProps {
  readonly countryCode: string
  readonly cityName: string
  /** Called with the new country code; the parent must clear the city (and everything derived from it). */
  readonly onCountryChange: (countryCode: string) => void
  readonly onCityChange: (cityName: string) => void
}

/**
 * Country → city selection (assessment workflow steps 1–2). The city control stays disabled until a country is chosen
 * and its cities have loaded. Each list has its own error state with retry, so a failed city lookup does not hide the
 * country list.
 */
export function LocationPicker({ countryCode, cityName, onCountryChange, onCityChange }: LocationPickerProps) {
  const countries = useCountries()
  const cities = useCities(countryCode)

  const countryOptions = useMemo(
    () => (countries.data ?? []).map((country) => ({ value: country.code, label: country.name })),
    [countries.data],
  )
  const cityOptions = useMemo(() => (cities.data ?? []).map((city) => ({ value: city.name, label: city.name })), [cities.data])

  const noCities = cities.status === 'success' && cityOptions.length === 0
  const cityHint = countryCode === '' ? 'Choose a country first.' : noCities ? 'No cities are listed for this country.' : undefined

  return (
    <Card aria-labelledby="location-heading">
      <h2 id="location-heading" className="mb-4 text-lg font-semibold">
        Location
      </h2>
      {countries.status === 'error' ? (
        <ErrorState title="Countries could not be loaded" message={countries.error?.message ?? ''} onRetry={countries.reload} />
      ) : (
        <div className="grid gap-4 sm:grid-cols-2">
          <SelectField
            label="Country"
            value={countryCode}
            options={countryOptions}
            onChange={onCountryChange}
            placeholder="Select a country"
            loading={countries.status === 'loading'}
          />
          {cities.status === 'error' ? (
            <ErrorState title="Cities could not be loaded" message={cities.error?.message ?? ''} onRetry={cities.reload} />
          ) : (
            <SelectField
              label="City"
              value={cityName}
              options={cityOptions}
              onChange={onCityChange}
              placeholder="Select a city"
              loading={cities.status === 'loading'}
              disabled={countryCode === '' || noCities}
              {...(cityHint === undefined ? {} : { hint: cityHint })}
            />
          )}
        </div>
      )}
    </Card>
  )
}
