import type { WeatherDto } from "../types";

interface WeatherCardProps {
  weather: WeatherDto;
}

function formatTemperature(fahrenheit: number | null, celsius: number | null): string {
  if (fahrenheit === null || celsius === null) {
    return "—";
  }
  return `${fahrenheit} °F / ${celsius} °C`;
}

function formatWind(weather: WeatherDto): string {
  const direction = weather.windDirection ? ` ${weather.windDirection} (${weather.windDirectionDegrees}°)` : "";
  return `${weather.windSpeedMph} mph${direction}`;
}

function formatVisibility(meters: number | null): string {
  return meters === null ? "—" : `${(meters / 1000).toFixed(1)} km`;
}

function formatUtcTime(isoDate: string): string {
  return `${new Date(isoDate).toLocaleString(undefined, { timeZone: "UTC" })} UTC`;
}

export function WeatherCard({ weather }: WeatherCardProps) {
  const rows: [string, string][] = [
    ["Time", formatUtcTime(weather.observedAtUtc)],
    ["Sky", `${weather.skyCondition} (${weather.description})`],
    ["Temperature", formatTemperature(weather.temperatureFahrenheit, weather.temperatureCelsius)],
    ["Dew point", formatTemperature(weather.dewPointFahrenheit, weather.dewPointCelsius)],
    ["Humidity", `${weather.humidityPercent}%`],
    ["Wind", formatWind(weather)],
    ["Visibility", formatVisibility(weather.visibilityMeters)],
    ["Pressure", `${weather.pressureHpa} hPa`],
  ];

  return (
    <section className="card">
      <h2>
        {weather.city}, {weather.country}
      </h2>
      <p className="temperature">{weather.temperatureCelsius} °C</p>
      <dl className="weather-details">
        {rows.map(([label, value]) => (
          <div key={label}>
            <dt>{label}</dt>
            <dd>{value}</dd>
          </div>
        ))}
      </dl>
    </section>
  );
}
