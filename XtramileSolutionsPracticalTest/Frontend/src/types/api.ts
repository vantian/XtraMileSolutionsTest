/**
 * RFC 9457 ProblemDetails as returned by the backend for every error response.
 * `errors` is present on 400 validation failures and is keyed by camelCase field name (e.g. `cityName`).
 */
export interface ProblemDetails {
  readonly type?: string
  readonly title?: string
  readonly status?: number
  readonly detail?: string
  readonly traceId?: string
  readonly errors?: Readonly<Record<string, readonly string[]>>
}
