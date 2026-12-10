import axios, { type AxiosInstance } from 'axios'
import { getEnvironment } from '../config/environment.ts'
import type { ProblemDetails } from '../types/api.ts'

/** Why a request failed, so UI code can choose wording and whether a retry makes sense. */
export type ApiErrorKind = 'network' | 'timeout' | 'http' | 'canceled'

/**
 * The single error type feature code sees. Axios details are hidden; ProblemDetails fields are surfaced so forms can
 * show per-field messages and support can correlate `traceId` with backend logs.
 */
export class ApiError extends Error {
  readonly kind: ApiErrorKind
  readonly status: number | undefined
  readonly fieldErrors: Readonly<Record<string, readonly string[]>>
  readonly traceId: string | undefined

  constructor(
    kind: ApiErrorKind,
    message: string,
    options: { status?: number; fieldErrors?: Readonly<Record<string, readonly string[]>>; traceId?: string } = {},
  ) {
    super(message)
    this.name = 'ApiError'
    this.kind = kind
    this.status = options.status
    this.fieldErrors = options.fieldErrors ?? {}
    this.traceId = options.traceId
  }

  /** True when the request was aborted on purpose (e.g. a newer selection superseded it); never shown to users. */
  get isCanceled(): boolean {
    return this.kind === 'canceled'
  }
}

/** Fallback wording when the backend sent no usable ProblemDetails. */
function messageForStatus(status: number): string {
  if (status === 404) return 'The requested information was not found.'
  if (status === 400 || status === 422) return 'Some of the information provided is not valid.'
  if (status >= 500 && status !== 503 && status !== 504) return 'The server ran into a problem. Please try again.'
  if (status === 503) return 'The weather service is temporarily unavailable. Please try again shortly.'
  if (status === 504) return 'The weather service took too long to respond. Please try again.'
  return `The request failed (status ${status}).`
}

/**
 * Converts anything thrown by Axios (or code around it) into an {@link ApiError}.
 * ProblemDetails `detail` (or `title`) becomes the message because the backend writes it to be user-safe.
 */
export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) {
    return error
  }

  if (axios.isCancel(error)) {
    return new ApiError('canceled', 'The request was canceled.')
  }

  if (axios.isAxiosError<ProblemDetails>(error)) {
    if (error.code === 'ECONNABORTED' || error.code === 'ETIMEDOUT') {
      return new ApiError('timeout', 'The request took too long. Check your connection and try again.')
    }

    const response = error.response
    if (response === undefined) {
      // No response at all: offline, DNS failure, server down, or a CORS rejection (browsers hide which one).
      return new ApiError('network', 'Cannot reach the Weather Explorer service. Check your connection and try again.')
    }

    const problem = typeof response.data === 'object' && response.data !== null ? response.data : undefined
    const message = problem?.detail ?? problem?.title ?? messageForStatus(response.status)
    const options: { status: number; fieldErrors?: Readonly<Record<string, readonly string[]>>; traceId?: string } = {
      status: response.status,
    }
    if (problem?.errors !== undefined) options.fieldErrors = problem.errors
    if (problem?.traceId !== undefined) options.traceId = problem.traceId
    return new ApiError('http', message, options)
  }

  return new ApiError('network', 'Something went wrong while contacting the service.')
}

let client: AxiosInstance | undefined

/**
 * Lazily creates the one Axios instance used by every feature.
 * `withCredentials: false` — the API uses no cookies, and the backend CORS policy does not allow credentials.
 * The base URL comes only from validated configuration; feature code never hardcodes a backend URL.
 */
export function getHttpClient(): AxiosInstance {
  if (client === undefined) {
    const environment = getEnvironment()
    client = axios.create({
      baseURL: environment.apiBaseUrl,
      timeout: environment.apiTimeoutMs,
      withCredentials: false,
      headers: { Accept: 'application/json' },
    })
  }
  return client
}

/** Per-call options: an AbortSignal for cancellation and optional query parameters (undefined values are omitted). */
export interface RequestOptions {
  readonly signal?: AbortSignal
  readonly params?: Readonly<Record<string, string | undefined>>
}

/** GET a JSON resource. @throws {ApiError} on any failure, including cancellation (`kind: 'canceled'`). */
export async function apiGet<T>(path: string, options: RequestOptions = {}): Promise<T> {
  try {
    const response = await getHttpClient().get<T>(path, { ...withSignal(options), params: compact(options.params) })
    return response.data
  } catch (error) {
    throw toApiError(error)
  }
}

/** POST a JSON body and return the JSON response. @throws {ApiError} on any failure. */
export async function apiPost<TResponse, TBody>(path: string, body: TBody, options: RequestOptions = {}): Promise<TResponse> {
  try {
    const response = await getHttpClient().post<TResponse>(path, body, {
      ...withSignal(options),
      headers: { 'Content-Type': 'application/json' },
    })
    return response.data
  } catch (error) {
    throw toApiError(error)
  }
}

/** Adds `signal` only when one was given (Axios' config type does not accept an explicit `undefined`). */
function withSignal(options: RequestOptions): { signal?: AbortSignal } {
  return options.signal === undefined ? {} : { signal: options.signal }
}

/** Drops undefined entries so optional filters are not sent as `key=undefined`. */
function compact(params: RequestOptions['params']): Record<string, string> | undefined {
  if (params === undefined) return undefined
  return Object.fromEntries(Object.entries(params).filter((entry): entry is [string, string] => entry[1] !== undefined))
}
