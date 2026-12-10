# Weather Explorer — Implementation Plan

Companion to `docs/PRD.md` (v1.3) and `AGENTS.md`. Phases run one at a time. A phase is complete only after its acceptance checks have actually passed, with the evidence recorded in `docs/REQUIREMENTS_TRACEABILITY.md`.

**Status legend:** Pending · In progress · Done · Blocked

| Phase | Title | Depends on | Status |
|---|---|---|---|
| 1 | Foundation | — | Done (2026-12-10) |
| 2 | Domain | 1 | Done (2026-12-10) |
| 3 | Application CQRS | 2 | Done (2026-12-10) |
| 4 | Infrastructure | 3 | Done (2026-12-10) |
| 5 | Presentation | 4 | Done (2026-12-10) |
| 6 | Offline backend tests | 5 | Done (2026-12-10) |
| 7 | Frontend foundation | 1 | Pending |
| 8 | Frontend features | 5, 7 | Pending |
| 9 | Animated UI | 8 | Pending |
| 10 | Docker | 6, 9 | Pending |
| 11 | Firebase | 9 | Pending |
| 12 | QA and delivery | all | Pending |

---

## Phase 1 — Foundation

**Tasks**
- Check that the .NET 11 SDK is installed (`dotnet --list-sdks`) and that EF Core 11 Sqlite, Mediator.SourceGenerator/Abstractions, FluentValidation, Scalar, xUnit, NSubstitute and Microsoft.AspNetCore.Mvc.Testing support net11.0. Check that the `sdk:11.0`/`aspnet:11.0` container tags exist. Pin the verified versions and do not silently downgrade.
- Create `Backend/` with `global.json`, `WeatherExplorer.slnx`, `Directory.Build.props` (nullable, implicit usings, TreatWarningsAsErrors for docs where practical), `Directory.Packages.props` (central package versions), `src/WeatherExplorer.Api`, `tests/WeatherExplorer.UnitTests` and `tests/WeatherExplorer.IntegrationTests`.
- Create the empty layer folders, following PRD §3.
- Root: `.editorconfig` (C# naming rules, file-scoped namespaces), `.gitignore`, and a README skeleton.
- Check the Node LTS and pnpm versions. The Frontend scaffold is created in Phase 7.

**Expected files:** `Backend/global.json`, `Backend/WeatherExplorer.slnx`, `Backend/Directory.Build.props`, `Backend/Directory.Packages.props`, the 3 csproj files, `.editorconfig`, `.gitignore`, `README.md`.

**Acceptance:** `dotnet build` (from Backend) succeeds. `dotnet test` runs and exits 0. The versions are recorded in the README.

**Risks:** .NET 11 or a package lacks net11.0 support. In that case stop and report; do not downgrade.

**Evidence (2026-12-10)**
- **SDK:** 11.0.101 is installed, and `global.json` pins it with latestPatch roll-forward.
- **Packages:** every package has a stable net11.0-compatible release; the versions are in `Directory.Packages.props` and the README.
- **Container tags:** `sdk:11.0.101`, `aspnet:11.0.1`, `node:24.13-alpine` and `nginxinc/nginx-unprivileged:1.29-alpine` were confirmed with `docker manifest inspect`.
- **Build:** `dotnet build` succeeds with 0 warnings and 0 errors (TreatWarningsAsErrors, latest-recommended analyzers, XML docs required).
- **Tests:** `dotnet test` exits 0 with 1 passed and 0 failed (`HostStartupTests.UnknownRoute_ReturnsNotFound`). The unit test project has no tests until Phase 2.
- **Deviations:**
  - xunit.v3 4.x needs Microsoft.Testing.Platform, so `global.json` opts in through `"test": {"runner": "Microsoft.Testing.Platform"}`, and `Microsoft.NET.Test.Sdk`/`xunit.runner.visualstudio` were removed.
  - The empty layer folders are not created, because git does not track empty folders. They appear as each phase adds files.
  - CA1707 is disabled under `Backend/tests/` so test names can follow the `Method_Scenario_Result` convention.
- **Observed once:** the first `dotnet test` straight after a rebuild reported an MTP handshake mismatch (exit 12). The next two runs passed cleanly. If it recurs, run `dotnet build` and then `dotnet test --no-build`.

## Phase 2 — Domain

**Tasks**
- `Domain/Entities/WeatherNote` (Id, CountryCode, CityName, Note, CreatedAtUtc, with a factory that enforces invariants).
- `Domain/Services/TemperatureConverter` (°F→°C), `WindSpeedConverter` (mph→km/h), `WindDirectionResolver` (degrees→16-point compass) and `DewPointCalculator` (Magnus, a = 17.62 and b = 243.12 °C; null when humidity is missing or ≤ 0 or > 100).
- Value objects where they help, e.g. `CountryCode` (two uppercase ASCII letters).

**Tests:** conversion of 32, 212, -40, 0, 98.6 and fractional values; dew point at 100 % (equals temperature), at 0 %/invalid/missing (null), and at known reference points; wind conversion and compass boundaries; WeatherNote invariants.

**Acceptance:** Domain has no `using` of ASP.NET, EF or third-party namespaces, and the unit tests pass.

**Evidence (2026-12-10)**
- **Domain code:** `WeatherNote` (GUID v7, UTC-only, trimmed and length-checked), the `CountryCode` value object, `TemperatureConverter`, `WindSpeedConverter`, `WindDirectionResolver` and `DewPointCalculator`.
- **Build:** `dotnet build` has 0 warnings and 0 errors.
- **Tests:** `dotnet test` exits 0 with 67 passed and 0 failed: 66 unit tests and 1 integration test.
- **Boundary check:** `Architecture/DomainLayerTests` uses reflection to confirm Domain signatures reference only `System.*` and Domain types.
- **Test correction:** one hand-computed dew point reference value (−5 °C, 80 %) was wrong. It was corrected to −7.9174 °C after checking the Magnus formula by hand; the code was unchanged.

## Phase 3 — Application CQRS and validation

**Tasks**
- Interfaces: `ICountryService`, `IWeatherService` (returns a provider-neutral imperial observation model) and `IWeatherNoteRepository` (`AddAsync`, `SaveChangesAsync`, or an explicit `AddAndSaveAsync`; `GetByIdAsync`; `ListAsync(countryCode, cityName)`).
- Modules:
  - Countries: `GetCountriesQuery`.
  - Cities: `GetCitiesQuery`.
  - Weather: `GetWeatherQuery(cityName, countryCode)` and `WeatherDto`.
  - WeatherNotes: `CreateWeatherNoteCommand`, `GetWeatherNotesQuery` and `GetWeatherNoteByIdQuery`.
- Validators: country code is two ASCII letters; city is trimmed, non-empty and at most 150 characters; note is trimmed, non-empty and at most 1000 characters. The create handler checks the country and city through `ICountryService`.
- `Common/Behaviors/ValidationBehavior` (an `IPipelineBehavior`). `Common/Exceptions`: `ValidationException` mapping, `NotFoundException`, `UpstreamException` (malformed/unavailable/timeout variants).
- Explicit mapping methods; `TimeProvider` for timestamps.

**Tests:** query handlers with NSubstitute fakes; validator rule tests; pipeline behaviour short-circuits on invalid input.

**Acceptance:** the unit tests pass, and Application references Domain only.

**Evidence (2026-12-10)**
- **Mediator 3.0.2:** the API was checked against the package DLL: `IQuery<T>`/`ICommand<T>`, `ValueTask` handlers, and `IPipelineBehavior` with a `(message, ct)` delegate. `AddApplication()` registers Mediator as scoped with `ValidationBehavior<,>` as the only pipeline behavior.
- **Modules:** Countries, Cities, Weather and WeatherNotes, each with a query/command, handler, validator and DTOs. `ICountryService`, `IWeatherService` (a provider-neutral imperial `WeatherObservation`) and `IWeatherNoteRepository` (`AddAsync` commits).
- **Exceptions:** `NotFoundException` (404) and `UpstreamServiceException` with `UpstreamFailureKind` (502/503/504). Validation uses FluentValidation's `ValidationException` (400).
- **Build:** `dotnet build` has 0 warnings and 0 errors.
- **Tests:** `dotnet test` exits 0 with 118 passed and 0 failed (117 unit, 1 integration).
- **Mediator wiring:** `MediatorPipelineTests` builds the real source-generated container with `ValidateOnBuild` and `ValidateScopes`, and checks that the validation step runs before the handler.
- **Boundary check:** `LayerDependencyTests` covers Domain and Application. A violation was injected temporarily (an Application type returning an ASP.NET `IResult`); the test failed as expected and the file was removed.
- **Not wired yet:** `AddApplication()` is not called from `Program.cs` yet. It is wired in Phase 5, once the Infrastructure implementations exist, because the Development host's startup DI validation would otherwise fail.

## Phase 4 — Infrastructure and persistence

**Tasks**
- `Persistence/WeatherExplorerDbContext`, `WeatherNoteConfiguration` (required columns, lengths, SQLite CHECK constraints, index on CountryCode+CityName), a `SqliteKeeperConnection` singleton (opened at startup, disposed at shutdown) and a schema initializer (`EnsureCreatedAsync` once).
- `Repositories/WeatherNoteRepository`: every read uses `AsNoTracking()`; lists are ordered newest first.
- `Services/CountriesNowCountryService`: first verify the live API contract manually. It maps ISO-2 codes and names, sorts and deduplicates, and caches successes only (`IMemoryCache`).
- `Services/OpenWeatherMapWeatherService`: a typed HttpClient with `units=imperial`, URL-encoded `q={city},{countryCode}`, a timeout and transient retry for GET only, maps errors to 502/503/504 exceptions, and redacts the key.
- `Options/*` with `ValidateOnStart` data annotations.

**Tests:** repository tests against real SQLite in-memory (unique DB name) that verify data with a fresh context; provider tests through a fake `HttpMessageHandler` (mapping, units, 404, 429, 5xx, timeout, malformed JSON, cache-only-success).

**Acceptance:** the tests pass offline, and no `IQueryable` leaves Infrastructure.

**Evidence (2026-12-10)**
- **CountriesNow contract (checked manually):** `GET api/v0.1/countries` returns `{error,msg,data:[{iso2,iso3,country,cities[]}]}` for 227 countries in about 970 KB. The codes are clean and unique, Bogor and Boston are both listed, six countries have no cities, and an unknown path returns a 404 with `error:true`. One cached request serves both countries and cities, and only successful responses are cached.
- **OpenWeatherMap:** implemented against the documented Current Weather contract with `units=imperial`. No API key was available, so **the live smoke test is still pending**.
- **Persistence:**
  - `SqliteKeeperConnection` is a singleton that keeps the database alive. `WeatherExplorerDbContext` is scoped and `DatabaseInitializer` calls `EnsureCreatedAsync` once.
  - `WeatherNoteConfiguration` adds CHECK constraints, uses NOCASE matching for city names, has a UTC value converter, and indexes (CountryCode, CityName, CreatedAtUtc).
  - `WeatherNoteRepository` uses `AsNoTracking` for every read.
- **Resilience:** the standard resilience handler is configured with the attempt timeout from config, a total timeout of twice that, and one retry. The OpenWeatherMap client's default HTTP logging is removed because request URIs contain the API key.
- **Build:** `dotnet build` has 0 warnings and 0 errors.
- **Tests:** `dotnet test` exits 0 with 162 passed and 0 failed. All of them are offline: they use a fake `HttpMessageHandler`, real SQLite in-memory databases with unique names, and `.invalid` hosts in the DI test.

## Phase 5 — Presentation

**Tasks**
- Endpoint groups: `CountryEndpoints`, `WeatherEndpoints` and `WeatherNoteEndpoints`, following the exact PRD §4 routes, plus `GET /health`.
- `POST /api/weather/notes` returns `201` with a `Location` of `/api/weather/notes/{id}`.
- A `GlobalExceptionHandler` (`IExceptionHandler`) with `AddProblemDetails`, mapping each exception type to its status code.
- `CorsOptions` (validated), `FrontendCorsPolicy`, and middleware in the order `UseExceptionHandler` → `UseRouting` → `UseCors` → endpoints.
- OpenAPI + Scalar in Development; no HTTPS redirection.
- `Program.cs` calls only composition extensions.
- `Http/Countries.http`, `Weather.http`, `WeatherNotes.http` and `Cors.http` (success, invalid, not found, create→get, allowed/disallowed origins, OPTIONS preflight, /health).

**Acceptance:** `dotnet build` succeeds, the app starts on `http://localhost:5080`, and `/health` returns 200. A manual live smoke test runs only if an API key is available.

**Evidence (2026-12-10)**
- **Build and tests:** `dotnet build` has 0 warnings and `dotnet test` passes 163 of 163, including the new `LayerDependencyTests` rule for Presentation.Endpoints.
- **Startup:** the app started on `http://localhost:5080`, `/health` returned 200 `Healthy`, `/openapi/v1.json` lists all 5 API paths, and `/scalar` returns 200.
- **Live smoke matrix (curl, live CountriesNow):**
  - Countries: 200.
  - Cities: 200 for `id`, 400 for `IDN`, 404 for `ZZ`.
  - Weather: 400 without `countryCode` and 503 "not configured" with the placeholder key.
  - Routing: unknown route 404 and DELETE 405, both as ProblemDetails.
  - Notes: POST 201 with `id` and relative `Location`; invalid input 400; malformed JSON 400; case-insensitive list 200; city without country 400; unknown ID 404.
- **CORS checks:**
  - Preflights are answered with 204, Max-Age 3600, methods GET,POST and headers Content-Type,Accept.
  - Allowed origins (5173, 3000, web.app, firebaseapp.com) get `Access-Control-Allow-Origin`. A disallowed origin does not.
  - 400 and 503 error responses keep their CORS headers.
  - The `Cors__AllowedOrigins__0` environment override works (it replaces index 0 only).
  - `*` stops startup with an `OptionsValidationException`.
- **No key leak:** the run log contains no `appid` or key text.
- **Still pending:** the live weather 200 needs an OpenWeatherMap key.

## Phase 6 — Offline backend test suite

**Tasks:** WebApplicationFactory integration tests with every provider replaced and a unique SQLite DB per factory. They cover routes, status codes, ProblemDetails shape, validation errors, persistence (create then get), 404s, provider failure mapping, CORS (localhost, Docker :3000 and Firebase origins; a disallowed origin; GET and POST preflight; CORS headers on error responses; config override), and architecture boundary tests (namespace dependency checks by reflection).

**Acceptance:** `dotnet test` passes with the network disabled or unreachable, and the results are recorded.

**Evidence (2026-12-10)**
- **Results:** `dotnet test` exits 0 with 224 passed and 0 failed: 163 unit and 61 integration tests, in about 5 s.
- **Offline proof:** the same suite passes with `HTTP_PROXY`/`HTTPS_PROXY`/`ALL_PROXY` pointed at `http://127.0.0.1:9`, so any real outbound request would fail.
- **Test host:** `WeatherApiFactory` boots the real `Program` in the `Testing` environment with `ValidateOnBuild` and `ValidateScopes` on and a unique SQLite database per factory. It replaces the primary handler of every `HttpClient` with `ProviderHttpHandler`, which refuses requests by default, and swaps in fake providers. The weather success test runs the real OpenWeatherMap adapter over a fake HTTP response.
- **Coverage:** health, 404/405 ProblemDetails, interception of real provider calls (503), and startup failure on invalid configuration (CORS `*` and paths, zero timeout, empty connection string). Locations: 200/400/404/502/503/504/500 with no secret leak. Weather: every metric end to end, provider 404, placeholder key returning 503 with no call, validation, and gateway statuses. Notes: 201 + relative `Location` + GET, a fresh-DbContext persistence check, filter and order, per-field 400s, lengths, malformed JSON 400, wrong content type 415, and 404. CORS: 7 allowed origins, denied and look-alike origins, method and header limits, CORS headers on 400/404/500/503, exposed `Location`, and the index override.
- **Test fixes (no product change):**
  - ASP.NET Core still echoes `Allow-Origin` on a preflight that asks for an unlisted method or header, and lets the browser enforce the published lists. The test now checks those lists instead.
  - A zero timeout invalidates two option sets at once, so the host throws an `AggregateException` of validation failures. The test now accepts both a single and an aggregated failure.

## Phase 7 — Frontend foundation

**Tasks:** scaffold Vite React-TS with pnpm (pin `packageManager`); strict tsconfig; linting (oxlint, see D-14); Tailwind v4 via `@tailwindcss/vite` with theme tokens in `src/styles`; Motion and Lucide; `src/config/environment.ts` (typed validation, HTTPS-or-loopback rule, trailing-slash normalization); `src/api/httpClient.ts` (Axios, timeout, `withCredentials: false`, ProblemDetails error normalization); `.env*` files; Vite port 5173 strictPort and preview 4173; Vitest + RTL setup; shared components (Select, Button, Card, Skeleton, Toast, ErrorState, EmptyState).

**Acceptance:** `pnpm install --frozen-lockfile`, `pnpm lint`, `pnpm test` and `pnpm build` all pass.

**Status:** Done.

**Evidence (2026-12-10)**
- **Scaffold:** `pnpm create vite@9.4.0 --template react-ts`. Node 24.23.0, pnpm 11.8.0 (`packageManager` pinned), dependencies pinned to exact versions.
- **Lint:** the current template ships **oxlint** (with jsx-a11y and vitest plugins), not ESLint, so oxlint is kept (PRD D-14). `pnpm lint` (`oxlint --deny-warnings`) reports 0 problems. One rule (`prefer-tag-over-role`) is suppressed inline on the toast live region, with the reason in a comment.
- **Config:**
  - `src/config/environment.ts` gives typed values. It requires HTTPS unless the host is loopback, rejects credentials, query strings and fragments, trims trailing slashes, and checks the timeout is between 1000 and 120000 ms. It collects every problem into one `EnvironmentError`.
  - `main.tsx` shows `ConfigurationError` instead of a blank page.
  - `apiUrl.ts` stays free of Vite APIs so the Phase 11 deploy validator can import it.
- **HTTP client:** one lazy Axios instance (`withCredentials: false`). Failures are normalized to `ApiError` (kinds network, timeout, http, canceled), with the ProblemDetails `detail`, field errors and traceId.
- **Shared components:**
  - Button, Card, SelectField (native, labelled), Skeleton, ErrorState with retry, EmptyState, and a ToastProvider (`aria-live` region with tone-based auto-dismiss).
  - AppLayout and a placeholder DashboardPage.
- **Tests:** `pnpm test` gives 4 files and 44 passed, 0 failed. They cover URL and environment validation, HTTP error mapping (ProblemDetails, status fallbacks, network, timeout, cancellation), params and body, `withCredentials`, and the shared components and toasts (using fake timers). The network is mocked through a swapped Axios adapter (`src/test/mockApi.ts`); no real requests are made.
- **Build:** `pnpm build` (`tsc -b` with strict settings, `exactOptionalPropertyTypes` and `noUncheckedIndexedAccess`, then `vite build`) succeeds: JS 229.6 kB (72.7 kB gzip), CSS 13.0 kB.
- **Install:** `pnpm install --frozen-lockfile` is up to date.

## Phase 8 — Frontend features

**Tasks:**
- `features/locations` (country and city selects; country change resets the rest).
- `features/weather` (fetches on city select and shows every metric).
- `features/weather-notes` (validated form, duplicate-submit guard, toast, list refresh).
- Hooks use AbortController and stale-response guards.
- Every view has loading, empty, error and retry states.

**Tests:** selection flow, cancelling a stale request, metrics rendering, note submit success/failure, retry.

**Acceptance:** lint, tests and build pass, and a manual run against the local backend works.

**Status:** Done (one manual check is still outstanding; see the end of the evidence).

**Evidence (2026-12-10)**
- **Shared hook:** `src/hooks/useAsyncResource.ts` gives every load its own `AbortController`. Changing the key, retrying or unmounting aborts the old request. Results are stored only when they were not aborted, and they are tagged with their key and attempt, so a stale response can never show for the current selection. `idle` and `loading` are worked out during render (this satisfies oxlint's `set-state-in-effect` rule). During a refresh, the same key's data stays visible.
- **Features:** each of `features/locations`, `features/weather` and `features/weather-notes` has `types`, `api`, `hooks` and `components`.
  - Changing the country clears the city, which aborts the weather request and unmounts the notes panel.
  - The city name is URL-encoded in the path, and `countryCode` is sent as a query parameter.
  - `useCreateNote` blocks duplicate submits with a ref, which works before the re-render, and aborts on unmount.
  - The note form checks the note before sending it (it must not be empty after trimming, and is at most 1000 characters). It shows the first field error returned by the server, and keeps the typed text when saving fails.
- **States:** every view handles loading (skeletons), empty, error with retry, and success.
- **Tests:** `pnpm test` gives 6 files and 61 passed, 0 failed, with the same result on 3 consecutive runs and no `act()` warnings. The flow tests in `DashboardPage.test.tsx` render the real page against the fake backend in `mockApi.ts`. They cover the selection flow, reset on country change, aborting a stale request, all metrics, the 503/504/network/500 errors with retry, and note validation, success, duplicate submit and failure. Number expectations follow the machine's locale, because this machine writes `17,8`.
- **Lint/build:** `pnpm lint` reports 0 problems. `pnpm build` succeeds: JS 305.5 kB (99.5 kB gzip), CSS 14.8 kB.
- **Live smoke test:** the backend ran on :5080 and `pnpm dev` on :5173, and I called the same routes the UI uses with `curl` and `Origin: http://localhost:5173`.
  - Countries and cities: 200, with the CORS origin echoed.
  - Weather with no key configured: 503 ProblemDetails with `detail` "Weather provider is not configured."
  - POST preflight: 204, with GET,POST and Content-Type,Accept allowed.
  - POST note: 201. POST with an unknown city: 400 with `errors.cityName`.
  - GET notes: returns the saved note.
  - All payloads match the frontend types.
- **Not done:** a click-through in a real browser, and live weather data (it needs `OpenWeatherMap__ApiKey`).

## Phase 9 — Animated, responsive, accessible UI

**Tasks:**
- Theme resolver (sunny/cloudy/rainy/night plus fallback) driven by the provider condition and day/night, with animated background transitions.
- Animated icons, temperature number transitions, staggered metric cards, note list animations and toasts.
- Mobile-first layout.
- `MotionConfig reducedMotion="user"` plus a CSS `prefers-reduced-motion` override.

**Tests:** theme resolution, and reduced motion disabling animation.

**Acceptance:** lint, tests and build pass, with a manual check at mobile and desktop widths.

**Status:** Done in code and tests. The manual check at mobile and desktop widths is still outstanding; see the end of the evidence.

**Evidence (2026-12-10)**
- **Themes:** `features/weather/theme.ts` `resolveWeatherTheme` applies these rules in order:
  - no data → default;
  - `isDaytime === false` → night;
  - Clear → sunny;
  - Rain, Drizzle or Thunderstorm → rainy;
  - Clouds, Snow or atmospheric conditions → cloudy;
  - anything else → default.
  `useWeatherTheme` keeps the previous theme while a new city loads, so the background doesn't flash, and resets to default when the selection is cleared. It does this by adjusting state during render, not in an effect.
- **Backdrop:** `WeatherBackdrop` cross-fades the `.weather-bg-*` gradient layers over 700 ms (opacity only). It adds a few ambient elements, all animated with transform or opacity: a sun glow, 3 clouds, 24 rain streaks or 30 stars. Their positions are deterministic, so renders stay pure. The backdrop is decorative (`aria-hidden`, `pointer-events: none`). All palettes are dark enough for the light text colour.
- **Motion:**
  - `WeatherIcon` idles: the sun spins slowly, the other icons float.
  - The temperature value slides when it changes (`AnimatePresence popLayout`).
  - Metric cards appear staggered, 50 ms apart.
  - Panel state changes use an enter-only `FadeIn` (250 ms). There is no exit wait, so content never waits on an animation.
  - A newly saved note slides in, with `layout` reflow of the list.
  - Toasts rise in and fade out.
  - Buttons scale to 97 % on press (CSS).
  - Standard transitions are 150–300 ms (`styles/motion.ts`); the theme cross-fade is 700 ms.
- **Reduced motion:**
  - `App` wraps everything in `MotionConfig reducedMotion="user"`. Components read `useReducedMotionConfig()`, which is the MotionConfig-aware form of `useReducedMotion`, and drop decorative loops entirely.
  - The CSS `prefers-reduced-motion` rule also neutralizes CSS transitions and keyframes.
- **Responsive:** mobile-first single column. From `lg`, weather and notes sit side by side (3 : 2). The temperature text is larger on bigger screens, and the metric grid goes from 2 to 3 columns.
- **Tests:** `pnpm test` gives 9 files and 83 passed, 0 failed.
  - `theme.test.ts` covers the resolver (13 cases).
  - `motion.test.tsx` covers each theme's ambient elements and the fallback, plus `MotionConfig reducedMotion="always"`, which drops all ambient elements but keeps the theme.
  - `App.reducedMotion.test.tsx` stubs the OS `matchMedia` and checks that the whole app runs in reduced mode. A mutation check confirmed it: changing `reducedMotion` to `"never"` makes this test fail.
  - `DashboardPage.test.tsx` checks the theme follows the cloudy, rainy and night cities, is kept while the next city loads, and resets on country change.
  - The test setup sets `MotionGlobalConfig.skipAnimations = true`, so tests check final state, not timing. The toast auto-dismiss test advances fake timers asynchronously so exit animations complete.
- **Lint/build:** `pnpm lint` reports 0 problems. `pnpm build` succeeds: main JS 412.5 kB (138.6 kB gzip) plus small chunks Motion loads lazily, CSS includes all 5 theme layers and the reduced-motion rule. Motion accounts for most of the growth; `LazyMotion` could trim it if size becomes a concern.
- **Not done:** viewing the app in a real browser at mobile and desktop widths. No browser automation was used.

## Phase 10 — Docker and Compose

**Tasks:** `Backend/Dockerfile` and `.dockerignore`; `Frontend/Dockerfile`, `.dockerignore` and `nginx.conf`; root `compose.yaml`, following AGENTS.md §12. Health check: the backend uses a probe that does not need curl (e.g. a small `dotnet` health probe or a documented external check); the frontend uses Nginx `wget` if present in the image, otherwise a documented check.

**Acceptance:**
- Both images build independently.
- `docker run` smoke tests pass: `/health`, SPA fallback, hashed asset cache headers, a 404 for a missing asset.
- `docker compose up --build` works on ports 5080 and 3000, and a created note is retrievable.
- If Docker is unavailable, report it.

**Status:** Done.

**Evidence (2026-12-10)** (Docker 29.7.2; Docker Desktop was started for this phase)
- **Images:**
  - `Backend/Dockerfile`: `sdk:11.0.101` build → `aspnet:11.0.1` runtime. It runs as the non-root `app` user (uid 1654), `ASPNETCORE_HTTP_PORTS=8080`, and the entrypoint is `dotnet WeatherExplorer.Api.dll`.
  - `Frontend/Dockerfile`: `node:24.13-alpine` with `pnpm@11.8.0` and `pnpm install --frozen-lockfile`, then `nginxinc/nginx-unprivileged:1.29-alpine` (uid 101) on port 8080. There is no Node in the runtime image.
  - Both build independently from their own context. The images are 498 MB (API) and 82.3 MB (web).
- **Health checks:**
  - API: the runtime image has no curl or wget, so bash `/dev/tcp` requests `GET /health` and expects 200.
  - Web: busybox `wget` against the Nginx-served `/healthz`.
  - Both containers reached `healthy`.
- **Secrets:**
  - The API image env holds no key (`docker inspect`). The key is passed only at run time: Compose maps `OPENWEATHERMAP_API_KEY` to `OpenWeatherMap__ApiKey`.
  - The root `.env` is gitignored.
  - `VITE_API_BASE_URL` is an optional build argument. When it is empty it is unset, so `.env.production` applies. Verified: a build with no argument embeds the placeholder, and a build with the argument embeds `http://localhost:5080`.
- **`docker run` smoke tests** (API on :15080, web on :13000):
  - API: `/health` returns 200 "Healthy". `/api/countries` returns 200 with `Access-Control-Allow-Origin: http://localhost:3000`. Weather with no key returns 503 ProblemDetails. `/openapi/v1.json` returns 404, because OpenAPI is Development only.
  - Web: `/` and the deep route `/city/bogor` return 200 with the app shell and `Cache-Control: no-cache`. The hashed `/assets/index-*.js` returns 200 with `public, max-age=31536000, immutable` and gzip. A missing `/assets/…js` returns 404 with no long cache. A missing `/nope.png` returns 404. `/healthz` returns 200. `nginx -t` passes.
- **Bug found and fixed:** at first, assets were served with `no-cache`, because the "files with an extension" regex location beat the `/assets/` prefix. The fix is `location ^~ /assets/`, with `Cache-Control` sent only on success (no `always`), so a 404 is never cached for a year.
- **Compose:**
  - `docker compose config` is valid. `docker compose up --build --wait` brought the backend up healthy before the frontend (`depends_on: service_healthy`), on ports `5080:8080` and `3000:8080`.
  - From the :3000 origin: preflight returned 204 with GET,POST allowed. The POST note returned 201 with a relative `Location` (exposed to the browser). GET on that `Location` returned 200 with the same note, and the filtered list included it.
  - After `docker compose restart backend`, the notes list was `[]`. That confirms the documented ephemeral SQLite limitation.
  - `docker compose down` removed everything.

## Phase 11 — Firebase Hosting

**Tasks:**
- `firebase.json` (target `vantian-xtramile-demo`, public `dist`, rewrite `**` → `/index.html`, no-cache HTML, immutable `/assets/**`) and `.firebaserc` target mapping.
- Pinned `firebase-tools` dev dependency.
- `scripts/validate-deploy-env` (rejects placeholder or HTTP public URLs).
- A `deploy` script, run with `pnpm run deploy`.
- README guidance.

**Acceptance:** the configuration validates (`firebase hosting:channel` and deploy run **only** with explicit approval), and the validator rejects bad URLs.

**Status:** Done. Nothing was deployed and no Firebase resources were created.

**Evidence (2026-12-10)**
- **Files:**
  - `Frontend/firebase.json`: target `vantian-xtramile-demo`, public `dist`, regex rewrite `^/[^.]*$` → `/index.html`, `no-cache` plus security headers for `**`, and `immutable` for `/assets/**`.
  - `Frontend/.firebaserc`: default project plus the target mapping. The project ID is an assumption (PRD D-15).
  - `firebase-tools@15.38.1`: an exact-pinned dev dependency (D-16). `pnpm-workspace.yaml` denies the `re2`/`protobufjs` install scripts, so `pnpm install --frozen-lockfile` passes locally and in Docker. The Dockerfile now copies that file as well, and the web image rebuilt successfully.
  - Scripts: `validate:deploy-env`, `deploy` (validate → build → `firebase deploy --only hosting:vantian-xtramile-demo`) and `serve:firebase`. The README documents `pnpm run deploy`.
- **Validator:** `scripts/validate-deploy-env.ts` runs directly on Node 24. It uses Vite's `loadEnv('production')` and `checkDeployApiUrl` in `src/config/apiUrl.ts`. The `scripts/` folder is type-checked through `tsconfig.node.json`. Real runs:
  - the committed `.env.production` placeholder → exit 1 ("placeholder");
  - `http://weather-api.onrender.com` → exit 1 (HTTPS);
  - `http://localhost:5080` → exit 1 (localhost and HTTPS);
  - `https://weather-api.onrender.com/` → exit 0, normalized.
  Because the committed placeholder fails, an accidental `pnpm run deploy` stops before building or deploying.
- **Tests:** `pnpm test` gives 9 files and 91 passed (8 new `checkDeployApiUrl` cases). `pnpm lint` reports 0 problems, and `pnpm typecheck` and `pnpm build` pass.
- **Config check:** the Hosting emulator ran from firebase-tools 15.38.1. It ran locally only, with no login and no deploy. It found an expired local Firebase login; its read-only site lookup failed harmlessly.
  - On Windows the emulator applied no header rules. The cause is superstatic's `glob-slasher`, which turns `/assets/**` into `\assets\**` on Windows, so the rules never match. I reproduced it in isolation. It's a tooling bug, not a config error, and is documented in the README.
  - Run instead in a Linux container (`node:24.13-alpine`, same firebase-tools version, copied hosting config with only an emulator host block added):
    - `/` and `/city/bogor` → 200, app shell, `no-cache` plus security headers;
    - `/assets/index-*.js` → `public, max-age=31536000, immutable`;
    - `/assets/missing…js` → 404; `/nope.png` → 404;
    - `/favicon.svg` → 200, `no-cache`.
  - With the earlier glob rewrite `**`, a missing root file returned the shell with 200. That is why the regex rewrite was chosen (D-17).
- **Not done (needs explicit approval):** creating the Firebase project/site, `firebase hosting:channel:deploy` and `pnpm run deploy`. A public HTTPS backend URL is also still needed.

## Phase 12 — QA and delivery

**Tasks:**
- Full backend and frontend build/lint/test.
- Connectivity matrix: Vite dev, preview, Docker and Firebase origins against the local API.
- README: architecture (Onion/Clean mapping, CQRS, Mediator substitution), setup, run, env config, HTTP files, tests, SQLite limits, Docker, Compose, Firebase, CORS troubleshooting, AI instructions file, and a section on what is required versus an enhancement.
- Update the traceability statuses with evidence.
- Record the pending items: Firebase project ID, production API URL, assessor acceptance and deployment status.

**Acceptance:** the PRD Definition of Done is met, apart from items that are explicitly pending.

**Status:** Done. The explicitly pending items are listed at the end.

**Evidence (2026-12-10)**
- **Gates:**
  - Backend: `dotnet build` (0 warnings, 0 errors) and `dotnet test` (224 passed, 0 failed).
  - Frontend: `pnpm install --frozen-lockfile`, `pnpm lint` (0 problems), `pnpm test` (9 files, 91 passed), `pnpm build`.
- **Connectivity matrix:** the local API ran on :5080, and I sent a preflight `POST /api/weather/notes` and a `GET /api/countries` from each origin.
  - Allowed, with ACAO echoed on both requests: Vite dev http and https 5173, preview 4173, Firebase emulator 5000, Docker 3000, Firebase web.app and firebaseapp.com.
  - Denied (no ACAO): an unlisted origin and a look-alike subdomain.
  - No `Access-Control-Allow-Credentials` header is ever sent.
  - Docker and Compose were checked from origin 3000 in Phase 10, and Firebase routing in Phase 11.
- **Servers:**
  - `pnpm dev` on 5173 serves the app, with `localhost:5080` from `.env.development`.
  - `pnpm preview` on 4173 serves the app and deep routes. The bundle embeds `localhost:5080` when built with `VITE_API_BASE_URL=http://localhost:5080`; the default production build embeds the placeholder, which the README documents.
- **Process hygiene:** three Node processes left over from earlier smoke tests were found and stopped: the Phase 8 dev server and two Phase 11 emulators. Stopping a background task had killed the `pnpm` wrapper but not its `node` child. No project processes or ports remain in use.
- **README:**
  - It now covers: architecture (Onion ↔ Clean mapping, CQRS, the Mediator substitution), the API, EF Core persistence, providers, frontend state management and themes, configuration, `.http` files, tests, SQLite limits, Docker, Compose, Firebase, CORS troubleshooting, required versus enhancements, decisions, pending items and the AI instructions file.
  - Each factual claim was checked against code or test names, for example `Reads_DoNotTrackEntities`, `Database_RejectsInvalidRows`, `Failures_AreClassifiedWithoutLeakingSecrets`, the absolute-zero `InlineData`, the resilience settings and the Development-only Scalar.
  - All relative links resolve.
- **Traceability:** A1–A33 and A35–A37 are Done, A34 is pending a push, and E1–E11 are Done (E4 has a pending manual viewport check; E5's deploy has not been performed).

**Definition of Done check (PRD §12):**

| Item | Status |
|---|---|
| Original functional and testing requirements traceable | Done |
| net11.0 builds | Done |
| Architecture boundaries and comments reviewed | Done (architecture tests, XML docs required by the build) |
| No-tracking reads and persisted writes verified | Done |
| All offline tests pass | Done |
| Frontend responsive, animated and accessible | Done; the manual viewport check is pending |
| `.env` configuration works | Done |
| Both Docker images build and serve | Done |
| Compose works on the documented ports | Done |
| Firebase site target and scripts configured | Done |
| CORS supports all documented origins | Done |
| README complete | Done |
| Hosted deployment | Pending until authorized and configured, as the PRD allows |

**Pending items (owner decisions):**
1. Firebase project ID: assumed `vantian-xtramile-demo` (D-15).
2. Production API URL and hosting for the backend: a public HTTPS host is needed.
3. Firebase project and site creation, then `pnpm run deploy`: needs explicit approval and a fresh `firebase login`.
4. Assessor acceptance of D-01 (Mediator) and D-03 (required `countryCode`).
5. Push `feature/weather-explorer` to GitHub and open or merge a PR (A34).
6. A live OpenWeatherMap check (needs a key) and a manual browser check at mobile and desktop widths.

---

## Post-delivery — Split backend layers into projects

Owner request after Phase 12: one csproj per Clean Architecture layer instead of folders in one project.

- Moved with `git mv` into `src/WeatherExplorer.Domain`, `.Application`, `.Infrastructure` and `.Api` (the `Presentation/` folder is flattened into the Api project). Namespaces follow the projects.
- References: Domain → none; Application → Domain; Infrastructure → Application, Domain; Api → Application, Infrastructure. Packages are scoped per project in `Directory.Packages.props`.
- `LayerDependencyTests` rewritten to check assembly references, project-reference direction, namespace dependencies and `IQueryable`/`DbContext` confinement.
- `Backend/Dockerfile` copies all four csproj files before restore.

Evidence (2026-12-10): `dotnet build` 0 warnings / 0 errors; `dotnet test` 229 passed, 0 failed (167 unit, 62 integration); `docker build ./Backend` succeeded; the container answered `/health` 200, `POST /api/weather/notes` 201 with `Location`, and `GET /api/weather/notes` 200 with the created note, running as non-root user 1654.

## Cross-cutting risks

| Risk | Mitigation |
|---|---|
| .NET 11 / package compatibility | Verify in Phase 1; stop and report rather than downgrade |
| Assessor may reject the Mediator substitution | Document clearly; the CQRS shape is the same, so a swap is mechanical |
| CountriesNow outages or contract changes | Abstraction plus caching; offline tests use fakes; document the limits |
| OpenWeatherMap key not available | Offline tests are unaffected; the manual smoke test is marked pending |
| City name ambiguity | `countryCode` is required on the weather route (documented deviation) |
| SQLite in-memory data loss | Documented; single replica |
| Docker or Firebase CLI missing locally | Report it; do not fabricate results |
| `pnpm deploy` is a built-in pnpm command | Use `pnpm run deploy` |
