import { checkApiBaseUrl } from './apiUrl.ts'

/**
 * Typed, validated application configuration.
 *
 * Values come from Vite `VITE_*` variables (`.env`, `.env.development`, `.env.production`, or a Docker build arg).
 * They are embedded into the bundle **at build time**: changing them requires a rebuild/redeploy, and setting them on a
 * running container has no effect. Nothing secret may ever be placed here — the bundle is public.
 */
export interface AppEnvironment {
  /** Display name shown in the header and document title. */
  readonly appName: string
  /** Version shown in the footer. */
  readonly appVersion: string
  /** Normalized API origin (and optional path prefix) without trailing slash. */
  readonly apiBaseUrl: string
  /** True when the API is on this machine (local dev or local Docker). */
  readonly isLoopbackApi: boolean
  /** Per-request timeout for API calls, milliseconds. */
  readonly apiTimeoutMs: number
}

/** Raw variable bag (subset of `import.meta.env`). */
export type RawEnvironment = Readonly<Record<string, string | boolean | undefined>>

const DEFAULT_TIMEOUT_MS = 30_000
const MIN_TIMEOUT_MS = 1_000
const MAX_TIMEOUT_MS = 120_000

/** Thrown when configuration is invalid; lists every problem so all can be fixed in one pass. */
export class EnvironmentError extends Error {
  readonly problems: readonly string[]

  constructor(problems: readonly string[]) {
    super(`Invalid frontend configuration:\n- ${problems.join('\n- ')}`)
    this.name = 'EnvironmentError'
    this.problems = problems
  }
}

/**
 * Parses and validates raw variables. Pure (no `import.meta` access) so it can be unit tested with any input.
 * @throws {EnvironmentError} when one or more values are invalid.
 */
export function parseEnvironment(raw: RawEnvironment): AppEnvironment {
  const problems: string[] = []
  const text = (key: string): string | undefined => {
    const value = raw[key]
    return typeof value === 'string' && value.trim() !== '' ? value.trim() : undefined
  }

  const api = checkApiBaseUrl(text('VITE_API_BASE_URL'))
  if (!api.ok) {
    problems.push(api.reason)
  }

  const timeoutText = text('VITE_API_TIMEOUT_MS')
  const timeout = timeoutText === undefined ? DEFAULT_TIMEOUT_MS : Number(timeoutText)
  if (!Number.isInteger(timeout) || timeout < MIN_TIMEOUT_MS || timeout > MAX_TIMEOUT_MS) {
    problems.push(`VITE_API_TIMEOUT_MS must be a whole number between ${MIN_TIMEOUT_MS} and ${MAX_TIMEOUT_MS} (got "${timeoutText}").`)
  }

  if (problems.length > 0 || !api.ok) {
    throw new EnvironmentError(problems)
  }

  return {
    appName: text('VITE_APP_NAME') ?? 'Weather Explorer',
    appVersion: text('VITE_APP_VERSION') ?? '0.0.0',
    apiBaseUrl: api.url,
    isLoopbackApi: api.isLoopback,
    apiTimeoutMs: timeout,
  }
}

let cached: AppEnvironment | undefined

/**
 * Returns the validated configuration for this build, parsing `import.meta.env` once.
 * Called lazily (not at module load) so `main.tsx` can catch {@link EnvironmentError} and render a readable message.
 */
export function getEnvironment(): AppEnvironment {
  cached ??= parseEnvironment(import.meta.env)
  return cached
}
