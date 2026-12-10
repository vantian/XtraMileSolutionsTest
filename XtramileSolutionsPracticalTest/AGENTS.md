# AGENTS.md — Weather Explorer AI Assistant Rules

Project-level instructions for AI coding assistants (Claude Code, Copilot, Codex, etc.) working on the Xtramile Solutions .NET practical assessment. These rules are mandatory. Source of truth for scope: `docs/PRD.md` (v1.3) and the original assessment PDF in `docs/`. Document any intentional deviation in `docs/PRD.md` §13 and the README.

## 1. Working agreement

- Use English for code, comments, docs and commit messages.
- Work one phase at a time per `docs/IMPLEMENTATION_PLAN.md`. For each phase: inspect existing files, state decisions, make focused changes, build/test, fix failures, update `docs/REQUIREMENTS_TRACEABILITY.md` with actual evidence, report blockers.
- Never claim a build, test, Docker run or deployment happened unless it was actually executed. Report unavailable tooling instead of fabricating results.
- Do not bypass failing tests or add unrelated scope. No microservices, background jobs, message brokers, auth, forecasting or favorites.
- Do not create Firebase resources or deploy without explicit user approval.

## 2. Repository layout

```text
Backend/   .NET solution (WeatherExplorer.slnx, global.json), API project, tests, Dockerfile, .dockerignore
Frontend/  React app, Firebase files (firebase.json, .firebaserc), nginx.conf, Dockerfile, .dockerignore
docs/      PRD, implementation plan, traceability, assessment PDF, AI prompt
compose.yaml, AGENTS.md, CLAUDE.md, README.md, .editorconfig, .gitignore at root
```

Backend and Frontend must each build and containerize independently (build contexts `./Backend` and `./Frontend`).

## 3. Backend architecture (Clean/Onion, one project per layer)

Four projects under `Backend/src/`, one per layer; project references point inward only, so the compiler enforces the boundaries.

| Layer | Project / folders | Owns | May depend on |
|---|---|---|---|
| Domain | `WeatherExplorer.Domain`: `{Entities,ValueObjects,Services}` | `WeatherNote`, temperature/wind/dew-point calculations, domain rules | nothing (no framework/NuGet references) |
| Application | `WeatherExplorer.Application`: `Common/{Behaviors,Exceptions,Validation}`, `Modules/{Countries,Cities,Weather,WeatherNotes}` | commands, queries, handlers, DTOs, validators, interfaces (`ICountryService`, `IWeatherService`, `IWeatherNoteRepository`) | Domain |
| Infrastructure | `WeatherExplorer.Infrastructure`: `{Persistence,Repositories,Services,Options}` | EF Core DbContext + `IEntityTypeConfiguration`, repositories, typed HttpClients, SQLite keeper connection | Application, Domain |
| Presentation | `WeatherExplorer.Api`: `{Endpoints,Extensions,ExceptionHandlers,Options}` | Minimal API endpoint registration, ProblemDetails, CORS, OpenAPI/Scalar, composition | Application; Infrastructure only for DI composition |

Rules:
- `Program.cs` is a thin composition root calling extension methods.
- Endpoints only map HTTP → request, call `mediator.Send(request, cancellationToken)`, return typed results. No DbContext or business logic in endpoints.
- Never expose `IQueryable` or EF entities outside Infrastructure / through API contracts.
- No generic repository, no AutoMapper for trivial mappings (write explicit mapping methods), no `dynamic`.
- Feature modules contain `Commands`, `Queries`, `Dtos`, and `Services`/`Repositories` subfolders as needed.
- Prefer architecture tests to enforce boundaries.

## 4. CQRS with Mediator

- Use **Mediator.SourceGenerator** + **Mediator.Abstractions** (martinothamar/Mediator). **Do not install MediatR.** Never describe Mediator as MediatR; the README documents the substitution.
- Queries: `record GetXxxQuery(...) : IQuery<TResponse>`; commands: `record CreateXxxCommand(...) : ICommand<TResponse>`. One handler per request, in the same feature module.
- Mediator lifetime: scoped. Validation is a single centralized FluentValidation `IPipelineBehavior` that throws a validation exception mapped to 400 ProblemDetails.
- Commands persist (await `SaveChangesAsync`) before returning the created ID.

## 5. Persistence

- Provider: `Microsoft.EntityFrameworkCore.Sqlite` in-memory. **Never** use `Microsoft.EntityFrameworkCore.InMemory`.
- Connection string `Data Source=WeatherExplorer;Mode=Memory;Cache=Shared`. A singleton keeper `SqliteConnection` stays open for the app lifetime and is disposed on shutdown; DbContexts are scoped and open their own connections. Schema created once with `EnsureCreatedAsync`.
- Every EF read uses `.AsNoTracking()` explicitly. All I/O is async with `CancellationToken`.
- Entity configuration lives in Infrastructure; add SQLite CHECK constraints for lengths (length metadata alone is not enforced).
- Data is lost on restart; run a single backend replica.

## 6. External integrations

- `ICountryService` → CountriesNow (verify actual contracts); cache successful results only, never failures.
- `IWeatherService` → OpenWeatherMap Current Weather, `units=imperial`, typed `HttpClient` via `IHttpClientFactory`, bounded timeouts, URL-encode inputs, redact the API key from logs and errors.
- Domain converts °F→°C `(f - 32d) * 5d / 9d`, mph→km/h `× 1.609344`, and estimates dew point with the Magnus formula (labelled estimated; null for missing/invalid humidity). Keep full precision until presentation.
- The browser never calls providers directly.

## 7. Errors

`IExceptionHandler` + ProblemDetails. Status codes: 200 query, 201 create (with `Location`), 400 validation, 404 missing, 409 conflict, 500 unexpected, 502 malformed upstream, 503 provider unavailable/rate-limited, 504 provider timeout. Never return stack traces, secrets or raw provider errors. Preserve cancellation. Structured `ILogger` logging with trace IDs; no swallowed exceptions.

## 8. C# conventions

- PascalCase types/methods/properties; `I`-prefixed interfaces; camelCase locals/parameters; `_camelCase` private fields.
- File-scoped namespaces, nullable reference types enabled, primary constructors where they help, records for DTOs/requests.
- `Async` suffix on async methods (except interface-mandated `Handle`). Always propagate `CancellationToken`. Timestamps are UTC (`DateTime.UtcNow` via injectable `TimeProvider` where testable).
- Every authored class, interface and method has a meaningful XML doc comment or explanatory comment describing intent, flow, business rules, formulas, integration, persistence lifetime, configuration or error handling. Do not write comments that merely restate the syntax.

## 9. Frontend rules

- React + strict TypeScript + Vite + pnpm; Tailwind CSS v4 via `@tailwindcss/vite`; Motion for React; Lucide React; one centralized Axios client (`withCredentials: false`).
- **Banned:** Bootstrap, Redux, Material UI, Firebase SDK, Vite proxy, `no-cors` workarounds, hardcoded backend URLs in feature code.
- Feature modules: `features/locations`, `features/weather`, `features/weather-notes` (api, types, hooks, components each).
- Hooks use `AbortController` and stale-response protection. Country change resets city/weather/notes; city change loads weather + notes. Note form validates, prevents duplicate submit, shows toast feedback, refreshes notes.
- Every view has loading (skeleton), empty, error and retry states; controls are labeled and keyboard-accessible.
- Animation: transform/opacity, 150–300 ms standard, 500–800 ms theme transitions, sunny/cloudy/rainy/night themes plus fallback, `MotionConfig`/`useReducedMotion` + CSS `prefers-reduced-motion`. No particle engines; no functionality depends on animation.
- JSDoc on every component, hook, service and nontrivial function.

## 10. Configuration and secrets

- Backend: `appsettings.json`, `appsettings.Development.json`, env overrides (`OpenWeatherMap__ApiKey`, `Cors__AllowedOrigins__0`). No User Secrets or external secret managers. Committed files use placeholders; keys stay backend-only. Local URL `http://localhost:5080`; container port 8080.
- Frontend: `.env`, `.env.development`, `.env.production`, `.env.example`; typed, validated `src/config/environment.ts` exposing `VITE_API_BASE_URL` (trailing slash normalized). HTTPS required for public URLs; HTTP allowed only for loopback. Vite vars are build-time — changing them needs a rebuild. Never put provider keys in `VITE_*` or Docker build args.
- Vite dev: 5173 `strictPort`; preview: 4173.

## 11. CORS

Named `FrontendCorsPolicy` bound to strongly typed, validated `Cors:AllowedOrigins` (scheme/host/port only, no wildcard, no empty list, trailing slashes trimmed). Defaults: `http://localhost:5173`, `https://localhost:5173`, `http://localhost:4173`, `http://localhost:5000`, `http://localhost:3000`, `https://vantian-xtramile-demo.web.app`, `https://vantian-xtramile-demo.firebaseapp.com`. No credentials; preflight max-age 3600 s. `UseRouting` → `UseCors` → endpoints. Error responses must keep CORS headers. CORS is not authentication.

## 12. Docker

- `Backend/Dockerfile`: `mcr.microsoft.com/dotnet/sdk:11.0` build → `aspnet:11.0` runtime (pin verified tags), publish Release, non-root, `ASPNETCORE_HTTP_PORTS=8080`, entrypoint `dotnet WeatherExplorer.Api.dll`, API key only at runtime, no HTTPS redirect, health check without assuming curl.
- `Frontend/Dockerfile`: pinned Node LTS + pinned pnpm, `pnpm install --frozen-lockfile`, optional `ARG VITE_API_BASE_URL`, unprivileged Nginx on 8080 with SPA fallback, no-cache HTML, immutable hashed assets; no Node in runtime.
- `compose.yaml`: ports `5080:8080` and `3000:8080`; browser API URL is host-accessible (not Compose DNS).
- Comment each Dockerfile stage meaningfully.

## 13. Firebase Hosting

Site ID / target `vantian-xtramile-demo`; `firebase.json` (public `dist`, SPA rewrite, cache headers), `.firebaserc` target mapping, pinned `firebase-tools` dev dependency. The `deploy` script validates a public HTTPS API URL, builds, then `firebase deploy --only hosting:vantian-xtramile-demo`. Run it with `pnpm run deploy` (plain `pnpm deploy` is a built-in pnpm command). No Functions, Auth, Firestore or SDK.

## 14. Testing

- All automated tests run **offline** — zero live network calls. Replace every provider with fakes / fake `HttpMessageHandler`.
- Backend: xUnit, NSubstitute, WebApplicationFactory, real SQLite in-memory with unique DB per test and verification via a fresh DbContext.
- Required coverage: temperature conversion (32→0, 212→100, -40→-40, 0→≈-17.7778, 98.6→37, fractional), dew point (100 %, 0, invalid, missing), isolated query handlers, validation, command persistence, repository filtering, provider mapping/timeout/malformed, API routes + ProblemDetails, CORS allowed/disallowed/preflight/error/override.
- Frontend: Vitest + React Testing Library with mocked network — selection flow, cancellation, rendering, note submission, errors, themes, reduced motion.
- Arrange–Act–Assert with meaningful comments. Manual `.http` files under `Backend/src/WeatherExplorer.Api/Http/` are separate from automated tests.

## 15. Commands

```bash
# Backend (from Backend/)
dotnet build
dotnet test

# Frontend (from Frontend/)
pnpm install --frozen-lockfile
pnpm lint
pnpm test
pnpm build

# Containers (from root)
docker compose up --build
docker compose down
```
