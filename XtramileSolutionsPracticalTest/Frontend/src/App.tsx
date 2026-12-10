import { MotionConfig } from 'motion/react'
import { ToastProvider } from './components/toast/ToastProvider.tsx'
import type { AppEnvironment } from './config/environment.ts'
import { AppLayout } from './layouts/AppLayout.tsx'
import { DashboardPage } from './pages/DashboardPage.tsx'
import { durations, easeStandard } from './styles/motion.ts'

/** Props for {@link App}. */
export interface AppProps {
  /** Validated configuration, passed in so the shell never reads `import.meta.env` directly. */
  readonly environment: AppEnvironment
}

/**
 * Application root: global providers, then layout and the dashboard page.
 *
 * `MotionConfig reducedMotion="user"` makes every Motion animation follow the OS "reduce motion" setting (transform
 * animations are skipped, opacity fades remain), and components read the same setting via `useReducedMotionConfig`
 * to drop decorative loops entirely. The default transition is the standard 250 ms ease.
 */
export function App({ environment }: AppProps) {
  return (
    <MotionConfig reducedMotion="user" transition={{ duration: durations.standard, ease: easeStandard }}>
      <ToastProvider>
        <AppLayout appName={environment.appName} appVersion={environment.appVersion}>
          <DashboardPage />
        </AppLayout>
      </ToastProvider>
    </MotionConfig>
  )
}
