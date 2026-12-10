import { useCallback, useEffect, useRef, useState } from 'react'
import { toApiError, type ApiError } from '../api/httpClient.ts'

/** Lifecycle of a remote resource. `idle` means there is nothing to load yet (e.g. no city chosen). */
export type ResourceStatus = 'idle' | 'loading' | 'success' | 'error'

/** What {@link useAsyncResource} returns. `data` is kept during a reload of the same key so lists do not flash. */
export interface AsyncResource<T> {
  readonly status: ResourceStatus
  readonly data: T | undefined
  readonly error: ApiError | undefined
  /** Re-runs the request for the current key (retry button, refresh after a create). */
  readonly reload: () => void
}

/** The outcome of one finished request, tagged with the key and attempt it belongs to. */
interface Settled<T> {
  readonly key: string
  readonly attempt: number
  readonly data: T | undefined
  readonly error: ApiError | undefined
}

/**
 * Loads data for `key` and keeps it in sync with the key.
 *
 * - Each load gets its own `AbortController`; changing the key, retrying or unmounting aborts the previous request, so
 *   the browser stops downloading it and the backend sees the cancellation.
 * - Stale-response protection: a result is stored only if its controller has not been aborted, and it is tagged with
 *   its key/attempt, so a slow response for an old selection can never be shown for the current one.
 * - `idle` and `loading` are derived during render from the key and the last settled result (no synchronous state
 *   updates inside the effect). Cancellations are expected and are never surfaced as errors.
 *
 * @param key identifies the request (e.g. `"weather/ID/Bogor"`); `null` means idle and sends nothing.
 * @param load performs the request; the latest function is used, so it may close over current props.
 */
export function useAsyncResource<T>(key: string | null, load: (signal: AbortSignal) => Promise<T>): AsyncResource<T> {
  const [settled, setSettled] = useState<Settled<T> | null>(null)
  const [attempt, setAttempt] = useState(0)

  // Latest loader without making the effect depend on a new function identity every render.
  const loadRef = useRef(load)
  useEffect(() => {
    loadRef.current = load
  })

  useEffect(() => {
    if (key === null) return undefined

    const controller = new AbortController()
    loadRef.current(controller.signal).then(
      (data) => {
        if (!controller.signal.aborted) setSettled({ key, attempt, data, error: undefined })
      },
      (thrown: unknown) => {
        const error = toApiError(thrown)
        if (controller.signal.aborted || error.isCanceled) return
        setSettled((previous) => ({ key, attempt, data: previous?.key === key ? previous.data : undefined, error }))
      },
    )

    return () => controller.abort()
  }, [key, attempt])

  const reload = useCallback(() => setAttempt((value) => value + 1), [])

  if (key === null) {
    return { status: 'idle', data: undefined, error: undefined, reload }
  }
  const sameKey = settled?.key === key
  if (!sameKey || settled.attempt !== attempt) {
    // In flight: keep the same key's previous data visible during a refresh.
    return { status: 'loading', data: sameKey ? settled.data : undefined, error: undefined, reload }
  }
  return { status: settled.error === undefined ? 'success' : 'error', data: settled.data, error: settled.error, reload }
}
