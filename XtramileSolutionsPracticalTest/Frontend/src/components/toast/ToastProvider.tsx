import { CircleAlert, CircleCheck, Info, X } from 'lucide-react'
import { AnimatePresence, motion } from 'motion/react'
import { useCallback, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { durations, easeStandard } from '../../styles/motion.ts'
import { ToastContext, type Toast, type ToastApi, type ToastTone } from './toastContext.ts'

/** How long each tone stays on screen; errors linger longer so they can be read. */
const DISMISS_AFTER_MS: Record<ToastTone, number> = { success: 4000, info: 4000, error: 7000 }

const toneStyles: Record<ToastTone, { icon: ReactNode; className: string }> = {
  success: { icon: <CircleCheck aria-hidden="true" className="size-5 text-success" />, className: 'border-success/40' },
  error: { icon: <CircleAlert aria-hidden="true" className="size-5 text-danger" />, className: 'border-danger/40' },
  info: { icon: <Info aria-hidden="true" className="size-5 text-accent" />, className: 'border-accent/40' },
}

/**
 * Provides toast notifications to the tree and renders them in a fixed corner region.
 *
 * Accessibility: the region is an `aria-live="polite"` status landmark, so messages are announced without stealing
 * focus; every toast has an explicit dismiss button. Timers are tracked and cleared on dismiss/unmount to avoid
 * state updates after the provider is gone.
 *
 * Animation: toasts rise in and fade out (200–250 ms, transform/opacity); neighbours reflow smoothly via `layout`.
 */
export function ToastProvider({ children }: { readonly children: ReactNode }) {
  const [toasts, setToasts] = useState<readonly Toast[]>([])
  const nextId = useRef(1)
  const timers = useRef(new Map<number, ReturnType<typeof setTimeout>>())

  const dismiss = useCallback((id: number) => {
    const timer = timers.current.get(id)
    if (timer !== undefined) {
      clearTimeout(timer)
      timers.current.delete(id)
    }
    setToasts((current) => current.filter((toast) => toast.id !== id))
  }, [])

  const show = useCallback(
    (tone: ToastTone, message: string) => {
      const id = nextId.current++
      setToasts((current) => [...current, { id, tone, message }])
      timers.current.set(
        id,
        setTimeout(() => dismiss(id), DISMISS_AFTER_MS[tone]),
      )
      return id
    },
    [dismiss],
  )

  useEffect(() => {
    const activeTimers = timers.current
    return () => {
      activeTimers.forEach(clearTimeout)
      activeTimers.clear()
    }
  }, [])

  const api = useMemo<ToastApi>(() => ({ show, dismiss }), [show, dismiss])

  return (
    <ToastContext.Provider value={api}>
      {children}
      <div
        // A live-region div is the standard toast pattern; <output> is meant for form calculation results.
        // oxlint-disable-next-line jsx-a11y/prefer-tag-over-role
        role="status"
        aria-live="polite"
        aria-label="Notifications"
        className="pointer-events-none fixed inset-x-0 bottom-0 z-50 flex flex-col items-center gap-2 p-4 sm:items-end"
      >
        <AnimatePresence initial={false}>
          {toasts.map((toast) => (
          <motion.div
            key={toast.id}
            layout
            initial={{ opacity: 0, y: 16, scale: 0.98 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: 8, transition: { duration: durations.fast } }}
            transition={{ duration: durations.standard, ease: easeStandard }}
            className={`glass-panel pointer-events-auto flex w-full max-w-sm items-start gap-3 border px-4 py-3 ${toneStyles[toast.tone].className}`}
          >
            {toneStyles[toast.tone].icon}
            <p className="flex-1 text-sm">{toast.message}</p>
            <button
              type="button"
              onClick={() => dismiss(toast.id)}
              aria-label="Dismiss notification"
              className="rounded-md p-1 text-ink-muted hover:text-ink"
            >
              <X aria-hidden="true" className="size-4" />
            </button>
          </motion.div>
          ))}
        </AnimatePresence>
      </div>
    </ToastContext.Provider>
  )
}
