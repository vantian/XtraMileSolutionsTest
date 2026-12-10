/**
 * Pure rules for the backend API base URL, shared by the browser runtime (`environment.ts`) and the Node deployment
 * validator (Phase 11). Kept free of Vite-specific APIs so plain Node can import it.
 */

/** Hostnames that only ever resolve to the local machine. */
const LOOPBACK_HOSTS = new Set(['localhost', '127.0.0.1', '[::1]'])

/** Result of {@link checkApiBaseUrl}: a normalized URL or a human-readable reason it was rejected. */
export type ApiUrlCheck =
  | { readonly ok: true; readonly url: string; readonly isLoopback: boolean }
  | { readonly ok: false; readonly reason: string }

/**
 * True for loopback hosts (`localhost`, `*.localhost`, `127.0.0.1`, `[::1]`).
 * Plain HTTP is acceptable only for these: traffic never leaves the machine (local dev, local Docker).
 */
export function isLoopbackHost(hostname: string): boolean {
  const host = hostname.toLowerCase()
  return LOOPBACK_HOSTS.has(host) || host.endsWith('.localhost')
}

/**
 * Validates and normalizes `VITE_API_BASE_URL`.
 *
 * Rules: absolute `http`/`https` URL; no credentials, query or fragment; HTTPS required unless the host is loopback
 * (an HTTPS page calling an HTTP API is blocked as mixed content anyway). Trailing slashes are removed so feature code
 * can append paths like `/api/countries` without producing `//`.
 */
export function checkApiBaseUrl(raw: string | undefined): ApiUrlCheck {
  const value = raw?.trim() ?? ''
  if (value === '') {
    return { ok: false, reason: 'VITE_API_BASE_URL is not set.' }
  }

  let url: URL
  try {
    url = new URL(value)
  } catch {
    return { ok: false, reason: `VITE_API_BASE_URL "${value}" is not an absolute URL.` }
  }

  if (url.protocol !== 'http:' && url.protocol !== 'https:') {
    return { ok: false, reason: `VITE_API_BASE_URL must use http or https (got "${url.protocol}").` }
  }

  if (url.username !== '' || url.password !== '' || url.search !== '' || url.hash !== '') {
    return { ok: false, reason: 'VITE_API_BASE_URL must not contain credentials, a query string or a fragment.' }
  }

  const isLoopback = isLoopbackHost(url.hostname)
  if (url.protocol === 'http:' && !isLoopback) {
    return { ok: false, reason: `VITE_API_BASE_URL must use HTTPS for non-local hosts (got "${url.origin}").` }
  }

  const path = url.pathname.replace(/\/+$/, '')
  return { ok: true, url: `${url.origin}${path}`, isLoopback }
}

/**
 * Extra rules for a public deployment (Firebase Hosting), on top of {@link checkApiBaseUrl}: the API must be a real,
 * publicly reachable HTTPS URL — not loopback (a visitor's own machine) and not the committed placeholder.
 * Returns the normalized URL or the reasons it is unacceptable.
 */
export function checkDeployApiUrl(raw: string | undefined): { readonly ok: true; readonly url: string } | { readonly ok: false; readonly problems: readonly string[] } {
  const base = checkApiBaseUrl(raw)
  if (!base.ok) return { ok: false, problems: [base.reason] }

  const problems: string[] = []
  if (base.isLoopback) {
    problems.push(`VITE_API_BASE_URL "${base.url}" points to localhost; visitors of the hosted site cannot reach it.`)
  }
  if (!base.url.startsWith('https://')) {
    problems.push('VITE_API_BASE_URL must use HTTPS for a hosted deployment.')
  }
  if (isPlaceholderApiUrl(base.url)) {
    problems.push(`VITE_API_BASE_URL "${base.url}" is a placeholder; set the real public backend URL.`)
  }
  return problems.length === 0 ? { ok: true, url: base.url } : { ok: false, problems }
}

/**
 * Detects the committed placeholder (`https://your-backend-api.example.com`) and other reserved example domains,
 * so a deployment cannot ship a bundle that points nowhere.
 */
export function isPlaceholderApiUrl(url: string): boolean {
  try {
    const host = new URL(url).hostname.toLowerCase()
    return /(^|\.)example\.(com|org|net)$/.test(host) || host.includes('your-backend')
  } catch {
    return true
  }
}
