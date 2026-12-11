# Weather Explorer — Xtramile Solutions Practical Test

- **Backend:** ASP.NET Core 11 Minimal API, Mediator (CQRS), FluentValidation, EF Core with SQLite in-memory
- **Frontend:** React 19, TypeScript, Vite
- **External services:** [CountriesNow](https://countriesnow.space) (countries and cities, loaded once at startup) and [OpenWeatherMap](https://openweathermap.org/api) (current weather)

## Contents

1. [Architecture overview](#1-architecture-overview)
2. [Setup, build, run, and test](#2-setup-build-run-and-test)
3. [Notes](#3-notes)

## Repository structure

```
.
├── Backend/
│   ├── Dockerfile
│   ├── global.json
│   └── XtrailePraticalTest/
│       ├── XtrailePraticalTest.Domain/
│       ├── XtrailePraticalTest.Application/
│       ├── XtrailePraticalTest.Infrastructure/
│       ├── XtrailePraticalTest.Api/
│       └── XtrailePraticalTest.Tests/
├── Frontend/
│   ├── Dockerfile
│   └── weather-app/
├── docker-compose.yml
├── .env.example
```

---

## 1. Architecture overview

### Clean Architecture

I chose Clean Architecture to separate business logic from infrastructure and presentation concerns. Each layer is separated into its own project to maintain clear responsibilities and dependency boundaries.

The Domain layer is intentionally lightweight and has no external framework dependencies. Domain entities protect their business rules through self-validation, ensuring that entities are created in a valid state.

The Application layer is organized by feature rather than grouping all commands, queries, and handlers into shared folders. This makes related business operations easier to locate, maintain, and extend as the application grows.

The Infrastructure layer handles database persistence and external API integrations, while the API layer is responsible for HTTP routing, dependency registration, and response handling.

### CQRS

I use CQRS to separate read and write operations and keep each business operation focused on its own responsibility.

I chose Mediator.SourceGenerator instead of MediatR because it provides a free, open-source implementation of the mediator pattern with compile-time source generation.

API endpoints dispatch commands and queries through Mediator without directly accessing the database or external services. This reduces coupling and allows individual handlers to be tested independently.

### Repository Pattern

I use the Repository Pattern to separate data access from application logic. Repository interfaces are defined in the Application layer, while their implementations are located in the Infrastructure layer.

This allows handlers to focus on business operations without depending directly on Entity Framework Core. It also makes dependencies easier to substitute during unit testing and allows persistence implementations to evolve independently.

I prefer repositories with specific responsibilities rather than introducing unnecessary generic abstractions.

### Validation and Error Handling

FluentValidation is integrated into the Mediator pipeline to validate incoming commands and queries before they reach their handlers.

This keeps input validation separate from business logic and avoids repeating validation code across API endpoints and handlers. Domain-level validation remains responsible for protecting business rules and entity consistency.

I also implemented a custom Result Pattern to minimize the use of exceptions for expected business failures and provide consistent API responses.

Expected failures, such as a city or weather note not being found, are returned explicitly through Result<T>. Exceptions are reserved for situations that require centralized exception handling, including validation exceptions and external service failures.

Application results and handled exceptions are mapped to appropriate HTTP status codes and standardized ProblemDetails error responses.

This approach makes business workflows more predictable, easier to read, and easier to debug.

---

## 2. Setup, build, run, and test

### Prerequisites

**To run with Docker:**

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) or Docker Engine with the Compose plugin (`docker compose`)
- An [OpenWeatherMap API key](https://home.openweathermap.org/api_keys) (the free plan is enough)
- Internet access at startup: the backend downloads the country and city list from CountriesNow when it starts

**To build and run the tests outside Docker, you also need:**

- [.NET SDK 11.0.101](https://dotnet.microsoft.com/download) or a later 11.0.1xx patch (pinned in `Backend/global.json`)
- [Node.js](https://nodejs.org/) 22.12 or later (tested with Node.js 24)
- [pnpm](https://pnpm.io/installation) 11

### Run with Docker

1. Copy the `.env.example` from root and renamed it to `.env` and add your API key:

   ```bash
   cp .env.example .env
   ```

   ```env
   OPENWEATHERMAP_API_KEY=your-openweathermap-api-key
   ```

   `.env` is gitignored. Docker Compose reads it and passes the key to the backend container as the `OpenWeatherMap__ApiKey` environment variable. The key is never baked into an image. If the key is missing, `docker compose` stops with an error that says so.

2. Build and start both containers:

   ```bash
   docker compose up --build
   ```

3. Open the app:

   | Service  | URL                   |
   | -------- | --------------------- |
   | Frontend | http://localhost:3000 |
   | Backend  | http://localhost:5000 |

   The frontend container (nginx) serves the built app and forwards `/api/*` to the backend container.

4. Stop the containers:

   ```bash
   docker compose down
   ```

### Build

| What          | Command                                         | Run from                      |
| ------------- | ----------------------------------------------- | ----------------------------- |
| Backend       | `dotnet build`                                  | `Backend/XtrailePraticalTest` |
| Frontend      | `pnpm build` (type-checks, then writes `dist/`) | `Frontend/weather-app`        |
| Docker images | `docker compose build`                          | repository root               |

### Unit and integration tests

```bash
cd Backend/XtrailePraticalTest
dotnet test
```

The tests run fully offline. CountriesNow and OpenWeatherMap are replaced with fake HTTP handlers, and every test uses its own SQLite in-memory database, so no API key or internet connection is needed.

| Folder                                  | What it covers                                                                                                     |
| --------------------------------------- | ------------------------------------------------------------------------------------------------------------------ |
| `XtrailePraticalTest.Tests/Domain`      | Fahrenheit to Celsius conversion: freezing, boiling, and negative values                                           |
| `XtrailePraticalTest.Tests/Application` | Query handlers with mocked dependencies (NSubstitute) and the create-note command handler against SQLite in-memory |
| `XtrailePraticalTest.Tests/Api`         | End-to-end HTTP tests through `WebApplicationFactory`                                                              |

### Manual API testing

`Backend/XtrailePraticalTest/XtrailePraticalTest.Api/XtrailePraticalTest.Api.http` contains a request for every endpoint. Open it in Visual Studio, Rider, or VS Code (REST Client extension). It targets `http://localhost:5108`; to test the Docker backend, change `@HostAddress` at the top of the file to `http://localhost:5000`.

Send **Cities of Indonesia** first. The weather note requests reuse the city id from that response, so you don't need to copy any ids by hand.

| Method | Endpoint                              | Description                                                                               |
| ------ | ------------------------------------- | ----------------------------------------------------------------------------------------- |
| GET    | `/api/countries`                      | All countries                                                                             |
| GET    | `/api/countries/{countryCode}/cities` | Cities of a country, by 3-letter code (for example `IDN`)                                 |
| GET    | `/api/weather/{cityName}`             | Current weather, in °F and °C                                                             |
| POST   | `/api/weather/notes`                  | Save a note for a city. Body: `{ "cityId": "...", "note": "..." }`. Returns `201 Created` |
| GET    | `/api/weather/notes/{id}`             | One note                                                                                  |
| GET    | `/api/weather/notes?cityId=...`       | All notes for a city, newest first                                                        |

### Good to know

- **Data resets on restart.** The database is SQLite in-memory. Countries and cities are downloaded again on every start, and saved notes are lost when the backend stops.
- **If CountriesNow is unreachable at startup,** the backend still starts, but the country list stays empty until the next restart. The error is in the backend log.

---

## 3. Notes

### EF Core Configuration

I chose EF Core with SQLite In-Memory to support relational database behavior without requiring a separate database server. Read-only queries use AsNoTracking() to reduce unnecessary tracking overhead. All stored data is reset when the application restarts.

### Data and State Management

Country and city data is loaded from the CountriesNow API during startup and stored locally to avoid repeated external API requests. For demonstration purposes, the dataset is limited to Indonesia, Australia, and the United States.

Weather data is retrieved on demand from OpenWeatherMap, while weather notes are persisted through CQRS commands.

The frontend uses React's built-in state management with useState and useEffect, as the application does not require a dedicated state management library.

### Design Decisions

Weather calculations: Temperature conversion is handled in the Domain layer. Dew point is estimated using the Magnus approximation.

Lightweight frontend: I use React, TypeScript, and plain CSS to keep the frontend simple and focused on demonstrating API functionality. API modules are organized by feature, following a similar approach to the backend.

Docker: Both applications are containerized to simplify setup and allow reviewers to run the application without installing additional development tools.

### AI-Assisted Development

I used Claude AI to review my code and architectural decisions, identify potential improvements, and assist with writing unit tests.

The architecture, technology choices, and coding standards were defined by me. AGENTS.md provides development guidelines focused on architectural boundaries, code readability, maintainability, and traceable business logic.

CLAUDE.md references AGENTS.md to maintain consistent development guidelines without duplicating instructions.
