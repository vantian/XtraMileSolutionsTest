import { AxiosError, CanceledError, type AxiosAdapter, type AxiosResponse, type InternalAxiosRequestConfig } from 'axios'
import { getHttpClient } from '../api/httpClient.ts'

/** What a mocked endpoint returns: a JSON response, a transport failure, or a response that never settles on its own. */
export type MockReply =
  | { readonly status: number; readonly data?: unknown; readonly delayMs?: number }
  | { readonly network: true }
  | { readonly timeout: true }
  | { readonly hang: true }

/** A recorded request as seen by the fake network. */
export interface RecordedRequest {
  readonly method: string
  readonly url: string
  readonly params: Readonly<Record<string, unknown>> | undefined
  readonly data: unknown
  readonly config: InternalAxiosRequestConfig
}

/** Handle returned by {@link mockApi}. */
export interface MockApi {
  readonly requests: RecordedRequest[]
  /** Restores the previous adapter. */
  readonly restore: () => void
}

/**
 * Replaces the shared Axios client's network adapter for a test, so the real `httpClient` code (base URL, headers,
 * error mapping, AbortSignal handling) runs without any real network. `route` receives "METHOD /path" and returns the
 * reply. Non-2xx replies are rejected the way Axios' own adapters do, so error handling is exercised faithfully.
 */
export function mockApi(route: (key: string, request: RecordedRequest) => MockReply): MockApi {
  const client = getHttpClient()
  const previous = client.defaults.adapter
  const requests: RecordedRequest[] = []

  const adapter: AxiosAdapter = (config) => {
    const request: RecordedRequest = {
      method: (config.method ?? 'get').toUpperCase(),
      url: config.url ?? '',
      params: config.params as Record<string, unknown> | undefined,
      data: typeof config.data === 'string' ? JSON.parse(config.data) : config.data,
      config,
    }
    requests.push(request)
    const reply = route(`${request.method} ${request.url}`, request)

    return new Promise<AxiosResponse>((resolve, reject) => {
      const signal = config.signal as AbortSignal | undefined
      const onAbort = () => reject(new CanceledError(undefined, undefined, config))
      if (signal?.aborted === true) {
        onAbort()
        return
      }
      signal?.addEventListener('abort', onAbort, { once: true })

      if ('network' in reply) {
        reject(new AxiosError('Network Error', AxiosError.ERR_NETWORK, config))
        return
      }
      if ('timeout' in reply) {
        reject(new AxiosError('timeout exceeded', AxiosError.ECONNABORTED, config))
        return
      }
      if ('hang' in reply) {
        return // settles only when aborted
      }

      const respond = () => {
        const response: AxiosResponse = { data: reply.data, status: reply.status, statusText: String(reply.status), headers: {}, config }
        if (reply.status >= 200 && reply.status < 300) {
          resolve(response)
        } else {
          reject(new AxiosError(`Request failed with status code ${reply.status}`, AxiosError.ERR_BAD_REQUEST, config, undefined, response))
        }
      }
      if (reply.delayMs === undefined) respond()
      else setTimeout(respond, reply.delayMs)
    })
  }

  client.defaults.adapter = adapter
  const restore = () => {
    if (previous === undefined) delete client.defaults.adapter
    else client.defaults.adapter = previous
  }
  return { requests, restore }
}
