/**
 * Vite + Vitest configuration.
 *
 * - React and Tailwind CSS v4 run as Vite plugins (no PostCSS config needed).
 * - Ports are fixed with `strictPort` so the URLs in the backend CORS allow-list (5173 dev, 4173 preview)
 *   always match; Vite fails instead of silently moving to another port.
 * - There is deliberately no dev proxy: the browser calls the API at `VITE_API_BASE_URL` directly, exactly as in
 *   production, so CORS problems surface locally instead of after deployment.
 * - Tests run in jsdom with network calls mocked at the Axios adapter level; no test reaches a real server.
 */
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    strictPort: true,
  },
  preview: {
    port: 4173,
    strictPort: true,
  },
  build: {
    sourcemap: false,
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    restoreMocks: true,
    css: false,
  },
})
