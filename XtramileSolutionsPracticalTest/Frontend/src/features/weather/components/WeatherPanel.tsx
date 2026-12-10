import { Droplets, Eye, Gauge, MapPin, Thermometer, Wind } from 'lucide-react'
import type { ReactNode } from 'react'
import { Card } from '../../../components/Card.tsx'
import { Skeleton } from '../../../components/Skeleton.tsx'
import { EmptyState, ErrorState } from '../../../components/StatusMessage.tsx'
import type { AsyncResource } from '../../../hooks/useAsyncResource.ts'
import { formatCelsius, formatDateTime, formatFahrenheit, formatPercent, formatPressure, formatVisibility, formatWind } from '../format.ts'
import type { WeatherSnapshot } from '../types.ts'

/** Props for {@link WeatherPanel}. */
export interface WeatherPanelProps {
  readonly weather: AsyncResource<WeatherSnapshot>
}

/**
 * Current-weather card (assessment workflow step 3). Renders every state: idle (choose a city), loading skeleton,
 * error with retry, and the full metric set — location, time, wind, visibility, sky conditions, °C and °F temperature,
 * dew point (marked "estimated" when calculated), relative humidity and pressure.
 */
export function WeatherPanel({ weather }: WeatherPanelProps) {
  return (
    <Card aria-labelledby="weather-heading" aria-busy={weather.status === 'loading'}>
      <h2 id="weather-heading" className="sr-only">
        Current weather
      </h2>
      {weather.status === 'idle' && (
        <EmptyState
          icon={<MapPin aria-hidden="true" className="size-8 text-accent" />}
          title="Choose a location"
          description="Select a country and a city to see the current weather and your saved notes."
        />
      )}
      {weather.status === 'loading' && <WeatherSkeleton />}
      {weather.status === 'error' && (
        <ErrorState title="Weather unavailable" message={weather.error?.message ?? ''} onRetry={weather.reload} />
      )}
      {weather.status === 'success' && weather.data !== undefined && <WeatherDetails weather={weather.data} />}
    </Card>
  )
}

/** Placeholder with the same layout as {@link WeatherDetails}, so nothing jumps when data arrives. */
function WeatherSkeleton() {
  return (
    <div>
      <p className="sr-only">Loading weather…</p>
      <Skeleton className="h-6 w-48" />
      <Skeleton className="mt-2 h-4 w-32" />
      <Skeleton className="mt-6 h-14 w-40" />
      <div className="mt-6 grid grid-cols-2 gap-3 sm:grid-cols-3">
        {Array.from({ length: 6 }, (_, index) => (
          <Skeleton key={index} className="h-16" />
        ))}
      </div>
    </div>
  )
}

/** The loaded weather: headline temperature and condition, then a grid of labelled metrics. */
function WeatherDetails({ weather }: { readonly weather: WeatherSnapshot }) {
  const dewPointLabel = weather.dewPointIsEstimated ? 'Dew point (estimated)' : 'Dew point'

  return (
    <div>
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <p className="text-xl font-semibold">
          {weather.cityName}, {weather.countryName}
        </p>
        <p className="text-sm text-ink-muted">
          Observed <time dateTime={weather.observedAtUtc}>{formatDateTime(weather.observedAtUtc)}</time>
        </p>
      </div>

      <div className="mt-4 flex flex-wrap items-end gap-x-6 gap-y-2">
        <p className="text-5xl font-bold tracking-tight">
          <span className="sr-only">Temperature </span>
          {formatCelsius(weather.temperatureCelsius)}
        </p>
        <div className="pb-1">
          <p className="text-ink-muted">{formatFahrenheit(weather.temperatureFahrenheit)}</p>
          <p className="font-medium">
            {weather.description}
            <span className="sr-only"> (sky: {weather.skyCondition})</span>
          </p>
        </div>
      </div>

      <dl className="mt-6 grid grid-cols-2 gap-3 sm:grid-cols-3">
        <Metric icon={<Thermometer className="size-4" />} label="Feels like" value={formatCelsius(weather.feelsLikeCelsius)} />
        <Metric icon={<Wind className="size-4" />} label="Wind" value={formatWind(weather.windSpeedKmh, weather.windDirection)} />
        <Metric icon={<Eye className="size-4" />} label="Visibility" value={formatVisibility(weather.visibilityMeters)} />
        <Metric icon={<Droplets className="size-4" />} label="Humidity" value={formatPercent(weather.relativeHumidity)} />
        <Metric icon={<Thermometer className="size-4" />} label={dewPointLabel} value={formatCelsius(weather.dewPointCelsius)} />
        <Metric icon={<Gauge className="size-4" />} label="Pressure" value={formatPressure(weather.pressureHpa)} />
      </dl>
    </div>
  )
}

/** One labelled value in the metrics grid (`<dt>`/`<dd>` keeps label and value associated for screen readers). */
function Metric({ icon, label, value }: { readonly icon: ReactNode; readonly label: string; readonly value: string }) {
  return (
    <div className="rounded-xl bg-surface p-3">
      <dt className="flex items-center gap-1.5 text-xs text-ink-muted">
        <span aria-hidden="true">{icon}</span>
        {label}
      </dt>
      <dd className="mt-1 text-base font-semibold">{value}</dd>
    </div>
  )
}
