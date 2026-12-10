# Weather Explorer — AI Agent Master Implementation Prompt

Act as a Senior .NET Architect and Full-Stack Engineer implementing the Xtramile Solutions practical assessment. Read the original assessment PDF and `docs/PRD.md` (v1.3) before making decisions. Preserve every assessment requirement; document intentional deviations. Do not claim that source-generated Mediator is MediatR. Use English throughout.

## Mandatory project rules

- Use .NET 11, ASP.NET Core Minimal API, Clean Architecture with folder-based separation and CQRS using free Mediator.SourceGenerator + Mediator.Abstractions. Do not install MediatR or EF Core InMemory. Verify official SDK, NuGet and container compatibility and pin versions. Do not silently downgrade.
- Repository must contain separate top-level `Backend/` and `Frontend/` directories. Place solution, API and tests inside Backend; React project, Firebase files and frontend dependencies inside Frontend. Each directory has its own Dockerfile and .dockerignore. Root contains compose.yaml, AGENTS.md, README.md, docs and editor configuration.
- Domain is framework-independent. Application owns CQRS requests/handlers, DTOs, validators and interfaces. Infrastructure implements EF Core repositories and external providers. Presentation contains thin endpoint registration, ProblemDetails, CORS and composition. Keep Program.cs clean. Enforce inward dependencies and feature modules. Avoid generic repository abstractions, unnecessary patterns, AutoMapper for simple mappings, microservices and background jobs.
- Use PascalCase, I-prefixed interfaces, camelCase locals, _camelCase fields, file-scoped namespaces, primary constructors where appropriate, nullable reference types, strong DTOs, async methods and cancellation tokens, UTC timestamps, explicit mappings and structured logging. Every authored class, interface and method requires meaningful XML documentation or explanatory comments. Add JSDoc for React components/hooks/services/functions. Explain flow, purpose, business rules, formulas, external integration, database lifetime, configuration, exception handling, Docker stages and test intent. Never add redundant comments that merely restate syntax.

## Backend implementation

Implement countries, cities by country, current weather by city and countryCode, create weather note, list notes filtered by location, get note by ID and lightweight /health. Follow exact routes and contracts in PRD. Return 201 Created with resource ID and Location after actual persistence. Use FluentValidation centralized pipeline and scoped mediator handlers. Use ProblemDetails with correct HTTP status codes and no secrets or stack traces in responses.

Use typed HttpClient and abstractions ICountryService and IWeatherService. CountriesNow is the proposed location provider; verify API contracts. Cache successful location data, not failures. OpenWeatherMap Current Weather uses imperial units. Domain converts Fahrenheit to Celsius and estimates dew point with Magnus approximation when unavailable; label estimate and handle invalid humidity. Convert mph to km/h and return all assessment metrics including UTC, direction, visibility, pressure, sky, humidity and both temperatures. Use safe URL encoding and redact API key. No browser direct provider requests.

Use EF Core 11 SQLite In-Memory relational provider, named shared memory database with dedicated open keeper connection and scoped DbContexts, schema initialization and proper disposal. All reads explicitly AsNoTracking; writes async and SaveChangesAsync; verify using fresh context. Document restart loss and single-replica demo constraint. Use entity configuration in Infrastructure. No IQueryable outside infrastructure.

## Frontend implementation

Use React strict TypeScript, Vite, pnpm, Tailwind CSS v4 via Vite plugin, Motion for React, Lucide React and centralized Axios. No Bootstrap, Redux, Material UI or Firebase SDK. Organize by locations/weather/weather-notes modules. Use React hooks, cancellation and stale-response protection. Load countries, reset city on country selection, load cities, weather and notes, and provide validated note form with feedback. Include loading, empty, error and retry states.

Build polished mobile-first animated weather dashboard: dynamic sunny/cloudy/rainy/night backgrounds derived from provider, subtle animated icons, temperature transitions, staggered metric cards, skeletons, note animations and toasts. Use accessible controls and reduced-motion support via Motion and CSS. Favor transform/opacity, reusable animations and centralized Tailwind tokens. No heavy particle engines.

## Configuration and CORS

No .NET User Secrets, external secret managers or cloud authentication for local execution. Use appsettings.json, appsettings.Development.json and standard env overrides. Configuration files can be committed for assessment; prefer placeholder/disposable credentials, never place provider keys in frontend or Docker build args. Frontend uses .env, .env.development, .env.production and .env.example, typed validated environment module and `VITE_API_BASE_URL`. Local backend http://localhost:5080, production backend configurable HTTPS. Allow loopback HTTP for local Docker builds; reject insecure public deployment URLs. Vite variables are embedded at build time; rebuild when changed. No hardcoded backend URLs in feature code. Use Axios withCredentials false, no Vite proxy or no-cors workaround. Vite dev 5173 strictPort; preview 4173.

Implement named FrontendCorsPolicy configured by Cors:AllowedOrigins with these defaults:

- http://localhost:5173
- https://localhost:5173
- http://localhost:4173
- http://localhost:5000
- http://localhost:3000
- https://vantian-xtramile-demo.web.app
- https://vantian-xtramile-demo.firebaseapp.com

Use strongly typed options, validated explicit origins, allowed methods/headers, preflight caching, no wildcard or credentials. Apply CORS after routing and before endpoint execution; verify successful and error responses. Support environment overrides and document that CORS is not authentication.

## Docker deliverables

Create `Backend/Dockerfile`, `Backend/.dockerignore`, `Frontend/Dockerfile`, `Frontend/.dockerignore`, `Frontend/nginx.conf`, and root `compose.yaml`. Use multi-stage builds and pinned verified base images, non-root runtime where supported, documented ports and meaningful comments. Build contexts are ./Backend and ./Frontend respectively.

Backend: official .NET 11 SDK build stage and ASP.NET 11 runtime stage, restore/publish Release, copy only published files, listen on 8080 and expose 5080:8080 for local demo. Entry point WeatherExplorer.Api.dll; configure provider API key at runtime via env. Include /health and suitable probe, do not assume curl exists. Avoid TLS redirect issues behind ingress; public HTTPS terminated at trusted ingress. SQLite remains memory-only and resets on restart.

Frontend: supported pinned Node LTS + explicitly pinned pnpm builder, frozen lockfile install, Vite build, unprivileged Nginx static runtime on 8080. Build arg VITE_API_BASE_URL overrides .env.production if provided. Serve SPA fallback, no-cache HTML and immutable hashed assets. Expose 3000:8080 locally. No Node or build tools in runtime. Do not pretend runtime env changes a prebuilt Vite bundle. Browser API URL must be host-accessible, not Compose DNS.

Compose: backend and frontend services with independent contexts, local ports 5080 and 3000, runtime backend key from environment, frontend build arg configurable with loopback default. Document commands:

```bash
docker build -t weather-explorer-api ./Backend
docker run --rm -p 5080:8080 -e OpenWeatherMap__ApiKey=YOUR_API_KEY weather-explorer-api
docker build --build-arg VITE_API_BASE_URL=http://localhost:5080 -t weather-explorer-web ./Frontend
docker run --rm -p 3000:8080 weather-explorer-web
docker compose up --build
docker compose down
```

Verify independent builds and Compose smoke tests when Docker is available. Report unavailable tooling instead of fabricating results.

## Firebase Hosting deliverables

Frontend Firebase Hosting site ID and target `vantian-xtramile-demo`. Expected URLs https://vantian-xtramile-demo.web.app and https://vantian-xtramile-demo.firebaseapp.com. Project ID is not necessarily site ID. Include firebase.json (dist, SPA rewrite, cache rules), .firebaserc target mapping, firebase-tools dev dependency, and `pnpm deploy` script that validates public HTTPS API URL, builds and deploys only the named target. Document Firebase login, project selection, site listing/creation if absent, target:apply and deployment. Firebase Hosting is independent of Docker; do not use Functions or Firebase SDK. Do not create resources or deploy without explicit approval. Verify site availability, actual project and deployed API URL before claiming deployment success.

## Testing

All automated tests must run offline after dependency restore, zero live external network requests. Use xUnit, NSubstitute, WebApplicationFactory, real SQLite In-Memory for persistence, fake HTTP handlers and providers. Test domain conversion freezing/boiling/negative/fractional values, dew point edge cases, isolated query handlers, validation, command persistence with fresh DbContext, repository filtering, HTTP mappings and failure scenarios, API routes and ProblemDetails. Test CORS GET/POST preflight for localhost, Docker and Firebase origins, disallowed origins, errors and configuration overrides. Frontend Vitest/React Testing Library with mocked network tests location selection, cancellation, rendering, note submission, themes and reduced motion. Arrange–Act–Assert and meaningful comments.

Provide `Backend/src/WeatherExplorer.Api/Http/Countries.http`, `Weather.http`, `WeatherNotes.http`, `Cors.http` with success, invalid input, not found, persistence and preflight examples, plus health request. Manual live smoke tests are separate from offline tests.

## Execution plan

**Start in planning mode. Do not implement application code until the PRD and plan are reviewed and approved.** First create or update:

1. docs/PRD.md — copy the supplied v1.3 PRD into repository and refine only with documented decisions.
2. AGENTS.md — mandatory architecture, coding, comments, frontend, configuration, Docker, Firebase and testing rules from this prompt.
3. docs/IMPLEMENTATION_PLAN.md — detailed phase tasks, dependencies, expected files, acceptance checks, build/test commands and risks.
4. docs/REQUIREMENTS_TRACEABILITY.md — map every original assessment requirement to PRD ID, component, phase, tests and status (initially Pending).

After approval implement one phase at a time:

| Phase | Work |
|---|---|
| 1 | Foundation, separated directories, tool/package versions |
| 2 | Domain and domain tests |
| 3 | Application CQRS and validation |
| 4 | Infrastructure and relational persistence |
| 5 | Minimal API, error handling, CORS, Scalar, HTTP files |
| 6 | Offline backend testing |
| 7 | React/Tailwind foundation and configuration |
| 8 | Location/weather/notes features |
| 9 | Animated, responsive, accessible UI |
| 10 | Dockerfiles, Nginx and Compose |
| 11 | Firebase hosting configuration and scripts |
| 12 | QA, traceability, README and delivery |

For each phase: inspect existing files, state decisions, make focused changes, build/test relevant projects, fix failures, update status with actual evidence, and report blockers. Use `dotnet build` and `dotnet test` from Backend; `pnpm install --frozen-lockfile`, `pnpm lint`, `pnpm test`, `pnpm build` from Frontend once manifests/lockfiles are created. Run Docker builds and smoke tests where possible. Do not bypass failures or add unrelated scope. Do not claim tests ran if they did not.

Final README must explain architecture and Mediator substitution, setup, local run, env configuration, HTTP files, test execution, SQLite limitations, Docker independent runs and Compose, Firebase setup and CORS troubleshooting. Record pending Firebase project ID, production backend URL, assessor acceptance, provider/package compatibility and actual deployment status. Distinguish required assessment scope from enhancements (notes retrieval, Motion, CountriesNow, Compose and frontend tests).

## Expected initial response

Return planning document paths, architecture summary, requirement conflicts, assumptions, technical risks and phase roadmap. Stop before implementation until approval. Subsequent implementation reports must list files changed, tests actually executed and unresolved blockers.
