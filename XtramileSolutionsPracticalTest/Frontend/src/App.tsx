import { ToastProvider } from './components/toast/ToastProvider.tsx'
import type { AppEnvironment } from './config/environment.ts'
import { AppLayout } from './layouts/AppLayout.tsx'
import { DashboardPage } from './pages/DashboardPage.tsx'

/** Props for {@link App}. */
export interface AppProps {
  /** Validated configuration, passed in so the shell never reads `import.meta.env` directly. */
  readonly environment: AppEnvironment
}

/** Application root: global providers, then layout and the dashboard page. */
export function App({ environment }: AppProps) {
  return (
    <ToastProvider>
      <AppLayout appName={environment.appName} appVersion={environment.appVersion}>
        <DashboardPage />
      </AppLayout>
    </ToastProvider>
  )
}
