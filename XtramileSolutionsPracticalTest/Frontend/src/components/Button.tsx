import { LoaderCircle } from 'lucide-react'
import type { ButtonHTMLAttributes, ReactNode } from 'react'

/** Visual style of a {@link Button}. */
export type ButtonVariant = 'primary' | 'ghost'

/** Props for {@link Button}: native button attributes plus variant and loading state. */
export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  readonly variant?: ButtonVariant
  /** Shows a spinner, sets `aria-busy` and disables the button so a request cannot be submitted twice. */
  readonly loading?: boolean
  readonly icon?: ReactNode
}

const variantClasses: Record<ButtonVariant, string> = {
  primary: 'bg-accent-strong text-white hover:bg-accent focus-visible:bg-accent',
  ghost: 'bg-surface text-ink hover:bg-surface-strong border border-surface-border',
}

/**
 * Accessible button. Defaults to `type="button"` so it never submits a form by accident; pass `type="submit"` explicitly.
 * While `loading`, it is disabled (ignores clicks) and announces `aria-busy`. Pressing scales it to 97 % as tactile
 * feedback (CSS transform, removed by the global reduced-motion rule).
 */
export function Button({ variant = 'primary', loading = false, icon, disabled, children, className = '', type = 'button', ...rest }: ButtonProps) {
  return (
    <button
      type={type}
      disabled={disabled === true || loading}
      aria-busy={loading || undefined}
      className={`inline-flex min-h-11 items-center justify-center gap-2 rounded-xl px-4 py-2 text-sm font-semibold transition-[background-color,transform] duration-200 ease-(--ease-standard) active:scale-[0.97] disabled:active:scale-100 disabled:cursor-not-allowed disabled:opacity-60 ${variantClasses[variant]} ${className}`}
      {...rest}
    >
      {loading ? <LoaderCircle aria-hidden="true" className="size-4 motion-safe:animate-spin" /> : icon}
      {children}
    </button>
  )
}
