import { useContext } from 'react'
import { ToastContext, type ToastApi } from './toastContext.ts'

/**
 * Access to toast notifications for success/error feedback (e.g. after saving a note).
 * @throws {Error} when used outside `ToastProvider`, which is a wiring bug that should fail loudly in development.
 */
export function useToast(): ToastApi {
  const api = useContext(ToastContext)
  if (api === null) {
    throw new Error('useToast must be used inside <ToastProvider>.')
  }
  return api
}
