import { ChevronDown } from 'lucide-react'
import { useId } from 'react'

/** One option of a {@link SelectField}. */
export interface SelectOption {
  readonly value: string
  readonly label: string
}

/** Props for {@link SelectField}. */
export interface SelectFieldProps {
  readonly label: string
  readonly value: string
  readonly options: readonly SelectOption[]
  readonly onChange: (value: string) => void
  /** Text of the empty first option, e.g. "Select a country". */
  readonly placeholder: string
  readonly disabled?: boolean
  /** Replaces the placeholder with "Loading…" and marks the control busy while options are fetched. */
  readonly loading?: boolean
  /** Short help text under the control (e.g. why it is disabled). */
  readonly hint?: string
}

/**
 * Labelled native `<select>`. A native control is used on purpose: it is keyboard and screen-reader accessible on every
 * platform and gives mobile users the OS picker. The label is programmatically associated via `useId`.
 */
export function SelectField({ label, value, options, onChange, placeholder, disabled = false, loading = false, hint }: SelectFieldProps) {
  const id = useId()
  const hintId = `${id}-hint`

  return (
    <div className="flex flex-col gap-1.5">
      <label htmlFor={id} className="text-sm font-medium text-ink-muted">
        {label}
      </label>
      <div className="relative">
        <select
          id={id}
          value={value}
          disabled={disabled || loading}
          aria-busy={loading || undefined}
          aria-describedby={hint === undefined ? undefined : hintId}
          onChange={(event) => onChange(event.target.value)}
          className="min-h-11 w-full appearance-none rounded-xl border border-surface-border bg-surface px-4 py-2 pr-10 text-base text-ink transition-colors duration-200 hover:bg-surface-strong disabled:cursor-not-allowed disabled:opacity-60"
        >
          <option value="" disabled>
            {loading ? 'Loading…' : placeholder}
          </option>
          {options.map((option) => (
            <option key={option.value} value={option.value}>
              {option.label}
            </option>
          ))}
        </select>
        <ChevronDown aria-hidden="true" className="pointer-events-none absolute top-1/2 right-3 size-4 -translate-y-1/2 text-ink-muted" />
      </div>
      {hint !== undefined && (
        <p id={hintId} className="text-xs text-ink-muted">
          {hint}
        </p>
      )}
    </div>
  )
}
