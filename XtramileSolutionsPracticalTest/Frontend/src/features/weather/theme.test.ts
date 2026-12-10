import { describe, expect, it } from 'vitest'
import { resolveWeatherTheme } from './theme.ts'

describe('resolveWeatherTheme', () => {
  it.each([
    ['Clear', true, 'sunny'],
    ['Clouds', true, 'cloudy'],
    ['Mist', true, 'cloudy'],
    ['Snow', true, 'cloudy'],
    ['Rain', true, 'rainy'],
    ['Drizzle', true, 'rainy'],
    ['Thunderstorm', true, 'rainy'],
    [' clear ', true, 'sunny'],
    ['Clear', null, 'sunny'],
    ['Rain', null, 'rainy'],
  ] as const)('maps %s (daytime %s) to %s', (skyCondition, isDaytime, expected) => {
    // Act
    const theme = resolveWeatherTheme({ skyCondition, isDaytime })

    // Assert
    expect(theme).toBe(expected)
  })

  it('uses the night theme after dark regardless of sky', () => {
    expect(resolveWeatherTheme({ skyCondition: 'Clear', isDaytime: false })).toBe('night')
    expect(resolveWeatherTheme({ skyCondition: 'Rain', isDaytime: false })).toBe('night')
  })

  it('falls back to the default theme for missing data or unknown conditions', () => {
    expect(resolveWeatherTheme(undefined)).toBe('default')
    expect(resolveWeatherTheme({ skyCondition: 'Volcanic', isDaytime: true })).toBe('default')
    expect(resolveWeatherTheme({ skyCondition: '', isDaytime: true })).toBe('default')
  })
})
