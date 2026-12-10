/** A country as returned by `GET /api/countries` (ISO 3166-1 alpha-2 code + display name). */
export interface Country {
  readonly code: string
  readonly name: string
}

/** A city as returned by `GET /api/countries/{code}/cities`. */
export interface City {
  readonly name: string
  readonly countryCode: string
}

/** The user's current selection; a weather lookup needs both parts because city names repeat across countries. */
export interface SelectedLocation {
  readonly countryCode: string
  readonly cityName: string
}
