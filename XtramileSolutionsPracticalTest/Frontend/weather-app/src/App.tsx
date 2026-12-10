import { useEffect, useState } from "react";
import { getErrorMessage } from "./api/apiClient";
import { getCities, getCountries } from "./api/countryApi";
import { getWeather } from "./api/weatherApi";
import { WeatherCard } from "./components/WeatherCard";
import { WeatherNotes } from "./components/WeatherNotes";
import type { CityDto, CountryDto, WeatherDto } from "./types";
import "./App.css";

function App() {
  const [countries, setCountries] = useState<CountryDto[]>([]);
  const [cities, setCities] = useState<CityDto[]>([]);
  const [countryCode, setCountryCode] = useState("");
  const [cityId, setCityId] = useState("");
  const [cityQuery, setCityQuery] = useState("");
  const [weather, setWeather] = useState<WeatherDto | null>(null);
  const [isLoadingCities, setIsLoadingCities] = useState(false);
  const [isLoadingWeather, setIsLoadingWeather] = useState(false);
  const [error, setError] = useState("");

  const selectedCity = cities.find((city) => city.id === cityId);
  const selectedCityName = selectedCity?.name;

  let cityPlaceholder = `Type to search ${cities.length} cities`;
  if (!countryCode) {
    cityPlaceholder = "Select a country first";
  } else if (isLoadingCities) {
    cityPlaceholder = "Loading cities…";
  }

  useEffect(() => {
    const controller = new AbortController();

    getCountries(controller.signal)
      .then(setCountries)
      .catch((error) => {
        if (!controller.signal.aborted) {
          setError(getErrorMessage(error));
        }
      });

    return () => controller.abort();
  }, []);

  useEffect(() => {
    if (!countryCode) {
      return;
    }

    const controller = new AbortController();

    getCities(countryCode, controller.signal)
      .then(setCities)
      .catch((error) => {
        if (!controller.signal.aborted) {
          setError(getErrorMessage(error));
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setIsLoadingCities(false);
        }
      });

    return () => controller.abort();
  }, [countryCode]);

  useEffect(() => {
    if (!selectedCityName) {
      return;
    }

    const controller = new AbortController();

    getWeather(selectedCityName, controller.signal)
      .then(setWeather)
      .catch((error) => {
        if (!controller.signal.aborted) {
          setError(getErrorMessage(error));
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setIsLoadingWeather(false);
        }
      });

    return () => controller.abort();
  }, [selectedCityName]);

  function handleCountryChange(code: string) {
    setCountryCode(code);
    setCities([]);
    setCityId("");
    setCityQuery("");
    setWeather(null);
    setError("");
    setIsLoadingCities(code !== "");
  }

  function handleCityQueryChange(query: string) {
    setCityQuery(query);

    const match = cities.find((city) => city.name.toLowerCase() === query.trim().toLowerCase());
    const matchedId = match?.id ?? "";
    if (matchedId === cityId) {
      return;
    }

    setCityId(matchedId);
    setWeather(null);
    setError("");
    setIsLoadingWeather(matchedId !== "");
  }

  return (
    <main className="app">
      <header>
        <h1>Weather Explorer</h1>
        <p className="hint">Choose a country and a city to see the current weather.</p>
      </header>

      <section className="card picker">
        <label>
          Country
          <select value={countryCode} onChange={(event) => handleCountryChange(event.target.value)}>
            <option value="">Select a country</option>
            {countries.map((country) => (
              <option key={country.code} value={country.code}>
                {country.name}
              </option>
            ))}
          </select>
        </label>

        <label>
          City
          <input
            type="search"
            list="city-options"
            value={cityQuery}
            onChange={(event) => handleCityQueryChange(event.target.value)}
            placeholder={cityPlaceholder}
            disabled={!countryCode || isLoadingCities}
            autoComplete="off"
          />
          <datalist id="city-options">
            {cities.map((city) => (
              <option key={city.id} value={city.name} />
            ))}
          </datalist>
          {cityQuery.trim() !== "" && !selectedCity && (
            <span className="hint">Pick a city from the list.</span>
          )}
        </label>
      </section>

      {error && (
        <p className="message error" role="alert">
          {error}
        </p>
      )}

      {isLoadingWeather && <p className="hint">Loading weather…</p>}

      {weather && !isLoadingWeather && <WeatherCard weather={weather} />}

      {selectedCity && <WeatherNotes key={selectedCity.id} cityId={selectedCity.id} cityName={selectedCity.name} />}
    </main>
  );
}

export default App;
