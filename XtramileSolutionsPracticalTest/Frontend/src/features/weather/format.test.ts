import { describe, expect, it } from 'vitest'
import { formatCelsius, formatDateTime, formatPercent, formatVisibility, formatWind } from './format.ts'

/** Formats a number the way the browser locale does, so expectations hold on any machine (e.g. "17,8" vs "17.8"). */
const n = (value: number) => new Intl.NumberFormat(undefined, { maximumFractionDigits: 1 }).format(value)

describe('weather formatting', () => {
  it('rounds only at display time and shows a dash for unknown values', () => {
    expect(formatCelsius(-17.77777)).toBe(`${n(-17.8)} °C`)
    expect(formatCelsius(null)).toBe('—')
    expect(formatPercent(null)).toBe('—')
  })

  it('formats wind with and without a compass direction', () => {
    expect(formatWind(16.09344, 'SW')).toBe(`${n(16.1)} km/h SW`)
    expect(formatWind(0, null)).toBe('0 km/h')
  })

  it('shows visibility in metres below 1 km and kilometres above', () => {
    expect(formatVisibility(800)).toBe('800 m')
    expect(formatVisibility(10000)).toBe('10 km')
    expect(formatVisibility(null)).toBe('—')
  })

  it('returns the raw value for an unparseable timestamp', () => {
    expect(formatDateTime('not-a-date')).toBe('not-a-date')
  })
})
