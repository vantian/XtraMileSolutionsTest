import { apiGet, apiPost } from '../../api/httpClient.ts'
import type { SelectedLocation } from '../locations/types.ts'
import type { CreateWeatherNoteRequest, WeatherNote } from './types.ts'

/** Notes saved for one city, newest first. */
export function fetchNotes(location: SelectedLocation, signal: AbortSignal): Promise<WeatherNote[]> {
  return apiGet<WeatherNote[]>('/api/weather/notes', {
    signal,
    params: { countryCode: location.countryCode, cityName: location.cityName },
  })
}

/** Saves a note; resolves with the stored note (201 Created). */
export function createNote(request: CreateWeatherNoteRequest, signal: AbortSignal): Promise<WeatherNote> {
  return apiPost<WeatherNote, CreateWeatherNoteRequest>('/api/weather/notes', request, { signal })
}
