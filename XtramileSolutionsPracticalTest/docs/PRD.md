# Weather Explorer — Product Requirements Document

**Project:** Xtramile Solutions .NET Practical Assessment 2026  
**Version:** 1.3  
**Status:** Proposed implementation guidelines

## 1. Objective and scope

Build a lightweight, polished weather application demonstrating professional .NET engineering, Clean Architecture, CQRS, relational persistence, external API integration, automated testing and developer tooling. Users select a country and city, view current weather, create notes and retrieve saved notes. Authentication, forecasting, favorites, background workers, message brokers and microservices are outside scope.

The original assessment explicitly requests Onion Architecture and MediatR. This PRD uses Clean Architecture terminology while preserving inward dependency rules, and substitutes the free source-generated Mediator library. Document the substitution in README and confirm assessor acceptance; do not describe the libraries as identical. Folder-based architecture is permitted by the assessment.

## 2. Technology stack

| Area | Technology |
|---|---|
| Backend | .NET 11, ASP.NET Core Minimal API, C# supported by SDK |
| Architecture | Clean Architecture, feature-based CQRS |
| Mediator | Mediator.SourceGenerator and Mediator.Abstractions (Martin Othamar) |
| Persistence | EF Core 11 SQLite relational provider, in-memory database |
| Validation | FluentValidation, centralized pipeline behavior |
| Integration | Typed HttpClient, IHttpClientFactory, System.Text.Json |
| API tooling | OpenAPI, Scalar, ProblemDetails, .http files |
| Backend tests | xUnit, NSubstitute, WebApplicationFactory |
| Frontend | React, strict TypeScript, Vite, pnpm |
| UI | Tailwind CSS v4, Motion for React, Lucide React |
| Frontend integration | Axios, React hooks |
| Frontend tests | Vitest, React Testing Library, mocked HTTP |
| Deployment | Docker for both applications; Firebase Hosting for frontend |
| Configuration | appsettings.json, appsettings.Development.json, environment variables, Vite .env files; no User Secrets |

Verify stable package and SDK compatibility with net11.0, including the official .NET 11 container tags, before implementation. Pin verified versions and lockfiles; do not silently downgrade frameworks or install MediatR/EF Core InMemory.

## 3. Repository and architecture

Use distinct top-level Backend and Frontend directories. Each is independently buildable and containerizable; keep documentation at repository root.

```text
WeatherExplorer/
├── Backend/
│   ├── WeatherExplorer.slnx
│   ├── global.json
│   ├── Dockerfile
│   ├── .dockerignore
│   ├── src/WeatherExplorer.Domain/{Entities,ValueObjects,Services}/
│   ├── src/WeatherExplorer.Application/
│   │   ├── Common/{Behaviors,Exceptions,Validation}/
│   │   └── Modules/{Countries,Cities,Weather,WeatherNotes}/
│   ├── src/WeatherExplorer.Infrastructure/{Persistence,Repositories,Services,Options}/
│   ├── src/WeatherExplorer.Api/
│   │   ├── {Endpoints,Extensions,ExceptionHandlers,Options}/
│   │   ├── Http/{Countries,Weather,WeatherNotes,Cors}.http
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   └── appsettings.Development.json
│   └── tests/{WeatherExplorer.UnitTests,WeatherExplorer.IntegrationTests}/
├── Frontend/
│   ├── src/{api,config,components,features,hooks,layouts,pages,styles,types,utils}/
│   ├── public/
│   ├── Dockerfile
│   ├── .dockerignore
│   ├── nginx.conf
│   ├── .env
│   ├── .env.development
│   ├── .env.production
│   ├── .env.example
│   ├── firebase.json
│   ├── .firebaserc
│   ├── vite.config.ts
│   ├── package.json
│   └── pnpm-lock.yaml
├── compose.yaml
├── docs/{PRD,IMPLEMENTATION_PLAN,REQUIREMENTS_TRACEABILITY}.md
├── AGENTS.md
├── README.md
├── .editorconfig
└── .gitignore
```

Backend uses one project per layer (Domain, Application, Infrastructure, Api) plus separate test projects; project references point inward only. Domain has no external framework dependencies. Application depends on Domain and owns interfaces, commands, queries, handlers, validators and DTOs. Infrastructure implements Application interfaces and may depend on Domain. Presentation depends on Application and references Infrastructure only for composition. Program.cs remains a thin composition root. Do not expose IQueryable or EF entities through API contracts. Organize feature modules into Commands, Queries, Dtos, Services/Repositories as needed. Enforce boundaries via reviews and preferably architecture tests.

## 4. Functional requirements and API contracts

| ID | Requirement / endpoint | CQRS |
|---|---|---|
| FR-01 | GET /api/countries | GetCountriesQuery |
| FR-02 | GET /api/countries/{countryCode}/cities | GetCitiesQuery |
| FR-03 | GET /api/weather/{cityName}?countryCode=ID | GetWeatherQuery |
| FR-04 | Fahrenheit-to-Celsius conversion in Domain | TemperatureConverter |
| FR-05 | Return complete weather metrics | GetWeatherQuery |
| FR-06/07 | POST /api/weather/notes, persist and return ID | CreateWeatherNoteCommand |
| FR-08 | GET /api/weather/notes?countryCode=ID&cityName=Bogor; GET /api/weather/notes/{id} | GetWeatherNotesQuery, GetWeatherNoteByIdQuery |
| FR-09–12 | Validation/errors, offline tests, HTTP files, AI guidelines | Cross-cutting |
| FR-13–17 | Animated dashboard, responsive layouts, transitions, weather themes, reduced motion | Frontend |
| FR-18–25 | Firebase deployment, configurable API URL, environment modes, CORS, HTTPS, SPA routing, repeatable scripts, CORS tests | Deployment |
| FR-26 | Independent Backend and Frontend Dockerfiles | Deployment |
| FR-27 | Local orchestration via Docker Compose | Deployment |

Countries return `[{"code":"ID","name":"Indonesia"}]`; cities return `[{"name":"Bogor","countryCode":"ID"}]`. Use ISO alpha-2 codes, alphabetical sorting and deduplication. Validate codes and return 404 for unknown country. Proposed provider: CountriesNow, behind ICountryService; verify actual endpoints and response mappings, cache successful country/city results, and never cache errors. Document provider limitations.

Weather response includes cityName, countryCode, countryName, observedAtUtc (ISO UTC), temperatureFahrenheit, temperatureCelsius, windSpeedKmh, windDirectionDegrees, windDirection, visibilityMeters, pressureHpa, skyCondition, description, dewPointCelsius (nullable), relativeHumidity, and optional feelsLikeCelsius and day/night indicator. Use explicit unit names and document unavailable metrics rather than fabricating values. Require countryCode to disambiguate city names; encode input safely.

Use OpenWeatherMap Current Weather behind IWeatherService via typed HttpClient, imperial units, and application/domain conversion: `(fahrenheit - 32d) * 5d / 9d`. Convert imperial wind mph to km/h (×1.609344). Standard Current Weather may not provide dew point; estimate with Magnus approximation in Domain using Celsius and relative humidity, label it as estimated, and return null for invalid/missing humidity. Preserve calculation precision until response/presentation rounding. Derive UTC observation time and day/night from provider data. Never expose provider API key or raw provider errors.

Weather note request:

```json
{"countryCode":"ID","cityName":"Bogor","note":"Cloudy weather, suitable for outdoor activities."}
```

Return 201 Created with resource ID, countryCode, cityName, note, createdAtUtc and Location pointing to GET by ID. Validate trimmed nonempty city (max 150), note (max 1000), two ASCII country letters; normalize country uppercase, verify country/city through location abstraction. Server generates Guid and UTC timestamp. Notes list ordered newest first; missing ID returns 404. Retrieval endpoints are enhancements demonstrating persistence; no edit/delete scope.

## 5. Persistence and CQRS

WeatherNote entity: Guid Id, string CountryCode, string CityName, string Note, DateTime CreatedAtUtc. Keep EF configuration in Infrastructure using IEntityTypeConfiguration; configure required columns, lengths and appropriate SQLite check constraints (length metadata alone is not enforced), index country/city as needed.

Use Microsoft.EntityFrameworkCore.Sqlite, NOT Microsoft.EntityFrameworkCore.InMemory. Prefer a named shared in-memory connection string `Data Source=WeatherExplorer;Mode=Memory;Cache=Shared`, with an open keeper connection for application lifetime and separately scoped DbContext connections for concurrency. Initialize schema once via EnsureCreatedAsync. Dispose keeper on shutdown. Tests use unique database names or isolated connections and verify persistence using fresh DbContexts. Data is lost when process/container restarts; independent replicas do not share data. Deploy a single backend instance for demonstration.

Use Mediator.SourceGenerator in the composition project and Mediator.Abstractions for contracts; use compatible scoped lifetime and register centralized FluentValidation IPipelineBehavior according to verified package API. Endpoints map requests, call mediator.Send with cancellation token, and return typed HTTP results. Commands persist before returning; explicit repository contracts define save semantics. Every EF read explicitly uses AsNoTracking(); use async queries/writes and SaveChangesAsync. No generic repositories, AutoMapper for trivial mapping, dynamic typing or direct DbContext injection into endpoints.

## 6. Error handling and configuration

Use IExceptionHandler, ProblemDetails and validation error dictionaries. Statuses: 200 query; 201 creation; 400 validation; 404 resource missing; 409 actual conflicts; 500 unexpected error; 502 malformed/upstream failure; 503 unavailable/rate-limited provider; 504 provider timeout. Preserve cancellation semantics. Structured ILogger logs with trace IDs; redact provider API keys and avoid exposing stack traces. Apply bounded timeouts and sensible retries only for transient idempotent external requests.

Backend appsettings example:

```json
{
  "Database": {"ConnectionString":"Data Source=WeatherExplorer;Mode=Memory;Cache=Shared"},
  "OpenWeatherMap": {"BaseUrl":"https://api.openweathermap.org/","ApiKey":"YOUR_API_KEY","TimeoutSeconds":15},
  "Countries": {"BaseUrl":"https://countriesnow.space/","TimeoutSeconds":15,"CacheDurationMinutes":60},
  "Cors": {"AllowedOrigins":["http://localhost:5173","https://localhost:5173","http://localhost:4173","http://localhost:5000","http://localhost:3000","https://vantian-xtramile-demo.web.app","https://vantian-xtramile-demo.firebaseapp.com"]}
}
```

Use standard ASP.NET Core environment overrides, e.g. `OpenWeatherMap__ApiKey` and `Cors__AllowedOrigins__0`. No User Secrets or secret manager required. Configuration files may be committed for this assessment; prefer placeholders or disposable assessment-only keys and keep keys backend-only. Do not copy credentials from other projects. Backend local URL http://localhost:5080; container listens on 8080. Hosted API must have trusted HTTPS via deployment ingress/reverse proxy.

## 7. Frontend and animated UX

Feature-based React modules: locations, weather and weather-notes, with API functions, types, hooks and components. Central Axios client consumes validated typed configuration from `src/config/environment.ts`. No Redux, Bootstrap or Firebase SDK. Use React hooks, AbortController and stale-response protection. Reset city/weather/notes on country change; fetch weather and notes on city change; prevent duplicate note submissions; show success/error feedback and refresh notes. Provide keyboard-accessible labeled controls, retry actions, loading skeletons, empty states and responsive layouts.

Modern mobile-first weather dashboard: large Celsius/Fahrenheit typography, all weather metrics, note form and history, subtle glass-style cards. Tailwind v4 via @tailwindcss/vite; centralized CSS theme tokens. Motion for React for reusable entrance/exit transitions, staggered metric cards, temperature changes, animated weather icons, background transitions, loading skeletons, button feedback and toasts. Themes: sunny, cloudy, rainy and night driven by provider condition/day-night; handle other conditions with sensible fallback. Standard transitions 150–300ms; theme transitions 500–800ms; prefer opacity/transforms, avoid heavy particle engines. Respect prefers-reduced-motion via MotionConfig/useReducedMotion and CSS; no functionality depends on animation.

Frontend `.env` shared settings: VITE_APP_NAME, VITE_APP_VERSION, VITE_API_TIMEOUT_MS=30000, optionally VITE_API_BASE_URL default. `.env.development`: `VITE_API_BASE_URL=http://localhost:5080`; `.env.production`: `VITE_API_BASE_URL=https://your-backend-api.example.com` (replace before deployment). `.env.example` documents all keys. Validate URL protocol and timeout; normalize trailing slash. Require HTTPS for public deployments; allow HTTP only for explicit loopback local demo (including local Docker builds). Do not use import.meta.env.PROD alone to reject loopback Docker builds. Fail deployment validation for placeholder/HTTP public URLs. Vite variables are build-time, not runtime; changing API URL requires rebuild/redeploy. Never put provider credentials in VITE_ variables. Vite dev uses port 5173 and strictPort; preview 4173. No proxy/no-cors workaround; Axios withCredentials false.

## 8. Firebase Hosting

Site ID and deploy target: `vantian-xtramile-demo`. Expected URLs: https://vantian-xtramile-demo.web.app and https://vantian-xtramile-demo.firebaseapp.com. Firebase project ID is separate and pending verification. Configure Frontend/firebase.json with hosting target, public dist, SPA rewrite ** to /index.html, non-cacheable index/SPA HTML and immutable fingerprinted /assets/**. Verify headers on rewritten routes. Use .firebaserc target mapping generated with Firebase CLI. No Firebase SDK, auth, Firestore or Functions.

Install firebase-tools as pinned dev dependency. Commands from Frontend:

```bash
pnpm exec firebase login
pnpm exec firebase projects:list
pnpm exec firebase use --add
pnpm exec firebase hosting:sites:list
# Only if missing and authorized:
pnpm exec firebase hosting:sites:create vantian-xtramile-demo
pnpm exec firebase target:apply hosting vantian-xtramile-demo vantian-xtramile-demo
pnpm deploy
```

`deploy` script validates public HTTPS API URL, builds (`tsc -b && vite build`), then `firebase deploy --only hosting:vantian-xtramile-demo`. Include dev, build, preview, lint, test, test:watch and deployment scripts. Actual deployment requires authorization, project access and real API URL.

## 9. CORS and connectivity

Named FrontendCorsPolicy reads strongly typed Cors:AllowedOrigins, validates origins (scheme/host/port only), trims trailing slashes, rejects wildcard and empty configurations. Allow configured origins, methods and headers, preflight max age 3600 seconds; no credentials. UseRouting then UseCors before endpoint execution (and before authentication/authorization if added). Ensure handled error responses preserve CORS headers. Allow both Firebase domains, local Vite, preview, emulator and Docker frontend http://localhost:3000. Additional origins through configuration, not code. Frontend does not implement CORS middleware; browser enforces backend headers. CORS is not authentication. Production Firebase HTTPS must call HTTPS API to avoid mixed content.

## 10. Containerization

Mandatory separate Backend/Dockerfile and Frontend/Dockerfile, each with its own .dockerignore. Use multi-stage builds, pinned verified base images, minimal runtime images, non-root processes where supported, no SDK/toolchains in runtime images. Add explanatory Dockerfile comments. Do not bake provider keys into image layers. Exclude bin/obj, node_modules, dist, git and test output from relevant contexts; preserve required manifests/configuration. Use explicit build contexts.

### Backend

Use official `mcr.microsoft.com/dotnet/sdk:11.0` and `mcr.microsoft.com/dotnet/aspnet:11.0` (verify availability). Restore project manifests, publish Release to /app/publish, copy output to runtime, listen on port 8080 via ASPNETCORE_HTTP_PORTS=8080, use supported non-root user, entrypoint `dotnet WeatherExplorer.Api.dll`. No HTTPS redirect that breaks local HTTP or reverse-proxy preflight; terminate production TLS at ingress. Add GET /health lightweight liveness endpoint without network calls and document Docker health checks using an available probe executable (do not assume curl exists). Avoid requiring an external database volume. Preserve keeper connection for process lifetime.

```bash
docker build -t weather-explorer-api ./Backend
docker run --rm -p 5080:8080 -e OpenWeatherMap__ApiKey=YOUR_API_KEY weather-explorer-api
```

### Frontend

Use a supported pinned Node LTS builder with pnpm pinned through packageManager and installed explicitly, `pnpm install --frozen-lockfile`, then build Vite. Accept `ARG VITE_API_BASE_URL` and expose it to build process only when provided; otherwise use .env.production. Prefer an unprivileged Nginx runtime listening on 8080, serving dist with SPA fallback (`try_files $uri $uri/ /index.html`), no-cache HTML and immutable hashed assets; missing assets return 404. No Node/pnpm in runtime. Firebase deployment remains independent of Docker and uses the same frontend source/build.

```bash
docker build --build-arg VITE_API_BASE_URL=http://localhost:5080 -t weather-explorer-web ./Frontend
docker run --rm -p 3000:8080 weather-explorer-web
```

Docker build arguments are public frontend configuration, not secrets. `docker run -e VITE_API_BASE_URL=...` does not change built static JS. Browser requests use host/public URL, not Docker service DNS. Include root compose.yaml with backend build context ./Backend, frontend ./Frontend, ports 5080:8080 and 3000:8080, backend API key from shell/Compose env, frontend build arg from configurable `VITE_API_BASE_URL` defaulting to http://localhost:5080. Document `docker compose up --build`, `docker compose down`, and optional detached mode. Verify containers, connectivity, SPA fallback and note persistence across requests. No deployment or Docker build claimed until actually executed.

## 11. Coding and testing standards

Use English comments/docs/commit messages; PascalCase types/methods/public properties, I-prefixed interfaces, camelCase locals/parameters, _camelCase fields, file-scoped namespaces, primary constructors where appropriate, nullable references, strong DTOs, async suffix where applicable (interface-mandated Handle excluded), cancellation propagation, UTC. Every authored class/interface/method and React component/hook/service/nontrivial function requires XML doc or meaningful explanatory comment/JSDoc. Explain intent, flow, domain formulas, persistence, configuration, external integrations, error handling and animation decisions; avoid comments repeating syntax. Document Docker stages and Compose networking. Use explicit mappings, structured logging and no swallowed exceptions.

Automated tests run offline after dependencies restored. xUnit/NSubstitute query tests with fakes; domain conversion cases 32°F=0°C, 212°F=100°C, -40°F=-40°C, 0°F≈-17.7778°C, 98.6°F=37°C; dew point tests including 100%, zero, invalid and missing humidity. Command/repository tests use actual SQLite and fresh context. Fake HttpMessageHandler for provider mapping, units, timeout and malformed responses. WebApplicationFactory tests real routing, mediator validation, status codes, persistence, CORS allowed/disallowed origins, OPTIONS, validation/provider error headers and configuration overrides; replace all live providers. Frontend tests mocked network: selection, stale request cancellation, metrics, note submission, errors, themes and reduced motion. Use Arrange–Act–Assert with comments. No arbitrary coverage quota; cover required behavior and edge cases.

Manual .http files: Countries, Weather, WeatherNotes, Cors. Include success, invalid/missing inputs, not found, create then retrieve, allowed Firebase/local/Docker origins, disallowed origin and OPTIONS preflight with Origin, Access-Control-Request-Method: POST, Access-Control-Request-Headers: content-type. Expect 204 preflight and matching allowed origin; denied origin lacks Access-Control-Allow-Origin, not necessarily 403. Include /health request. Manual live-provider smoke tests are distinct from offline automated tests.

## 12. Implementation phases and acceptance

| Phase | Deliverable and quality gate |
|---|---|
| 1 | Foundation: Backend/Frontend structure, pinned tools/packages, docs, build baseline |
| 2 | Domain: WeatherNote and calculations, unit tests |
| 3 | Application: CQRS, interfaces, DTOs, validators and handler tests |
| 4 | Infrastructure: SQLite lifetime, provider clients, persistence and fake HTTP tests |
| 5 | Presentation: endpoints, ProblemDetails, CORS, health, Scalar and HTTP files |
| 6 | Backend tests: offline unit/integration suite passes |
| 7 | Frontend foundation: typed env, Axios, Tailwind, shared components |
| 8 | Frontend features: location, weather, notes, mocked component tests |
| 9 | Animated UI: themes, responsive design, reduced motion |
| 10 | Docker: independent multi-stage Dockerfiles, Compose, smoke checks |
| 11 | Firebase: target config, SPA caching, scripts and deployment guidance |
| 12 | QA and delivery: build/test/lint, connectivity matrix, README, traceability |

Definition of Done: all original functional and testing requirements traceable; net11.0 builds; architecture boundaries and comments reviewed; no-tracking reads and persisted writes verified; all offline tests pass; frontend responsive/animated and accessible; .env configuration works; both Docker images build and serve correctly; Compose works at documented ports; Firebase site target and scripts configured; CORS supports all documented origins; README explains setup, configuration, test commands, Docker, Firebase, limitations and AI instructions. Actual hosted deployment remains pending until authorized and configured.

Open decisions: Firebase project ID, production API URL/provider, site availability, assessor acceptance of Mediator substitution, verified package/container versions and provider availability. SQLite data is ephemeral. Motion, Lucide, CountriesNow, Compose and additional note retrieval are proposed implementation choices beyond the assessment minimum.

## 13. Documented decisions and deviations

| ID | Decision | Rationale | Impact |
|---|---|---|---|
| D-01 | Mediator.SourceGenerator replaces MediatR | Free, source-generated, the same CQRS request/handler/pipeline shape | Assessor acceptance pending; documented in the README; it is not the same library |
| D-02 | Clean Architecture terminology for the assessment's Onion Architecture | Same inward dependency rule; one project per layer (originally folders; split into projects after Phase 12 at the owner's request) | The README maps Onion layers to projects |
| D-03 | `GET /api/weather/{cityName}` requires `?countryCode=` | City names are ambiguous across countries; OpenWeatherMap uses `q=city,country` | The route path matches the assessment; the extra query parameter is a deviation |
| D-04 | SQLite in-memory (relational) instead of the EF Core InMemory provider | The assessment allows "In-Memory or SQLite"; relational behaviour and constraints are enforced | Data is ephemeral; single replica |
| D-05 | The Firebase deploy script is run as `pnpm run deploy` | `pnpm deploy` is a built-in pnpm command and would not run the package.json script | The README and docs use `pnpm run deploy` |
| D-06 | `AGENTS.md` is the AI instructions file; `CLAUDE.md` imports it | The assessment's example names CLAUDE.md, and AGENTS.md is tool-neutral | Both files are at the repository root |
| D-07 | Unknown country or city in `POST /api/weather/notes` returns **400** with a field error; unknown country or city on `GET` endpoints returns **404** | For a POST, an invalid reference is bad input in the request body; for a GET, it is a missing resource named in the route | Validation runs through `CreateWeatherNoteCommandValidator` (async location check, skipped when the shape is already invalid) |
| D-08 | The weather response adds `dewPointIsEstimated` and `windDirection` (16-point compass) next to `windDirectionDegrees` | Labels the Magnus estimate clearly (PRD §4) and gives a readable direction | Additive response fields |
| D-09 | CountriesNow `GET api/v0.1/countries` (countries with ISO-2 codes and cities in one response) is fetched once and cached | Checked against the live API on 2026-12-10. One cached request answers both the country and city endpoints with no per-country calls | About 1 MB is fetched on a cold cache (about 1.7 s); later requests are served from memory |
| D-10 | OpenWeatherMap HTTP 400 and 404 both mean "location not found" (API 404). HTTP 401, 429 and 5xx mean "unavailable" (503). A placeholder key returns 503 without sending a request | 400 is returned for input it cannot geocode; 401 is a server configuration problem the client cannot fix | Clear statuses, and no request is sent with an invalid key |
| D-11 | `Location` on 201 is a relative path (`/api/weather/notes/{id}`) | Behind a TLS-terminating ingress, an absolute URL would be built with the internal `http` scheme | Clients resolve it against the URL they called |
| D-12 | The literal `/api/weather/notes` route takes precedence over `/api/weather/{cityName}` | This is standard ASP.NET Core routing precedence | A city literally named "notes" cannot be queried; this is accepted |
| D-13 | CORS allows methods GET and POST, request headers Content-Type and Accept, and exposes `Location` | Least privilege for the endpoints that exist | Add methods or headers only when the API needs them |
| D-14 | Frontend linting uses oxlint (react, typescript, jsx-a11y, vitest plugins; `--deny-warnings`) instead of ESLint | The current Vite React-TS template ships oxlint; it is fast and supports TypeScript 7, where typescript-eslint support was uncertain | Switch to ESLint if a reviewer requires it; the `pnpm lint` script name stays the same |
| D-15 | Firebase project ID assumed to be `vantian-xtramile-demo` (the same as the site ID) in `.firebaserc` | The PRD names only the site/target; Firebase's default site normally shares the project ID | Change `projects.default` and the `targets` key in `Frontend/.firebaserc` if the project ID differs |
| D-16 | `firebase-tools` pinned to 15.38.1, not the newest 15.39.0; firebase-tools install scripts (`re2`, `protobufjs`) are denied in `pnpm-workspace.yaml` | 15.39.0 was released the same day and fails pnpm's minimum-release-age safety gate; the denied scripts are optional (`re2` falls back to JavaScript RegExp) | Upgrade after the release-age window passes; allow a build only if the CLI needs it |
| D-17 | The Firebase SPA rewrite uses `regex: ^/[^.]*$` instead of `source: **` | Matches the Nginx behaviour: client routes get the app shell, while missing files (e.g. `/assets/old.js`) return a real 404 instead of HTML with status 200 | Routes containing a dot would 404; none exist |
