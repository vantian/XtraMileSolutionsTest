import { createContext } from 'react'

/** Toast severity; drives icon, colour and how long the toast stays visible. */
export type ToastTone = 'success' | 'error' | 'info'

/** A notification currently on screen. */
export interface Toast {
  readonly id: number
  readonly tone: ToastTone
  readonly message: string
}

/** API exposed to components through `useToast`. */
export interface ToastApi {
  /** Shows a toast and returns its id. */
  readonly show: (tone: ToastTone, message: string) => number
  /** Removes a toast early (e.g. the user dismissed it). */
  readonly dismiss: (id: number) => void
}

/** Context carrying the toast API; `null` outside a `ToastProvider`. */
export const ToastContext = createContext<ToastApi | null>(null)
