/** Props for {@link ConfigurationError}. */
export interface ConfigurationErrorProps {
  readonly problems: readonly string[]
}

/**
 * Shown instead of the app when build-time configuration is invalid (e.g. an HTTP API URL for a public host).
 * A readable message beats a blank page; it is aimed at whoever built/deployed the frontend, and says that a rebuild
 * is required because Vite embeds the values at build time.
 */
export function ConfigurationError({ problems }: ConfigurationErrorProps) {
  return (
    <main className="mx-auto flex min-h-dvh max-w-xl flex-col justify-center gap-4 p-6">
      <h1 className="text-2xl font-bold">Weather Explorer is not configured correctly</h1>
      <ul className="list-disc space-y-1 pl-5 text-sm">
        {problems.map((problem) => (
          <li key={problem}>{problem}</li>
        ))}
      </ul>
      <p className="text-sm text-ink-muted">Fix the VITE_* values (see .env.example) and rebuild the frontend.</p>
    </main>
  )
}
