import { describe, expect, it } from 'vitest'
import { checkApiBaseUrl, checkDeployApiUrl, isLoopbackHost, isPlaceholderApiUrl } from './apiUrl.ts'

describe('checkDeployApiUrl', () => {
  it('accepts a public HTTPS URL and normalizes it', () => {
    expect(checkDeployApiUrl('https://weather-api.onrender.com/')).toEqual({ ok: true, url: 'https://weather-api.onrender.com' })
  })

  it.each([
    [undefined, 'not set'],
    ['https://your-backend-api.example.com', 'placeholder'],
    ['http://weather-api.onrender.com', 'HTTPS'],
    ['http://localhost:5080', 'localhost'],
    ['https://localhost:5080', 'localhost'],
    ['https://api.example.org', 'placeholder'],
  ])('rejects %s', (raw, reason) => {
    // Act
    const result = checkDeployApiUrl(raw)

    // Assert
    expect(result.ok).toBe(false)
    expect(result.ok ? [] : result.problems.join(' ')).toContain(reason)
  })

  it('reports loopback and non-HTTPS together for http://localhost', () => {
    const result = checkDeployApiUrl('http://localhost:5080')
    expect(result.ok ? [] : result.problems).toHaveLength(2)
  })
})

describe('checkApiBaseUrl', () => {
  it.each([
    ['https://api.example.org/', 'https://api.example.org', false],
    ['https://api.example.org/base///', 'https://api.example.org/base', false],
    ['http://localhost:5080', 'http://localhost:5080', true],
    ['http://127.0.0.1:5080/', 'http://127.0.0.1:5080', true],
    ['http://app.localhost:5080', 'http://app.localhost:5080', true],
    ['  https://api.example.org  ', 'https://api.example.org', false],
  ])('accepts %s and normalizes it', (raw, expected, loopback) => {
    // Act
    const result = checkApiBaseUrl(raw)

    // Assert: trailing slashes trimmed, loopback detected.
    expect(result).toEqual({ ok: true, url: expected, isLoopback: loopback })
  })

  it.each([
    [undefined, 'not set'],
    ['', 'not set'],
    ['/api', 'not an absolute URL'],
    ['ftp://api.example.org', 'http or https'],
    ['http://api.example.org', 'HTTPS for non-local hosts'],
    ['https://user:pass@api.example.org', 'credentials'],
    ['https://api.example.org?x=1', 'query string'],
    ['https://api.example.org#top', 'fragment'],
  ])('rejects %s', (raw, reason) => {
    // Act
    const result = checkApiBaseUrl(raw)

    // Assert
    expect(result.ok).toBe(false)
    expect(result.ok ? '' : result.reason).toContain(reason)
  })
})

describe('isLoopbackHost', () => {
  it('recognizes loopback names case-insensitively and rejects public hosts', () => {
    expect(isLoopbackHost('LOCALHOST')).toBe(true)
    expect(isLoopbackHost('[::1]')).toBe(true)
    expect(isLoopbackHost('localhost.evil.com')).toBe(false)
    expect(isLoopbackHost('api.example.org')).toBe(false)
  })
})

describe('isPlaceholderApiUrl', () => {
  it('flags the committed placeholder and reserved example domains only', () => {
    expect(isPlaceholderApiUrl('https://your-backend-api.example.com')).toBe(true)
    expect(isPlaceholderApiUrl('https://api.example.net')).toBe(true)
    expect(isPlaceholderApiUrl('not a url')).toBe(true)
    expect(isPlaceholderApiUrl('https://weather-api.onrender.com')).toBe(false)
  })
})
