# Weather Explorer — Requirements Traceability

Maps every requirement from the original assessment PDF (`docs/Practical Test .NET Xtramile Solutions 2026.pdf`) to its PRD ID, component, implementation phase, verifying tests and status. Each status is updated only with actual evidence, such as a test name, command output or a commit.

**Status legend:** Pending · In progress · Done · Deviation (documented) · Blocked

## A. Assessment requirements

| # | Assessment requirement (PDF §) | PRD ID | Component | Phase | Verification | Status |
|---|---|---|---|---|---|---|
| A1 | Onion Architecture, folders allowed (§1) | §3 | One project per layer (Domain, Application, Infrastructure, Api) | 1–5 | Project references; `LayerDependencyTests` (assembly reference allow-lists, `ProjectReferences_PointInwardOnly`, namespace rules incl. Api.Endpoints, `OnlyInfrastructure_UsesQueryablesOrDbContext`) | Done (Phase 5) |
| A2 | Domain: entities, value objects, rules, zero framework deps (§1) | §3, FR-04 | `WeatherExplorer.Domain` | 2 | `LayerDependencyTests` (Domain row) | Done (Phase 2) |
| A3 | Application: CQRS **using MediatR**, requests, handlers, DTOs, FluentValidation, interfaces (§1) | §3, §5 | `WeatherExplorer.Application` | 3 | `LocationQueryHandlerTests`, `GetWeatherQueryHandlerTests`, `WeatherNoteHandlerTests`, `ValidatorTests`, `MediatorPipelineTests`, `LayerDependencyTests` | Done (Phase 3) — Deviation: Mediator.SourceGenerator, assessor acceptance pending |
| A4 | Infrastructure: EF Core DbContext, HTTP clients, repositories (§1) | §3, §5 | `WeatherExplorer.Infrastructure` | 4 | `WeatherNotePersistenceTests`, `CountriesNowCountryServiceTests`, `OpenWeatherMapWeatherServiceTests`, `InfrastructureRegistrationTests` | Done (Phase 4) |
| A5 | API: thin Web API routing through the mediator pipeline (§1) | §3 | `WeatherExplorer.Api/Endpoints` | 5 | `LocationEndpointsTests`, `WeatherEndpointsTests`, `WeatherNoteEndpointsTests` (real pipeline via WebApplicationFactory) | Done (Phase 6) |
| A6 | `GET /api/countries` (§2) | FR-01 | `GetCountriesQuery`, `ICountryService` | 3–5 | `LocationQueryHandlerTests`; `LocationEndpointsTests.GetCountries_ReturnsSortedContract` | Done (Phase 6) |
| A7 | `GET /api/countries/{countryCode}/cities` (§2) | FR-02 | `GetCitiesQuery` | 3–5 | `LocationQueryHandlerTests`; `LocationEndpointsTests` (200/400/404/502/503/504/500) | Done (Phase 6) |
| A8 | `GET /api/weather/{cityName}` via a mediator query (§2) | FR-03 | `GetWeatherQuery`, `IWeatherService` | 3–5 | `GetWeatherQueryHandlerTests`; `WeatherEndpointsTests` (real adapter over fake HTTP; live smoke pending an API key) | Done (Phase 6) — Deviation: `?countryCode=` required |
| A9 | All EF reads use `.AsNoTracking()` (§2) | §5 | `WeatherNoteRepository` | 4 | `WeatherNotePersistenceTests.Reads_DoNotTrackEntities` + code review | Done (Phase 4) |
| A10 | `POST /api/weather/notes` accepts note payload (§2) | FR-06 | `WeatherEndpoints` | 5 | `WeatherNoteEndpointsTests` (201, 400 per field, 400 malformed, 415) | Done (Phase 6) |
| A11 | Dispatches a mediator command (§2) | FR-06 | `CreateWeatherNoteCommand` | 3 | `WeatherNoteHandlerTests`, `MediatorPipelineTests` | Done (Phase 3) |
| A12 | Persists via EF Core (In-Memory or SQLite) (§2) | FR-07, §5 | SQLite in-memory DbContext | 4 | `WeatherNotePersistenceTests` (fresh context, CHECK constraints, keeper lifetime), `InfrastructureRegistrationTests` (cross-scope) | Done (Phase 4) |
| A13 | Returns the created resource identifier (§2) | FR-07 | Endpoint + handler | 5 | `WeatherNoteEndpointsTests.Create_Returns201WithLocation_AndNoteIsRetrievable`, `Create_PersistsBeforeResponding_VerifiedWithFreshDbContext` | Done (Phase 6) |
| A14 | OpenWeatherMap behind `IWeatherService` (§2) | FR-03 | `OpenWeatherMapWeatherService` | 4 | `OpenWeatherMapWeatherServiceTests` (fake handler; live smoke test pending an API key) | Done (Phase 4) |
| A15 | Accept Fahrenheit and convert to Celsius in domain/application (§2) | FR-04 | `TemperatureConverter` | 2 | `TemperatureConverterTests`; applied in `GetWeatherQueryHandler` (`GetWeatherQueryHandlerTests`) | Done (Phase 3) |
| A16 | Payload: location (city, country) (§2) | FR-05 | `WeatherDto` | 3 | `GetWeatherQueryHandlerTests.Handle_CompleteObservation_MapsAllMetrics` | Done (Phase 3) |
| A17 | Payload: time (UTC) (§2) | FR-05 | `observedAtUtc` | 3–4 | Handler test; `OpenWeatherMapWeatherServiceTests.Response_MapsAllFields` (Unix → UTC) | Done (Phase 4) |
| A18 | Payload: wind speed and direction (§2) | FR-05 | `WindSpeedConverter`, `WindDirectionResolver` | 2–4 | `WindConversionTests`; handler test; provider mapping test | Done (Phase 4) |
| A19 | Payload: visibility and pressure (§2) | FR-05 | `WeatherDto` | 3–4 | Handler test; provider mapping test | Done (Phase 4) |
| A20 | Payload: sky conditions (§2) | FR-05 | `skyCondition`, `description` | 3–4 | Handler test; provider mapping test | Done (Phase 4) |
| A21 | Payload: temperature in °F and °C (§2) | FR-05 | `WeatherDto` | 3 | `GetWeatherQueryHandlerTests` (77 °F = 25 °C) | Done (Phase 3) |
| A22 | Payload: dew point and relative humidity (§2) | FR-05 | `DewPointCalculator` | 2–4 | `DewPointCalculatorTests`; handler test; provider mapping test (humidity optional) | Done (Phase 4) |
| A23 | Frontend: load countries into the Country dropdown (§3) | FR-13 | `features/locations` | 8 | `DashboardPage.test.tsx` ("loads countries, then cities…", countries error + retry) | Done (Phase 8) |
| A24 | Frontend: country selection populates City (§3) | FR-13 | `features/locations` | 8 | `DashboardPage.test.tsx` (cities request per country; country change resets city/weather/notes; cities network error + retry) | Done (Phase 8) |
| A25 | Frontend: city selection triggers weather and renders metrics (§3) | FR-13 | `features/weather` | 8 | `DashboardPage.test.tsx` (all metrics rendered, `countryCode` param, encoded city path, stale request aborted, 504 ProblemDetails + retry); `format.test.ts` | Done (Phase 8) |
| A26 | Frontend: UI action executes POST with feedback (§3) | FR-13 | `features/weather-notes` | 8 | `DashboardPage.test.tsx` (local validation sends no request, trimmed POST + success toast + list refresh, duplicate submit → 1 POST, 400 field error + error toast keeps text, notes error + retry, empty state) | Done (Phase 8) |
| A27 | Domain unit tests: freezing, boiling, negative (§4) | FR-10 | UnitTests | 2 | `TemperatureConverterTests` (32, 212, −40, 0, 98.6, absolute zero, invalid) | Done (Phase 2) |
| A28 | Query handlers tested in isolation with mocks (§4) | FR-10 | UnitTests | 3 | `LocationQueryHandlerTests`, `GetWeatherQueryHandlerTests`, `WeatherNoteHandlerTests` (NSubstitute) | Done (Phase 3) |
| A29 | Command handlers verify EF state changes and persistence (§4) | FR-10 | UnitTests | 4 | `WeatherNotePersistenceTests.CreateCommand_PersistsNote_VisibleFromFreshContext` (real SQLite) | Done (Phase 4) |
| A30 | API endpoint / integration tests (§4) | FR-10 | IntegrationTests | 6 | 61 WebApplicationFactory tests (hosts, locations, weather, notes, CORS) | Done (Phase 6) |
| A31 | All automated tests run offline (§4) | FR-10 | All tests | 6, 8 | Backend: every `HttpClient` primary handler intercepted (`ProviderHttpHandler` blocks by default); suite also passes with HTTP(S)_PROXY → 127.0.0.1:9. Frontend: the shared Axios instance's adapter is replaced by `src/test/mockApi.ts` in every network test; unknown routes return 404 | Done (Phase 8) |
| A32 | AI instructions file in the root (§5) | FR-12 | `AGENTS.md`, `CLAUDE.md` | 0 | File present | Done (planning step) |
| A33 | AI file defines architecture, layer boundaries, CQRS patterns and naming (§5) | FR-12 | `AGENTS.md` §3–§8 | 0 | Review | Done (planning step) |
| A34 | GitHub repo containing backend, frontend and tests (§6) | §3 | Repository | 1–12 | `Backend/`, `Frontend/`, both test suites and docs are committed locally on `feature/weather-explorer`; `origin` (github.com/vantian/XtraMileSolutionsTest) has only `main` | Pending (push/merge by the owner) |
| A35 | README: Onion Architecture and CQRS decoupling (§6) | §12 | `README.md` | 12 | README §Architecture: Onion ring ↔ folder table, dependency rule enforced by architecture tests, thin composition root, CQRS request/handler/pipeline flow, Mediator substitution (D-01) | Done (Phase 12) |
| A36 | README: setup, build, run and test instructions (§6) | §12 | `README.md` | 12 | README §Quick start, §Testing, §Docker and Compose, §Firebase. Commands executed in Phases 1–12: `dotnet build/test`, `pnpm install --frozen-lockfile/lint/test/typecheck/build`, `pnpm dev/preview`, `docker build/run`, `docker compose up/down` | Done (Phase 12) |
| A37 | README: EF Core config, state management, design decisions, AI prompt file (§6) | §12 | `README.md` | 12 | README §Persistence (provider, keeper connection, configuration, CHECK constraints, AsNoTracking, limits), §Frontend (state management), §Design decisions, §AI instructions file | Done (Phase 12) |

## B. Enhancements beyond the assessment minimum

| # | Enhancement | PRD ID | Phase | Verification | Status |
|---|---|---|---|---|---|
| E1 | `GET /api/weather/notes` (filtered) and `GET /api/weather/notes/{id}` | FR-08 | 3–5 | Handler tests + `WeatherNoteEndpointsTests` | Done (Phase 6) |
| E2 | Validation/ProblemDetails status mapping | FR-09 | 3, 5 | `ProblemAssert` across all endpoint tests (400/404/405/415/500/502/503/504) | Done (Phase 6) |
| E3 | Manual `.http` files | FR-11 | 5 | `Http/Countries.http`, `Weather.http`, `WeatherNotes.http`, `Cors.http` | Done (Phase 5) |
| E4 | Animated dashboard, responsive, themes, reduced motion | FR-13–17 | 9 | `theme.test.ts`, `motion.test.tsx`, `App.reducedMotion.test.tsx` (OS preference via matchMedia, mutation-checked), theme flow in `DashboardPage.test.tsx`; manual viewport check pending | Done (Phase 9; manual check pending) |
| E5 | Firebase Hosting config and scripts | FR-18, FR-23, FR-24 | 11 | `firebase.json`, `.firebaserc`, pinned `firebase-tools` 15.38.1, `validate:deploy-env` (placeholder/HTTP/localhost rejected, HTTPS accepted; 8 unit tests), `pnpm run deploy`; config verified in the Hosting emulator on Linux. Real deploy pending approval | Done (Phase 11; deploy not performed) |
| E6 | Configurable API URL / env modes / HTTPS | FR-19–21 | 7 | `apiUrl.test.ts`, `environment.test.ts` (HTTPS-or-loopback, normalization, timeout range, aggregated errors); `.env`, `.env.development`, `.env.production`, `.env.example`; `ConfigurationError` screen | Done (Phase 7) |
| E7 | SPA routing | FR-22 | 10–11 | Nginx (Phase 10) and Firebase emulator (Phase 11): deep route `/city/bogor` → app shell (200, no-cache); missing asset/file → 404 | Done (Phase 11) |
| E8 | CORS policy and tests | FR-21, FR-25 | 5–6 | `CorsTests` (7 allowed origins, denied/look-alike, method/header limits, errors 400/404/500/503, Location exposed, override) | Done (Phase 6) |
| E9 | Independent Dockerfiles | FR-26 | 10 | `docker build ./Backend` and `docker build ./Frontend` both succeed; non-root (uid 1654 / 101); health checks healthy; `docker run` smoke checks (health, CORS, 503 without key, SPA fallback, immutable assets, 404s) | Done (Phase 10) |
| E10 | Docker Compose | FR-27 | 10 | `docker compose up --build --wait` on 5080/3000; preflight + POST 201 + GET by `Location` from origin :3000; restart shows ephemeral data; `down` clean | Done (Phase 10) |
| E11 | CountriesNow provider, Motion, Lucide, frontend tests | §2 | 4, 8–9 | CountriesNow: Phase 4 tests; Lucide icons throughout; Motion for React (backdrop, icon, panels, metrics, notes, toasts); 83 offline frontend tests | Done (Phase 9) |
