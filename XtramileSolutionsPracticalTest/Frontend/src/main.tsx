import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { App } from './App.tsx'
import { ConfigurationError } from './components/ConfigurationError.tsx'
import { EnvironmentError, getEnvironment } from './config/environment.ts'
import './styles/index.css'

/**
 * Entry point: validates build-time configuration first, then renders either the app or a readable configuration
 * error. Validating here (not at module load) means a bad VITE_* value can never produce a blank page.
 */
const container = document.getElementById('root')
if (container === null) {
  throw new Error('Root element #root is missing from index.html.')
}

const root = createRoot(container)

try {
  const environment = getEnvironment()
  document.title = environment.appName
  root.render(
    <StrictMode>
      <App environment={environment} />
    </StrictMode>,
  )
} catch (error) {
  if (!(error instanceof EnvironmentError)) {
    throw error
  }
  console.error(error.message)
  root.render(<ConfigurationError problems={error.problems} />)
}
