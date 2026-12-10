import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it } from 'vitest'
import { ToastProvider } from '../components/toast/ToastProvider.tsx'
import type { WeatherSnapshot } from '../features/weather/types.ts'
import type { WeatherNote } from '../features/weather-notes/types.ts'
import { mockApi, type MockApi, type MockReply, type RecordedRequest } from '../test/mockApi.ts'
import { DashboardPage } from './DashboardPage.tsx'

// ---------- fixtures ----------

/** Locale-aware number text, matching what the UI renders on this machine. */
const n = (value: number, digits = 1) => new Intl.NumberFormat(undefined, { maximumFractionDigits: digits }).format(value)

const countries = [
  { code: 'ID', name: 'Indonesia' },
  { code: 'US', name: 'United States' },
]
const citiesByCountry: Readonly<Record<string, { name: string; countryCode: string }[]>> = {
  ID: [
    { name: 'Bogor', countryCode: 'ID' },
    { name: 'Jakarta', countryCode: 'ID' },
  ],
  US: [{ name: 'Boston', countryCode: 'US' }],
}

function weatherFor(cityName: string, countryCode: string, overrides: Partial<WeatherSnapshot> = {}): WeatherSnapshot {
  return {
    cityName,
    countryCode,
    countryName: countryCode === 'ID' ? 'Indonesia' : 'United States',
    observedAtUtc: '2026-12-10T05:00:00Z',
    temperatureFahrenheit: 82.4,
    temperatureCelsius: 28,
    feelsLikeCelsius: 31.2,
    windSpeedKmh: 12.87,
    windDirectionDegrees: 22.5,
    windDirection: 'NNE',
    visibilityMeters: 8000,
    pressureHpa: 1009,
    skyCondition: 'Clouds',
    description: 'Scattered clouds',
    dewPointCelsius: 23.4,
    dewPointIsEstimated: true,
    relativeHumidity: 76,
    isDaytime: true,
    ...overrides,
  }
}

const savedNote: WeatherNote = {
  id: '0193a1b2-0000-7000-8000-000000000001',
  countryCode: 'ID',
  cityName: 'Bogor',
  note: 'Afternoon showers likely',
  createdAtUtc: '2026-12-10T04:00:00Z',
}

// ---------- harness ----------

type Override = (key: string, request: RecordedRequest) => MockReply | undefined

let api: MockApi | undefined

afterEach(() => {
  api?.restore()
  api = undefined
})

/**
 * Installs a fake backend: countries, cities, weather and notes respond with fixtures unless `override` returns a
 * reply for that request. Unknown routes return 404 so a wrong URL fails loudly.
 */
function startBackend(override: Override = () => undefined, notes: WeatherNote[] = []): MockApi {
  api = mockApi((key, request) => {
    const custom = override(key, request)
    if (custom !== undefined) return custom
    if (key === 'GET /api/countries') return { status: 200, data: countries }
    const cities = /^GET \/api\/countries\/(\w+)\/cities$/.exec(key)
    if (cities?.[1] !== undefined) return { status: 200, data: citiesByCountry[cities[1]] ?? [] }
    if (key === 'GET /api/weather/notes') return { status: 200, data: notes }
    const weather = /^GET \/api\/weather\/(.+)$/.exec(key)
    if (weather?.[1] !== undefined) {
      return { status: 200, data: weatherFor(decodeURIComponent(weather[1]), String(request.params?.['countryCode'])) }
    }
    return { status: 404 }
  })
  return api
}

function renderPage() {
  return render(
    <ToastProvider>
      <DashboardPage />
    </ToastProvider>,
  )
}

/** Picks country then city through the real selects, waiting for each list to load. */
async function chooseLocation(countryName: string, cityName: string) {
  const country = screen.getByLabelText('Country')
  await waitFor(() => expect(country).toBeEnabled())
  await userEvent.selectOptions(country, countryName)
  const city = screen.getByLabelText('City')
  await waitFor(() => expect(within(city).getByRole('option', { name: cityName })).toBeInTheDocument())
  await userEvent.selectOptions(city, cityName)
}

const requestsTo = (mock: MockApi, key: string) => mock.requests.filter((request) => `${request.method} ${request.url}` === key)

// ---------- tests ----------

describe('DashboardPage selection flow', () => {
  it('loads countries, then cities, then weather and notes for the chosen city', async () => {
    // Arrange
    const backend = startBackend(undefined, [savedNote])
    renderPage()

    // Assert initial state: city disabled with a hint, weather idle.
    expect(screen.getByLabelText('City')).toBeDisabled()
    expect(screen.getByText('Choose a country first.')).toBeInTheDocument()
    expect(screen.getByText('Choose a location')).toBeInTheDocument()

    // Act
    await chooseLocation('Indonesia', 'Bogor')

    // Assert: every required metric is rendered, and requests carry the right parameters.
    expect(await screen.findByText('Bogor, Indonesia')).toBeInTheDocument()
    expect(screen.getByText(`${n(28)} °C`)).toBeInTheDocument()
    expect(screen.getByText(`${n(82.4)} °F`)).toBeInTheDocument()
    expect(screen.getByText('Scattered clouds')).toBeInTheDocument()
    expect(screen.getByText(`${n(12.9)} km/h NNE`)).toBeInTheDocument()
    expect(screen.getByText(`${n(8)} km`)).toBeInTheDocument()
    expect(screen.getByText('76%')).toBeInTheDocument()
    expect(screen.getByText('Dew point (estimated)')).toBeInTheDocument()
    expect(screen.getByText(`${n(23.4)} °C`)).toBeInTheDocument()
    expect(screen.getByText(`${n(1009, 0)} hPa`)).toBeInTheDocument()
    expect(await screen.findByText('Afternoon showers likely')).toBeInTheDocument()

    expect(requestsTo(backend, 'GET /api/countries/ID/cities')).toHaveLength(1)
    expect(requestsTo(backend, 'GET /api/weather/Bogor')[0]?.params).toEqual({ countryCode: 'ID' })
    expect(requestsTo(backend, 'GET /api/weather/notes')[0]?.params).toEqual({ countryCode: 'ID', cityName: 'Bogor' })
  })

  it('encodes city names with spaces in the weather path', async () => {
    // Arrange
    const backend = startBackend((key) =>
      key === 'GET /api/countries/US/cities' ? { status: 200, data: [{ name: 'New York', countryCode: 'US' }] } : undefined,
    )
    renderPage()

    // Act
    await chooseLocation('United States', 'New York')

    // Assert
    expect(await screen.findByText('New York, United States')).toBeInTheDocument()
    expect(requestsTo(backend, 'GET /api/weather/New%20York')).toHaveLength(1)
  })

  it('resets city, weather and notes when the country changes', async () => {
    // Arrange
    startBackend(undefined, [savedNote])
    renderPage()
    await chooseLocation('Indonesia', 'Bogor')
    await screen.findByText('Bogor, Indonesia')

    // Act
    await userEvent.selectOptions(screen.getByLabelText('Country'), 'United States')

    // Assert: previous location's data is gone and the page is back to "choose a location".
    expect(screen.getByLabelText('City')).toHaveValue('')
    expect(screen.queryByText('Bogor, Indonesia')).not.toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Notes' })).not.toBeInTheDocument()
    expect(screen.getByText('Choose a location')).toBeInTheDocument()
    await waitFor(() => expect(within(screen.getByLabelText('City')).getByRole('option', { name: 'Boston' })).toBeInTheDocument())
  })

  it('cancels the previous weather request when another city is chosen, and ignores its result', async () => {
    // Arrange: Bogor never answers on its own; Jakarta answers immediately.
    const backend = startBackend((key) => (key === 'GET /api/weather/Bogor' ? { hang: true } : undefined))
    renderPage()
    await chooseLocation('Indonesia', 'Bogor')
    expect(screen.getByText('Loading weather…')).toBeInTheDocument()

    // Act
    await userEvent.selectOptions(screen.getByLabelText('City'), 'Jakarta')

    // Assert
    expect(await screen.findByText('Jakarta, Indonesia')).toBeInTheDocument()
    const bogor = requestsTo(backend, 'GET /api/weather/Bogor')[0]
    expect((bogor?.config.signal as AbortSignal | undefined)?.aborted).toBe(true)
    expect(screen.queryByText('Bogor, Indonesia')).not.toBeInTheDocument()
  })
})

describe('DashboardPage error states', () => {
  it('shows a countries error and recovers on retry', async () => {
    // Arrange: the first countries call fails with 503, the retry succeeds.
    let calls = 0
    startBackend((key) => (key === 'GET /api/countries' && calls++ === 0 ? { status: 503 } : undefined))
    renderPage()

    // Act
    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('Countries could not be loaded')
    await userEvent.click(within(alert).getByRole('button', { name: 'Try again' }))

    // Assert
    await waitFor(() => expect(screen.getByLabelText('Country')).toBeEnabled())
    expect(screen.getByRole('option', { name: 'Indonesia' })).toBeInTheDocument()
  })

  it('shows the backend ProblemDetails message for weather and retries', async () => {
    // Arrange
    let calls = 0
    startBackend((key) =>
      key.startsWith('GET /api/weather/Bogor') && calls++ === 0
        ? { status: 504, data: { title: 'Gateway Timeout', detail: 'The weather provider did not respond in time.' } }
        : undefined,
    )
    renderPage()
    await chooseLocation('Indonesia', 'Bogor')

    // Act
    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('The weather provider did not respond in time.')
    await userEvent.click(within(alert).getByRole('button', { name: 'Try again' }))

    // Assert
    expect(await screen.findByText('Bogor, Indonesia')).toBeInTheDocument()
  })

  it('shows a network error for cities with retry', async () => {
    let calls = 0
    startBackend((key) => (key === 'GET /api/countries/ID/cities' && calls++ === 0 ? { network: true } : undefined))
    renderPage()
    await waitFor(() => expect(screen.getByLabelText('Country')).toBeEnabled())
    await userEvent.selectOptions(screen.getByLabelText('Country'), 'Indonesia')

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('Cannot reach the Weather Explorer service')
    await userEvent.click(within(alert).getByRole('button', { name: 'Try again' }))

    await waitFor(() => expect(screen.getByLabelText('City')).toBeEnabled())
  })
})

describe('Weather notes', () => {
  it('shows the empty state when a city has no notes', async () => {
    startBackend()
    renderPage()
    await chooseLocation('Indonesia', 'Bogor')
    expect(await screen.findByText('No notes yet')).toBeInTheDocument()
  })

  it('validates locally without sending a request', async () => {
    // Arrange
    const backend = startBackend()
    renderPage()
    await chooseLocation('Indonesia', 'Bogor')
    await screen.findByText('No notes yet')

    // Act: submit whitespace only.
    await userEvent.type(screen.getByLabelText('Add a note for Bogor'), '   ')
    await userEvent.click(screen.getByRole('button', { name: 'Save note' }))

    // Assert
    expect(screen.getByText('Please write a note before saving.')).toBeInTheDocument()
    expect(screen.getByLabelText('Add a note for Bogor')).toHaveAttribute('aria-invalid', 'true')
    expect(requestsTo(backend, 'POST /api/weather/notes')).toHaveLength(0)
  })

  it('saves a trimmed note, shows a toast, clears the form and refreshes the list', async () => {
    // Arrange: notes list is empty first, then contains the new note.
    let created = false
    const backend = startBackend((key) => {
      if (key === 'POST /api/weather/notes') {
        created = true
        return { status: 201, data: savedNote }
      }
      if (key === 'GET /api/weather/notes') return { status: 200, data: created ? [savedNote] : [] }
      return undefined
    })
    renderPage()
    await chooseLocation('Indonesia', 'Bogor')
    await screen.findByText('No notes yet')

    // Act
    const textarea = screen.getByLabelText('Add a note for Bogor')
    await userEvent.type(textarea, '  Afternoon showers likely  ')
    await userEvent.click(screen.getByRole('button', { name: 'Save note' }))

    // Assert
    expect(await screen.findByText('Note saved for Bogor.')).toBeInTheDocument()
    expect(await screen.findByText('Afternoon showers likely')).toBeInTheDocument()
    expect(textarea).toHaveValue('')
    expect(requestsTo(backend, 'POST /api/weather/notes')[0]?.data).toEqual({ countryCode: 'ID', cityName: 'Bogor', note: 'Afternoon showers likely' })
    expect(requestsTo(backend, 'GET /api/weather/notes')).toHaveLength(2)
  })

  it('sends only one request when the form is submitted twice quickly', async () => {
    // Arrange: the POST takes a moment, so the second submit arrives while the first is in flight.
    const backend = startBackend((key) => (key === 'POST /api/weather/notes' ? { status: 201, data: savedNote, delayMs: 50 } : undefined))
    renderPage()
    await chooseLocation('Indonesia', 'Bogor')
    await screen.findByText('No notes yet')
    await userEvent.type(screen.getByLabelText('Add a note for Bogor'), 'Hello')
    const form = screen.getByRole('button', { name: 'Save note' }).closest('form')
    expect(form).not.toBeNull()

    // Act: two synchronous submits, before React can re-render the disabled button.
    act(() => {
      fireEvent.submit(form as HTMLFormElement)
      fireEvent.submit(form as HTMLFormElement)
    })

    // Assert
    expect(screen.getByRole('button', { name: 'Saving…' })).toBeDisabled()
    expect(await screen.findByText('Note saved for Bogor.')).toBeInTheDocument()
    expect(requestsTo(backend, 'POST /api/weather/notes')).toHaveLength(1)
  })

  it('keeps the text and shows the server field error when saving fails', async () => {
    // Arrange
    startBackend((key) =>
      key === 'POST /api/weather/notes'
        ? { status: 400, data: { title: 'Validation failed', detail: 'One or more validation errors occurred.', errors: { cityName: ["City 'Bogor' is not available for country 'ID'."] } } }
        : undefined,
    )
    renderPage()
    await chooseLocation('Indonesia', 'Bogor')
    await screen.findByText('No notes yet')

    // Act
    await userEvent.type(screen.getByLabelText('Add a note for Bogor'), 'Hello')
    await userEvent.click(screen.getByRole('button', { name: 'Save note' }))

    // Assert
    expect(await screen.findByText("City 'Bogor' is not available for country 'ID'.")).toBeInTheDocument()
    expect(screen.getByText(/The note was not saved/)).toBeInTheDocument()
    expect(screen.getByLabelText('Add a note for Bogor')).toHaveValue('Hello')
  })

  it('shows a notes load error with retry', async () => {
    let calls = 0
    startBackend((key) => (key === 'GET /api/weather/notes' && calls++ === 0 ? { status: 500 } : undefined))
    renderPage()
    await chooseLocation('Indonesia', 'Bogor')

    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('Notes could not be loaded')
    await userEvent.click(within(alert).getByRole('button', { name: 'Try again' }))

    expect(await screen.findByText('No notes yet')).toBeInTheDocument()
  })
})

describe('Weather themes', () => {
  /** The page backdrop exposes the active theme in `data-theme`. */
  const currentTheme = () => document.querySelector('[data-theme]')?.getAttribute('data-theme')

  it('starts with the fallback theme and follows the loaded weather', async () => {
    // Arrange: Bogor is cloudy by day, Jakarta is rainy, Boston is at night.
    startBackend((key, request) => {
      const country = String(request.params?.['countryCode'])
      if (key === 'GET /api/weather/Jakarta') return { status: 200, data: weatherFor('Jakarta', country, { skyCondition: 'Rain' }) }
      if (key === 'GET /api/weather/Boston') return { status: 200, data: weatherFor('Boston', country, { skyCondition: 'Clear', isDaytime: false }) }
      return undefined
    })
    renderPage()
    expect(currentTheme()).toBe('default')

    // Act + Assert: each loaded city switches the theme.
    await chooseLocation('Indonesia', 'Bogor')
    await waitFor(() => expect(currentTheme()).toBe('cloudy'))

    await userEvent.selectOptions(screen.getByLabelText('City'), 'Jakarta')
    await waitFor(() => expect(currentTheme()).toBe('rainy'))

    await chooseLocation('United States', 'Boston')
    await waitFor(() => expect(currentTheme()).toBe('night'))
  })

  it('keeps the current theme while the next city loads, and resets when the selection is cleared', async () => {
    // Arrange: Jakarta never answers.
    startBackend((key) => (key === 'GET /api/weather/Jakarta' ? { hang: true } : undefined))
    renderPage()
    await chooseLocation('Indonesia', 'Bogor')
    await waitFor(() => expect(currentTheme()).toBe('cloudy'))

    // Act: pick a city that is still loading.
    await userEvent.selectOptions(screen.getByLabelText('City'), 'Jakarta')

    // Assert: no flash back to the fallback while loading.
    expect(screen.getByText('Loading weather…')).toBeInTheDocument()
    expect(currentTheme()).toBe('cloudy')

    // Act: change country (clears the city).
    await userEvent.selectOptions(screen.getByLabelText('Country'), 'United States')

    // Assert
    await waitFor(() => expect(currentTheme()).toBe('default'))
  })
})
