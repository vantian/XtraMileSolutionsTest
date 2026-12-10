FROM node:24-slim AS build
WORKDIR /app
RUN npm install --global pnpm@11.8.0
COPY weather-app/package.json weather-app/pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile
COPY weather-app/ ./
RUN pnpm build

FROM nginx:stable-alpine AS final
ENV API_URL=http://backend:8080
COPY nginx.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
