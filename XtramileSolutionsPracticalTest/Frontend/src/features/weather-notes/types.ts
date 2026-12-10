/** A saved note as returned by the notes endpoints. */
export interface WeatherNote {
  readonly id: string
  readonly countryCode: string
  readonly cityName: string
  readonly note: string
  /** ISO-8601 UTC creation time; the list is ordered newest first by the backend. */
  readonly createdAtUtc: string
}

/** Body of `POST /api/weather/notes`. */
export interface CreateWeatherNoteRequest {
  readonly countryCode: string
  readonly cityName: string
  readonly note: string
}

/** Same limit as the backend domain (`WeatherNote.MaxNoteLength`); the backend remains the authority. */
export const MAX_NOTE_LENGTH = 1000
