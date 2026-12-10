import { CloudSun } from 'lucide-react'
import type { ReactNode } from 'react'

/** Props for {@link AppLayout}. */
export interface AppLayoutProps {
  readonly appName: string
  readonly appVersion: string
  readonly children: ReactNode
}

/**
 * Page chrome: header, a single `<main>` landmark, and a footer. Mobile-first: one column with comfortable padding,
 * widening to a centered container on larger screens. Safe-area padding keeps content clear of notches.
 */
export function AppLayout({ appName, appVersion, children }: AppLayoutProps) {
  return (
    <div className="mx-auto flex min-h-dvh w-full max-w-5xl flex-col px-4 pt-[max(1rem,env(safe-area-inset-top))] pb-[max(1rem,env(safe-area-inset-bottom))] sm:px-6">
      <header className="flex items-center gap-3 py-4">
        <CloudSun aria-hidden="true" className="size-8 text-accent" />
        <h1 className="text-xl font-bold tracking-tight sm:text-2xl">{appName}</h1>
      </header>
      <main className="flex flex-1 flex-col gap-4 sm:gap-6">{children}</main>
      <footer className="py-6 text-center text-xs text-ink-muted">
        {appName} v{appVersion} · Weather data by OpenWeatherMap · Locations by CountriesNow
      </footer>
    </div>
  )
}
