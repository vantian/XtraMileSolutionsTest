# syntax=docker/dockerfile:1
#
# Weather Explorer web image. Build context: ./Frontend (independent of the backend).
#   docker build -t weather-explorer-web --build-arg VITE_API_BASE_URL=http://localhost:5080 ./Frontend
#   docker run --rm -p 3000:8080 weather-explorer-web
#
# VITE_API_BASE_URL is embedded into the JavaScript bundle at BUILD time: changing it needs a rebuild, and setting it
# on a running container has no effect. It is public by nature — never pass secrets (e.g. provider API keys) as build
# arguments. Without the argument, .env.production is used.

# ---------------------------------------------------------------------------------------------------------------------
# Stage 1 — build: pinned Node LTS + pinned pnpm (matching package.json "packageManager"), reproducible install from
# the lockfile, then type-check and bundle with Vite. Manifest files are copied first so the dependency layer is
# cached until package.json or the lockfile changes.
# ---------------------------------------------------------------------------------------------------------------------
FROM node:24.13-alpine AS build
WORKDIR /app

RUN npm install --global pnpm@11.8.0 && pnpm --version

# pnpm-workspace.yaml carries the install-script decisions (allowBuilds) that a frozen install requires.
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml ./
RUN pnpm install --frozen-lockfile

COPY . .

ARG VITE_API_BASE_URL
# An unset or empty build arg must not override .env.production with an empty value.
RUN if [ -z "${VITE_API_BASE_URL}" ]; then unset VITE_API_BASE_URL; fi && pnpm build

# ---------------------------------------------------------------------------------------------------------------------
# Stage 2 — runtime: unprivileged Nginx (runs as a non-root user, listens on 8080) serving only the static bundle.
# No Node.js, sources or node_modules in this image. nginx.conf provides the SPA fallback and cache headers.
# ---------------------------------------------------------------------------------------------------------------------
FROM nginxinc/nginx-unprivileged:1.29-alpine AS runtime

COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 8080

# busybox wget ships with the Alpine base image; /healthz is answered by Nginx itself.
HEALTHCHECK --interval=30s --timeout=5s --start-period=5s --retries=3 \
  CMD wget --quiet --spider http://127.0.0.1:8080/healthz || exit 1
