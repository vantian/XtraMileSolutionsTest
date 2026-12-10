import { CloudOff, RotateCcw, TriangleAlert } from 'lucide-react'
import type { ReactNode } from 'react'
import { Button } from './Button.tsx'

/** Props for {@link ErrorState}. */
export interface ErrorStateProps {
  readonly title: string
  readonly message: string
  /** When provided, a "Try again" button re-runs the failed request. */
  readonly onRetry?: () => void
}

/**
 * Inline error panel with an optional retry action. `role="alert"` makes screen readers announce it immediately,
 * because it replaces content the user was waiting for.
 */
export function ErrorState({ title, message, onRetry }: ErrorStateProps) {
  return (
    <div role="alert" className="flex flex-col items-center gap-3 py-6 text-center">
      <TriangleAlert aria-hidden="true" className="size-8 text-danger" />
      <div>
        <p className="font-semibold">{title}</p>
        <p className="text-sm text-ink-muted">{message}</p>
      </div>
      {onRetry !== undefined && (
        <Button variant="ghost" icon={<RotateCcw aria-hidden="true" className="size-4" />} onClick={onRetry}>
          Try again
        </Button>
      )}
    </div>
  )
}

/** Props for {@link EmptyState}. */
export interface EmptyStateProps {
  readonly title: string
  readonly description?: string
  /** Decorative icon; defaults to a cloud. */
  readonly icon?: ReactNode
}

/** Neutral "nothing here yet" message, e.g. before a city is chosen or when no notes exist. */
export function EmptyState({ title, description, icon }: EmptyStateProps) {
  return (
    <div className="flex flex-col items-center gap-2 py-6 text-center">
      {icon ?? <CloudOff aria-hidden="true" className="size-8 text-ink-muted" />}
      <p className="font-semibold">{title}</p>
      {description !== undefined && <p className="max-w-sm text-sm text-ink-muted">{description}</p>}
    </div>
  )
}
