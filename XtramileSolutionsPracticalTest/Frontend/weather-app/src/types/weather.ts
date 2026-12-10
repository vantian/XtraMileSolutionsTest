export interface WeatherDto {
  city: string;
  country: string;
  observedAtUtc: string;
  windSpeedMph: number;
  windDirectionDegrees: number | null;
  windDirection: string | null;
  visibilityMeters: number | null;
  pressureHpa: number;
  skyCondition: string;
  description: string;
  temperatureFahrenheit: number;
  temperatureCelsius: number;
  dewPointFahrenheit: number | null;
  dewPointCelsius: number | null;
  humidityPercent: number;
}
