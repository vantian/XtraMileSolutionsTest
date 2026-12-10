import { useCallback, useEffect, useRef, useState } from 'react'
import { ApiError, toApiError } from '../../api/httpClient.ts'
import { useAsyncResource, type AsyncResource } from '../../hooks/useAsyncResource.ts'
import type { SelectedLocation } from '../locations/types.ts'
import { createNote, fetchNotes } from './api.ts'
import type { CreateWeatherNoteRequest, WeatherNote } from './types.ts'

/** Notes for the selected location; idle when nothing is selected. Switching city aborts the previous request. */
export function useWeatherNotes(location: SelectedLocation | null): AsyncResource<WeatherNote[]> {
  const key = location === null ? null : `notes/${location.countryCode}/${location.cityName}`
  return useAsyncResource(key, (signal) => {
    if (location === null) return Promise.reject(new Error('No location selected.'))
    return fetchNotes(location, signal)
  })
}

/** Result of one submit: the saved note, or the error to show (field errors included). */
export type CreateNoteResult = { readonly ok: true; readonly note: WeatherNote } | { readonly ok: false; readonly error: ApiError }

/** What {@link useCreateNote} returns. */
export interface CreateNoteApi {
  readonly submitting: boolean
  /** Sends the note. A second call while one is in flight is rejected without a request (duplicate-submit guard). */
  readonly submit: (request: CreateWeatherNoteRequest) => Promise<CreateNoteResult | undefined>
}

/**
 * Creates notes. The in-flight flag is held in a ref as well as state: state drives the UI, while the ref blocks a
 * double click that arrives before React re-renders the disabled button. Unmounting aborts the request.
 */
export function useCreateNote(): CreateNoteApi {
  const [submitting, setSubmitting] = useState(false)
  const inFlight = useRef(false)
  const controllerRef = useRef<AbortController | null>(null)

  useEffect(() => () => controllerRef.current?.abort(), [])

  const submit = useCallback(async (request: CreateWeatherNoteRequest): Promise<CreateNoteResult | undefined> => {
    if (inFlight.current) return undefined
    inFlight.current = true
    setSubmitting(true)
    const controller = new AbortController()
    controllerRef.current = controller
    try {
      const note = await createNote(request, controller.signal)
      return { ok: true, note }
    } catch (thrown) {
      const error = toApiError(thrown)
      return error.isCanceled ? undefined : { ok: false, error }
    } finally {
      inFlight.current = false
      controllerRef.current = null
      if (!controller.signal.aborted) setSubmitting(false)
    }
  }, [])

  return { submitting, submit }
}
