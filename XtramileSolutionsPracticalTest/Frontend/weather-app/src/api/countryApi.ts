import type { CityDto, CountryDto } from "../types";
import { apiGet } from "./apiClient";

export function getCountries(signal?: AbortSignal): Promise<CountryDto[]> {
  return apiGet<CountryDto[]>("/api/countries", signal);
}

export function getCities(countryCode: string, signal?: AbortSignal): Promise<CityDto[]> {
  return apiGet<CityDto[]>(`/api/countries/${encodeURIComponent(countryCode)}/cities`, signal);
}
