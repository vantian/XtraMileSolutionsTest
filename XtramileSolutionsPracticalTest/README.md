# Weather Explorer

Xtramile Solutions .NET practical assessment 2026. Users pick a country and a city, view the current weather, and save weather notes.

> **Status:** Phase 1 (foundation) is complete. This README will be completed in Phase 12. Scope and decisions: [docs/PRD.md](docs/PRD.md). Plan: [docs/IMPLEMENTATION_PLAN.md](docs/IMPLEMENTATION_PLAN.md). Requirement coverage: [docs/REQUIREMENTS_TRACEABILITY.md](docs/REQUIREMENTS_TRACEABILITY.md).

## Repository layout

```text
Backend/   .NET 11 Minimal API (folder-based Clean/Onion layers) and the test projects
Frontend/  React + TypeScript + Vite client (added in Phase 7)
docs/      PRD, implementation plan, traceability, assessment brief
AGENTS.md  AI assistant rules (CLAUDE.md imports it)
```

## Verified toolchain (Phase 1, 2026-12-10)

| Tool / package | Version |
|---|---|
| .NET SDK (pinned in `Backend/global.json`, latestPatch roll-forward) | 11.0.101 |
| Target framework | net11.0 |
| Microsoft.EntityFrameworkCore.Sqlite | 11.0.1 |
| Mediator.SourceGenerator / Mediator.Abstractions | 3.0.2 |
| FluentValidation (+ DependencyInjectionExtensions) | 12.2.0 |
| Microsoft.AspNetCore.OpenApi | 11.0.1 |
| Microsoft.Extensions.Http.Resilience | 11.1.0 |
| Scalar.AspNetCore | 3.4.4 |
| xunit.v3 (Microsoft.Testing.Platform runner) | 4.0.4 |
| NSubstitute | 6.2.0 |
| Microsoft.AspNetCore.Mvc.Testing | 11.0.1 |
| Container images (tags confirmed to exist) | `mcr.microsoft.com/dotnet/sdk:11.0.101`, `mcr.microsoft.com/dotnet/aspnet:11.0.1` |
| Node / pnpm (local) | 24.x LTS / 11.8.0 |
| Docker (local) | 29.7.2 |

Package versions are pinned centrally in `Backend/Directory.Packages.props`. MediatR and EF Core InMemory are intentionally not used (see PRD §13, decisions D-01 and D-04).

## Backend quick start

```bash
cd Backend
dotnet build
dotnet test
dotnet run --project src/WeatherExplorer.Api   # http://localhost:5080
```

`dotnet test` uses the Microsoft.Testing.Platform runner, which `Backend/global.json` opts into. This is required by xunit.v3 on the .NET 10+ SDK.
