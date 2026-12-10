import { afterEach, describe, expect, it } from 'vitest'
import { mockApi, type MockApi } from '../test/mockApi.ts'
import { ApiError, apiGet, apiPost, getHttpClient, toApiError } from './httpClient.ts'

let api: MockApi | undefined

afterEach(() => {
  api?.restore()
  api = undefined
})

/** Runs `action` and returns the ApiError it rejects with (fails the test if it resolves). */
async function captureError(action: () => Promise<unknown>): Promise<ApiError> {
  const outcome = await action().then(
    () => new Error('Expected the request to fail.'),
    (error: unknown) => error,
  )
  expect(outcome).toBeInstanceOf(ApiError)
  return outcome as ApiError
}

describe('getHttpClient', () => {
  it('is a single instance with base URL from configuration and no credentials', () => {
    // Act
    const client = getHttpClient()

    // Assert: test runs use .env (loopback dev API); cookies are never sent.
    expect(getHttpClient()).toBe(client)
    expect(client.defaults.baseURL).toBe('http://localhost:5080')
    expect(client.defaults.withCredentials).toBe(false)
  })
})

describe('apiGet', () => {
  it('returns JSON data and omits undefined query parameters', async () => {
    // Arrange
    api = mockApi(() => ({ status: 200, data: [{ id: 1 }] }))

    // Act
    const data = await apiGet<{ id: number }[]>('/api/items', { params: { a: 'x', b: undefined } })

    // Assert
    expect(data).toEqual([{ id: 1 }])
    expect(api.requests[0]?.url).toBe('/api/items')
    expect(api.requests[0]?.params).toEqual({ a: 'x' })
  })

  it('maps ProblemDetails to an http ApiError with field errors and trace id', async () => {
    // Arrange
    api = mockApi(() => ({
      status: 400,
      data: { title: 'Validation failed', detail: 'Note is required.', errors: { note: ['Required'] }, traceId: '00-abc' },
    }))

    // Act
    const error = await captureError(() => apiGet('/api/x'))

    // Assert
    expect(error.kind).toBe('http')
    expect(error.status).toBe(400)
    expect(error.message).toBe('Note is required.')
    expect(error.fieldErrors).toEqual({ note: ['Required'] })
    expect(error.traceId).toBe('00-abc')
  })

  it.each([
    [404, 'not found'],
    [503, 'temporarily unavailable'],
    [504, 'took too long'],
    [500, 'ran into a problem'],
  ])('uses fallback wording for status %i without a body', async (status, text) => {
    // Arrange
    api = mockApi(() => ({ status }))

    // Act
    const error = await captureError(() => apiGet('/api/x'))

    // Assert
    expect(error.status).toBe(status)
    expect(error.message).toContain(text)
  })

  it('maps a transport failure to a network error', async () => {
    api = mockApi(() => ({ network: true }))
    const error = await captureError(() => apiGet('/api/x'))
    expect(error.kind).toBe('network')
  })

  it('maps a client timeout to a timeout error', async () => {
    api = mockApi(() => ({ timeout: true }))
    const error = await captureError(() => apiGet('/api/x'))
    expect(error.kind).toBe('timeout')
  })

  it('maps an aborted request to a canceled error', async () => {
    // Arrange: the request never settles on its own.
    api = mockApi(() => ({ hang: true }))
    const controller = new AbortController()

    // Act
    const pending = captureError(() => apiGet('/api/x', { signal: controller.signal }))
    controller.abort()
    const error = await pending

    // Assert
    expect(error.isCanceled).toBe(true)
  })
})

describe('apiPost', () => {
  it('sends a JSON body and returns the response', async () => {
    // Arrange
    api = mockApi(() => ({ status: 201, data: { id: 'n1' } }))

    // Act
    const created = await apiPost<{ id: string }, { note: string }>('/api/notes', { note: 'Hi' })

    // Assert
    expect(created).toEqual({ id: 'n1' })
    expect(api.requests[0]?.method).toBe('POST')
    expect(api.requests[0]?.data).toEqual({ note: 'Hi' })
    expect(api.requests[0]?.config.headers['Content-Type']).toBe('application/json')
  })
})

describe('toApiError', () => {
  it('passes ApiError through and wraps unknown values', () => {
    const original = new ApiError('http', 'x', { status: 409 })
    expect(toApiError(original)).toBe(original)
    expect(toApiError(new TypeError('boom')).kind).toBe('network')
  })
})
