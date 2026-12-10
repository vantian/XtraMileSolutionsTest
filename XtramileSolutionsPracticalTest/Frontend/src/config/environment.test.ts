import { describe, expect, it } from 'vitest'
import { EnvironmentError, parseEnvironment } from './environment.ts'

describe('parseEnvironment', () => {
  it('returns typed values with defaults for optional keys', () => {
    // Arrange: only the required URL is set.
    const raw = { VITE_API_BASE_URL: 'https://api.weather.test/' }

    // Act
    const environment = parseEnvironment(raw)

    // Assert
    expect(environment).toEqual({
      appName: 'Weather Explorer',
      appVersion: '0.0.0',
      apiBaseUrl: 'https://api.weather.test',
      isLoopbackApi: false,
      apiTimeoutMs: 30_000,
    })
  })

  it('uses provided name, version and timeout', () => {
    // Act
    const environment = parseEnvironment({
      VITE_API_BASE_URL: 'http://localhost:5080',
      VITE_APP_NAME: ' Weather Lab ',
      VITE_APP_VERSION: '2.1.0',
      VITE_API_TIMEOUT_MS: '5000',
    })

    // Assert
    expect(environment.appName).toBe('Weather Lab')
    expect(environment.appVersion).toBe('2.1.0')
    expect(environment.apiTimeoutMs).toBe(5000)
    expect(environment.isLoopbackApi).toBe(true)
  })

  it('collects every problem into one EnvironmentError', () => {
    // Arrange: insecure public URL and an out-of-range timeout.
    const raw = { VITE_API_BASE_URL: 'http://api.weather.test', VITE_API_TIMEOUT_MS: '10' }

    // Act
    let error: unknown
    try {
      parseEnvironment(raw)
    } catch (caught) {
      error = caught
    }

    // Assert
    expect(error).toBeInstanceOf(EnvironmentError)
    const problems = (error as EnvironmentError).problems
    expect(problems).toHaveLength(2)
    expect(problems[0]).toContain('HTTPS')
    expect(problems[1]).toContain('VITE_API_TIMEOUT_MS')
  })

  it.each(['abc', '1.5', '999', '120001'])('rejects timeout %s', (timeout) => {
    expect(() => parseEnvironment({ VITE_API_BASE_URL: 'http://localhost:5080', VITE_API_TIMEOUT_MS: timeout })).toThrow(EnvironmentError)
  })

  it('rejects a missing API URL', () => {
    expect(() => parseEnvironment({})).toThrow(/VITE_API_BASE_URL is not set/)
  })
})
