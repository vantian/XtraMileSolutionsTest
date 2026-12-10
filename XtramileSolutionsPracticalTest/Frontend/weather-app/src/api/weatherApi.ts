import type { WeatherDto, WeatherNoteDto } from "../types";
import { apiGet, apiPost } from "./apiClient";

export function getWeather(cityName: string, signal?: AbortSignal): Promise<WeatherDto> {
  return apiGet<WeatherDto>(`/api/weather/${encodeURIComponent(cityName)}`, signal);
}

export function getWeatherNotes(cityId: string, signal?: AbortSignal): Promise<WeatherNoteDto[]> {
  return apiGet<WeatherNoteDto[]>(`/api/weather/notes?cityId=${encodeURIComponent(cityId)}`, signal);
}

export function createWeatherNote(cityId: string, note: string): Promise<WeatherNoteDto> {
  return apiPost<WeatherNoteDto>("/api/weather/notes", { cityId, note });
}
