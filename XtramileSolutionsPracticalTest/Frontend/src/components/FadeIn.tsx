import { motion } from 'motion/react'
import type { ReactNode } from 'react'
import { durations, easeStandard } from '../styles/motion.ts'

/** Props for {@link FadeIn}. */
export interface FadeInProps {
  readonly children: ReactNode
  readonly className?: string
}

/**
 * Entrance transition used when a panel switches state (loading → loaded, error, empty): fade in and rise 8 px over
 * 250 ms. Deliberately enter-only: the previous state is removed at once, so content is never blocked waiting for
 * an exit animation. Under reduced motion, Motion skips the transform and only the opacity fade remains.
 */
export function FadeIn({ children, className }: FadeInProps) {
  return (
    <motion.div
      className={className}
      initial={{ opacity: 0, y: 8 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: durations.standard, ease: easeStandard }}
    >
      {children}
    </motion.div>
  )
}
