/**
 * Pre-deploy guard for Firebase Hosting, run by `pnpm run deploy` before the build.
 *
 * Resolves VITE_API_BASE_URL exactly as `vite build` will for production mode (process environment first, then
 * `.env.production.local`, `.env.production`, `.env.local`, `.env`) and refuses to continue unless it is a public HTTPS
 * URL that is not loopback and not the committed placeholder. Vite embeds the value at build time, so a wrong value
 * would ship a site that cannot reach its API — failing here is far cheaper.
 *
 * Usage: node scripts/validate-deploy-env.ts   (Node 24 runs TypeScript directly; exit code 1 on failure)
 */
import { fileURLToPath } from 'node:url'
import { loadEnv } from 'vite'
import { checkDeployApiUrl } from '../src/config/apiUrl.ts'

const projectRoot = fileURLToPath(new URL('..', import.meta.url))
const env = loadEnv('production', projectRoot, 'VITE_')
const result = checkDeployApiUrl(env['VITE_API_BASE_URL'])

if (!result.ok) {
  console.error('Deployment blocked: the production API URL is not deployable.')
  for (const problem of result.problems) console.error(`  - ${problem}`)
  console.error('Set VITE_API_BASE_URL in .env.production (or the environment) to the public HTTPS backend URL, e.g.')
  console.error('  VITE_API_BASE_URL=https://weather-api.example-host.app pnpm run deploy')
  process.exit(1)
}

process.stdout.write(`Deployment API URL OK: ${result.url}\n`)
