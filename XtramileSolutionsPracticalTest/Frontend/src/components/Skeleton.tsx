/** Props for {@link Skeleton}. */
export interface SkeletonProps {
  /** Tailwind sizing/shape classes, e.g. `h-6 w-32`. */
  readonly className?: string
}

/**
 * Loading placeholder that mirrors the shape of the content it stands in for, so the layout does not jump when data
 * arrives. Hidden from assistive technology: the surrounding region announces the loading state instead.
 * The pulse only runs when the user has not requested reduced motion.
 */
export function Skeleton({ className = '' }: SkeletonProps) {
  return <div aria-hidden="true" className={`rounded-lg bg-surface-strong motion-safe:animate-pulse ${className}`} />
}
