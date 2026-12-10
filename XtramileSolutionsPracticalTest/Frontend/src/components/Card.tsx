import type { HTMLAttributes } from 'react'

/** Props for {@link Card}: any section attributes, e.g. `aria-labelledby`. */
export type CardProps = HTMLAttributes<HTMLElement>

/**
 * Glass-style content panel (see the `glass-panel` utility in `styles/index.css`).
 * Renders a `<section>` so each card can be a labelled landmark for assistive technology.
 */
export function Card({ className = '', children, ...rest }: CardProps) {
  return (
    <section className={`glass-panel p-5 sm:p-6 ${className}`} {...rest}>
      {children}
    </section>
  )
}
