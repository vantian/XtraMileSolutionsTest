# Weather Explorer

Xtramile Solutions .NET practical assessment 2026. You pick a country and a city, see the current weather, and save notes for that city.

- **Backend:** .NET 11 Minimal API. It uses Onion/Clean layering, CQRS through Mediator, and EF Core on SQLite in-memory.
- **Frontend:** React 19, TypeScript, Vite, Tailwind v4 and Motion. Each part has its own Docker image; Compose runs both, and Firebase Hosting serves the frontend.

| Document | Purpose |
|---|---|
| [docs/PRD.md](docs/PRD.md) | Scope, requirements, and the decision log (§13, D-01 to D-17) |
| [docs/IMPLEMENTATION_PLAN.md](docs/IMPLEMENTATION_PLAN.md) | The 12 phases, each with the evidence that was actually run |
| [docs/REQUIREMENTS_TRACEABILITY.md](docs/REQUIREMENTS_TRACEABILITY.md) | Every assessment requirement, mapped to code and tests |
| [AGENTS.md](AGENTS.md) / [CLAUDE.md](CLAUDE.md) | AI assistant instructions (see [AI instructions file](#ai-instructions-file)) |

## Contents

- [Quick start](#quick-start)
- [Repository layout](#repository-layout)
- [Architecture](#architecture)
- [API](#api)
- [Persistence (EF Core)](#persistence-ef-core)
- [External providers](#external-providers)
- [Frontend](#frontend)
- [Configuration](#configuration)
- [Testing](#testing)
- [Docker and Compose](#docker-and-compose)
- [Firebase Hosting (frontend)](#firebase-hosting-frontend)
- [CORS and troubleshooting](#cors-and-troubleshooting)
- [Required versus enhancements](#required-versus-enhancements)
- [Design decisions and deviations](#design-decisions-and-deviations)
- [Known limitations and pending items](#known-limitations-and-pending-items)
- [AI instructions file](#ai-instructions-file)
- [Verified toolchain](#verified-toolchain)

## Quick start

**Prerequisites:**
- .NET SDK 11.0.101 (pinned in `Backend/global.json`)
- Node 24 LTS and pnpm 11.8.0 (`corepack enable` or `npm i -g pnpm@11.8.0`)
- Optional: Docker, and an [OpenWeatherMap](https://openweathermap.org/api) API key for live weather

```bash
# 1) Backend — http://localhost:5080
cd Backend
dotnet build
dotnet test
OpenWeatherMap__ApiKey=<your-key> dotnet run --project src/WeatherExplorer.Api   # PowerShell: $env:OpenWeatherMap__ApiKey="<key>"

# 2) Frontend — http://localhost:5173 (second terminal)
cd Frontend
pnpm install --frozen-lockfile
pnpm dev
```

Without an API key, everything works except the current weather. Countries, cities and notes all work, and weather requests return a clear 503 ("Weather provider is not configured"), which the UI shows with a retry button.

To run the whole stack in containers instead, run `docker compose up --build` from the repository root. The app is then at http://localhost:3000 and the API at http://localhost:5080. See [Docker and Compose](#docker-and-compose).

## Repository layout

```text
Backend/                         .NET solution (WeatherExplorer.slnx), Dockerfile, .dockerignore
  global.json                    SDK pin + Microsoft.Testing.Platform runner
  Directory.Build.props          net11.0, nullable, warnings-as-errors, analyzers (shared by all projects)
  Directory.Packages.props       central package versions
  src/WeatherExplorer.Domain/          core model and calculations (no dependencies)
  src/WeatherExplorer.Application/     CQRS requests, handlers, DTOs, validators, ports
  src/WeatherExplorer.Infrastructure/  EF Core/SQLite, repository, provider HttpClients
  src/WeatherExplorer.Api/             Minimal API host and composition root
    Http/                              manual .http request files
  tests/WeatherExplorer.UnitTests/         domain, handlers, validators, persistence, providers, architecture
  tests/WeatherExplorer.IntegrationTests/  WebApplicationFactory: routes, ProblemDetails, CORS, persistence
Frontend/                        React app, Dockerfile, nginx.conf, firebase.json, .firebaserc
  src/features/{locations,weather,weather-notes}/{api,types,hooks,components}
  scripts/validate-deploy-env.ts pre-deploy guard
docs/                            PRD, implementation plan, traceability, assessment brief, master AI prompt
compose.yaml                     local full stack
AGENTS.md, CLAUDE.md             AI assistant rules
```

## Architecture

### Onion / Clean mapping

The assessment asks for Onion Architecture. Onion and Clean Architecture share the same core rule: dependencies point inward only. This solution gives **each layer its own project**, so the inward rule is enforced twice: by the compiler (a project can only use what it references) and by **architecture tests** (`Backend/tests/WeatherExplorer.UnitTests/Architecture`), which also check assembly references and stop `IQueryable`/`DbContext` leaking out of Infrastructure.

| Onion ring | Project | Contains | May depend on |
|---|---|---|---|
| Domain model (core) | `WeatherExplorer.Domain` | `WeatherNote` entity, `CountryCode` value object, temperature/wind/dew-point/compass calculations | nothing (no framework or NuGet references) |
| Domain services / application | `WeatherExplorer.Application` | CQRS requests and handlers, DTOs, FluentValidation validators, the `ValidationBehavior` pipeline, ports (`ICountryService`, `IWeatherService`, `IWeatherNoteRepository`) | Domain |
| Infrastructure (outer) | `WeatherExplorer.Infrastructure` | EF Core DbContext and configuration, repository, typed HttpClients for CountriesNow and OpenWeatherMap, options | Application, Domain |
| UI / API (outer) | `WeatherExplorer.Api` | Minimal API endpoints, ProblemDetails exception handler, CORS, OpenAPI/Scalar, composition | Application; Infrastructure only for DI wiring |

`Program.cs` is a thin composition root: `AddApplication()` → `AddInfrastructure()` → `AddPresentation()` → `InitializeDatabaseAsync()` → `UsePresentation()`.

### CQRS and the Mediator substitution

Every endpoint only maps HTTP to a request and calls `sender.Send(request, cancellationToken)`. Endpoints never touch a DbContext or contain business logic.

- **Queries** (`IQuery<T>`) read data: countries, cities, weather, the notes list, and a note by ID. **Commands** (`ICommand<T>`) change state: creating a note. Each request has exactly one handler, in its feature module under `WeatherExplorer.Application/Modules/*`.
- **Validation** is a single pipeline behavior. It runs every FluentValidation validator for the request and throws a validation exception, which becomes a 400 ProblemDetails response with per-field errors.
- **Library:** the assessment names **MediatR**. This project uses **[Mediator](https://github.com/martinothamar/Mediator)** (`Mediator.SourceGenerator` + `Mediator.Abstractions` 3.0.2), a source-generated mediator: no reflection at runtime, MIT-licensed, and with the same request/handler/pipeline shape. MediatR is not installed. This is a deliberate substitution, not an equivalent (PRD D-01). Because the CQRS shape is the same, swapping back to MediatR would be mechanical. The mediator is registered with a scoped lifetime.

### Errors

A global `IExceptionHandler` turns every failure into RFC 9457 ProblemDetails with a `traceId`, and never includes stack traces, secrets or raw provider responses:

| Status | When |
|---|---|
| 400 | Validation failed: `errors` keyed by camelCase field name |
| 404 | Unknown country, city or note |
| 502 | Malformed provider response |
| 503 | Provider unavailable, rate-limited, or the key is not configured |
| 504 | Provider timeout |
| 500 | Unexpected error (generic message, logged with the trace ID) |

Client cancellations are preserved.

## API

Base URL locally: `http://localhost:5080`. In Development, OpenAPI is at `/openapi/v1.json` and Scalar at `/scalar`. In Production both are disabled.

| Method and route | Purpose | Success |
|---|---|---|
| `GET /api/countries` | All countries `{ code, name }`, sorted by name | 200 |
| `GET /api/countries/{countryCode}/cities` | Cities of a country (ISO alpha-2) | 200 |
| `GET /api/weather/{cityName}?countryCode=XX` | Current weather, see below | 200 |
| `POST /api/weather/notes` | Save a note `{ countryCode, cityName, note }`. The city must belong to the country | 201 + relative `Location` |
| `GET /api/weather/notes?countryCode=&cityName=` | Notes, newest first, optionally filtered | 200 |
| `GET /api/weather/notes/{id}` | One note | 200 |
| `GET /health` | Liveness check, with no network calls | 200 |

The weather response includes:

| Group | Fields |
|---|---|
| Location and time | `cityName`, `countryCode`, `countryName`, `observedAtUtc` |
| Temperature | `temperatureFahrenheit`, `temperatureCelsius`, `feelsLikeCelsius` |
| Wind | `windSpeedKmh`, `windDirectionDegrees`, `windDirection` (16-point compass) |
| Conditions | `visibilityMeters`, `pressureHpa`, `skyCondition`, `description`, `isDaytime` |
| Humidity and dew point | `relativeHumidity`, `dewPointCelsius`, `dewPointIsEstimated` |

The domain does the conversions and keeps full precision; the UI rounds only for display:
- **°F → °C:** `(f − 32) × 5 / 9`
- **mph → km/h:** `× 1.609344`
- **Dew point:** estimated with the Magnus formula (a = 17.62, b = 243.12 °C). It is `null` when humidity is missing or not in (0, 100].

**Manual requests:** `Backend/src/WeatherExplorer.Api/Http/` contains `Countries.http`, `Weather.http`, `WeatherNotes.http` and `Cors.http`, for the VS Code REST Client or Visual Studio/Rider. These are separate from the automated tests.

## Persistence (EF Core)

- **Provider:** `Microsoft.EntityFrameworkCore.Sqlite` with an **in-memory** database: `Data Source=WeatherExplorer;Mode=Memory;Cache=Shared`. The EF Core InMemory provider is deliberately not used, because SQLite enforces real relational behaviour and constraints (PRD D-04).
- **Lifetime:** an in-memory SQLite database exists only while at least one connection is open. A singleton `SqliteKeeperConnection` therefore opens on startup and stays open until shutdown. DbContexts are scoped and open their own connections to the same shared-cache database. The schema is created once with `EnsureCreatedAsync`.
- **Mapping:** done with `IEntityTypeConfiguration<WeatherNote>` in `Infrastructure/Persistence/Configurations`:
  - Required columns, with max lengths (city 150, note 1000).
  - **SQLite CHECK constraints** for the country-code format and trimmed lengths. Length metadata alone is not enforced by SQLite.
  - `NOCASE` collation on the city name.
  - A UTC value converter for `CreatedAtUtc`.
  - An index on (country, city, created).
- **Reads** use `.AsNoTracking()` explicitly. **Writes** await `SaveChangesAsync` before the command returns the created ID. All I/O is async and takes a `CancellationToken`.
- **Limitation:** data is lost when the process or container restarts, so run a **single** backend replica.

## External providers

- **Countries and cities:** [CountriesNow](https://countriesnow.space) `GET api/v0.1/countries`, behind `ICountryService`. One cached snapshot (60 minutes) serves both endpoints. Only successful responses are cached, never failures.
- **Weather:** [OpenWeatherMap Current Weather](https://openweathermap.org/current) with `units=imperial`, behind `IWeatherService`.
  - It uses a typed `HttpClient` with `Microsoft.Extensions.Http.Resilience`: a bounded attempt timeout, one retry, and a circuit breaker.
  - Inputs are URL-encoded.
  - The API key is never logged: HttpClient logging is removed for this client, and the key is redacted from errors.
  - If the key is the placeholder `YOUR_API_KEY`, the service returns 503 without calling the provider.
- The browser never calls either provider directly; the backend is the only client.

## Frontend

- **Stack:** React 19 with strict TypeScript and Vite 8. Styling is Tailwind CSS v4 (`@tailwindcss/vite`, tokens in `src/styles/index.css`), animation is Motion for React, and icons are Lucide React. Banned by AGENTS.md: Bootstrap, Redux, MUI, the Firebase SDK and a Vite proxy.
- **HTTP:** one Axios instance (`src/api/httpClient.ts`) with `withCredentials: false`, the base URL from validated config, and a timeout. Every failure becomes an `ApiError`, with a kind (`network`, `timeout`, `http` or `canceled`), the server's message, field errors and `traceId`.
- **State management:** plain React state and hooks, without a global store.
  - `DashboardPage` owns the selection (country, then city).
  - Each feature has its own hooks, built on one shared `useAsyncResource`. Every request gets an `AbortController`, and changing the key or unmounting aborts it. Results are tagged by key, so a slow response for an old city can never replace the current one.
  - Changing the country clears the city, weather and notes. Choosing a city loads weather and notes in parallel.
  - The note form validates locally, blocks duplicate submits even before the button re-renders as disabled, shows toast feedback, and refreshes the list.
- **States:** every view has loading (skeleton), empty, error (with retry) and success states. Controls are native, labelled and keyboard-accessible.
- **Themes and motion:**
  - The background follows the weather: sunny, cloudy, rainy, night, plus a fallback. Theme changes cross-fade over 700 ms; other transitions take 150–300 ms and animate only transform and opacity.
  - `MotionConfig reducedMotion="user"` plus a CSS `prefers-reduced-motion` rule honour the OS setting, and decorative loops are removed entirely. Nothing depends on animation.
- **Layout:** mobile-first. One column on phones; weather and notes side by side from the `lg` breakpoint.

## Configuration

### Backend

The backend uses `appsettings.json` and `appsettings.Development.json`, plus environment variables (`__` separates sections). User Secrets and external secret stores are not used. Committed files contain placeholders only.

| Setting | Environment variable | Default |
|---|---|---|
| OpenWeatherMap API key | `OpenWeatherMap__ApiKey` | `YOUR_API_KEY` (placeholder → weather returns 503) |
| OpenWeatherMap timeout | `OpenWeatherMap__TimeoutSeconds` | 15 |
| CountriesNow cache | `Countries__CacheDurationMinutes` | 60 |
| Allowed CORS origins | `Cors__AllowedOrigins__0`, `__1`, … | see [CORS](#cors-and-troubleshooting) |
| Database | `Database__ConnectionString` | shared in-memory SQLite |

Local URL: `http://localhost:5080` (`launchSettings.json`). In containers the API listens on `8080`.

### Frontend

Vite reads `.env` (shared), then `.env.development` (`pnpm dev`) or `.env.production` (`pnpm build`), with `.env.*.local` on top. All keys are documented in `.env.example`. **Values are embedded at build time**: changing them means rebuilding, and setting them on a running container has no effect. Never put secrets in `VITE_*` variables; they ship in the public bundle.

| Variable | Purpose |
|---|---|
| `VITE_API_BASE_URL` | Backend origin. HTTPS is required except for loopback hosts. Trailing slashes are removed. |
| `VITE_API_TIMEOUT_MS` | Request timeout (1000–120000, default 30000) |
| `VITE_APP_NAME`, `VITE_APP_VERSION` | Shown in the header and footer |

`src/config/environment.ts` validates these values at startup. If the config is invalid, the page shows a readable configuration error instead of a blank screen.

Ports: dev on 5173 and preview on 4173, both with `strictPort`. Note that `pnpm build` uses `.env.production`, whose committed value is a placeholder. To preview against the local API, run `VITE_API_BASE_URL=http://localhost:5080 pnpm build && pnpm preview`.

## Testing

All automated tests run **offline**. Every provider is replaced by fakes or a fake `HttpMessageHandler` (backend), or by a mocked Axios adapter (frontend). The backend suite also passes with `HTTP(S)_PROXY` pointed at a dead port.

```bash
cd Backend && dotnet test                  # 224 tests (unit + integration)
cd Frontend && pnpm lint && pnpm test      # oxlint (0 warnings allowed) + 91 Vitest/RTL tests
cd Frontend && pnpm typecheck && pnpm build
```

| Area | What is covered |
|---|---|
| Domain | °F→°C (32→0, 212→100, −40→−40, 0→≈−17.7778, 98.6→37, fractional, absolute zero), mph→km/h, compass, dew point (100 %, 0 %, invalid, missing, reference points), `WeatherNote` invariants |
| Application | Query handlers in isolation with NSubstitute, validators, the Mediator validation pipeline |
| Persistence | Real SQLite in-memory with a unique DB per test, verified through a fresh DbContext: command persistence, filtering, ordering, CHECK constraints, no-tracking reads |
| Providers | Mapping, units, timeout, malformed and error responses, key redaction (fake `HttpMessageHandler`) |
| API (`WebApplicationFactory`) | Routes and status codes, ProblemDetails shape, `Location` header, CORS (7 allowed origins, denied and look-alike origins, preflight, headers on error responses, config override) |
| Architecture | Layer dependencies (Domain → nothing, Application → Domain, and so on) |
| Frontend | Config and URL validation, the HTTP error mapping, the full selection flow, stale-request cancellation, all metrics, note validation, submit, duplicate-submit guard, failure, error and retry states, themes, reduced motion (including the OS media query), toasts |

Tests follow Arrange–Act–Assert, with comments.

## Docker and Compose

Each image builds independently from its own context:

```bash
docker build -t weather-explorer-api ./Backend
docker run --rm -p 5080:8080 -e OpenWeatherMap__ApiKey=<key> weather-explorer-api

docker build -t weather-explorer-web --build-arg VITE_API_BASE_URL=http://localhost:5080 ./Frontend
docker run --rm -p 3000:8080 weather-explorer-web
```

- **API image:** builds with `dotnet/sdk:11.0.101` and runs on `dotnet/aspnet:11.0.1`.
  - It runs as a non-root user on port 8080, without HTTPS redirection (TLS is terminated in front of the container).
  - The health check calls `/health` using bash's `/dev/tcp`, because the runtime image has no curl or wget.
  - The API key is supplied **only at run time**.
- **Web image:** builds with `node:24.13-alpine`, pinned pnpm and `--frozen-lockfile`, then runs on `nginx-unprivileged:1.29-alpine`, non-root, on port 8080, with no Node in the runtime image.
  - Routing: client routes fall back to the app shell, and missing files return 404.
  - Caching: `index.html` gets `no-cache`, and hashed `/assets` are `immutable` for a year. Responses are gzipped.
  - Health check: `/healthz`.

**Compose** (`compose.yaml`):

```bash
# optional: live weather — put OPENWEATHERMAP_API_KEY=<key> in an (untracked) root .env file or your shell
docker compose up --build      # web http://localhost:3000, API http://localhost:5080
docker compose down
```

- **Ports:** `5080:8080` (API) and `3000:8080` (web). The frontend waits until the backend is healthy.
- **Networking:** the browser calls the API at the **host** URL `http://localhost:5080`, baked in at build time. It cannot use `http://backend:8080`, because that name only resolves between containers.
- **CORS:** `http://localhost:3000` is already in the default CORS list.

## Firebase Hosting (frontend)

The frontend is a static site on Firebase Hosting, with site and target `vantian-xtramile-demo`. There are no Functions, Auth or Firestore, and the Firebase SDK is not used. The backend must be hosted elsewhere on a public **HTTPS** URL, and that origin must be in the backend's CORS list. Both Firebase origins (`https://vantian-xtramile-demo.web.app` and `https://vantian-xtramile-demo.firebaseapp.com`) are already in the list.

Files in `Frontend/`:
- **`firebase.json`:**
  - Serves `dist`.
  - Extensionless paths (`^/[^.]*$`) are rewritten to `/index.html` for client-side routing, so a missing file such as `/assets/x.js` returns a real 404.
  - HTML and other files get `Cache-Control: no-cache`; hashed `/assets/**` get `public, max-age=31536000, immutable`.
  - Basic security headers are set.
- **`.firebaserc`:** maps the hosting target `vantian-xtramile-demo` to the site of the same name in project `vantian-xtramile-demo`. The project ID is an assumption; see [pending items](#known-limitations-and-pending-items).
- **`firebase-tools`:** a pinned dev dependency (`pnpm exec firebase …`), so no global install is needed.

Deploying requires the Firebase project and site to exist, and you must be signed in (`pnpm exec firebase login`):

```bash
cd Frontend
# Vite embeds the API URL at BUILD time; set the real public backend URL (or put it in .env.production)
VITE_API_BASE_URL=https://<your-backend-host> pnpm run deploy
```

`pnpm run deploy` runs three steps and stops at the first failure:
1. `validate:deploy-env` resolves `VITE_API_BASE_URL` exactly as the production build will, and refuses the committed placeholder, plain HTTP and localhost.
2. `pnpm build`.
3. `firebase deploy --only hosting:vantian-xtramile-demo`.

Use `pnpm run deploy`, not `pnpm deploy`: `pnpm deploy` is a built-in pnpm command and would not run this script. To check a URL without deploying, run `pnpm run validate:deploy-env`.

To preview locally, run `pnpm build && pnpm run serve:firebase`, which starts the Hosting emulator at http://127.0.0.1:5000.

The emulator has two quirks:
- **Windows:** header rules (`Cache-Control` and the security headers) are not applied. Its static server builds glob patterns with Windows path separators, so they never match. Production hosting is unaffected, and so is the emulator on macOS, Linux or WSL.
- **404s:** Firebase applies header rules regardless of status code, so a 404 under `/assets/` also carries the immutable header. This is harmless: deploys are atomic, and a content-hashed name never changes meaning.

## CORS and troubleshooting

The policy is called `FrontendCorsPolicy`. It is bound to the strongly typed `Cors:AllowedOrigins` and validated at startup:
- Origins contain scheme, host and port only. Wildcards and an empty list are rejected, and trailing slashes are trimmed.
- Methods `GET` and `POST`; headers `Content-Type` and `Accept`; `Location` is exposed.
- No credentials, and a preflight max-age of 3600 s.
- Error responses keep their CORS headers.

The middleware order is `UseExceptionHandler` → `UseStatusCodePages` → `UseRouting` → `UseCors` → endpoints. **CORS is not authentication.**

Default allowed origins:

| Origin | Used by |
|---|---|
| `http://localhost:5173`, `https://localhost:5173` | Vite dev |
| `http://localhost:4173` | Vite preview |
| `http://localhost:5000` | Firebase Hosting emulator |
| `http://localhost:3000` | Docker / Compose frontend |
| `https://vantian-xtramile-demo.web.app`, `https://vantian-xtramile-demo.firebaseapp.com` | Firebase Hosting |

To replace the list, set indexed variables: `Cors__AllowedOrigins__0=https://my-site.example`, `Cors__AllowedOrigins__1=…`. Setting only `__0` replaces only the first entry; the others stay.

| Symptom in the browser | Likely cause and fix |
|---|---|
| "blocked by CORS policy: No 'Access-Control-Allow-Origin'" | The page's origin isn't in the list. Add it exactly (scheme, host and port; no path or trailing slash) and restart the API. |
| "Cannot reach the Weather Explorer service" | The API isn't running, the wrong `VITE_API_BASE_URL` was built in (rebuild after changing it), or the browser is hiding a CORS rejection; check DevTools → Network. |
| HTTPS page calling an `http://` API fails | Mixed content: hosted frontends need an HTTPS API. The validator and the deploy script enforce this. |
| Weather returns 503 "not configured" | Set `OpenWeatherMap__ApiKey` (or `OPENWEATHERMAP_API_KEY` for Compose). |
| Notes disappear | Expected after an API restart: the database is in-memory. |

## Required versus enhancements

**Required by the assessment** (all are traced in [REQUIREMENTS_TRACEABILITY.md](docs/REQUIREMENTS_TRACEABILITY.md), A1–A37):
- Onion layers.
- CQRS with a mediator.
- Countries, cities and weather endpoints, plus `POST` for notes.
- EF Core with `AsNoTracking` reads.
- `IWeatherService` and °F→°C in the domain, with the full weather payload.
- The four-step frontend workflow.
- Unit, handler, persistence and API tests, all offline.
- The AI instructions file, the GitHub repository and this README.

**Enhancements beyond the minimum** (E1–E11):
- **Notes:** read endpoints (list and by ID).
- **Errors:** ProblemDetails mapped across all status codes.
- **API extras:** `.http` files, the health endpoint, OpenAPI/Scalar.
- **Weather extras:** dew point estimation, wind direction and day/night.
- **Frontend:** animated weather themes with reduced-motion support.
- **Configuration and CORS:** validated configuration and a CORS policy with tests.
- **Delivery:** Docker images, Compose, and Firebase Hosting config with a guarded deploy script.
- **Data source:** CountriesNow as the country and city source.

## Design decisions and deviations

All decisions are in [PRD §13](docs/PRD.md). The ones that change what an assessor might expect:

| ID | Decision |
|---|---|
| D-01 | **Mediator** (source-generated) instead of MediatR; the same CQRS shape |
| D-02 | Onion is implemented as Clean-style layers, one project each, with boundaries enforced by project references and architecture tests |
| D-03 | `GET /api/weather/{cityName}` **requires `?countryCode=`**, because city names repeat across countries |
| D-04 | SQLite in-memory instead of EF Core InMemory (the assessment allows either) |
| D-07 | An unknown location on `POST` is a 400 validation error; on `GET` it is a 404 |
| D-08 | Extra response fields: `dewPointIsEstimated` and `windDirection` |
| D-10 | OpenWeatherMap 400/404 → not found; 401/429/5xx → 503; placeholder key → 503 without a call |
| D-11 | `Location` header is relative (`/api/weather/notes/{id}`) |
| D-14 | Frontend linting uses **oxlint** (the current Vite template's choice) instead of ESLint |
| D-15 | The Firebase project ID is assumed to equal the site ID (`vantian-xtramile-demo`) |
| D-16 | `firebase-tools` is pinned to 15.38.1, respecting pnpm's minimum-release-age gate; optional install scripts are denied |
| D-17 | The Firebase SPA rewrite uses a regex, so missing files 404, the same as Nginx |

## Known limitations and pending items

- **Firebase project ID:** assumed to be `vantian-xtramile-demo` (D-15). If it differs, edit `Frontend/.firebaserc`.
- **Production API URL:** no public HTTPS backend has been chosen yet. `.env.production` contains a placeholder that the deploy script refuses.
- **Deployment:** **not performed.** Creating Firebase resources and running `pnpm run deploy` both need the project owner's explicit approval and a signed-in Firebase CLI.
- **Assessor acceptance:** pending for the Mediator substitution (D-01) and the required `countryCode` (D-03).
- **Live weather:** verified offline with fakes. A live OpenWeatherMap call needs a real key, which was not available during development.
- **Data persistence:** the SQLite in-memory database is lost on restart. Run a single backend replica.
- **CountriesNow:** a free third-party service; outages surface as 502, 503 or 504 with a retry option in the UI.
- **Bundle size:** about 139 kB gzip, mostly Motion. It could be trimmed with `LazyMotion` if it matters.

## AI instructions file

[`AGENTS.md`](AGENTS.md) is the AI assistant rulebook required by assessment §5. It defines:
- the architecture and layer boundaries;
- the CQRS and Mediator patterns;
- C# and TypeScript naming and documentation conventions;
- the persistence, provider, error, CORS, configuration, Docker and Firebase rules;
- the testing rules, including that tests run offline.

[`CLAUDE.md`](CLAUDE.md) is one line, `@AGENTS.md`, so Claude Code loads the same rules automatically; other assistants read `AGENTS.md` directly. The master prompt used to drive the work is in [`docs/AI_PROMPT.md`](docs/AI_PROMPT.md).

## Verified toolchain

The versions below were verified on 2026-12-10.

| Tool / package | Version |
|---|---|
| .NET SDK (pinned in `Backend/global.json`, latestPatch roll-forward) / target | 11.0.101 / net11.0 |
| Microsoft.EntityFrameworkCore.Sqlite | 11.0.1 |
| Mediator.SourceGenerator / Mediator.Abstractions | 3.0.2 |
| FluentValidation (+ DependencyInjectionExtensions) | 12.2.0 |
| Microsoft.AspNetCore.OpenApi / Scalar.AspNetCore | 11.0.1 / 3.4.4 |
| Microsoft.Extensions.Http.Resilience | 11.1.0 |
| xunit.v3 (Microsoft.Testing.Platform runner) / NSubstitute / Mvc.Testing | 4.0.4 / 6.2.0 / 11.0.1 |
| Node / pnpm | 24 LTS (24.23.0 locally, `node:24.13-alpine` in Docker) / 11.8.0 |
| React / TypeScript / Vite / Vitest | 19.3.1 / 7.0.2 / 8.4.2 / 5.1.2 |
| Tailwind CSS / Motion / Lucide React / Axios | 4.3.5 / 15.0.2 / 1.89.0 / 1.22.0 |
| oxlint / firebase-tools | 1.97.0 / 15.38.1 |
| Container images | `dotnet/sdk:11.0.101`, `dotnet/aspnet:11.0.1`, `node:24.13-alpine`, `nginxinc/nginx-unprivileged:1.29-alpine` |
| Docker | 29.7.2 |

`dotnet test` uses the Microsoft.Testing.Platform runner, opted into in `Backend/global.json`; xunit.v3 requires it on the .NET 10+ SDK. Backend package versions are pinned centrally in `Backend/Directory.Packages.props`, and frontend versions are exact in `Frontend/package.json`.
