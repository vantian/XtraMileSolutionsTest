# syntax=docker/dockerfile:1
#
# Weather Explorer API image. Build context: ./Backend (independent of the frontend).
#   docker build -t weather-explorer-api ./Backend
#   docker run --rm -p 5080:8080 -e OpenWeatherMap__ApiKey=<key> weather-explorer-api
#
# Tags are pinned to the versions verified in Phase 1 (SDK must match Backend/global.json).
# The OpenWeatherMap key is supplied ONLY at run time (environment variable); it is never a build argument and never
# baked into a layer.

# ---------------------------------------------------------------------------------------------------------------------
# Stage 1 — build: restore and publish a Release build with the .NET SDK.
# Project/props files are copied first so the restore layer is cached until dependencies change; source edits then
# only re-run the publish step. The root .editorconfig is outside this context, so the container build is never
# stricter than the local `dotnet build`, which remains the quality gate.
# ---------------------------------------------------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:11.0.101 AS build
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./
# One project per Clean Architecture layer; the Api project references the other three transitively.
COPY src/WeatherExplorer.Domain/WeatherExplorer.Domain.csproj src/WeatherExplorer.Domain/
COPY src/WeatherExplorer.Application/WeatherExplorer.Application.csproj src/WeatherExplorer.Application/
COPY src/WeatherExplorer.Infrastructure/WeatherExplorer.Infrastructure.csproj src/WeatherExplorer.Infrastructure/
COPY src/WeatherExplorer.Api/WeatherExplorer.Api.csproj src/WeatherExplorer.Api/
RUN dotnet restore src/WeatherExplorer.Api/WeatherExplorer.Api.csproj

COPY src/ src/
RUN dotnet publish src/WeatherExplorer.Api/WeatherExplorer.Api.csproj \
      --configuration Release \
      --no-restore \
      --output /app/publish \
      -p:UseAppHost=false

# ---------------------------------------------------------------------------------------------------------------------
# Stage 2 — runtime: ASP.NET Core runtime only (no SDK, no sources), running as the image's non-root `app` user.
# Plain HTTP on 8080: TLS is terminated by the host/platform in front of the container, so there is no HTTPS
# redirection here. Data lives in SQLite in-memory: it is lost when the container stops; run a single replica.
# ---------------------------------------------------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:11.0.1 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_NOLOGO=1

COPY --from=build --chown=app:app /app/publish ./

USER $APP_UID
EXPOSE 8080

# Liveness probe without curl/wget (not present in the runtime image): bash's /dev/tcp sends a raw HTTP request to
# /health and succeeds only on a 200 status line.
HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
  CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /health HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && head -n 1 <&3 | grep -q ' 200 '"]

ENTRYPOINT ["dotnet", "WeatherExplorer.Api.dll"]
